using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem; // New Input System
using TMPro;
using UnityEngine.UI;

public class PlayerShooter2D : MonoBehaviour
{
    [Header("Unarmed / Insufficient MP Fallback")]
    [SerializeField] private MeleeSO defaultMeleeWeapon;
    private bool usingDefaultMelee;
    private bool NeedsDefaultMelee => equippedWeapon == null ||
        (equippedWeapon is not MeleeSO { attackType: 3 } && player != null && player.Data != null &&
        !player.IsGodMode && (equippedWeapon is WandSO { attackMode: 4 }
            ? player.Data.currentMP <= 0 : player.Data.currentMP < Mathf.Max(0, equippedWeapon.MPCost)));

    [Header("Bullet Setup")]
    [SerializeField] private Transform firePoint; // Optional offset point (e.g., gun tip)
    [SerializeField, Min(0.01f)] private float shootInterval;
    [SerializeField] private InventoryUIController inventoryUIController;
    [SerializeField] private GameObject reloadStatusText;
    [SerializeField] private ChargingBar chargingBar;
    [SerializeField] private Animator animator;
    [SerializeField] private SpecialAttackManager specialAttackManager;
    [SerializeField] private TMP_Text[] weaponAmmoTexts = new TMP_Text[3];
    [SerializeField] private Transform weaponFrameSlotGrid;
    private Image[] weaponFrames = Array.Empty<Image>();

    private Camera mainCamera;
    private WeaponHolder weaponHolder;
    private Player player;
    private RegionTracker regionTracker;
    private bool waterBlocksAttacks;
    private TMP_Text reloadCountdownText;
    private bool shootingEnabled = true;
    private float nextShotTime;
    private WeaponSO equippedWeapon;
    private readonly MeleeAttack meleeAttack = new MeleeAttack();
    private readonly LazerAttack lazerAttack = new LazerAttack();
    private readonly List<IWeaponAttackHandler> attackHandlers = new List<IWeaponAttackHandler>
    {
        new ChargedAttack(),
        new ProjectileAttack()
    };
    private bool isReloading;
    private float reloadFinishTime;
    private float reloadDuration;
    private bool isChargingAttack;
    private float chargeStartTime;
    private SpriteRenderer chargePreview;
    private BulletSO chargePreviewData;
    private Vector3 chargePreviewBaseScale;
    private float chargePreviewBaseAngle;

    private void Awake()
    {
        mainCamera = Camera.main;
        if (weaponFrameSlotGrid != null)
            weaponFrames = weaponFrameSlotGrid.GetComponentsInChildren<Image>(true);
        ClearWeaponFrames();
        attackHandlers.Insert(0, meleeAttack);
        attackHandlers.Insert(0, lazerAttack);
        player = GetComponent<Player>();
        if (player == null)
            player = GetComponentInParent<Player>();
        if (player != null)
            regionTracker = player.GetComponent<RegionTracker>() ?? player.gameObject.AddComponent<RegionTracker>();
        else
            regionTracker = GetComponentInParent<RegionTracker>();
        attackHandlers.Insert(0, new WandProjectileAttack());
        attackHandlers.Insert(0, new MeteoriteAttack());
        attackHandlers.Insert(0, new TornadoAttack());
        attackHandlers.Insert(0, new AttractionWandAttack());
        attackHandlers.Insert(0, new ExecutionWandAttack());
        weaponHolder = GetComponent<WeaponHolder>();
        if (weaponHolder == null)
            weaponHolder = GetComponentInParent<WeaponHolder>();
        if (inventoryUIController == null)
            inventoryUIController = FindFirstObjectByType<InventoryUIController>();
        if (chargingBar == null)
            chargingBar = GetComponentInChildren<ChargingBar>(true);
        chargingBar?.SetVisible(false);

        if (reloadStatusText != null)
            reloadCountdownText = reloadStatusText.GetComponent<TMP_Text>();

        SetReloadTextVisible(false);
        RefreshWeaponAmmoTexts();
    }

