using System.Collections.Generic;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem; // Required for New Input System

[RequireComponent(typeof(Rigidbody2D))] // Automatically adds Rigidbody2D if missing
public class Player : MonoBehaviour, IEffectSource
{
    [Header("Data References")]
    private GameDataManager.PlayerAPI playerData => GameDataManager.Instance?.Player;
    [SerializeField] private HealthBar healthBar;
    [SerializeField] private HealthBar manaBar;
    [SerializeField] private SpriteRenderer playerSpriteRenderer;
    [Header("Facing Sprites - Normal")]
    [SerializeField] private Sprite front;
    [SerializeField] private Sprite rightBottom;
    [SerializeField] private Sprite right;
    [SerializeField] private Sprite topRight;
    [SerializeField] private Sprite back;
    [Header("Facing Sprites - Water")]
    [SerializeField] private Sprite waterFront;
    [SerializeField] private Sprite waterRightBottom;
    [SerializeField] private Sprite waterRight;
    [SerializeField] private Sprite waterTopRight;
    [SerializeField] private Sprite waterBack;
    [SerializeField] private WeaponHolder weaponHolder;
    private bool showingFront = true;
    private Vector2 facingDirection = Vector2.down;
    private int lastAttackFacingFrame = -1;
    [SerializeField, Min(0f)] private float attackFacingHoldDuration = 0.2f;
    private float attackFacingHoldUntil;

    [Header("Damage & Respawn")]
    [SerializeField, Tooltip("Optional corpse prefab with DeadBody and a sprite. Without one, a body is created using Dead Body Sprite or the player's sprite.")]
    private DeadBody deadBodyPrefab;
    [SerializeField] private Sprite deadBodySprite;
    [SerializeField, TextArea] private string deathRecoveryTutorialText = "死亡時掉落的金幣與物品會留在屍體。\n回到死亡地點按下 {Interact} 就能取回全部物品與金幣。";
    private bool droppedDeathLoot;
    private DeadBody pendingDeadBody;
    [SerializeField] private CanvasGroup damageFlash;
    [SerializeField, Min(0.01f)] private float damageFlashSpeed = 3f;
    private float damageFlashRemaining;
    private Coroutine deathRoutine;
    private PlayerShooter2D deathShooter;
    private bool shooterEnabledBeforeDeath;
    private Color colorBeforeDeath;
    private Vector3 initialPosition;
    [Header("Boss Arena Teleport Positions")]
    [SerializeField] private Vector2 treeBossArenaPosition = new Vector2(-135f, 14.5f);
    [SerializeField] private Vector2 apeBossArenaPosition = new Vector2(110f, -120f);
    public bool IsDying { get; private set; }
    public bool AttacksBlocked => EffectRuntime.BlocksAttacks(activeEffects);
    public bool IsGodMode { get; private set; }
    public event System.Action Died;
    public event System.Action TeleportedHome;
    private readonly HashSet<UnityEngine.Object> movementLocks = new HashSet<UnityEngine.Object>();
    private RigidbodyConstraints2D constraintsBeforeMovementLock;
    private bool hasMovementLockConstraints;
    public bool IsMovementLocked
    {
        get
        {
            movementLocks.RemoveWhere(owner => owner == null);
            if (movementLocks.Count == 0) RestoreMovementConstraints();
            return movementLocks.Count > 0;
        }
    }

    public void SetMovementLocked(UnityEngine.Object owner, bool locked)
    {
        if (locked)
        {
            if (owner == null) return;
            if (!hasMovementLockConstraints && _rb != null)
            {
                constraintsBeforeMovementLock = _rb.constraints;
                hasMovementLockConstraints = true;
                _rb.constraints |= RigidbodyConstraints2D.FreezePosition;
            }
            movementLocks.Add(owner);
            EndMeleeDash();
            ClearKnockback();
            if (_rb != null) _rb.linearVelocity = Vector2.zero;
        }
        else
        {
            movementLocks.Remove(owner);
            if (movementLocks.Count == 0) RestoreMovementConstraints();
        }
    }

