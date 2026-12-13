using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.Cinemachine;

/// <summary>Single-operation scene streaming for the exported row/column map. Persistent beside SceneLoader.</summary>
public sealed class MapChunkStreamer : MonoBehaviour
{
    public static MapChunkStreamer Instance { get; private set; }
    [Header("Exported Grid - Row increases down, column increases right")]
    [SerializeField] private string sceneFolder = "Assets/Scenes/MapChunks_6x6";
    [SerializeField] private Vector2 topLeft = new Vector2(-152.57581f, 160.47746f);
    [SerializeField, Min(1f)] private float chunkSize = 50f;
    [SerializeField, Min(1)] private int rows = 6, columns = 6;
    [Header("Memory and Preloading")]
    public int MaxResidentChunks => GameOptions.LoadedChunkLimit;
    // A lower user setting must never evict terrain that is still visible.
    private int EffectiveChunkBudget => Mathf.Max(MaxResidentChunks, required.Count);
    [SerializeField, Min(0f)] private float visibleMargin = 2f;
    [SerializeField, Min(0f)] private float preloadSeconds = 1.5f;
    [SerializeField, Min(0f)] private float unloadMargin = 8f;
    [SerializeField] private bool releaseUnusedAssetsAfterEviction = true;
    public bool IsRunning { get; private set; }
    public string Error { get; private set; }
    private Player player;
    private Rigidbody2D body;
    private Collider2D[] playerAreas;
    private Camera view;
    private Coroutine worker;
    private bool operationBusy, ownOverlay;
    private readonly HashSet<Vector2Int> loaded = new HashSet<Vector2Int>();
    private readonly HashSet<Vector2Int> required = new HashSet<Vector2Int>();
    private readonly HashSet<Vector2Int> desired = new HashSet<Vector2Int>();
    private readonly List<Vector2Int> candidates = new List<Vector2Int>();
    private readonly List<Vector2Int> evictions = new List<Vector2Int>();
    private Rect retention;
    private Vector2 lastPosition;
    private bool teleport;
    private Vector2? destinationFocus;
    private Bounds? destinationRoomBounds;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => Instance = null;
    private void Awake() { if (Instance != null && Instance != this) { Destroy(this); return; } Instance = this; }
    private void OnDestroy() { if (Instance == this) Instance = null; }
    private string ScenePath(Vector2Int cell) => $"{sceneFolder}/Map_{cell.y}_{cell.x}.unity";
    private Rect CellRect(Vector2Int cell) => new Rect(topLeft.x + cell.x * chunkSize,
        topLeft.y - (cell.y + 1) * chunkSize, chunkSize, chunkSize);
    private Rect WorldRect => new Rect(topLeft.x, topLeft.y - rows * chunkSize, columns * chunkSize, rows * chunkSize);
    private static Rect Expand(Rect rect, float distance) => Rect.MinMaxRect(rect.xMin - distance, rect.yMin - distance, rect.xMax + distance, rect.yMax + distance);
    private static Rect Union(Rect a, Rect b) => Rect.MinMaxRect(Mathf.Min(a.xMin, b.xMin), Mathf.Min(a.yMin, b.yMin), Mathf.Max(a.xMax, b.xMax), Mathf.Max(a.yMax, b.yMax));

    public IEnumerator WarmUp()
    {
        Error = null;
        player = FindFirstObjectByType<Player>();
        view = Camera.main;
        if (player == null || view == null) { Fail("Chunk streaming needs Player and Main Camera."); yield break; }
        body = player.GetComponent<Rigidbody2D>();
        playerAreas = player.GetComponentsInChildren<Collider2D>(true);
        loaded.Clear();
        for (int row = 0; row < rows; row++)
            for (int col = 0; col < columns; col++)
            {
                var cell = new Vector2Int(col, row);
                if (!Application.CanStreamedLevelBeLoaded(ScenePath(cell)))
                { Fail("Enable chunk scene in Build Settings: " + ScenePath(cell)); yield break; }
                if (SceneManager.GetSceneByPath(ScenePath(cell)).isLoaded) loaded.Add(cell);
            }
        IsRunning = true;
        lastPosition = player.transform.position;
        teleport = true;
        while (IsRunning)
        {
            Plan();
            if (Error != null || AllRequiredLoaded()) break;
            yield return WorkOnce();
        }
        teleport = false;
        if (Error == null && IsRunning) worker = StartCoroutine(Stream());
    }
    public IEnumerator PrepareDestination(Vector2 position, bool retainSource = false, Bounds? roomBounds = null)
    {
        yield return StopStreaming();
        Error = null;
        loaded.Clear();
        for (int row = 0; row < rows; row++)
            for (int col = 0; col < columns; col++)
            {
                var cell = new Vector2Int(col, row);
                if (SceneManager.GetSceneByPath(ScenePath(cell)).isLoaded) loaded.Add(cell);
            }
        destinationFocus = position;
        destinationRoomBounds = roomBounds;
        teleport = true;
        IsRunning = true;
        while (IsRunning)
        {
            Plan();
            if (Error != null || AllRequiredLoaded()) break;
            if (!retainSource) yield return WorkOnce();
            else
            {
                // Portal preloading deliberately retains source terrain until arrival.
                // The temporary union can exceed the normal resident-chunk budget.
                Vector2Int? next = null;
                foreach (Vector2Int cell in required)
                    if (!loaded.Contains(cell)) { next = cell; break; }
                if (!next.HasValue) break;
                operationBusy = true;
                AsyncOperation load = BeginLoad(ScenePath(next.Value));
                if (load != null) { yield return load; loaded.Add(next.Value); }
                operationBusy = false;
                if (Error != null) break;
            }
        }
        destinationFocus = null;
        destinationRoomBounds = null;
        if (!retainSource) IsRunning = false;
    }