    private void Update()
    {
        if (equippedWeapon is MeleeSO { attackType: 3 })
        {
            if (specialAttackManager == null) specialAttackManager = FindFirstObjectByType<SpecialAttackManager>();
            var action = specialAttackManager != null ? specialAttackManager.GetAction(2) as ScytheSpecialAttackSO : null;
            chargingBar?.SetVisible(true);
            chargingBar?.SetCharge((float)WeaponKillCounter.Count(player, equippedWeapon) / (action != null ? action.kill_count_needed + 1 : 8));
        }
        if (regionTracker != null)
        {
            regionTracker.RefreshRegions();
            bool inWater = regionTracker.IsInWater;
            if (inWater && !waterBlocksAttacks)
            {
                CancelReload();
                meleeAttack.CancelAttack();
                meleeAttack.HideRange();
                lazerAttack.HideImmediate();
            }
            waterBlocksAttacks = inWater;
        }
        else waterBlocksAttacks = false;
        if (player != null && player.AttacksBlocked)
        {
            meleeAttack.CancelAttack();
            meleeAttack.HideRange();
            lazerAttack.HideImmediate();
            isChargingAttack = false;
            chargeStartTime = 0f;
            if (UsesChargedInput) chargingBar?.ResetCharge();
            if (chargePreview != null) chargePreview.gameObject.SetActive(false);
            return;
        }
        if (Time.timeScale == 0f || waterBlocksAttacks) return;

        for (int i = 0; i < attackHandlers.Count; i++)
        {
            if (attackHandlers[i] is ITimedWeaponAttackHandler timedHandler)
                timedHandler.Tick(Time.deltaTime);
        }
        if (meleeAttack.IsAttacking) player?.NotifyAttack();

        if (GameInput.Pressed(GameBinding.ChangeAttackMode) && shootingEnabled)
            inventoryUIController?.TrySwitchEquippedAttackMode();

        if (GameInput.Pressed(GameBinding.Reload))
            StartReload();

        if (isReloading)
        {
            if (Time.time >= reloadFinishTime)
                CompleteReload();

            if (isReloading)
            {
                UpdateReloadCountdown();
                return;
            }
        }

        if (IsSpecialInputHeld)
        {
            isChargingAttack = false;
            chargeStartTime = 0f;
            if (UsesChargedInput) chargingBar?.ResetCharge();
            if (shootingEnabled && Time.time >= nextShotTime) Shoot(special: true);
            return;
        }

        if (NeedsDefaultMelee && defaultMeleeWeapon != null)
        {
            isChargingAttack = false;
            chargingBar?.ResetCharge();
            if (shootingEnabled && Mouse.current != null && Mouse.current.leftButton.isPressed && Time.time >= nextShotTime)
                Shoot();
            return;
        }
        if (UsesChargedInput && equippedWeapon is IChargedProjectileWeapon chargedWeapon)
        {
            UpdateChargedAttackInput(chargedWeapon);
            return;
        }

        bool leftClickHeld = Mouse.current != null && Mouse.current.leftButton.isPressed;
        if (shootingEnabled && leftClickHeld && Time.time >= nextShotTime)
        {
            Shoot();
        }
    }

    private bool IsSpecialInputHeld => equippedWeapon != null && equippedWeapon.specialAttackID > 0 &&
        Mouse.current != null && Mouse.current.rightButton.isPressed;
    private bool UsesChargedInput => equippedWeapon is IChargedProjectileWeapon &&
        (equippedWeapon is not WandSO wand || wand.attackMode == 3);