    private void RestoreMovementConstraints()
    {
        if (!hasMovementLockConstraints) return;
        if (_rb != null) _rb.constraints = constraintsBeforeMovementLock;
        hasMovementLockConstraints = false;
    }

    [Header("Movement Configuration")]
    [SerializeField] private float moveSpeed = 5.0f; // Movement speed in units/sec
    [SerializeField, Min(1f)] private float runSpeedMultiplier = 1.5f;

    [Header("Knockback")]
    [SerializeField, Min(0f)] private float knockbackDuration = 0.12f;

    private Rigidbody2D _rb;
    private Vector2 _inputVector;
    private bool isKnockedBack;
    private Vector2 meleeDashDirection;
    private float meleeDashRemaining;
    private float meleeDashSpeed;
    private float meleeDashTimeRemaining;
    private const float MeleeDashSkin = 0.02f;
    private readonly List<RaycastHit2D> meleeDashHits = new List<RaycastHit2D>();
    public bool IsMeleeDashing { get; private set; }
    public bool CanMeleeDash => isActiveAndEnabled && !isKnockedBack && !IsMovementLocked;

    public void BeginMeleeDash(Vector2 direction, float distance, float duration)
    {
        if (IsMovementLocked) return;
        meleeDashDirection = direction.normalized;
        meleeDashRemaining = distance;
        meleeDashTimeRemaining = Mathf.Max(Time.fixedDeltaTime, duration);
        meleeDashSpeed = distance / meleeDashTimeRemaining;
        IsMeleeDashing = true;
    }

    public void EndMeleeDash()
    {
        if (!IsMeleeDashing) return;
        IsMeleeDashing = false;
        meleeDashRemaining = 0f;
        meleeDashTimeRemaining = 0f;
        if (_rb != null && !isKnockedBack) _rb.linearVelocity = Vector2.zero;
    }

    private Coroutine knockbackRoutine;
    private readonly List<ActiveEffect> activeEffects = new List<ActiveEffect>();
    private float effectTickElapsed;
    private float positiveEffectImmunityUntil;
    public bool HasPositiveEffectImmunity => Time.time < positiveEffectImmunityUntil;

    public void PreventPositiveEffects(float duration)
    {
        ClearPositiveEffects();
        positiveEffectImmunityUntil = Mathf.Max(positiveEffectImmunityUntil, Time.time + Mathf.Max(0f, duration));
    }
    public IReadOnlyList<ActiveEffect> ActiveEffects => activeEffects;
    public event System.Action EffectsChanged;
    private Camera mainCamera;
    private Coroutine startupTutorialRoutine;
    private RegionTracker regionTracker;

    [Header("Combat")]
    [SerializeField, Min(0f)] private float combatExitDelay = 5f;
    [SerializeField, Min(0.05f)] private float combatScreenCheckInterval = 0.25f;
    public bool InCombat { get; private set; } = true;
    private float combatQuietElapsed;
    private float nextCombatScreenCheck;
    private bool enemiesOnScreen;
    private readonly Plane[] combatFrustum = new Plane[6];

    public GameDataManager.PlayerAPI Data => playerData;

    private void Awake()
    {
        initialPosition = transform.position;
        if (damageFlash != null)
        {
            damageFlash.alpha = 0f;
            damageFlash.blocksRaycasts = false;
            damageFlash.interactable = false;
        }
        // Cache the Rigidbody2D reference
        _rb = GetComponent<Rigidbody2D>();
        _rb.bodyType = RigidbodyType2D.Dynamic;
        _rb.gravityScale = 0f;
        _rb.constraints |= RigidbodyConstraints2D.FreezeRotation;
        mainCamera = Camera.main;
        if (playerSpriteRenderer == null)
            playerSpriteRenderer = GetComponent<SpriteRenderer>();

        if (playerSpriteRenderer != null)
            playerSpriteRenderer.flipX = false;

        if (weaponHolder == null)
            weaponHolder = GetComponentInChildren<WeaponHolder>(true);
        showingFront = back == null || playerSpriteRenderer == null || playerSpriteRenderer.sprite != back;
        facingDirection = showingFront ? Vector2.down : Vector2.up;
        weaponHolder?.SetPlayerFacing(playerSpriteRenderer, showingFront);

        if (GetComponent<RegionTracker>() == null)
            gameObject.AddComponent<RegionTracker>();
        regionTracker = GetComponent<RegionTracker>();

        if (GetComponent<PlayerConsumables>() == null)
            gameObject.AddComponent<PlayerConsumables>();
    }