    public IEnumerator StopStreaming()
    {
        IsRunning = false;
        // A Unity load cannot be cancelled: finish it before SceneLoader starts another scene operation.
        while (operationBusy) yield return null;
        if (worker != null) StopCoroutine(worker);
        worker = null;
        ownOverlay = false;
        loaded.Clear();
    }
    private IEnumerator Stream()
    {
        while (IsRunning && player != null)
        {
            if (SceneLoader.IsLoading && !ownOverlay) { yield return null; continue; }
            Vector2 position = player.transform.position;
            if (Vector2.Distance(position, lastPosition) > chunkSize * 0.5f)
            {
                teleport = true;
                EnemyPoolSpawner.Instance?.DespawnAll();
                foreach (CinemachineCamera camera in FindObjectsByType<CinemachineCamera>(FindObjectsSortMode.None))
                {
                    camera.OnTargetObjectWarped(player.transform, (Vector3)(position - lastPosition));
                    camera.PreviousStateIsValid = false;
                }
                if (view != null && view.TryGetComponent(out CinemachineBrain brain)) brain.ResetState();
            }
            lastPosition = position;
            Plan();
            if (Error != null) { EnsureOverlay(); SceneLoader.Instance?.SetChunkProgress(0f, Error); yield return null; continue; }
            if (!AllRequiredLoaded()) EnsureOverlay();
            yield return WorkOnce();
            if (!IsRunning) break;
            Plan();
            if (ownOverlay && Error == null && AllRequiredLoaded())
            {
                SceneLoader.Instance?.EndChunkTransition();
                ownOverlay = false;
                teleport = false;
            }
            yield return null;
        }
    }
    private void EnsureOverlay()
    {
        if (ownOverlay) return;
        ownOverlay = true;
        SceneLoader.Instance?.BeginChunkTransition();
    }
    private bool AllRequiredLoaded()
    {
        foreach (Vector2Int cell in required) if (!loaded.Contains(cell)) return false;
        return true;
    }
    private void Plan()
    {
        required.Clear(); desired.Clear(); candidates.Clear();
        Vector2 position = destinationFocus ?? (Vector2)player.transform.position;
        Vector2 center = view != null ? (Vector2)view.transform.position : position;
        if (teleport || Vector2.Distance(center, position) > chunkSize) center = position;
        float halfHeight = view != null && view.orthographic ? view.orthographicSize : 10f;
        float halfWidth = halfHeight * (view != null ? view.aspect : 1.8f);
        Rect visible = new Rect(center - new Vector2(halfWidth, halfHeight), new Vector2(halfWidth * 2f, halfHeight * 2f));
        visible = Expand(visible, visibleMargin);
        Bounds playerBounds = destinationFocus.HasValue ? new Bounds((Vector3)position, Vector3.one) : PlayerBounds();
        visible = Union(visible, Expand(new Rect((Vector2)playerBounds.min, (Vector2)playerBounds.size), 0.5f));
        retention = Expand(visible, unloadMargin);
        Vector2 lead = !destinationFocus.HasValue && body != null ? body.linearVelocity * preloadSeconds : Vector2.zero;
        Rect ahead = visible; ahead.position += lead;
        Rect preload = Union(visible, ahead);
        for (int row = 0; row < rows; row++)
            for (int col = 0; col < columns; col++)
            {
                var cell = new Vector2Int(col, row);
                Rect bounds = CellRect(cell);
                RoomController room = RoomModeManager.Instance != null ? RoomModeManager.Instance.CurrentRoom : null;
                Bounds? requiredRoom = destinationFocus.HasValue ? destinationRoomBounds : room != null && room.spawnArea != null ? room.spawnArea.bounds : (Bounds?)null;
                bool roomNeeded = RoomModeManager.IsRoomMode && requiredRoom.HasValue &&
                    bounds.Overlaps(new Rect((Vector2)requiredRoom.Value.min, (Vector2)requiredRoom.Value.size));
                if (roomNeeded || bounds.Overlaps(visible)) required.Add(cell);
                else if (bounds.Overlaps(preload)) candidates.Add(cell);
            }
        if (!WorldRect.Contains(position)) { Fail("Player is outside the configured streaming grid. Check Top Left and Chunk Size."); return; }
        foreach (Vector2Int cell in required) desired.Add(cell);
        Vector2 future = position + lead;
        candidates.Sort((a, b) => ((Vector2)CellRect(a).center - future).sqrMagnitude.CompareTo(((Vector2)CellRect(b).center - future).sqrMagnitude));
        foreach (Vector2Int cell in candidates) { if (desired.Count >= EffectiveChunkBudget) break; desired.Add(cell); }
    }
    private IEnumerator WorkOnce()
    {
        operationBusy = true;
        evictions.Clear();
        bool waiting = false;
        foreach (Vector2Int cell in desired) if (!loaded.Contains(cell)) waiting = true;
        foreach (Vector2Int cell in loaded)
            if (!desired.Contains(cell) && (teleport || loaded.Count > EffectiveChunkBudget || !retention.Overlaps(CellRect(cell)) || waiting && loaded.Count >= EffectiveChunkBudget)) evictions.Add(cell);
        foreach (Vector2Int cell in evictions)
        {
            EnemyPoolSpawner.Instance?.DespawnInRect(CellRect(cell));
            AsyncOperation unload = BeginUnload(ScenePath(cell));
            if (Error != null) { operationBusy = false; yield break; }
            if (unload != null) yield return unload;
            loaded.Remove(cell);
        }
        if (evictions.Count > 0 && releaseUnusedAssetsAfterEviction) yield return Resources.UnloadUnusedAssets();
        if (!IsRunning) { operationBusy = false; yield break; }
        Vector2Int? next = null;
        float distance = float.PositiveInfinity;
        foreach (Vector2Int cell in desired)
        {
            if (loaded.Contains(cell)) continue;
            float score = ((Vector2)CellRect(cell).center - (Vector2)player.transform.position).sqrMagnitude - (required.Contains(cell) ? 1000000f : 0f);
            if (score < distance) { distance = score; next = cell; }
        }
        if (next.HasValue && loaded.Count < EffectiveChunkBudget)
        {
            AsyncOperation load = BeginLoad(ScenePath(next.Value));
            if (load != null)
            {
                while (!load.isDone)
                {
                    if (ownOverlay) SceneLoader.Instance?.SetChunkProgress(load.progress, "正在載入地圖……");
                    yield return null;
                }
                loaded.Add(next.Value);
            }
        }
        operationBusy = false;
    }
    private AsyncOperation BeginLoad(string path)
    {
        try { return SceneManager.LoadSceneAsync(path, LoadSceneMode.Additive); }
        catch (Exception error) { Fail(error.Message); return null; }
    }
    private AsyncOperation BeginUnload(string path)
    {
        try { return SceneManager.UnloadSceneAsync(path); }
        catch (Exception error) { Fail(error.Message); return null; }
    }
    private void Fail(string message)
    {
        if (Error == message) return;
        Error = message;
        Debug.LogError(message, this);
    }
    private Bounds PlayerBounds()
    {
        Bounds bounds = new Bounds(player.transform.position, Vector3.one * 0.2f);
        foreach (Collider2D area in playerAreas)
            if (area != null && area.enabled && !area.isTrigger && area.gameObject.activeInHierarchy) bounds.Encapsulate(area.bounds);
        return bounds;
    }
    public bool IsPositionLoaded(Vector2 position)
    {
        if (!IsRunning) return true;
        if (!WorldRect.Contains(position)) return false;
        var cell = new Vector2Int(Mathf.FloorToInt((position.x - topLeft.x) / chunkSize), Mathf.FloorToInt((topLeft.y - position.y) / chunkSize));
        return loaded.Contains(cell);
    }
    private bool IsRectLoaded(Rect rect)
    {
        if (!WorldRect.Contains(rect.min) || !WorldRect.Contains(rect.max)) return false;
        for (int row = 0; row < rows; row++)
            for (int col = 0; col < columns; col++)
            {
                var cell = new Vector2Int(col, row);
                if (CellRect(cell).Overlaps(rect) && !loaded.Contains(cell)) return false;
            }
        return true;
    }
    public void ConstrainVelocity(Rigidbody2D targetBody, float deltaTime)
    {
        if (!IsRunning || player == null || targetBody != body) return;
        Bounds bounds = PlayerBounds();
        Rect rect = new Rect((Vector2)bounds.min, (Vector2)bounds.size);
        Vector2 velocity = targetBody.linearVelocity;
        Rect moved = rect; moved.position += velocity * deltaTime;
        if (IsRectLoaded(moved)) return;
        moved = rect; moved.position += new Vector2(velocity.x * deltaTime, 0f);
        if (!IsRectLoaded(moved)) velocity.x = 0f;
        moved = rect; moved.position += new Vector2(0f, velocity.y * deltaTime);
        if (!IsRectLoaded(moved)) velocity.y = 0f;
        moved = rect; moved.position += velocity * deltaTime;
        if (!IsRectLoaded(moved))
        {
            // Both axes may be safe separately while the diagonal crosses a missing corner chunk.
            velocity.y = 0f;
            moved = rect; moved.position += velocity * deltaTime;
            if (!IsRectLoaded(moved)) velocity = Vector2.zero;
        }
        targetBody.linearVelocity = velocity;
    }
}
