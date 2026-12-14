using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Cinemachine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

public class BossManager : MonoBehaviour
{
    [Header("Both Bosses - Save Progress")]
    [SerializeField, Tooltip("Globally unique save ID for this boss encounter.")]
    private string saveID;
    public string SaveID => saveID;
    private MapObjectLoadManager progressManager;
    private bool bossDefeated;
    public event System.Action RoomVictory;
    [Header("Room Mode - Coin Rewards")]
    [SerializeField, Min(0)] private int firstVictoryCoins = 100;
    [SerializeField, Min(0)] private int repeatVictoryCoins = 25;
    private bool repeatingRoomBoss;
    public void SetRoomTriggerEnabled(bool available)
    {
        available &= !bossDefeated && state == EncounterState.Sleeping;
        if (bossTrigger != null) bossTrigger.enabled = available;
        if (banana != null) banana.SetAvailable(available);
    }
    public void PrepareRoomAttempt(bool defeatedBefore)
    {
        // Crossing a room boundary can request preparation again during the same fight.
        // Only a sleeping or completed encounter can become a new attempt.
        if (state != EncounterState.Sleeping && state != EncounterState.Died) return;
        repeatingRoomBoss = defeatedBefore;
        bossDefeated = false;
        state = EncounterState.Sleeping;
        if (treeBoss != null) treeBoss.SetDeathMoney(defeatedBefore ? repeatVictoryCoins : firstVictoryCoins);
        if (apeBoss != null) apeBoss.SetDeathMoney(defeatedBefore ? repeatVictoryCoins : firstVictoryCoins);
        if (bossTrigger != null) bossTrigger.enabled = true;
        if (banana != null) { banana.gameObject.SetActive(true); banana.SetAvailable(true); }
    }

    public void RestoreMapState(MapObjectLoadManager manager)
    {
        progressManager = manager;
        bossDefeated = manager.IsBossDefeated(saveID);
        if (bossDefeated) ApplyDefeatedMapState();
    }

    private void ApplyDefeatedMapState()
    {
        SetPlayerRestriction(false);
        state = EncounterState.Died;
        if (EncounterBoss != null) EncounterBoss.gameObject.SetActive(false);
        if (bossTrigger != null) bossTrigger.enabled = false;
        if (banana != null) { banana.SetAvailable(false); banana.gameObject.SetActive(false); }
        if (sealDoor != null) sealDoor.SetActive(false);
        if (bossPanel != null) bossPanel.SetActive(false);
        SetTreasuresVisible(true);
    }

    public enum EncounterState { Sleeping, Active, Died, Awakening, Dying, Resetting }

    [Header("Both Bosses - Arena and UI")]
    [SerializeField] private GameObject bossPanel;
    [SerializeField] private Image bossImage;
    [SerializeField] private Sprite treeBossPortrait;
    [SerializeField] private Sprite apeBossPortrait;
    [Header("Free Mode - Treasures")]
    [UnityEngine.Serialization.FormerlySerializedAs("treasures")]
    [SerializeField, Tooltip("Existing treasure objects revealed on completion in Free Mode.")]
    private List<GameObject> freeModeTreasures = new List<GameObject>();
    [Header("Room Mode - Treasures (First Victory Only)")]
    [SerializeField, Tooltip("One-time boss treasures in Room Mode. Repeat rewards use RoomChest.")]
    private List<GameObject> roomModeTreasures = new List<GameObject>();
    [SerializeField, HideInInspector] private GameObject treasure; // Legacy scene reference.

    private void MigrateTreasure()
    {
        if (freeModeTreasures == null) freeModeTreasures = new List<GameObject>();
        if (treasure == null) return;
        if (!freeModeTreasures.Contains(treasure)) freeModeTreasures.Add(treasure);
        treasure = null;
    }

    private void Awake() => MigrateTreasure();
    private void OnValidate() => MigrateTreasure();

    private void SetTreasuresVisible(bool visible)
    {
        MigrateTreasure();
        bool roomMode = RoomModeManager.IsRoomMode;
        List<GameObject> selected = roomMode ? roomModeTreasures : freeModeTreasures;
        List<GameObject> other = roomMode ? freeModeTreasures : roomModeTreasures;
        if (other != null)
            foreach (GameObject item in other)
                if (item != null && (selected == null || !selected.Contains(item))) item.SetActive(false);
        if (selected == null) return;
        foreach (GameObject item in selected)
            MapObjectLoadManager.SetTreasureVisible(item, visible && !(roomMode && repeatingRoomBoss));
    }
    [SerializeField] private GameObject sealDoor;