    private void Start()
    {
        if (manaBar != null)
        {
            manaBar.SetManaBar(true);
        }

        if (healthBar != null)
        {
            healthBar.SetManaBar(false);
        }

        if (playerData != null)
        {
            UpdatePlayerBarsFromData();
        }
    }

    private void OnEnable()
    {
        startupTutorialRoutine = StartCoroutine(RequestStartupTutorials());
    }

    private IEnumerator RequestStartupTutorials()
    {
        // Allow scene initialization to finish, then also handle a controller enabled later.
        yield return null;
        while (SceneLoader.IsLoading || Tutorial.Instance == null || !Tutorial.Instance.isActiveAndEnabled)
            yield return null;

        Tutorial tutorial = Tutorial.Instance;
        tutorial.ShowTutorial("startup-shortcuts", "輔助功能：\n地圖：{OpenMap}\n傳送回家：{Teleport}\n增加 100 金幣：{AddCoin}");
        startupTutorialRoutine = null;
    }

    private void Update()
    {
        UpdateDamageFlash();
        if (IsDying) return;
        if (playerData != null && playerData.currentHealth <= 0f)
        {
            BeginDeath();
            return;
        }
        if (!StateManager.Instance.IsGameplay)
        {
            UpdateCombatState(0f);
            _inputVector = Vector2.zero;
            return;
        }
        if (GameInput.Pressed(GameBinding.GodMode))
        {
            IsGodMode = !IsGodMode;
            Debug.Log($"God mode: {(IsGodMode ? "ON" : "OFF")}");
        }
        if (GameInput.Pressed(GameBinding.AddCoin))
            addMoney(100);
        if (!RoomModeManager.IsRoomMode && GameInput.Pressed(GameBinding.Teleport))
            TeleportTo(initialPosition);
        else if (!RoomModeManager.IsRoomMode && regionTracker != null && regionTracker.IsInRegion(RegionType.Home) && GameInput.Pressed(GameBinding.TeleportTreeBoss))
            TeleportTo(new Vector3(treeBossArenaPosition.x, treeBossArenaPosition.y, transform.position.z));
        else if (!RoomModeManager.IsRoomMode && regionTracker != null && regionTracker.IsInRegion(RegionType.Home) && GameInput.Pressed(GameBinding.TeleportApeBoss))
            TeleportTo(new Vector3(apeBossArenaPosition.x, apeBossArenaPosition.y, transform.position.z));
        Interactable.UpdateInteraction(transform);
        regionTracker?.RefreshRegions();
        UpdateCombatState(Time.deltaTime);
        if (EffectRuntime.Tick(activeEffects, Time.deltaTime, amount => TakeDamage(amount), ref effectTickElapsed,
            restoreMP: amount => RestoreEffectResource(EffectRuntime.MPRegeneration, amount)))
            EffectsChanged?.Invoke();
        if (IsDying) return;
        ReadMovementInput();
        FaceTowardCursor();
    }

    private void TeleportTo(Vector3 position)
    {
        // Existing encounter listeners release their camera and restrictions before any teleport.
        TeleportedHome?.Invoke();
        EndMeleeDash();
        ClearKnockback();
        transform.position = position;
        _rb.position = position;
        _rb.linearVelocity = Vector2.zero;
        _rb.angularVelocity = 0f;
        Interactable.ClearSelection();
        Physics2D.SyncTransforms();
    }

