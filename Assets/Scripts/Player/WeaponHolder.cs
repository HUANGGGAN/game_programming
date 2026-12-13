using UnityEngine;
using UnityEngine.InputSystem;

public class WeaponHolder : MonoBehaviour
{
    [SerializeField] private SpriteRenderer weaponRenderer;
    [Header("Ranged Aim")]
    [SerializeField, Min(0.01f)] private float minimumAimDistance = 0.6f;
    [SerializeField] private Vector2 aimOrbitRadii = new Vector2(0.65f, 0.35f);
    [SerializeField] private float rangedYOffset = -0.25f;
    private WeaponSO equippedWeapon;
    private Player player;
    private Camera mainCamera;
    private float meleeSpinAngle;
    private Vector3 defaultLocalPosition, defaultLocalScale;
    private Vector2 playerFacingDirection = Vector2.down;
    private bool initialized, defaultFlipY;
    private Transform meleeAnimationMirror;
    private bool meleeAnimationOverride;
    public bool IsRanged => !meleeAnimationOverride && equippedWeapon != null && equippedWeapon is not MeleeSO;
    public void SetMeleeAnimationOverride(bool active)
    {
        EnsureInitialized();
        if (meleeAnimationOverride == active) return;
        meleeAnimationOverride = active;
        RefreshPose();
    }
    public Vector2 AimDirection { get; private set; } = Vector2.down;
    public Vector2 AimTarget { get; private set; }
    public float MinimumAimDistance => minimumAimDistance;

    private void Awake() => EnsureInitialized();
    private void EnsureInitialized()
    {
        if (initialized) return;
        initialized = true;
        defaultLocalPosition = transform.localPosition;
        defaultLocalScale = transform.localScale;
        mainCamera = Camera.main;
        player = GetComponentInParent<Player>();
        if (weaponRenderer == null) weaponRenderer = GetComponentInChildren<SpriteRenderer>();
        if (weaponRenderer != null) defaultFlipY = weaponRenderer.flipY;
        // Mirror outside the Animator so its existing rotation curves play in reverse on the left.
        // Its own hierarchy and clip bindings remain unchanged.
        Animator animator = weaponRenderer != null ? weaponRenderer.GetComponentInParent<Animator>() : null;
        if (animator != null && animator.transform != transform && animator.transform.IsChildOf(transform))
        {
            meleeAnimationMirror = new GameObject("Melee Animation Mirror").transform;
            meleeAnimationMirror.SetParent(animator.transform.parent, false);
            animator.transform.SetParent(meleeAnimationMirror, false);
        }
    }
    private void LateUpdate() => RefreshPose();
    public void SetMeleeSpin(float angle)
    {
        meleeSpinAngle = angle;
        if (initialized) ApplyPose();
    }
    public void SetEquippedWeapon(WeaponSO weapon)
    {
        EnsureInitialized();
        equippedWeapon = weapon;
        meleeSpinAngle = 0f;
        if (weaponRenderer != null) weaponRenderer.sprite = weapon != null ? weapon.WeaponHolderIcon : null;
        RefreshPose();
    }
    public void SetPlayerFacing(SpriteRenderer playerRenderer, bool showingFront, int horizontalFacing = 0,
        Vector2 facingDirection = default)
    {
        playerFacingDirection = facingDirection.sqrMagnitude > Mathf.Epsilon
            ? facingDirection.normalized : showingFront ? Vector2.down : Vector2.up;
        if (initialized) RefreshPose();
        if (weaponRenderer == null) weaponRenderer = GetComponentInChildren<SpriteRenderer>();
        if (weaponRenderer == null || playerRenderer == null) return;
        weaponRenderer.sortingLayerID = playerRenderer.sortingLayerID;
        weaponRenderer.sortingOrder = playerRenderer.sortingOrder + (showingFront ? 1 : -1);
    }
    private Vector2 PlayerCenter => player != null ? (Vector2)player.transform.position :
        transform.parent != null ? (Vector2)transform.parent.position : (Vector2)transform.position;