    private void LateUpdate()
    {
        if (player != null && player.AttacksBlocked)
        {
            meleeAttack.CancelAttack(); meleeAttack.HideRange(); lazerAttack.HideImmediate();
            if (chargePreview != null) chargePreview.gameObject.SetActive(false);
            return;
        }
        bool showHand = defaultMeleeWeapon != null && (NeedsDefaultMelee || (usingDefaultMelee && meleeAttack.IsAttacking));
        weaponHolder?.SetMeleeAnimationOverride(showHand);
        UpdateChargePreview();
        if (showHand && !waterBlocksAttacks && player != null)
        {
            weaponHolder?.RefreshPose();
            Vector2 handAim = weaponHolder != null ? weaponHolder.AimDirection : Vector2.right;
            meleeAttack.UpdateRange(player.transform.position, handAim, defaultMeleeWeapon, true);
            lazerAttack.HideImmediate();
            return;
        }
        // MP recovery can end the hand fallback without changing the equipped weapon.
        // Clear its preview before the ranged-weapon path returns without drawing melee.
        if (waterBlocksAttacks || (equippedWeapon is not MeleeSO && !meleeAttack.IsAttacking))
            meleeAttack.HideRange();
        UpdateWeaponFrames();
        bool firingLazer = !NeedsDefaultMelee && !IsSpecialInputHeld && !waterBlocksAttacks && equippedWeapon is LazerSO && shootingEnabled && !isReloading && Time.timeScale > 0f &&
            Mouse.current != null && Mouse.current.leftButton.isPressed;
        if (!firingLazer)
            lazerAttack.Hide();
        if (Time.timeScale <= 0f)
            lazerAttack.HideImmediate();
        lazerAttack.TickVisual(Time.deltaTime);
        if (waterBlocksAttacks || (equippedWeapon is not MeleeSO && !firingLazer && !meleeAttack.IsAttacking))
            return;

        weaponHolder?.RefreshPose();
        if (usingDefaultMelee && meleeAttack.IsAttacking && player != null)
        {
            Vector2 handDirection = weaponHolder != null ? weaponHolder.AimDirection : Vector2.right;
            meleeAttack.UpdateRange(player.transform.position, handDirection);
            return;
        }
        Transform weaponTransform = weaponHolder != null ? weaponHolder.transform : transform;
        Vector2 direction = weaponTransform.right;
        Vector2? aimPosition = null;
        if (Mouse.current != null && mainCamera != null)
        {
            Vector2 cursor = Mouse.current.position.ReadValue();
            Vector3 worldPosition = mainCamera.ScreenToWorldPoint(new Vector3(
                cursor.x, cursor.y, Mathf.Abs(mainCamera.transform.position.z)));
            Vector2 aim = (Vector2)worldPosition - (Vector2)weaponTransform.position;
            aimPosition = worldPosition;
            if (aim.sqrMagnitude > Mathf.Epsilon)
                direction = aim.normalized;
        }

        Vector2 origin = weaponHolder != null ? weaponHolder.GetMuzzlePosition(equippedWeapon)
            : (Vector2)weaponTransform.TransformPoint(equippedWeapon.firePointOffset);
        if (weaponHolder != null && weaponHolder.IsRanged)
        {
            direction = weaponHolder.GetShotDirection(origin);
            aimPosition = weaponHolder.AimTarget;
        }
        if (firingLazer)
        {
            lazerAttack.UpdateBeam((LazerSO)equippedWeapon, origin, direction, aimPosition);
            player?.FaceAttack(aimPosition ?? origin + direction);
        }
        else
            meleeAttack.UpdateRange(usingDefaultMelee && player != null ? (Vector2)player.transform.position : equippedWeapon is MeleeSO melee && (melee.attackType == 1 || melee.attackType == 2) && player != null
                ? (Vector2)player.transform.position : origin, direction);
    }

    private void OnDisable()
    {
        weaponHolder?.SetMeleeAnimationOverride(false);
        if (chargePreview != null) chargePreview.gameObject.SetActive(false);
        CancelReload();
        nextShotTime = 0f;
        ClearWeaponFrames();
        meleeAttack.CancelAttack();
        meleeAttack.HideRange();
        lazerAttack.HideImmediate();
    }

    private void OnDestroy()
    {
        if (chargePreview != null) Destroy(chargePreview.gameObject);
        meleeAttack.DisposeRange();
        lazerAttack.Dispose();
    }