    private void OnDisable()
    {
        movementLocks.Clear();
        RestoreMovementConstraints();
        if (deathRoutine != null)
        {
            StopCoroutine(deathRoutine);
            deathRoutine = null;
            RestoreDeathPresentation();
        }
        if (damageFlash != null) damageFlash.alpha = 0f;
        EndMeleeDash();
        ClearKnockback();
        _inputVector = Vector2.zero;
        if (startupTutorialRoutine != null)
        {
            StopCoroutine(startupTutorialRoutine);
            startupTutorialRoutine = null;
        }
        Interactable.ClearSelection();
    }

    /// <summary>Normal movement for camera look-ahead, excluding knockback and melee dashes.</summary>
    public Vector2 CameraMovementVelocity { get; private set; }

    private void FixedUpdate()
    {
        CameraMovementVelocity = Vector2.zero;
        if (IsDying || IsMovementLocked)
        {
            _rb.linearVelocity = Vector2.zero;
            return;
        }
        if (IsMeleeDashing)
        {
            if (isKnockedBack || meleeDashRemaining <= 0.0001f || meleeDashTimeRemaining <= 0f)
                EndMeleeDash();
            else
            {
                float distance = Mathf.Min(meleeDashRemaining, meleeDashSpeed * Time.fixedDeltaTime);
                meleeDashTimeRemaining -= Time.fixedDeltaTime;
                ContactFilter2D filter = new ContactFilter2D();
                filter.SetLayerMask(Physics2D.GetLayerCollisionMask(gameObject.layer));
                filter.useTriggers = false;
                meleeDashHits.Clear();
                int count = _rb.Cast(meleeDashDirection, filter, meleeDashHits, distance + MeleeDashSkin);
                bool blocked = false;
                for (int i = 0; i < count; i++)
                {
                    Collider2D hit = meleeDashHits[i].collider;
                    if (hit == null || hit.GetComponentInParent<EnemyChase>() != null || hit.attachedRigidbody == _rb) continue;
                    // Touching a wall behind or beside us must not block moving away.
                    if (Vector2.Dot(meleeDashDirection, meleeDashHits[i].normal) >= -0.001f) continue;
                    blocked = true;
                    distance = Mathf.Min(distance, Mathf.Max(0f, meleeDashHits[i].distance - MeleeDashSkin));
                }
                // Finish after the safe partial step; never keep pushing toward the wall.
                meleeDashRemaining = blocked ? 0f : Mathf.Max(0f, meleeDashRemaining - distance);
                if (distance <= 0.0001f)
                {
                    EndMeleeDash();
                    return;
                }
                _rb.linearVelocity = meleeDashDirection * (distance / Time.fixedDeltaTime);
                MapChunkStreamer.Instance?.ConstrainVelocity(_rb, Time.fixedDeltaTime);
                return;
            }
        }
        // Let physics own movement until the knockback impulse has finished.
        if (isKnockedBack)
        {
            MapChunkStreamer.Instance?.ConstrainVelocity(_rb, Time.fixedDeltaTime);
            return;
        }

        bool isRunning = GameInput.Held(GameBinding.Run);
        float effectiveMoveSpeed = moveSpeed * (isRunning ? runSpeedMultiplier : 1f) * (IsGodMode ? 5f : 1f) * EffectRuntime.GetMovementMultiplier(activeEffects) *
            (regionTracker != null ? regionTracker.MovementMultiplier : 1f);
        _rb.linearVelocity = _inputVector * effectiveMoveSpeed;
        MapChunkStreamer.Instance?.ConstrainVelocity(_rb, Time.fixedDeltaTime);
        CameraMovementVelocity = _rb.linearVelocity;
    }

