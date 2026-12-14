using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum RoomKind { Normal, Home, Boss }
public enum RoomState { Undiscovered, Discovered, Active }
[Serializable] public class RoomWave
{
    public Vector2 points = new Vector2(5, 10);
    [Min(0f)] public float interval = 5f;
    [Range(0f, 1f), Tooltip("Independent chance for each enemy to spawn as an elite. 0.05 = 5%.")]
    public float eliteChance = 0.05f;
    public List<GameObject> enemyPrefabs = new List<GameObject>();
}
public class RoomController : MonoBehaviour
{
    public string roomID;
    public RoomKind kind;
    public BoxCollider2D spawnArea;
    [SerializeField, Tooltip("Home detection collider; falls back to the existing Home Region when no Spawn Area is assigned.")]
    private Collider2D homeArea;
    public Transform entrance;
    public Transform walls;
    public RoomChest chest;
    public Portal[] portals;
    public BossManager bossManager;
    [SerializeField, Tooltip("Save ID of the BossManager in another loaded scene. Leave the direct Boss Manager reference empty for cross-scene bosses.")]
    private string bossManagerID;
    private BossManager subscribedBoss;

    private void ResolveBossManager()
    {
        if (kind != RoomKind.Boss) return;
        if (bossManager == null && !string.IsNullOrWhiteSpace(bossManagerID))
        {
            foreach (BossManager candidate in FindObjectsByType<BossManager>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (candidate.SaveID != bossManagerID) continue;
                if (bossManager != null)
                {
                    Debug.LogError("Multiple BossManagers share Save ID: " + bossManagerID, this);
                    bossManager = null;
                    return;
                }
                bossManager = candidate;
            }
        }
        if (subscribedBoss == bossManager) return;
        if (subscribedBoss != null) subscribedBoss.RoomVictory -= Complete;
        subscribedBoss = bossManager;
        if (subscribedBoss != null) subscribedBoss.RoomVictory += Complete;
    }
    [Min(0f)] public float firstDelay = 1f;
    public List<RoomWave> waves = new List<RoomWave>();
    public RoomState State { get; private set; }
    private readonly List<GameObject> enemies = new List<GameObject>();
    private Coroutine encounter;
    private readonly List<GameObject> pendingEnemies = new List<GameObject>();
    private readonly List<SpawnMarker> markers = new List<SpawnMarker>();
    private SpawnMarkerPool markerPool;
    private RoomProgress progress;
    public Vector3 EntryPosition => entrance != null ? entrance.position : transform.position;
    public bool Cleared => progress != null && progress.cleared;
    public RoomProgress Progress => progress;
    public void Initialize(RoomProgress saved)
    {
        progress = saved;
        if (spawnArea != null) spawnArea.isTrigger = true;
        if (kind == RoomKind.Home) progress.cleared = true;
        if (progress.budgets.Count != waves.Count)
        {
            progress.budgets.Clear();
            foreach (RoomWave wave in waves) progress.budgets.Add(UnityEngine.Random.Range(Mathf.Max(0f, wave.points.x), Mathf.Max(wave.points.x, wave.points.y)));
        }
        progress.replayOnEntry = false; // Older automatic Home-reset markers no longer restart cleared rooms.
        State = progress.cleared ? RoomState.Discovered : RoomState.Undiscovered;
        ResolveBossManager();
        Refresh();
    }
    public bool Contains(Vector2 point)
    {
        if (spawnArea != null) return spawnArea.OverlapPoint(point);
        if (kind != RoomKind.Home) return false;
        if (homeArea != null) return homeArea.isActiveAndEnabled && homeArea.OverlapPoint(point);
        foreach (Region region in Region.ActiveRegions)
        {
            if ((region.Type & RegionType.Home) == 0) continue;
            foreach (Collider2D area in region.GetComponentsInChildren<Collider2D>())
                if (area.isActiveAndEnabled && area.OverlapPoint(point)) return true;
        }
        return false;
    }
    public void ResetForNextVisit()
    {
        if (kind == RoomKind.Home || progress == null) return;
        Abort();
        progress.replayOnEntry = true;
        progress.pendingReward = null;
        // A new clear is needed for another reward, even if the last chest was left unopened.
        progress.chestOpened = progress.cleared;
        State = RoomState.Undiscovered;
        Refresh();
    }
    public void Enter()
    {
        if (State != RoomState.Undiscovered || kind == RoomKind.Home) return;
        BeginAttempt();
    }
    public void Restart()
    {
        if (kind != RoomKind.Home && State == RoomState.Discovered && progress.chestOpened) BeginAttempt();
    }
    private void BeginAttempt()
    {
        progress.replayOnEntry = false;
        State = RoomState.Active;
        Refresh();
        if (kind == RoomKind.Boss)
        {
            ResolveBossManager();
            if (bossManager == null) { Debug.LogError("Assign Boss Manager or a matching Boss Manager ID for room " + roomID + ". The boss scene must be loaded.", this); Abort(); return; }
            bossManager.PrepareRoomAttempt(progress.bossDefeated);
        }
        else encounter = StartCoroutine(RunWaves());
    }
    private bool Alive()
    {
        foreach (GameObject item in enemies)
            if (item != null && item.GetComponent<EnemyChase>().CurrentHealth > 0f) return true;
        return false;
    }
    private IEnumerator RunWaves()
    {
        yield return new WaitForSeconds(firstDelay);
        for (int i = 0; i < waves.Count; i++)
        {
            RoomWave wave = waves[i];
            markerPool = RoomModeManager.Instance != null ? RoomModeManager.Instance.spawnMarkerPool : null;
            if (markerPool == null || !markerPool.IsConfigured)
            {
                Debug.LogError("Assign a configured SpawnMarkerPool on RoomModeManager before starting room waves.", this);
                encounter = null; Abort(); yield break;
            }
            List<GameObject> reserved = RoomWaveSpawner.Spawn(this, wave, progress.budgets[i]);
            // A full pool or temporarily blocked spawn positions must not erase earlier waves.
            // Retry this wave when capacity/positions become available.
            while (progress.budgets[i] > 0f && reserved.Count == 0 && Alive())
            {
                yield return new WaitForSeconds(0.5f);
                reserved = RoomWaveSpawner.Spawn(this, wave, progress.budgets[i]);
            }
            pendingEnemies.AddRange(reserved);
            float warning = RoomModeManager.Instance.spawnWarningDuration;
            foreach (GameObject enemy in reserved) markers.Add(markerPool.Show(enemy.transform.position, warning));
            yield return new WaitForSeconds(Mathf.Max(0.01f, warning));
            ReleaseMarkers();
            var spawned = new List<GameObject>();
            foreach (GameObject enemy in pendingEnemies)
                if (EnemyPoolSpawner.Instance != null && EnemyPoolSpawner.Instance.ActivateReserved(enemy)) spawned.Add(enemy);
            pendingEnemies.Clear();
            if (progress.budgets[i] > 0f && spawned.Count == 0)
            {
                if (Alive())
                {
                    // Activation can also fail after the warning (for example, a failed NavMesh warp).
                    yield return new WaitForSeconds(0.5f);
                    i--;
                    continue;
                }
                Debug.LogError("Room wave could not spawn. Check pool capacity, enemy points, room area and baked NavMesh: " + roomID, this);
                encounter = null;
                Abort();
                yield break;
            }
            enemies.AddRange(spawned);
            float elapsed = 0f;
            while (i < waves.Count - 1 && Alive() && elapsed < wave.interval)
            { elapsed += Time.deltaTime; yield return null; }
        }
        while (Alive()) yield return null;
        encounter = null;
        Complete();
    }
    private void Complete()
    {
        if (State != RoomState.Active) return;
        progress.cleared = true;
        if (kind == RoomKind.Boss) progress.bossDefeated = true;
        progress.chestOpened = false;
        progress.pendingReward = null;
        State = RoomState.Discovered;
        Refresh();
    }
    public void Abort()
    {
        if (encounter != null) StopCoroutine(encounter);
        encounter = null;
        foreach (GameObject item in pendingEnemies) EnemyPoolSpawner.Instance?.CancelReserved(item);
        pendingEnemies.Clear();
        ReleaseMarkers();
        foreach (GameObject item in enemies)
            if (item != null && item.activeSelf) EnemyPoolSpawner.Instance?.Despawn(item);
        enemies.Clear();
        if (progress == null) return;
        State = progress.cleared ? RoomState.Discovered : RoomState.Undiscovered;
        Refresh();
    }
    public void Refresh()
    {
        if (chest != null) { chest.Initialize(this); chest.gameObject.SetActive(State == RoomState.Discovered); }
        if (portals == null) return;
        foreach (Portal portal in portals)
            if (portal != null) { portal.Source = this; portal.gameObject.SetActive(State == RoomState.Discovered); }
    }
    private void ReleaseMarkers()
    {
        foreach (SpawnMarker marker in markers)
        {
            if (marker == null) continue;
            if (markerPool != null) markerPool.Release(marker);
            else marker.gameObject.SetActive(false);
        }
        markers.Clear();
    }
    private void OnDisable() { if (State == RoomState.Active) Abort(); }
    private void OnDestroy()
    {
        if (subscribedBoss != null) subscribedBoss.RoomVictory -= Complete;
    }
}