    public void RefreshPose()
    {
        EnsureInitialized();
        if (mainCamera == null) mainCamera = Camera.main;
        Vector2 center = PlayerCenter;
        Vector2 target = center + AimDirection * Mathf.Max(0.01f, minimumAimDistance);
        bool validCursor = false;
        if (Mouse.current != null && mainCamera != null)
        {
            Vector2 screen = Mouse.current.position.ReadValue();
            target = mainCamera.ScreenToWorldPoint(new Vector3(screen.x, screen.y,
                Mathf.Abs(mainCamera.transform.position.z - transform.position.z)));
            Vector2 aim = target - center;
            validCursor = aim.sqrMagnitude >= minimumAimDistance * minimumAimDistance;
            if (validCursor) AimDirection = aim.normalized;
        }
        // Keep the target beyond the weapon/muzzle so near-body clicks never reverse the gun.
        Vector2 offset = equippedWeapon != null ? equippedWeapon.firePointOffset : Vector2.zero;
        Vector3 scale = transform.lossyScale;
        float muzzleReach = new Vector2(offset.x * Mathf.Abs(scale.x), offset.y * Mathf.Abs(scale.y)).magnitude;
        float safeDistance = Mathf.Max(minimumAimDistance,
            Mathf.Max(Mathf.Abs(aimOrbitRadii.x), Mathf.Abs(aimOrbitRadii.y)) + Mathf.Abs(defaultLocalPosition.y + rangedYOffset) + muzzleReach + 0.1f);
        AimTarget = validCursor && Vector2.Distance(center, target) >= safeDistance
            ? target : center + AimDirection * safeDistance;
        ApplyPose();
    }
    private void ApplyPose()
    {
        Vector2 direction = IsRanged ? AimDirection : playerFacingDirection;
        bool left = direction.x < -0.001f;
        // The pivot always has positive scale. Only the sprite is mirrored.
        transform.localScale = new Vector3(Mathf.Abs(defaultLocalScale.x), Mathf.Abs(defaultLocalScale.y), defaultLocalScale.z);
        if (IsRanged)
        {
            Vector2 center = PlayerCenter;
            transform.position = new Vector3(center.x + direction.x * Mathf.Abs(aimOrbitRadii.x),
                center.y + defaultLocalPosition.y + rangedYOffset + direction.y * Mathf.Abs(aimOrbitRadii.y), transform.position.z);
        }
        else
        {
            Vector3 resting = defaultLocalPosition;
            resting.x = left ? -Mathf.Abs(resting.x) : Mathf.Abs(resting.x);
            transform.localPosition = resting;
        }
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        if (IsRanged)
        {
            Vector2 toTarget = AimTarget - (Vector2)transform.position;
            float distance = toTarget.magnitude;
            float offsetY = equippedWeapon.firePointOffset.y * Mathf.Abs(transform.lossyScale.y) * (left ? -1f : 1f);
            // Account for a muzzle above/below the barrel's pivot, keeping barrel and shot aligned.
            if (distance > Mathf.Epsilon)
                angle = Mathf.Atan2(toTarget.y, toTarget.x) * Mathf.Rad2Deg -
                    Mathf.Asin(Mathf.Clamp(offsetY / distance, -1f, 1f)) * Mathf.Rad2Deg;
        }
        bool mirrorMelee = !IsRanged && left;
        transform.rotation = Quaternion.Euler(0f, 0f, angle + (mirrorMelee ? -meleeSpinAngle : meleeSpinAngle));
        if (meleeAnimationMirror != null)
            meleeAnimationMirror.localScale = new Vector3(1f, mirrorMelee ? -1f : 1f, 1f);
        if (weaponRenderer != null)
            weaponRenderer.flipY = defaultFlipY ^ (left && (IsRanged || meleeAnimationMirror == null));
    }
    public Vector2 GetMuzzlePosition(WeaponSO weapon)
    {
        Vector2 offset = weapon != null ? weapon.firePointOffset : Vector2.zero;
        bool left = (IsRanged ? AimDirection : playerFacingDirection).x < -0.001f;
        if (left) offset.y = -offset.y;
        return transform.TransformPoint(offset);
    }
    public Vector2 GetShotDirection(Vector2 muzzle)
    {
        Vector2 aim = AimTarget - muzzle;
        // AimTarget is clamped forward; keep a fallback for malformed muzzle offsets.
        return aim.sqrMagnitude > Mathf.Epsilon && Vector2.Dot(aim, AimDirection) > 0f ? aim.normalized : AimDirection;
    }
}
