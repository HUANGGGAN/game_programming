using UnityEngine;

/// <summary>Normal enemy combat with front/back body and three-frame hammer windup visuals.</summary>
public class Rabbit : EnemyChase
{
    [Header("Body")]
    [SerializeField] private SpriteRenderer rabbitRenderer;
    [SerializeField] private Sprite rabbitFront;
    [SerializeField] private Sprite rabbitBack;
    [Header("Hammer")]
    [SerializeField] private Transform weaponHolder;
    [SerializeField] private SpriteRenderer hammerRenderer;
    [SerializeField] private Sprite hammerFront1;
    [SerializeField] private Sprite hammerFront2;
    [SerializeField] private Sprite hammerFront3;
    [SerializeField] private Sprite hammerBack1;
    [SerializeField] private Sprite hammerBack2;
    [SerializeField] private Sprite hammerBack3;
    private Vector3 holderPosition;
    private bool showingFront = true;

    protected override void Awake()
    {
        base.Awake();
        if (rabbitRenderer != null) EnemySprite = rabbitRenderer;
        else rabbitRenderer = EnemySprite;
        if (weaponHolder == null)
        {
            weaponHolder = new GameObject("Rabbit Weapon Holder").transform;
            weaponHolder.SetParent(transform, false);
            weaponHolder.localPosition = new Vector3(0.4f, 0f, 0f);
        }
        holderPosition = weaponHolder.localPosition;
        if (hammerRenderer == null) hammerRenderer = weaponHolder.GetComponentInChildren<SpriteRenderer>(true);
        if (hammerRenderer == null) hammerRenderer = weaponHolder.gameObject.AddComponent<SpriteRenderer>();
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        RefreshVisuals();
    }

    // Base combat can face its attack direction; apply the two-view sprites after combat updates.
    protected override void UpdateSpriteFacing() { }
    private void LateUpdate() => RefreshVisuals();

    private void RefreshVisuals()
    {
        if (weaponHolder == null || hammerRenderer == null) return;
        if (PlayerTarget != null) showingFront = PlayerTarget.position.y <= transform.position.y;
        if (rabbitRenderer != null)
        {
            Sprite body = showingFront ? rabbitFront : rabbitBack;
            if (body != null) rabbitRenderer.sprite = body;
            rabbitRenderer.flipX = false;
            hammerRenderer.sortingLayerID = rabbitRenderer.sortingLayerID;
            hammerRenderer.sortingOrder = rabbitRenderer.sortingOrder + (showingFront ? 1 : -1);
        }
        Vector3 position = holderPosition;
        position.x = (showingFront ? -1f : 1f) * Mathf.Abs(holderPosition.x);
        weaponHolder.localPosition = position;
        weaponHolder.localRotation = Quaternion.identity;
        hammerRenderer.flipX = false;
        hammerRenderer.flipY = false;
        hammerRenderer.enabled = CurrentHealth > 0f;
        int frame = IsAttackInProgress ? Mathf.Min(2, Mathf.FloorToInt(AttackVisualProgress * 3f)) : 0;
        Sprite hammer = showingFront
            ? (frame == 0 ? hammerFront1 : frame == 1 ? hammerFront2 : hammerFront3)
            : (frame == 0 ? hammerBack1 : frame == 1 ? hammerBack2 : hammerBack3);
        if (hammer != null) hammerRenderer.sprite = hammer;
    }
}