    private void ReadMovementInput()
    {
        if (Keyboard.current == null) return;

        _inputVector = Vector2.zero;

        // Horizontal Movement
        if (GameInput.Held(GameBinding.Left) || Keyboard.current.leftArrowKey.isPressed)
        {
            _inputVector.x -= 1f;
        }
        if (GameInput.Held(GameBinding.Right) || Keyboard.current.rightArrowKey.isPressed)
        {
            _inputVector.x += 1f;
        }

        // Vertical Movement
        if (GameInput.Held(GameBinding.Up) || Keyboard.current.upArrowKey.isPressed)
        {
            _inputVector.y += 1f;
        }
        if (GameInput.Held(GameBinding.Down) || Keyboard.current.downArrowKey.isPressed)
        {
            _inputVector.y -= 1f;
        }

        // Normalize vector to prevent faster diagonal movement
        if (_inputVector.sqrMagnitude > 1f)
        {
            _inputVector.Normalize();
        }
    }

    public bool TakeDamage(float amount)
    {
        if (IsGodMode || IsDying || playerData == null || amount <= 0f || playerData.currentHealth <= 0f)
            return false;

        playerData.ApplyDamage(amount);
        UpdatePlayerBarsFromData();
        if (playerData.currentHealth <= 0f) BeginDeath();
        else damageFlashRemaining = 0.15f;
        return true;
    }

    private void UpdateDamageFlash()
    {
        if (damageFlash == null) return;
        if (IsDying) { damageFlash.alpha = 0.5f; return; }
        float target = damageFlashRemaining > 0f ? 0.3f : 0f;
        damageFlashRemaining = Mathf.Max(0f, damageFlashRemaining - Time.unscaledDeltaTime);
        damageFlash.alpha = Mathf.MoveTowards(damageFlash.alpha, target, damageFlashSpeed * Time.unscaledDeltaTime);
    }

    private void BeginDeath()
    {
        if (IsDying) return;
        IsDying = true;
        droppedDeathLoot = false;
        if (GameOptions.DeathPenalty)
        {
            if (RoomModeManager.Instance != null && RoomModeManager.Instance.IsActiveEncounter)
            {
                GameDataManager.Instance.Inventory.ExtractDeathDrops();
                playerData.SetMoney(0);
                FindFirstObjectByType<InventoryUIController>(FindObjectsInactive.Include)?.RefreshUI();
            }
            else DropDeathLoot();
        }
        RoomModeManager.Instance?.OnPlayerDeath();
        movementLocks.Clear();
        RestoreMovementConstraints();
        Died?.Invoke();
        EndMeleeDash();
        ClearKnockback();
        ClearEffects();
        _inputVector = Vector2.zero;
        _rb.linearVelocity = Vector2.zero;
        _rb.angularVelocity = 0f;
        Interactable.ClearSelection();
        deathShooter = GetComponentInChildren<PlayerShooter2D>(true);
        if (deathShooter != null)
        {
            shooterEnabledBeforeDeath = deathShooter.enabled;
            deathShooter.enabled = false;
        }
        if (playerSpriteRenderer != null)
        {
            colorBeforeDeath = playerSpriteRenderer.color;
            playerSpriteRenderer.color = Color.red;
        }
        if (damageFlash != null) damageFlash.alpha = 0.5f;
        deathRoutine = StartCoroutine(RespawnAfterDeath());
    }

    private IEnumerator RespawnAfterDeath()
    {
        yield return new WaitForSecondsRealtime(1f);
        Vector3 position = initialPosition;
        Debug.Log($"{position}");
        transform.position = position;
        _rb.position = position;
        _rb.linearVelocity = Vector2.zero;
        _rb.angularVelocity = 0f;
        playerData.Heal(playerData.maxHealth);
        playerData.RestoreMP(playerData.maxMP);
        UpdatePlayerBarsFromData();
        RestoreDeathPresentation();
        Physics2D.SyncTransforms();
        regionTracker?.RefreshRegions();
        if (pendingDeadBody != null)
        {
            pendingDeadBody.gameObject.SetActive(true);
            pendingDeadBody = null;
        }
        if (droppedDeathLoot)
            Tutorial.RequestTutorial("death-recovery", deathRecoveryTutorialText.Replace("{Interact}", GameInput.Label(GameBinding.Interact)));
        deathRoutine = null;
    }

