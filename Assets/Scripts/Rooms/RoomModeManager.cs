using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Cinemachine;

[Serializable] public class RoomProgress
{
    public bool cleared, chestOpened, bossDefeated, replayOnEntry;
    public List<float> budgets = new List<float>();
    public List<InventorySlotData> pendingReward;
}
public class RoomModeManager : MonoBehaviour
{
    public static RoomModeManager Instance { get; private set; }
    public static bool IsRoomMode => GameDataManager.Instance != null && GameDataManager.Instance.ActiveLevel == GameplayLevel.Room;
    private static readonly Dictionary<string, RoomProgress> saved = new Dictionary<string, RoomProgress>();
    public RoomController home;
    [Serializable] public class EnemyDataOverride
    {
        public GameObject prefab;
        public EnemySO roomData;
    }
    [Header("Room Mode Enemy Data")]
    [SerializeField, Tooltip("Optional overrides for prefab-based room waves. Original prefab data is used when no override is assigned.")]
    private List<EnemyDataOverride> enemyDataOverrides = new List<EnemyDataOverride>();
    public EnemySO GetEnemyDataOverride(GameObject prefab)
    {
        foreach (EnemyDataOverride entry in enemyDataOverrides)
            if (entry != null && entry.prefab == prefab && entry.roomData != null) return entry.roomData;
        return null;
    }
    [Header("Enemy Spawn Warning")]
    public SpawnMarkerPool spawnMarkerPool;
    [Min(0.01f)] public float spawnWarningDuration = 1f;
    [Min(0f), Tooltip("Minimum distance from the player when selecting room enemy spawn positions, in world units.")]
    public float minimumEnemySpawnDistance = 5f;
    [SerializeField, Tooltip("Shared prefab asset used by room portals and chests when their own prefab is empty. It can be authored in any scene, but assign the prefab from the Project window.")]
    private GameObject progressBarPrefab;
    public GameObject ProgressBarPrefab => progressBarPrefab;
    [SerializeField, Tooltip("Optional full loading screen instead of leaving the portal's world-space progress bar visible.")]
    private bool showPortalLoadingScreen;
    [Serializable] public class PortalIdleAnimation
    {
        public Sprite[] frames = new Sprite[6];
        [Min(0.01f)] public float framesPerSecond = 8f;
    }
    [Header("Shared Portal Visuals")]
    [SerializeField, Tooltip("One shared scene object with a SpriteRenderer. Its sprite faces left at zero rotation. Keep separate from this manager.")]
    private SpriteRenderer sharedPortalArrow;
    [SerializeField] private Vector3 portalArrowOffset = new Vector3(0f, 0.8f, 0f);
    [SerializeField, Min(0f), Tooltip("Distance from the portal center toward the destination, in world units. Added to Portal Arrow Offset.")]
    private float portalArrowDistance = 1f;
    [SerializeField, Tooltip("Blue arrow sprite, facing left: destination already discovered.")]
    private Sprite discoveredArrowSprite;
    [SerializeField, Tooltip("Red arrow sprite, facing left: destination undiscovered.")]
    private Sprite undiscoveredArrowSprite;
    [SerializeField] private PortalIdleAnimation[] portalAnimations = {
        new PortalIdleAnimation(), new PortalIdleAnimation(), new PortalIdleAnimation(), new PortalIdleAnimation()
    };
    public Sprite GetPortalFrame(int kind, float elapsed)
    {
        if (portalAnimations == null || kind < 0 || kind >= portalAnimations.Length) return null;
        PortalIdleAnimation animation = portalAnimations[kind];
        if (animation == null || animation.frames == null || animation.frames.Length == 0) return null;
        int frame = Mathf.FloorToInt(elapsed * Mathf.Max(0.01f, animation.framesPerSecond)) % animation.frames.Length;
        return animation.frames[frame];
    }
    private void LateUpdate()
    {
        if (sharedPortalArrow == null || sharedPortalArrow.transform == transform || transform.IsChildOf(sharedPortalArrow.transform)) return;
        Portal selected = null;
        if (!SceneLoader.IsLoading && CurrentRoom != null && CurrentRoom.portals != null)
            foreach (Portal portal in CurrentRoom.portals)
                if (portal != null && portal.ShowSharedArrow) { selected = portal; break; }
        sharedPortalArrow.gameObject.SetActive(selected != null);
        if (selected == null) return;
        Vector2 direction = selected.destination.EntryPosition - selected.transform.position;
        sharedPortalArrow.transform.position = selected.transform.position + portalArrowOffset +
            (Vector3)(direction.normalized * portalArrowDistance);
        sharedPortalArrow.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 180f);
        sharedPortalArrow.sprite = selected.destination.Cleared ? discoveredArrowSprite : undiscoveredArrowSprite;
    }
    private readonly Dictionary<string, RoomController> rooms = new Dictionary<string, RoomController>();
    private Player player;
    private bool travelling;

    public RoomController CurrentRoom { get; private set; }
    public bool IsRoomDiscovered(string roomID) => !string.IsNullOrWhiteSpace(roomID) &&
        rooms.TryGetValue(roomID, out RoomController room) && room != null && room.Cleared;
    public bool IsActiveEncounter => CurrentRoom != null && CurrentRoom.State == RoomState.Active;
    public static void NewRun() => saved.Clear();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() { saved.Clear(); Instance = null; }
    private void Awake()
    {
        if (!IsRoomMode || Instance != null) { enabled = false; return; }
        Instance = this;
        foreach (RoomController room in GetComponentsInChildren<RoomController>(true))
        {
            if (string.IsNullOrWhiteSpace(room.roomID) || rooms.ContainsKey(room.roomID))
            { Debug.LogError("Room IDs must be non-empty and unique.", room); continue; }
            rooms.Add(room.roomID, room);
            if (!saved.TryGetValue(room.roomID, out RoomProgress progress)) saved[room.roomID] = progress = new RoomProgress();
            room.Initialize(progress);
        }
    }
    private void Update()
    {
        if (travelling || SceneLoader.IsLoading) return;
        if (player == null) player = FindFirstObjectByType<Player>();
        if (player == null || player.IsDying) return;
        // Spawn areas constrain enemy placement, not the lifetime of an ongoing encounter.
        // Keep ownership until completion or an explicit death/cancellation/portal transition.
        if (IsActiveEncounter) return;
        RoomController containing = null;
        foreach (RoomController room in rooms.Values) if (room.Contains(player.transform.position)) { containing = room; break; }
        if (containing == null || containing == CurrentRoom) return;
        CurrentRoom = containing;
        if (CurrentRoom != null)
        {
            CurrentRoom.Enter();
            if (CurrentRoom.kind == RoomKind.Boss && CurrentRoom.bossManager != null)
                CurrentRoom.bossManager.SetRoomTriggerEnabled(CurrentRoom.State == RoomState.Active);
        }
    }
    public void OnPlayerDeath()
    {
        if (IsActiveEncounter) CurrentRoom.Abort();
    }
    public void CancelAttempt()
    {
        if (CurrentRoom != null) CurrentRoom.Abort();
    }
    public void Travel(RoomController destination, Transform arrival, float minimumTime = 0f, Action<float> progress = null, Action finished = null, Func<bool> canContinue = null)
    {
        if (travelling || destination == null || player == null || player.IsDying || IsActiveEncounter) { finished?.Invoke(); return; }
        if (destination.Progress == null)
        {
            Debug.LogError("Portal destination is not registered under RoomModeManager.", destination);
            finished?.Invoke(); return;
        }
        StartCoroutine(TravelRoutine(destination, arrival, minimumTime, progress, finished, canContinue));
    }
    private IEnumerator TravelRoutine(RoomController destination, Transform arrival, float minimumTime,
        Action<float> progress, Action finished, Func<bool> canContinue)
    {
        travelling = true;
        Vector3 point = arrival != null ? arrival.position : destination.EntryPosition;
        MapChunkStreamer streamer = MapChunkStreamer.Instance;
        bool ready = streamer == null;
        if (streamer != null) StartCoroutine(Prepare());
        IEnumerator Prepare()
        {
            yield return streamer.PrepareDestination(point, retainSource: true,
                roomBounds: destination.spawnArea != null ? destination.spawnArea.bounds : (Bounds?)null);
            ready = true;
        }
        float elapsed = 0f;
        bool cancelled = false;
        while (!ready || elapsed < minimumTime)
        {
            cancelled |= player == null || player.IsDying || (canContinue != null && !canContinue());
            // Unity loads cannot be cancelled; drain the current load before resuming streaming.
            if (cancelled && ready) break;
            elapsed += Time.deltaTime;
            if (!cancelled) progress?.Invoke(Mathf.Min(ready ? 1f : 0.95f, elapsed / Mathf.Max(0.01f, minimumTime)));
            yield return null;
        }
        cancelled |= player == null || player.IsDying || (canContinue != null && !canContinue());
        if (cancelled || (streamer != null && streamer.Error != null))
        {
            if (streamer != null)
            {
                if (streamer.Error != null) Debug.LogError("Portal preparation failed; keeping the player in the source room: " + streamer.Error, this);
                yield return streamer.WarmUp();
            }
            travelling = false;
            finished?.Invoke();
            yield break;
        }
        progress?.Invoke(1f);
        // Movement is locked only for the actual warp, after the destination is ready.
        player.SetMovementLocked(this, true);
        SceneLoader.Instance?.BeginChunkTransition(showPortalLoadingScreen);
        Vector3 delta = point - player.transform.position;
        player.transform.position = point;
        Rigidbody2D body = player.GetComponent<Rigidbody2D>();
        body.position = point; body.linearVelocity = Vector2.zero;
        foreach (CinemachineCamera camera in FindObjectsByType<CinemachineCamera>(FindObjectsSortMode.None))
        {
            camera.OnTargetObjectWarped(player.transform, delta);
            camera.PreviousStateIsValid = false;
        }
        if (Camera.main != null && Camera.main.TryGetComponent<CinemachineBrain>(out var brain)) brain.ResetState();
        CurrentRoom = destination;
        Physics2D.SyncTransforms();
        // Normal streaming may now evict source chunks, with the player already at the destination.
        if (streamer != null) yield return streamer.WarmUp();
        player.SetMovementLocked(this, false);
        SceneLoader.Instance?.EndChunkTransition();
        travelling = false;
        finished?.Invoke();
        destination.Enter();
    }
    private void OnDestroy() { if (Instance == this) { CancelAttempt(); Instance = null; } }
}