    [Header("Both Bosses - Camera")]
    [SerializeField] private CinemachineCamera playerCamera;
    [SerializeField, Min(0.01f)] private float cameraBlendTime = 1.5f;

    [Header("Tree Boss Only - Boss and Trigger")]
    [SerializeField, Tooltip("Assign for a Tree encounter; leave Ape Boss unassigned.")]
    private TreeBoss treeBoss;
    [SerializeField] private Collider2D bossTrigger;

    [Header("Tree Boss Only - Arena Camera")]
    [SerializeField] private Vector2 treeArenaCenter = new Vector2(-135f, 14.5f);
    [SerializeField, Min(0.01f), Tooltip("Exact visible arena width in world units. Pixel Perfect zoom is suspended during the encounter.")]
    private float treeArenaWidth = 30f;
    [Header("Tree Boss Only - Awakening")]
    [SerializeField, Min(0f)] private float awakeningDuration = 2f;
    [SerializeField, Min(0f)] private float awakeningCameraShake = 0.12f;

    [Header("Ape Boss Only - Boss and Banana")]
    [SerializeField, Tooltip("Assign for an Ape encounter; leave Tree Boss and Boss Trigger unassigned.")]
    private ApeBoss apeBoss;
    [SerializeField] private ApeBossBanana banana;

    [Header("Ape Boss Only - Player Restriction")]
    [SerializeField, Tooltip("Scene object containing the player boundary colliders. Enabled during the Ape entrance and fight, disabled when the encounter ends. Keep it separate from BossManager and ApeBossArena.")]
    private GameObject playerRestrictArea;

    private void SetPlayerRestriction(bool active)
    {
        if (playerRestrictArea != null && playerRestrictArea != gameObject &&
            !transform.IsChildOf(playerRestrictArea.transform))
            playerRestrictArea.SetActive(active && IsApe);
    }

    [Header("Ape Boss Only - Entrance and Landing")]
    [SerializeField] private GameObject circleAttackIndicatorPrefab;
    [SerializeField, Min(0.01f)] private float apeEntranceDuration = 1f;
    [SerializeField, Min(0f)] private float apeJumpHeight = 10f;
    [SerializeField, Min(0f), Tooltip("Fallback landing radius when the indicator has no root CircleCollider2D.")]
    private float apeLandingRadius = 3f;
    [SerializeField, Min(0f)] private float apeAirShakeAmount = 0.05f;
    [SerializeField, Min(0f)] private float apeLandingShakeDuration = 0.4f;
    [SerializeField, Min(0f)] private float apeLandingShakeAmount = 0.35f;
    [Header("Ape Boss Only - Arena Camera")]
    [SerializeField] private float apeArenaLeft = 95f;
    [SerializeField] private float apeArenaRight = 125f;
    private GameObject entranceIndicator;
    private Vector3 impactCameraPosition;
    private bool impactShaking;
    private bool IsApe => apeBoss != null;
    private EnemyChase EncounterBoss => IsApe ? (EnemyChase)apeBoss : treeBoss;

    private EncounterState state;
    private CinemachineBrain brain;
    private Camera outputCamera;
    private PixelPerfectCamera pixelPerfectCamera;
    private bool restorePixelPerfect;
    private CinemachineCamera arenaCamera;
    private CinemachineBlenderSettings originalBlends;
    private CinemachineBlenderSettings encounterBlends;
    private Coroutine encounterRoutine;
    private Coroutine checkpointShakeRoutine;
    private Player encounterPlayer;
    private bool ownsBossState;
    private StateManager encounterStateManager;

    public EncounterState State => state;