    public void RefreshWeaponAmmoTexts()
    {
        if (weaponAmmoTexts == null)
            return;

        const string infinity = "\u221E";
        for (int i = 0; i < weaponAmmoTexts.Length; i++)
        {
            TMP_Text ammoText = weaponAmmoTexts[i];
            if (ammoText == null)
                continue;

            ItemSO item = inventoryUIController != null ? inventoryUIController.GetItemAtSlot(i) : null;
            if (item is MultiWeaponSO)
                item = inventoryUIController.GetWeaponAtSlot(i);
            if (item == null)
            {
                ammoText.text = string.Empty;
                continue;
            }

            if (item is WandSO || (item is WeaponSO weapon && !weapon.consumeAmmo))
            {
                ammoText.text = string.Empty;
            }
            else if (item is GunSO gun && !gun.hasLimitedAmmo)
            {
                int ammo = inventoryUIController.GetWeaponAmmoCountAtSlot(i);
                ammoText.text = $"{ammo}/{gun.capacity}";
            }
            else if (item is WeaponSO consumingWeapon && !consumingWeapon.hasLimitedAmmo)
            {
                int ammo = inventoryUIController.GetWeaponAmmoCountAtSlot(i);
                ammoText.text = $"{ammo}/{infinity}";
            }
            else
            {
                int itemCount = inventoryUIController.GetWeaponItemCountAtSlot(i);
                ammoText.text = itemCount.ToString();
            }
        }
    }

    public void SetShootInterval(float intervalSeconds)
    {
        shootInterval = Mathf.Max(0.01f, intervalSeconds);
    }

    public bool EquipWeapon(WeaponSO equippedWeapon, InventoryUIController inventoryUIController)
    {
        lazerAttack.Hide();
        CancelReload();
        if (equippedWeapon is MultiWeaponSO && inventoryUIController != null)
            equippedWeapon = inventoryUIController.GetWeaponAtSlot(inventoryUIController.GetEquippedWeaponIndex());

        if (equippedWeapon == null || inventoryUIController == null)
        {
            Debug.LogWarning("Cannot equip a null weapon or a weapon without an inventory controller.", this);
            return false;
        }

        if (equippedWeapon is not WandSO { attackMode: 1 or 2 or 4 } &&
            equippedWeapon is IProjectileWeapon projectileWeapon && projectileWeapon.ProjectileData is RandomBulletSO random &&
            !random.HasValidBullets)
        {
            Debug.LogWarning($"Configure at least one bullet with a positive finite weight on {random.name}.", this);
            return false;
        }

        if (FindAttackHandler(equippedWeapon) == null)
        {
            Debug.LogWarning($"No registered attack handler supports {equippedWeapon.name}.", this);
            return false;
        }

        this.inventoryUIController = inventoryUIController;
        this.equippedWeapon = equippedWeapon;
        meleeAttack.SetEquippedWeapon(equippedWeapon as MeleeSO);
        chargingBar?.SetVisible(UsesChargedInput || equippedWeapon is MeleeSO { attackType: 3 });
        weaponHolder?.SetEquippedWeapon(equippedWeapon);
        SetShootInterval(equippedWeapon.shootInterval);
        nextShotTime = Time.time + shootInterval;
        UpdateWeaponFrames();
        RefreshWeaponAmmoTexts();
        return true;
    }

    public void UnequipWeapon()
    {
        lazerAttack.Hide();
        CancelReload();
        equippedWeapon = null;
        nextShotTime = 0f;
        ClearWeaponFrames();
        meleeAttack.SetEquippedWeapon(null);
        chargingBar?.SetVisible(false);
        weaponHolder?.SetEquippedWeapon(null);
        RefreshWeaponAmmoTexts();
    }

    private void StartReload()
    {
        if (isReloading || equippedWeapon is not IReloadableWeapon reloadable || inventoryUIController == null ||
            !equippedWeapon.consumeAmmo || equippedWeapon.hasLimitedAmmo || reloadable.AmmoCapacity <= 0 ||
            inventoryUIController.GetEquippedWeaponAmmoCount() >= reloadable.AmmoCapacity)
            return;

        isChargingAttack = false;
        chargeStartTime = 0f;
        chargingBar?.ResetCharge();
        isReloading = true;
        reloadDuration = Mathf.Max(0f, reloadable.ReloadDuration);
        reloadFinishTime = Time.time + reloadDuration;
        nextShotTime = Time.time;
        UpdateWeaponFrames();
        SetReloadTextVisible(true);
    }

