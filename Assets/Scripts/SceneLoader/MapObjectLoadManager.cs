using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Session-only world progress, stored independently for Free Mode and Room Mode. Keep on the persistent SceneLoader root.</summary>
[DisallowMultipleComponent]
public sealed class MapObjectLoadManager : MonoBehaviour
{
    public struct PickupState
    {
        public int remaining;
        public bool trapTriggered;
    }
    public enum ChestProgress { Locked, Closed, Opened }
    public static MapObjectLoadManager Instance { get; private set; }
    private sealed class Profile
    {
        public readonly Dictionary<string, PickupState> pickups = new Dictionary<string, PickupState>();
        public readonly Dictionary<string, ChestProgress> chests = new Dictionary<string, ChestProgress>();
        public readonly Dictionary<string, bool[]> iceLakes = new Dictionary<string, bool[]>();
        public readonly Dictionary<string, int> statuePuzzles = new Dictionary<string, int>();
        public readonly HashSet<string> defeatedBosses = new HashSet<string>();
        public readonly Dictionary<string, Component> registered = new Dictionary<string, Component>();
    }
    private readonly Dictionary<GameplayLevel, Profile> profiles = new Dictionary<GameplayLevel, Profile>();
    private GameplayLevel ActiveLevel => GameDataManager.Instance != null ? GameDataManager.Instance.ActiveLevel : GameplayLevel.MainGame;
    private Profile ActiveProfile
    {
        get
        {
            if (!profiles.TryGetValue(ActiveLevel, out Profile profile)) profiles[ActiveLevel] = profile = new Profile();
            return profile;
        }
    }
    private Dictionary<string, PickupState> pickups => ActiveProfile.pickups;
    private Dictionary<string, ChestProgress> chests => ActiveProfile.chests;
    private Dictionary<string, bool[]> iceLakes => ActiveProfile.iceLakes;
    private Dictionary<string, int> statuePuzzles => ActiveProfile.statuePuzzles;
    private HashSet<string> defeatedBosses => ActiveProfile.defeatedBosses;
    private Dictionary<string, Component> registered => ActiveProfile.registered;
    public bool IsMainGame => ActiveLevel == GameplayLevel.MainGame;
    public bool SupportsProgress => GameDataManager.Instance != null &&
        (ActiveLevel == GameplayLevel.MainGame || ActiveLevel == GameplayLevel.Room);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => Instance = null;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
        if (transform.root.gameObject.scene.name != "DontDestroyOnLoad")
            DontDestroyOnLoad(transform.root.gameObject);
    }
    private void OnEnable()
    {
        if (Instance != this) return;
        SceneManager.sceneLoaded += OnSceneLoaded;
        for (int i = 0; i < SceneManager.sceneCount; i++) RestoreScene(SceneManager.GetSceneAt(i));
    }
    private void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;
    private void OnDestroy() { if (Instance == this) Instance = null; }
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => RestoreScene(scene);

    public void ClearProgress()
    {
        pickups.Clear();
        chests.Clear();
        iceLakes.Clear();
        statuePuzzles.Clear();
        defeatedBosses.Clear();
        registered.Clear();
    }

    public void RestoreScene(Scene scene)
    {
        if (!SupportsProgress || !scene.IsValid() || !scene.isLoaded) return;
        var visited = new HashSet<Component>();
        foreach (GameObject root in scene.GetRootGameObjects())
            foreach (MapObjectsRoot marker in root.GetComponentsInChildren<MapObjectsRoot>(true))
            {
                if (!AvailableInCurrentMode(marker)) continue;
                foreach (Chest chest in marker.GetComponentsInChildren<Chest>(true))
                    if (visited.Add(chest) && Register(chest.ChestID, chest)) chest.RestoreMapState(this);
                foreach (PickableItem pickup in marker.GetComponentsInChildren<PickableItem>(true))
                    if (visited.Add(pickup) && Register(pickup.PickableItemID, pickup)) pickup.RestoreMapState(this);
                foreach (IceLakeManager lake in marker.GetComponentsInChildren<IceLakeManager>(true))
                    if (visited.Add(lake) && Register(lake.SaveID, lake)) lake.RestoreMapState(this);
                foreach (IceStatuePuzzle puzzle in marker.GetComponentsInChildren<IceStatuePuzzle>(true))
                    if (visited.Add(puzzle) && Register(puzzle.SaveID, puzzle)) puzzle.RestoreMapState(this);
                // RoomController owns replayable boss progress; don't permanently disable room bosses here.
                if (ActiveLevel == GameplayLevel.Room) continue;
                foreach (BossManager boss in marker.GetComponentsInChildren<BossManager>(true))
                    if (visited.Add(boss) && Register(boss.SaveID, boss)) boss.RestoreMapState(this);
            }
    }

    private bool AvailableInCurrentMode(Component owner)
    {
        foreach (GameplayModeObject mode in owner.GetComponentsInParent<GameplayModeObject>(true))
            if (!mode.IsAvailableFor(ActiveLevel)) return false;
        return true;
    }

    private bool Register(string id, Component owner)
    {
        if (!AvailableInCurrentMode(owner)) return false;
        if (string.IsNullOrWhiteSpace(id))
        {
            Debug.LogWarning("Map object has no save ID; its progress will not persist.", owner);
            return false;
        }
        if (registered.TryGetValue(id, out Component existing) && existing != null && existing != owner)
        {
            Debug.LogError("Duplicate map object save ID: " + id + ". Assign globally unique IDs.", owner);
            return false;
        }
        registered[id] = owner;
        return true;
    }

    public bool[] GetIceLake(string id) => iceLakes.TryGetValue(id, out bool[] state) ? (bool[])state.Clone() : null;
    public void SaveIceLake(string id, bool[] broken)
    {
        if (SupportsProgress && !string.IsNullOrWhiteSpace(id) && broken != null) iceLakes[id] = (bool[])broken.Clone();
    }
    public int GetStatueStage(string id) => statuePuzzles.TryGetValue(id, out int stage) ? stage : 0;
    public void SaveStatueStage(string id, int stage)
    {
        if (SupportsProgress && !string.IsNullOrWhiteSpace(id)) statuePuzzles[id] = Mathf.Max(0, stage);
    }
    public bool IsBossDefeated(string id) => defeatedBosses.Contains(id);
    public void SaveBossDefeated(string id)
    {
        if (SupportsProgress && !string.IsNullOrWhiteSpace(id)) defeatedBosses.Add(id);
    }

    // Completion reveals the authored reward, but never revives an already opened chest.
    public static void SetTreasureVisible(GameObject treasure, bool visible)
    {
        if (treasure == null) return;
        Chest chest = treasure.GetComponentInChildren<Chest>(true);
        treasure.SetActive(visible && (chest == null || !chest.IsOpened));
    }

    public bool TryGetPickup(string id, out PickupState state) => pickups.TryGetValue(id, out state);
    public bool TryGetChest(string id, out ChestProgress state) => chests.TryGetValue(id, out state);
    public void SavePickup(string id, int remaining, bool trapTriggered)
    {
        if (SupportsProgress && !string.IsNullOrWhiteSpace(id))
            pickups[id] = new PickupState { remaining = Mathf.Max(0, remaining), trapTriggered = trapTriggered };
    }
    public void SaveChest(string id, ChestProgress state)
    {
        if (SupportsProgress && !string.IsNullOrWhiteSpace(id)) chests[id] = state;
    }
}