    private void Start()
    {
        SetPlayerRestriction(false);
        if (bossDefeated) { ApplyDefeatedMapState(); return; }
        outputCamera = Camera.main;
        if (outputCamera != null)
        {
            brain = outputCamera.GetComponent<CinemachineBrain>();
            pixelPerfectCamera = outputCamera.GetComponent<PixelPerfectCamera>();
        }
        if (playerCamera == null)
            playerCamera = FindFirstObjectByType<CinemachineCamera>();

        if (EncounterBoss == null || (IsApe ? banana == null || circleAttackIndicatorPrefab == null || circleAttackIndicatorPrefab.transform.Find("FillPart") == null : bossTrigger == null) || sealDoor == null || playerCamera == null || brain == null)
        {
            Debug.LogError("Assign the boss, its trigger (Tree: collider; Ape: banana and circle indicator with FillPart), Seal Door, player camera and main-camera CinemachineBrain.", this);
            enabled = false;
            return;
        }

        state = EncounterState.Sleeping;
        EnsurePixelPerfectExtension(playerCamera);
        SetTreasuresVisible(false);
        if (IsApe)
        {
            apeBoss.Died += OnBossDied;
            apeBoss.CameraShakeRequested += OnApeImpact;
            banana.Initialize(this);
            banana.SetAvailable(true);
            if (bossTrigger != null) bossTrigger.enabled = false;
        }
        else
        {
            treeBoss.Died += OnBossDied;
            treeBoss.CheckpointReached += OnCheckpointReached;
            bossTrigger.isTrigger = true;
            BossEncounterTrigger trigger = bossTrigger.GetComponent<BossEncounterTrigger>();
            if (trigger == null) trigger = bossTrigger.gameObject.AddComponent<BossEncounterTrigger>();
            trigger.Initialize(this);
        }
        EncounterBoss.gameObject.SetActive(false);
        ResolveBossPanel();
        if (bossPanel != null)
        {
            bossPanel.SetActive(false);
        }
        sealDoor.SetActive(false);
    }

    private void ResolveBossPanel()
    {
        if (bossPanel == null)
        {
            // The shared UI may belong to Main while this manager belongs to an additive map scene.
            BossHealthBar bar = FindFirstObjectByType<BossHealthBar>(FindObjectsInactive.Include);
            if (bar != null) bossPanel = bar.gameObject;
        }
        if (bossPanel != null && bossImage == null)
            foreach (Image image in bossPanel.GetComponentsInChildren<Image>(true))
                if (image.name == "BossImage") { bossImage = image; break; }
        if (bossImage != null)
        {
            Sprite portrait = IsApe ? apeBossPortrait : treeBossPortrait;
            SpriteRenderer visual = EncounterBoss != null ? EncounterBoss.GetComponentInChildren<SpriteRenderer>(true) : null;
            bossImage.sprite = portrait != null ? portrait : visual != null ? visual.sprite : null;
            bossImage.enabled = bossImage.sprite != null;
        }
        if (bossPanel != null)
            foreach (BossHealthBar bar in bossPanel.GetComponentsInChildren<BossHealthBar>(true))
                if (IsApe) bar.SetBoss(apeBoss); else bar.SetBoss(treeBoss);
    }

    private void Update()
    {
        if ((state == EncounterState.Active || (!IsApe && state == EncounterState.Awakening)) && arenaCamera != null)
            UpdateArenaLens();
    }