    private void CompleteReload()
    {
        if (inventoryUIController != null && equippedWeapon is IReloadableWeapon reloadable)
            inventoryUIController.TryReloadEquippedWeapon(equippedWeapon, reloadable.AmmoCapacity);

        isReloading = false;
        ClearWeaponFrames();
        SetReloadTextVisible(false);
        RefreshWeaponAmmoTexts();
    }

    private void CancelReload()
    {
        isReloading = false;
        reloadFinishTime = 0f;
        reloadDuration = 0f;
        ClearWeaponFrames();
        isChargingAttack = false;
        chargeStartTime = 0f;
        chargingBar?.ResetCharge();
        SetReloadTextVisible(false);
    }

    private void SetReloadTextVisible(bool visible)
    {
        if (reloadStatusText != null && reloadStatusText.activeSelf != visible)
            reloadStatusText.SetActive(visible);
    }

    private void ClearWeaponFrames()
    {
        foreach (Image frame in weaponFrames)
        {
            if (frame != null)
            {
                frame.type = Image.Type.Filled;
                frame.raycastTarget = false;
                frame.fillAmount = 0f;
            }
        }
    }

    private void UpdateWeaponFrames()
    {
        ClearWeaponFrames();
        if (equippedWeapon == null || inventoryUIController == null)
            return;

        int index = inventoryUIController.GetEquippedWeaponIndex();
        if (index < 0 || index >= weaponFrames.Length || weaponFrames[index] == null)
            return;

        Image frame = weaponFrames[index];
        frame.type = Image.Type.Filled;
        frame.raycastTarget = false;
        if (isReloading)
        {
            frame.fillMethod = Image.FillMethod.Radial360;
            frame.fillOrigin = (int)Image.Origin360.Top;
            frame.fillClockwise = true;
            frame.fillAmount = reloadDuration > 0f
                ? Mathf.Clamp01((reloadFinishTime - Time.time) / reloadDuration) : 0f;
        }
        else
        {
            frame.fillMethod = Image.FillMethod.Vertical;
            frame.fillOrigin = (int)Image.OriginVertical.Bottom;
            frame.fillAmount = shootInterval > 0f
                ? Mathf.Clamp01((nextShotTime - Time.time) / shootInterval) : 0f;
        }
    }

    private void UpdateReloadCountdown()
    {
        if (reloadCountdownText == null)
            return;

        float secondsRemaining = Mathf.Max(0f, reloadFinishTime - Time.time);
        reloadCountdownText.text = $"Reloading: {secondsRemaining:F1}s";
    }

    public void SetShootingEnabled(bool enabled)
    {
        shootingEnabled = enabled;
    }