    private void DropDeathLoot()
    {
        GameDataManager data = GameDataManager.Instance;
        if (data == null) return;
        DeadBody body;
        if (deadBodyPrefab != null) body = Instantiate(deadBodyPrefab, transform.position, Quaternion.identity);
        else
        {
            var root = new GameObject("DeadBody");
            root.transform.position = transform.position;
            body = root.AddComponent<DeadBody>();
            var visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);
            SpriteRenderer image = visual.AddComponent<SpriteRenderer>();
            image.sprite = deadBodySprite != null ? deadBodySprite : playerSpriteRenderer != null ? playerSpriteRenderer.sprite : front;
            if (playerSpriteRenderer != null)
            {
                visual.transform.localScale = playerSpriteRenderer.transform.lossyScale;
                image.sortingLayerID = playerSpriteRenderer.sortingLayerID;
                image.sortingOrder = playerSpriteRenderer.sortingOrder;
            }
        }
        // A streamed chunk unloading must not discard unrecovered loot.
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(body.gameObject, gameObject.scene);
        body.gameObject.SetActive(false);
        body.Initialize(data.Player.money, data.Inventory.ExtractDeathDrops());
        data.Player.SetMoney(0);
        pendingDeadBody = body;
        droppedDeathLoot = true;
        FindFirstObjectByType<InventoryUIController>(FindObjectsInactive.Include)?.RefreshUI();
    }

    private void RestoreDeathPresentation()
    {
        IsDying = false;
        damageFlashRemaining = 0f;
        if (playerSpriteRenderer != null) playerSpriteRenderer.color = colorBeforeDeath;
        if (deathShooter != null) deathShooter.enabled = shooterEnabledBeforeDeath;
        deathShooter = null;
    }

    public bool TryUseMP(int amount)
    {
        if (IsGodMode) return true;
        bool success = amount <= 0 || (playerData != null && playerData.TryUseMP(amount));
        if (success)
            UpdatePlayerBarsFromData();
        return success;
    }

    public void ClearEffects()
    {
        positiveEffectImmunityUntil = 0f;
        effectTickElapsed = 0f;
        if (EffectRuntime.Clear(activeEffects))
            EffectsChanged?.Invoke();
    }

    public void ClearPositiveEffects()
    {
        if (activeEffects.RemoveAll(effect => effect != null && effect.effectID > 0 && effect.effectID != EffectRuntime.MPRegeneration) == 0) return;
        if (activeEffects.Count == 0) effectTickElapsed = 0f;
        EffectsChanged?.Invoke();
    }

    public bool RemoveEffect(int effectID)
    {
        bool removed = EffectRuntime.Remove(activeEffects, effectID);
        if (activeEffects.Count == 0)
            effectTickElapsed = 0f;
        if (removed)
            EffectsChanged?.Invoke();
        return removed;
    }

    public void ApplyEffects(EffectDefinition[] effects, System.Action<int, int> restoreAttacker = null, bool stackMatchingLevels = true)
    {
        if (IsDying) return;
        if (HasPositiveEffectImmunity && effects != null)
            effects = System.Array.FindAll(effects, effect => effect != null &&
                (effect.effectID <= 0 || effect.effectID == EffectRuntime.MPRegeneration));
        if (EffectRuntime.Apply(activeEffects, effects, restoreAttacker: restoreAttacker, stackMatchingLevels: stackMatchingLevels))
            EffectsChanged?.Invoke();
    }

    public void RestoreEffectResource(int effectID, int amount)
    {
        if (playerData == null || amount <= 0 || playerData.currentHealth <= 0f)
            return;
        if (effectID == EffectRuntime.HPStealing)
            playerData.Heal(amount);
        else if (effectID == EffectRuntime.MPStealing || effectID == EffectRuntime.MPRegeneration)
            playerData.RestoreMP(Mathf.Min(amount, Mathf.Max(0, playerData.maxMP - playerData.currentMP)));
        UpdatePlayerBarsFromData();
    }

    public void NotifyAttack()
    {
        combatQuietElapsed = 0f;
        SetInCombat(regionTracker == null || !regionTracker.IsInRegion(RegionType.Home));
    }

    private void UpdateCombatState(float deltaTime)
    {
        if (regionTracker != null && regionTracker.IsInRegion(RegionType.Home))
        {
            combatQuietElapsed = 0f;
            nextCombatScreenCheck = 0f;
            SetInCombat(false);
            return;
        }
        if (StateManager.Instance.IsBossEncounter)
        {
            combatQuietElapsed = 0f;
            SetInCombat(true);
            return;
        }
        // Paused menus must not advance the quiet period or perform scene-wide searches.
        if (deltaTime <= 0f) return;
        if (Time.time >= nextCombatScreenCheck)
        {
            nextCombatScreenCheck = Time.time + Mathf.Max(0.05f, combatScreenCheckInterval);
            enemiesOnScreen = HasEnemiesOnScreen();
        }
        combatQuietElapsed = enemiesOnScreen ? 0f : combatQuietElapsed + deltaTime;
        SetInCombat(enemiesOnScreen || combatQuietElapsed < combatExitDelay);
    }

    private bool HasEnemiesOnScreen()
    {
        if (mainCamera == null) mainCamera = Camera.main;
        if (mainCamera == null) return true;
        GeometryUtility.CalculateFrustumPlanes(mainCamera, combatFrustum);
        foreach (EnemyChase enemy in FindObjectsByType<EnemyChase>(FindObjectsSortMode.None))
        {
            if (!enemy.isActiveAndEnabled || enemy.CurrentHealth <= 0f) continue;
            Collider2D area = enemy.GetComponent<Collider2D>();
            Bounds bounds = area != null && area.enabled ? area.bounds : new Bounds(enemy.transform.position, Vector3.zero);
            if (GeometryUtility.TestPlanesAABB(combatFrustum, bounds)) return true;
        }
        return false;
    }

    private void SetInCombat(bool value)
    {
        InCombat = value;
        if (value)
        {
            RemoveEffect(EffectRuntime.MPRegeneration);
            return;
        }
        if (activeEffects.Exists(effect => effect != null && effect.effectID == EffectRuntime.MPRegeneration &&
            effect.level == 1 && float.IsPositiveInfinity(effect.remainTime))) return;
        activeEffects.Add(new ActiveEffect
        {
            effectID = EffectRuntime.MPRegeneration,
            level = 1,
            remainTime = float.PositiveInfinity
        });
        EffectsChanged?.Invoke();
    }

    public void ApplyKnockback(Vector2 direction, float force)
    {
        if (IsDying || IsMovementLocked || !isActiveAndEnabled || force <= 0f || direction.sqrMagnitude <= Mathf.Epsilon)
            return;

        if (!isKnockedBack)
        {
            _rb.linearVelocity = Vector2.zero;
            isKnockedBack = true;
        }
        _rb.AddForce(direction.normalized * force, ForceMode2D.Impulse);
        if (knockbackRoutine != null)
            StopCoroutine(knockbackRoutine);
        knockbackRoutine = StartCoroutine(ResetKnockback());
    }

    private IEnumerator ResetKnockback()
    {
        yield return new WaitForSeconds(Mathf.Max(0f, knockbackDuration));
        knockbackRoutine = null;
        ClearKnockback();
    }

    private void ClearKnockback()
    {
        if (knockbackRoutine != null)
        {
            StopCoroutine(knockbackRoutine);
            knockbackRoutine = null;
        }
        isKnockedBack = false;
        if (_rb != null)
        {
            _rb.linearVelocity = Vector2.zero;
            _rb.angularVelocity = 0f;
        }
    }

    public void UpdatePlayerBarsFromData()
    {
        if (healthBar != null && playerData != null)
        {
            healthBar.RefreshFromData(playerData);
        }

        if (manaBar != null && playerData != null)
        {
            manaBar.RefreshFromData(playerData);
        }
    }

    private void FaceTowardCursor()
    {
        // Refresh the region-specific sprite even while standing still.
        if (weaponHolder != null && weaponHolder.IsRanged)
        {
            weaponHolder.RefreshPose();
            SetFacing(weaponHolder.AimDirection);
            return;
        }
        SetFacing(facingDirection);
        bool attemptingAttack = Mouse.current != null && Mouse.current.leftButton.isPressed;
        if (!attemptingAttack && Time.time >= attackFacingHoldUntil && lastAttackFacingFrame != Time.frameCount && _inputVector.sqrMagnitude > Mathf.Epsilon)
            SetFacing(_inputVector);
        if (Mouse.current == null || mainCamera == null || playerSpriteRenderer == null)
            return;

        Vector2 mouseScreenPosition = Mouse.current.position.ReadValue();
        Vector3 mouseWorldPosition = mainCamera.ScreenToWorldPoint(new Vector3(
            mouseScreenPosition.x,
            mouseScreenPosition.y,
            Mathf.Abs(mainCamera.transform.position.z - transform.position.z)
        ));

        if (attemptingAttack)
            FaceAttack(mouseWorldPosition);
    }

    public void FaceAttack(Vector2 targetPosition)
    {
        lastAttackFacingFrame = Time.frameCount;
        attackFacingHoldUntil = Time.time + Mathf.Max(0f, attackFacingHoldDuration);
        Vector2 direction = targetPosition - (Vector2)transform.position;
        float deadZone = weaponHolder != null ? weaponHolder.MinimumAimDistance : 0.6f;
        if (weaponHolder != null && weaponHolder.IsRanged)
        {
            weaponHolder.RefreshPose();
            SetFacing(weaponHolder.AimDirection);
        }
        else if (direction.sqrMagnitude >= deadZone * deadZone) SetFacing(direction);
    }

    private void SetFacing(Vector2 direction)
    {
        if (direction.sqrMagnitude > Mathf.Epsilon) facingDirection = direction.normalized;
        // Mirror the three right-facing sprites for left-facing directions.
        // Eight equal 45-degree sectors use the five authored images.
        float angle = Mathf.Atan2(facingDirection.y, Mathf.Abs(facingDirection.x)) * Mathf.Rad2Deg;
        int sector = Mathf.Clamp(Mathf.FloorToInt((angle + 112.5f) / 45f), 0, 4);
        showingFront = sector <= 2;
        Sprite facingSprite = GetFacingSprite(sector, false);
        if (regionTracker != null && regionTracker.IsInWater)
        {
            Sprite waterSprite = GetFacingSprite(sector, true);
            if (waterSprite != null) facingSprite = waterSprite;
        }
        if (facingSprite == null) facingSprite = showingFront ? front : back;
        if (playerSpriteRenderer != null)
        {
            if (facingSprite != null) playerSpriteRenderer.sprite = facingSprite;
            playerSpriteRenderer.flipX = facingDirection.x < 0f;
        }
        int horizontalFacing = sector == 0 || sector == 4 ? 0 : facingDirection.x < 0f ? -1 : 1;
        Vector2 weaponFacing = Quaternion.Euler(0f, 0f, (sector - 2) * 45f) * Vector2.right;
        if (horizontalFacing < 0) weaponFacing.x = -weaponFacing.x;
        weaponHolder?.SetPlayerFacing(playerSpriteRenderer, showingFront, horizontalFacing, weaponFacing);
    }

    private Sprite GetFacingSprite(int sector, bool water)
    {
        switch (sector)
        {
            case 0: return water ? waterFront : front;
            case 1: return water ? waterRightBottom : rightBottom;
            case 2: return water ? waterRight : right;
            case 3: return water ? waterTopRight : topRight;
            default: return water ? waterBack : back;
        }
    }

    public void CancelEncounterForMenu() => TeleportedHome?.Invoke();

    public void addMoney(int amount)
    {
        if (playerData != null && amount > 0)
        {
            playerData.AddMoney(amount);
        }
    }
}