    public void ActivateEncounter()
    {
        if (RoomModeManager.IsRoomMode && (RoomModeManager.Instance == null ||
            RoomModeManager.Instance.CurrentRoom == null || RoomModeManager.Instance.CurrentRoom.bossManager != this ||
            RoomModeManager.Instance.CurrentRoom.State != RoomState.Active)) return;
        if (bossDefeated || !isActiveAndEnabled || state != EncounterState.Sleeping || brain == null || playerCamera == null) return;
        ResolveBossPanel();
        encounterPlayer = FindFirstObjectByType<Player>();
        encounterStateManager = StateManager.Instance;
        if (encounterPlayer == null || encounterPlayer.IsDying || !encounterStateManager.IsGameplay ||
            encounterStateManager.CurrentState == GameState.Boss || !encounterStateManager.RequestState(GameState.Boss)) return;
        ownsBossState = true;
        SetPlayerRestriction(true);
        encounterPlayer.Died += OnPlayerDied;
        encounterPlayer.TeleportedHome += OnPlayerTeleportedHome;
        // Pixel Perfect quantizes/clamps the lens size, so it cannot represent an arbitrary arena width.
        restorePixelPerfect = pixelPerfectCamera != null && pixelPerfectCamera.enabled;
        if (restorePixelPerfect) pixelPerfectCamera.enabled = false;
        GameObject cameraObject = new GameObject("Boss Arena Camera");
        cameraObject.SetActive(false);
        arenaCamera = cameraObject.AddComponent<CinemachineCamera>();
        arenaCamera.OutputChannel = playerCamera.OutputChannel;
        arenaCamera.Lens = playerCamera.Lens;
        // Default horizontal bounds: -150 to -120.
        Vector2 center = IsApe ? new Vector2((apeArenaLeft + apeArenaRight) * 0.5f, banana.transform.position.y) : treeArenaCenter;
        cameraObject.transform.position = SnapCameraPosition(new Vector3(center.x, center.y, outputCamera.transform.position.z));
        cameraObject.transform.rotation = Quaternion.identity;
        if (!IsApe) UpdateArenaLens();
        arenaCamera.Priority = (int)playerCamera.Priority + 1;
        ConfigureEncounterBlends();

        state = EncounterState.Awakening;
        if (!IsApe) cameraObject.SetActive(true);
        if (IsApe) banana.SetAvailable(false);
        sealDoor.SetActive(true);
        EnemyPoolSpawner.Instance?.DespawnAll();
        encounterRoutine = StartCoroutine(IsApe ? AwakenApeBoss() : AwakenTreeBoss());
    }