    private void UpdateChargePreview()
    {
        if (!isChargingAttack || equippedWeapon is not WandSO { attackMode: 3 } wand ||
            !shootingEnabled || waterBlocksAttacks || isReloading || Time.timeScale <= 0f || wand.bulletData == null)
        {
            if (chargePreview != null) chargePreview.gameObject.SetActive(false);
            chargePreviewData = null;
            return;
        }
        if (chargePreviewData != wand.bulletData)
        {
            if (BulletPool.Instance == null) return;
            Bullet2D source = BulletPool.Instance.GetBullet(wand.bulletData);
            if (source == null) return;
            SpriteRenderer sourceImage = null;
            foreach (SpriteRenderer image in source.GetComponentsInChildren<SpriteRenderer>(true))
                if (image.sprite == wand.bulletData.bulletSprite) sourceImage = image;
            if (sourceImage == null) return;
            if (chargePreview == null)
            {
                var root = new GameObject("Wand Charge Preview");
                chargePreview = root.AddComponent<SpriteRenderer>();
            }
            chargePreview.sprite = wand.bulletData.bulletSprite;
            chargePreview.color = wand.bulletData.tint;
            chargePreview.sharedMaterial = sourceImage.sharedMaterial;
            chargePreview.sortingLayerID = sourceImage.sortingLayerID;
            chargePreview.sortingOrder = sourceImage.sortingOrder;
            chargePreview.flipX = sourceImage.flipX;
            chargePreview.flipY = sourceImage.flipY;
            chargePreviewBaseScale = sourceImage.transform.lossyScale;
            chargePreviewBaseAngle = source.transform.eulerAngles.z;
            chargePreviewData = wand.bulletData;
        }
        weaponHolder?.RefreshPose();
        Vector2 origin = weaponHolder != null ? weaponHolder.GetMuzzlePosition(wand)
            : (Vector2)transform.TransformPoint(wand.firePointOffset);
        Vector2 direction = weaponHolder != null ? weaponHolder.GetShotDirection(origin) : (Vector2)transform.right;
        float charge = wand.maxChargeTime <= 0f ? 1f : Mathf.Clamp01((Time.time - chargeStartTime) / wand.maxChargeTime);
        chargePreview.transform.position = origin;
        chargePreview.transform.rotation = Quaternion.Euler(0f, 0f, wand.bulletData.preserveAngle
            ? chargePreviewBaseAngle : Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
        chargePreview.transform.localScale = chargePreviewBaseScale * Mathf.Max(0.01f, Mathf.Lerp(1f, wand.sizeMul, charge));
        chargePreview.gameObject.SetActive(true);
    }

    private void UpdateChargedAttackInput(IChargedProjectileWeapon chargedWeapon)
    {
        if (Mouse.current == null || !shootingEnabled)
        {
            isChargingAttack = false;
            chargeStartTime = 0f;
            chargingBar?.ResetCharge();
            return;
        }

        var leftButton = Mouse.current.leftButton;
        if (!isChargingAttack && leftButton.wasPressedThisFrame && Time.time >= nextShotTime)
        {
            if (equippedWeapon is not WandSO && equippedWeapon.consumeAmmo && !inventoryUIController.HasEquippedWeaponAmmo())
            {
                StartReload();
                return;
            }

            isChargingAttack = true;
            chargeStartTime = Time.time;
            chargingBar?.SetCharge(0f);
        }

        if (isChargingAttack)
        {
            float currentCharge = chargedWeapon.MaxChargeTime <= 0f
                ? 1f
                : Mathf.Clamp01((Time.time - chargeStartTime) / chargedWeapon.MaxChargeTime);
            chargingBar?.SetCharge(currentCharge);
        }

        if (isChargingAttack && leftButton.wasReleasedThisFrame)
        {
            isChargingAttack = false;
            float chargeRatio = chargedWeapon.MaxChargeTime <= 0f
                ? 1f
                : Mathf.Clamp01((Time.time - chargeStartTime) / chargedWeapon.MaxChargeTime);
            Shoot(chargeRatio);
            chargingBar?.ResetCharge();
        }
    }

    private bool Shoot(float? chargeRatio = null, bool special = false)
    {
        if (player != null && player.AttacksBlocked) return false;
        if (!special && NeedsDefaultMelee) return TryDefaultMelee();
        if (!shootingEnabled || isReloading || Time.time < nextShotTime || waterBlocksAttacks || (regionTracker != null && regionTracker.IsInWater) ||
            Mouse.current == null || inventoryUIController == null || equippedWeapon == null)
            return false;
        if (mainCamera == null) mainCamera = Camera.main;
        if (mainCamera == null) return false;
        if (special && meleeAttack.IsAttacking) return false;

        bool shouldConsumeAmmo = equippedWeapon is not WandSO && equippedWeapon.consumeAmmo;
        if (shouldConsumeAmmo && !inventoryUIController.HasEquippedWeaponAmmo())
        {
            StartReload();
            return false;
        }

        weaponHolder?.RefreshPose();
        if (!special && equippedWeapon is MeleeSO && weaponHolder != null) player?.FaceAttack(weaponHolder.AimTarget);
        Transform weaponTransform = weaponHolder != null ? weaponHolder.transform : transform;
        Vector3 firePointPosition = weaponHolder != null ? (Vector3)weaponHolder.GetMuzzlePosition(equippedWeapon)
            : weaponTransform.TransformPoint(equippedWeapon.firePointOffset);
        if (firePoint != null)
        {
            firePoint.position = firePointPosition;
        }

        Vector3 spawnPosition = firePoint != null ? firePoint.position : firePointPosition;

        // 1. Get mouse position in screen space
        Vector2 mouseScreenPos = Mouse.current.position.ReadValue();

        // 2. Convert to World Space with explicit Z depth relative to the camera
        // We set Z to distance between camera and the Z=0 plane
        Vector3 mouseWorldPos = mainCamera.ScreenToWorldPoint(new Vector3(
            mouseScreenPos.x,
            mouseScreenPos.y,
            Mathf.Abs(mainCamera.transform.position.z) // Accounts for Cinemachine camera distance
        ));

        // Ensure 2D projection stays strictly at Z = 0
        mouseWorldPos.z = 0f;
        Vector2 releaseCursorPosition = mouseWorldPos;

        // 3. Calculate direction vector snapshot
        Vector2 shootDirection;
        if (weaponHolder != null && weaponHolder.IsRanged)
        {
            mouseWorldPos = weaponHolder.AimTarget;
            shootDirection = weaponHolder.GetShotDirection(spawnPosition);
        }
        else
        {
            Vector2 aim = (Vector2)mouseWorldPos - (player != null ? (Vector2)player.transform.position : (Vector2)weaponTransform.position);
            shootDirection = aim.sqrMagnitude > Mathf.Epsilon ? aim.normalized : (Vector2)weaponTransform.right;
        }

        usingDefaultMelee = false;
        meleeAttack.SetWeaponHolder(weaponHolder);
        MeleeSO meleeWeapon = equippedWeapon as MeleeSO;
        bool countsAsAttack = true;
        bool performed;
        if (special)
        {
            if (specialAttackManager == null)
                specialAttackManager = FindFirstObjectByType<SpecialAttackManager>(FindObjectsInactive.Include);
            lazerAttack.HideImmediate();
            performed = specialAttackManager != null && specialAttackManager.TryPerform(equippedWeapon.specialAttackID,
                new SpecialAttackContext(equippedWeapon, player, spawnPosition, shootDirection, mouseWorldPos),
                CreateResourceConsumer(equippedWeapon), out countsAsAttack);
        }
        else performed = TryPerformAttack(spawnPosition, shootDirection, chargeRatio,
            equippedWeapon is WandSO { attackMode: 3 } ? releaseCursorPosition : (Vector2)mouseWorldPos);
        if (!performed)
        {
            lazerAttack.Hide();
            return false;
        }

        if (countsAsAttack)
        {
            player?.NotifyAttack();
            player?.FaceAttack(mouseWorldPos);
        }
        if (equippedWeapon != null)
        {
            nextShotTime = Time.time + shootInterval;
            UpdateWeaponFrames();
        }

        if (!special && meleeWeapon != null && animator != null)
        {
            switch (meleeWeapon.attackAnimation)
            {
                case MeleeAttackAnimation.SwingAttack:
                    animator.SetTrigger("Swing");
                    break;
                case MeleeAttackAnimation.PokeAttack:
                    animator.SetTrigger("Poke");
                    break;
                case MeleeAttackAnimation.SpinAttack:
                    animator.SetTrigger("Spin");
                    break;
            }
        }

        if (shouldConsumeAmmo)
            RefreshWeaponAmmoTexts();
        return true;
    }

    private bool TryDefaultMelee()
    {
        if ((player != null && player.AttacksBlocked) || defaultMeleeWeapon == null || !shootingEnabled || isReloading || Time.time < nextShotTime ||
            waterBlocksAttacks || Time.timeScale <= 0f || Mouse.current == null || player == null || player.IsDying ||
            (regionTracker != null && regionTracker.IsInWater)) return false;
        if (mainCamera == null) mainCamera = Camera.main;
        if (mainCamera == null) return false;
        Vector2 screen = Mouse.current.position.ReadValue();
        Vector2 target = mainCamera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, Mathf.Abs(mainCamera.transform.position.z)));
        Vector2 origin = player.transform.position;
        Vector2 direction = target - origin;
        if (direction.sqrMagnitude <= Mathf.Epsilon) direction = Vector2.right;
        weaponHolder?.SetMeleeAnimationOverride(true);
        player.FaceAttack(target);
        weaponHolder?.RefreshPose();
        meleeAttack.SetWeaponHolder(weaponHolder);
        // Hands have no equipment/ammo/MP cost and never replace the held weapon's sprite.
        if (!meleeAttack.TryPerform(defaultMeleeWeapon, origin, direction.normalized, () => true, target, player)) return false;
        usingDefaultMelee = true;
        lazerAttack.HideImmediate();
        player.NotifyAttack();
        nextShotTime = Time.time + Mathf.Max(0.01f, defaultMeleeWeapon.shootInterval);
        if (animator != null)
        {
            switch (defaultMeleeWeapon.attackAnimation)
            {
                case MeleeAttackAnimation.SwingAttack: animator.SetTrigger("Swing"); break;
                case MeleeAttackAnimation.PokeAttack: animator.SetTrigger("Poke"); break;
                case MeleeAttackAnimation.SpinAttack: animator.SetTrigger("Spin"); break;
            }
        }
        return true;
    }

    public void RegisterAttackHandler(IWeaponAttackHandler handler)
    {
        if (handler != null && !attackHandlers.Contains(handler))
            attackHandlers.Insert(0, handler);
    }

    private IWeaponAttackHandler FindAttackHandler(WeaponSO weapon)
    {
        for (int i = 0; i < attackHandlers.Count; i++)
        {
            if (attackHandlers[i].CanHandle(weapon))
                return attackHandlers[i];
        }

        return null;
    }

    private bool TryPerformAttack(Vector2 origin, Vector2 direction, float? chargeRatio = null, Vector2? targetPosition = null)
    {
        IWeaponAttackHandler handler = FindAttackHandler(equippedWeapon);
        if (handler == null)
            return false;

        if (!chargeRatio.HasValue && handler is IVariableMPCostAttackHandler variableCost)
        {
            WeaponSO attackingWeapon = equippedWeapon;
            return variableCost.TryPerformWithMPCost(attackingWeapon, origin,
                cost => CreateResourceConsumer(attackingWeapon, cost)(), player);
        }

        Func<bool> tryConsumeAmmo = CreateResourceConsumer(equippedWeapon);
        if (chargeRatio.HasValue)
        {
            return handler is IChargedAttackHandler chargedHandler && chargedHandler.TryPerformCharged(
                equippedWeapon,
                origin,
                direction,
                chargeRatio.Value,
                tryConsumeAmmo, targetPosition, player);
        }

        return handler.TryPerform(equippedWeapon, origin, direction, tryConsumeAmmo, targetPosition, player);
    }

    private Func<bool> CreateResourceConsumer(WeaponSO attackingWeapon, int? overrideMPCost = null)
    {
        // Capture the weapon: consuming the final item can unequip it immediately.
        return () =>
        {
            int mpCost = Mathf.Max(0, overrideMPCost ?? attackingWeapon.MPCost);
            if (attackingWeapon is MeleeSO { attackType: 3 })
            {
                if (player == null || player.Data == null || (!player.IsGodMode && player.Data.currentHealth <= mpCost)) return false;
                if (attackingWeapon.consumeAmmo && !inventoryUIController.TryConsumeEquippedWeaponAmmo()) return false;
                if (!player.IsGodMode) player.Data.ApplyDamage(mpCost);
                player.UpdatePlayerBarsFromData();
                return true;
            }
            if (mpCost > 0 && (player == null || player.Data == null || player.Data.currentMP < mpCost)) return false;
            bool usesAmmo = attackingWeapon is not WandSO && attackingWeapon.consumeAmmo;
            if (usesAmmo && !inventoryUIController.TryConsumeEquippedWeaponAmmo()) return false;
            return mpCost == 0 || player.TryUseMP(mpCost);
        };
    }
}