    private IEnumerator AwakenApeBoss()
    {
        Vector3 landing = banana.transform.position;
        entranceIndicator = Instantiate(circleAttackIndicatorPrefab, landing, Quaternion.identity, transform);
        Transform fill = entranceIndicator.transform.Find("FillPart");
        if (fill == null)
        {
            Debug.LogError("Ape entrance indicator needs a FillPart child.", this);
            OnPlayerDied();
            yield break;
        }
        Vector3 fillScale = fill.localScale;
        CircleCollider2D circle = entranceIndicator.GetComponent<CircleCollider2D>();
        float radius = circle != null ? circle.radius * Mathf.Max(Mathf.Abs(circle.transform.lossyScale.x), Mathf.Abs(circle.transform.lossyScale.y)) : apeLandingRadius;
        Vector2 impactCenter = circle != null ? (Vector2)circle.transform.TransformPoint(circle.offset) : (Vector2)landing;
        foreach (Collider2D area in entranceIndicator.GetComponentsInChildren<Collider2D>(true)) area.enabled = false;
        fill.localScale = Vector3.zero;
        entranceIndicator.SetActive(true);
        apeBoss.transform.position = landing + Vector3.up * apeJumpHeight;
        apeBoss.gameObject.SetActive(true);
        apeBoss.FaceJumpDirection(Vector2.down);
        apeBoss.SetJumpVisual(0f);
        if (bossPanel != null) bossPanel.SetActive(true);
        // Hold the current view during the jump; frame the arena after the impact.
        arenaCamera.transform.position = outputCamera.transform.position;
        arenaCamera.Lens = playerCamera.Lens;
        arenaCamera.gameObject.SetActive(true);
        impactCameraPosition = arenaCamera.transform.position;
        impactShaking = true;
        float elapsed = 0f;
        while (elapsed < apeEntranceDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, apeEntranceDuration));
            fill.localScale = fillScale * t;
            apeBoss.SetJumpVisual(t);
            if (Time.deltaTime > 0f)
                arenaCamera.transform.position = SnapCameraPosition(impactCameraPosition + (Vector3)(Random.insideUnitCircle * apeAirShakeAmount));
            apeBoss.transform.position = landing + Vector3.up * (apeJumpHeight * (1f - t * t));
            yield return null;
        }
        fill.localScale = fillScale;
        apeBoss.transform.position = landing;
        apeBoss.ShowLandingVisual();
        ParticlePool.Instance?.Play("5", landing);
        banana.gameObject.SetActive(false);
        if (encounterPlayer != null && !encounterPlayer.IsDying &&
            ((Vector2)encounterPlayer.transform.position - impactCenter).sqrMagnitude <= radius * radius)
        {
            float health = encounterPlayer.Data.currentHealth;
            encounterPlayer.TakeDamage(CalculateLandingDamage(health));
            encounterPlayer.ApplyEffects(new[] { new EffectDefinition { effectID = EffectRuntime.Faint, duration = 7f, level = 1 } });
            Vector2 away = (Vector2)encounterPlayer.transform.position - impactCenter;
            encounterPlayer.ApplyKnockback(away.sqrMagnitude > 0f ? away.normalized : Vector2.down, 10f);
        }
        Destroy(entranceIndicator);
        entranceIndicator = null;
        // Increase the shake on impact, retaining the same stable camera origin.
        elapsed = 0f;
        while (elapsed < apeLandingShakeDuration)
        {
            if (Time.deltaTime > 0f)
                arenaCamera.transform.position = SnapCameraPosition(impactCameraPosition + (Vector3)(Random.insideUnitCircle * apeLandingShakeAmount));
            yield return null;
            elapsed += Time.deltaTime;
        }
        arenaCamera.transform.position = impactCameraPosition;
        impactShaking = false;
        apeBoss.RestoreNormalVisual();
        LensSettings fromLens = arenaCamera.Lens;
        Vector3 target = new Vector3((apeArenaLeft + apeArenaRight) * 0.5f, landing.y, impactCameraPosition.z);
        float targetSize = Mathf.Max(0.01f, Mathf.Abs(apeArenaRight - apeArenaLeft)) * 0.5f / Mathf.Max(0.01f, outputCamera.aspect);
        elapsed = 0f;
        while (elapsed < cameraBlendTime)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / Mathf.Max(0.01f, cameraBlendTime)));
            arenaCamera.transform.position = SnapCameraPosition(Vector3.Lerp(impactCameraPosition, target, t));
            LensSettings lens = fromLens;
            lens.ModeOverride = LensSettings.OverrideModes.Orthographic;
            lens.OrthographicSize = Mathf.Lerp(fromLens.OrthographicSize, targetSize, t);
            arenaCamera.Lens = lens;
            yield return null;
        }
        arenaCamera.transform.position = SnapCameraPosition(target);
        UpdateArenaLens();
        while (brain != null && brain.IsBlending) yield return null;
        apeBoss.ConfigureEncounterArena(new Vector2((apeArenaLeft + apeArenaRight) * 0.5f, landing.y));
        apeBoss.BeginFight();
        state = EncounterState.Active;
        encounterRoutine = null;
    }

    private static float CalculateLandingDamage(float health) => Mathf.Max(0f, Mathf.Min(health * 0.5f, health - 1f));

    private void ClearApeEntrance()
    {
        if (entranceIndicator != null) Destroy(entranceIndicator);
        entranceIndicator = null;
        if (impactShaking && arenaCamera != null) arenaCamera.transform.position = impactCameraPosition;
        impactShaking = false;
    }

    private IEnumerator AwakenTreeBoss()
    {
        // Complete the smooth move to the fixed arena view before revealing the boss.
        yield return null;
        while (brain != null && brain.IsBlending) yield return null;
        treeBoss.gameObject.SetActive(true);
        treeBoss.SetPresentationAlpha(0f);
        if (bossPanel != null) bossPanel.SetActive(true);
        Vector3 cameraPosition = arenaCamera.transform.position;
        float elapsed = 0f;
        while (elapsed < awakeningDuration)
        {
            treeBoss.SetPresentationAlpha(elapsed / awakeningDuration);
            if (Time.deltaTime > 0f)
                arenaCamera.transform.position = SnapCameraPosition(cameraPosition + (Vector3)(Random.insideUnitCircle * awakeningCameraShake));
            yield return null;
            elapsed += Time.deltaTime;
        }
        arenaCamera.transform.position = cameraPosition;
        treeBoss.SetPresentationAlpha(1f);
        treeBoss.BeginFight();
        state = EncounterState.Active;
        encounterRoutine = null;
    }

    private void UpdateArenaLens()
    {
        LensSettings lens = arenaCamera.Lens;
        lens.ModeOverride = LensSettings.OverrideModes.Orthographic;
        lens.OrthographicSize = Mathf.Max(0.01f, IsApe ? Mathf.Abs(apeArenaRight - apeArenaLeft) : treeArenaWidth) * 0.5f / Mathf.Max(0.01f, outputCamera.aspect);
        arenaCamera.Lens = lens;
    }

    private void EnsurePixelPerfectExtension(CinemachineCamera camera)
    {
        if (pixelPerfectCamera == null || !pixelPerfectCamera.isActiveAndEnabled) return;
        CinemachinePixelPerfect extension = camera.GetComponent<CinemachinePixelPerfect>();
        if (extension == null) extension = camera.gameObject.AddComponent<CinemachinePixelPerfect>();
        extension.enabled = true;
    }

    private Vector3 SnapCameraPosition(Vector3 position)
    {
        if (pixelPerfectCamera == null || (!pixelPerfectCamera.isActiveAndEnabled && !restorePixelPerfect)) return position;
        float ppu = Mathf.Max(1, pixelPerfectCamera.assetsPPU);
        position.x = Mathf.Round(position.x * ppu) / ppu;
        position.y = Mathf.Round(position.y * ppu) / ppu;
        return position;
    }

    private void ConfigureEncounterBlends()
    {
        originalBlends = brain.CustomBlends;
        encounterBlends = ScriptableObject.CreateInstance<CinemachineBlenderSettings>();
        var existing = originalBlends != null ? originalBlends.CustomBlends : null;
        encounterBlends.CustomBlends = new CinemachineBlenderSettings.CustomBlend[(existing != null ? existing.Length : 0) + 2];
        var blend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, cameraBlendTime);
        encounterBlends.CustomBlends[0] = new CinemachineBlenderSettings.CustomBlend
        {
            From = playerCamera.Name, To = arenaCamera.Name, Blend = blend
        };
        encounterBlends.CustomBlends[1] = new CinemachineBlenderSettings.CustomBlend
        {
            From = arenaCamera.Name, To = playerCamera.Name, Blend = blend
        };
        if (existing != null)
            System.Array.Copy(existing, 0, encounterBlends.CustomBlends, 2, existing.Length);
        brain.CustomBlends = encounterBlends;
    }

    private void OnBossDied()
    {
        if (state != EncounterState.Active)
            return;
        bossDefeated = true;
        SetPlayerRestriction(false);
        if (bossTrigger != null) bossTrigger.enabled = false;
        state = EncounterState.Dying;
        progressManager?.SaveBossDefeated(saveID);
        if (!IsApe) SetTreasuresVisible(true);
        LeaveBossState();
        StopCheckpointShake();
        if (bossPanel != null) bossPanel.SetActive(false);
        encounterRoutine = StartCoroutine(FinishTreeBossEncounter());
    }

    private void LeaveBossState()
    {
        if (encounterPlayer != null) encounterPlayer.Died -= OnPlayerDied;
        if (!ownsBossState) return;
        ownsBossState = false;
        if (encounterStateManager != null) encounterStateManager.CloseState(GameState.Boss);
    }

    private void OnPlayerTeleportedHome()
    {
        if (state == EncounterState.Active || state == EncounterState.Awakening)
        {
            OnPlayerDied();
            return;
        }
        // Teleporting during the boss death animation must also release the arena camera.
        if (state != EncounterState.Dying) return;
        if (encounterRoutine != null) StopCoroutine(encounterRoutine);
        encounterRoutine = null;
        StopCheckpointShake();
        if (EncounterBoss != null) EncounterBoss.gameObject.SetActive(false);
        if (bossPanel != null) bossPanel.SetActive(false);
        if (sealDoor != null) sealDoor.SetActive(false);
        state = EncounterState.Died;
        if (IsApe) SetTreasuresVisible(true);
        RestoreCameraSettings();
    }

    private void OnPlayerDied()
    {
        if (bossDefeated) return;
        SetPlayerRestriction(false);
        ClearApeEntrance();
        if (banana != null) { banana.gameObject.SetActive(true); banana.SetAvailable(true); }
        if (encounterRoutine != null) StopCoroutine(encounterRoutine);
        encounterRoutine = null;
        StopCheckpointShake();
        if (EncounterBoss != null) EncounterBoss.gameObject.SetActive(false);
        if (bossPanel != null) bossPanel.SetActive(false);
        if (sealDoor != null) sealDoor.SetActive(false);
        LeaveBossState();
        // A failed attempt can be triggered again after respawning.
        state = EncounterState.Resetting;
        if (arenaCamera != null)
        {
            arenaCamera.gameObject.SetActive(false);
            encounterRoutine = StartCoroutine(RestoreFailedEncounter());
        }
        else state = EncounterState.Sleeping;
    }

    private IEnumerator RestoreFailedEncounter()
    {
        yield return RestoreAfterBlend();
        encounterRoutine = null;
        state = EncounterState.Sleeping;
    }

    private Vector3 checkpointCameraPosition;
    private void OnCheckpointReached()
    {
        if (arenaCamera == null || state != EncounterState.Active) return;
        StopCheckpointShake();
        checkpointCameraPosition = arenaCamera.transform.position;
        checkpointShakeRoutine = StartCoroutine(ShakeCheckpointCamera());
    }

    private void OnApeImpact(float amount)
    {
        if (state != EncounterState.Active || arenaCamera == null) return;
        StopCheckpointShake();
        checkpointCameraPosition = arenaCamera.transform.position;
        checkpointShakeRoutine = StartCoroutine(ShakeCheckpointCamera(0.35f, amount));
    }

    private IEnumerator ShakeCheckpointCamera(float duration = 1f, float amount = -1f)
    {
        float elapsed = 0f;
        if (amount < 0f) amount = awakeningCameraShake;
        while (elapsed < duration && arenaCamera != null)
        {
            if (Time.deltaTime > 0f)
                arenaCamera.transform.position = SnapCameraPosition(checkpointCameraPosition + (Vector3)(Random.insideUnitCircle * amount));
            yield return null;
            elapsed += Time.deltaTime;
        }
        if (arenaCamera != null) arenaCamera.transform.position = checkpointCameraPosition;
        checkpointShakeRoutine = null;
    }

    private void StopCheckpointShake()
    {
        if (checkpointShakeRoutine == null) return;
        StopCoroutine(checkpointShakeRoutine);
        checkpointShakeRoutine = null;
        if (arenaCamera != null) arenaCamera.transform.position = checkpointCameraPosition;
    }

    private IEnumerator FinishTreeBossEncounter()
    {
        // TreeBoss owns the red fade and body shake. Keep the arena sealed until it finishes.
        while (EncounterBoss != null && EncounterBoss.gameObject.activeSelf) yield return null;
        state = EncounterState.Died;
        arenaCamera.gameObject.SetActive(false);
        yield return RestoreAfterBlend();
        if (sealDoor != null) sealDoor.SetActive(false);
        if (IsApe) SetTreasuresVisible(true);
        encounterRoutine = null;
        if (RoomModeManager.IsRoomMode) RoomVictory?.Invoke();
    }

    private IEnumerator RestoreAfterBlend()
    {
        // Let the brain begin the return blend before checking its state.
        yield return null;
        while (brain != null && brain.IsBlending)
            yield return null;
        RestoreCameraSettings();
    }

    private void RestoreCameraSettings()
    {
        SetPlayerRestriction(false);
        if (encounterPlayer != null) encounterPlayer.TeleportedHome -= OnPlayerTeleportedHome;
        if (restorePixelPerfect && pixelPerfectCamera != null)
            pixelPerfectCamera.enabled = true;
        restorePixelPerfect = false;
        if (brain != null && brain.CustomBlends == encounterBlends)
            brain.CustomBlends = originalBlends;
        if (encounterBlends != null)
            Destroy(encounterBlends);
        encounterBlends = null;
        if (arenaCamera != null)
            Destroy(arenaCamera.gameObject);
        arenaCamera = null;
    }

    private void OnDisable() => SetPlayerRestriction(false);

    private void OnDestroy()
    {
        ClearApeEntrance();
        if (apeBoss != null)
        {
            apeBoss.Died -= OnBossDied;
            apeBoss.CameraShakeRequested -= OnApeImpact;
        }
        if (treeBoss != null)
        {
            treeBoss.Died -= OnBossDied;
            treeBoss.CheckpointReached -= OnCheckpointReached;
        }
        LeaveBossState();
        StopCheckpointShake();
        if (encounterRoutine != null) StopCoroutine(encounterRoutine);
        RestoreCameraSettings();
    }
}
