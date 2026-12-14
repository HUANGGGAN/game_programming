using System;
using System.Collections.Generic;
using UnityEngine;

public enum GameplayLevel { MainGame, Tutorial, Room }

/// <summary>Owns all access to level-specific player, inventory, and decomposition assets.</summary>
public sealed class GameDataManager : MonoBehaviour
{
    [Serializable]
    private class LevelData
    {
        public PlayerData player;
        public InventorySO inventory;
        public DecompositionInventorySO decomposition;
    }
    [SerializeField] private LevelData mainGame = new LevelData();
    [SerializeField] private LevelData tutorial = new LevelData();
    [SerializeField] private LevelData roomMode = new LevelData();
    private LevelData roomRuntime;
    // Inspector assets are templates; a session only writes to these runtime copies.
    private LevelData mainGameRuntime;
    private LevelData tutorialRuntime;
    private static GameDataManager instance;
    private static bool shuttingDown;
    public static GameDataManager Instance
    {
        get
        {
            if (shuttingDown || !Application.isPlaying) return null;
            if (instance == null) instance = FindFirstObjectByType<GameDataManager>(FindObjectsInactive.Include);
            if (instance == null) instance = new GameObject(nameof(GameDataManager)).AddComponent<GameDataManager>();
            return instance;
        }
    }
    public GameplayLevel ActiveLevel { get; private set; }
    private bool initialized;
    private PlayerData boundPlayer;
    private event Action moneyChanged;
    private PlayerAPI playerAPI;
    private InventoryAPI inventoryAPI;
    private DecompositionAPI decompositionAPI;
    public PlayerAPI Player => playerAPI ??= new PlayerAPI(this);
    public InventoryAPI Inventory => inventoryAPI ??= new InventoryAPI(this);
    public DecompositionAPI Decomposition => decompositionAPI ??= new DecompositionAPI(this);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        instance = null;
        shuttingDown = false;
    }
    private void Awake()
    {
        if (instance != null && instance != this)
        {
            instance.AdoptMissingProfiles(this);
            Destroy(this);
            return;
        }
        instance = this;
        if (transform.root.gameObject.scene.name != "DontDestroyOnLoad")
            DontDestroyOnLoad(transform.root.gameObject);
    }

    public void RegisterConfiguredProfiles()
    {
        GameDataManager owner = Instance;
        if (owner != null && owner != this) owner.AdoptMissingProfiles(this);
    }

    private void AdoptMissingProfiles(GameDataManager configured)
    {
        AdoptProfile(ref mainGame, configured.mainGame, ref mainGameRuntime);
        AdoptProfile(ref tutorial, configured.tutorial, ref tutorialRuntime);
        AdoptProfile(ref roomMode, configured.roomMode, ref roomRuntime);
    }

    private void AdoptProfile(ref LevelData profile, LevelData configured, ref LevelData runtime)
    {
        if (configured == null) return;
        if (profile == null) profile = new LevelData();
        bool playerChanged = profile.player == null && configured.player != null;
        bool inventoryChanged = profile.inventory == null && configured.inventory != null;
        bool decompositionChanged = profile.decomposition == null && configured.decomposition != null;
        if (playerChanged) profile.player = configured.player;
        if (inventoryChanged) profile.inventory = configured.inventory;
        if (decompositionChanged) profile.decomposition = configured.decomposition;
        if (runtime == null) return;
        // Replace only data originally created from missing templates; retain valid saved data.
        if (playerChanged)
        {
            bool wasBound = boundPlayer == runtime.player;
            if (wasBound) boundPlayer.OnMoneyChanged -= RaiseMoney;
            if (runtime.player != null) Destroy(runtime.player);
            runtime.player = RuntimeCopy(profile.player);
            runtime.player.Reset(profile.player);
            if (wasBound) { boundPlayer = runtime.player; boundPlayer.OnMoneyChanged += RaiseMoney; }
        }
        if (inventoryChanged)
        {
            if (runtime.inventory != null) { runtime.inventory.BindItemAcquisition(null); Destroy(runtime.inventory); }
            runtime.inventory = RuntimeCopy(profile.inventory);
        }
        if (decompositionChanged)
        {
            if (runtime.decomposition != null) Destroy(runtime.decomposition);
            runtime.decomposition = RuntimeCopy(profile.decomposition);
        }
        if (playerChanged || inventoryChanged) runtime.inventory.BindItemAcquisition(runtime.player.RegisterItem);
    }
    private LevelData Active
    {
        get
        {
            if (!initialized) SelectLevel(ActiveLevel, true);
            return GetRuntimeData(ActiveLevel);
        }
    }
    public void SelectLevel(GameplayLevel level, bool newGame)
    {
        if (boundPlayer != null)
        {
            boundPlayer.OnMoneyChanged -= RaiseMoney;
        }
        ActiveLevel = level;
        LevelData data = GetRuntimeData(level);
        if (level == GameplayLevel.Room) data.inventory.SetUniversalCapacity(0);
        initialized = true;
        boundPlayer = data.player;
        boundPlayer.OnMoneyChanged += RaiseMoney;
        if (newGame)
        {
            if (level == GameplayLevel.Room) RoomModeManager.NewRun();
            if (level == GameplayLevel.MainGame || level == GameplayLevel.Room) MapObjectLoadManager.Instance?.ClearProgress();
            LevelData template = level == GameplayLevel.Room ? roomMode :
                level == GameplayLevel.MainGame ? mainGame : tutorial;
            data.player.Reset(template != null ? template.player : null);
            data.inventory.Clear();
            data.decomposition.Clear();
        }
        data.inventory.BindItemAcquisition(data.player.RegisterItem);
        RaiseMoney();
        LogPlayerDataInitialization();
    }

    [ContextMenu("Log Player Data Initialization")]
    public void LogPlayerDataInitialization()
    {
        LevelData template = ActiveLevel == GameplayLevel.Room ? roomMode :
            ActiveLevel == GameplayLevel.MainGame ? mainGame : tutorial;
        LevelData runtime = ActiveLevel == GameplayLevel.Room ? roomRuntime :
            ActiveLevel == GameplayLevel.MainGame ? mainGameRuntime : tutorialRuntime;
        PlayerData source = template != null ? template.player : null;
        PlayerData actual = runtime != null ? runtime.player : null;
        string sourceInfo = source != null
            ? $"{source.name}, initial HP={source.initialMaxHealth}, initial MP={source.initialMaxMP}"
            : "UNASSIGNED (using defaults)";
        string runtimeInfo = actual != null
            ? $"HP={actual.currentHealth}/{actual.maxHealth}, MP={actual.currentMP}/{actual.maxMP}"
            : "not created";
        Debug.Log($"[GameDataManager] Mode={ActiveLevel}; Template: {sourceInfo}; Runtime: {runtimeInfo}", this);
    }
    private LevelData GetRuntimeData(GameplayLevel level)
    {
        if (level == GameplayLevel.MainGame)
            return mainGameRuntime ??= CreateRuntimeData(mainGame);
        if (level == GameplayLevel.Room) return roomRuntime ??= CreateRuntimeData(roomMode);
        return tutorialRuntime ??= CreateRuntimeData(tutorial);
    }

    private static LevelData CreateRuntimeData(LevelData template) => new LevelData
    {
        player = RuntimeCopy(template?.player),
        inventory = RuntimeCopy(template?.inventory),
        decomposition = RuntimeCopy(template?.decomposition)
    };

    private static T RuntimeCopy<T>(T template) where T : ScriptableObject
    {
        T copy = template != null ? Instantiate(template) : ScriptableObject.CreateInstance<T>();
        copy.name = (template != null ? template.name : typeof(T).Name) + " (Runtime)";
        copy.hideFlags = HideFlags.DontSave;
        return copy;
    }

    private void RaiseMoney() => moneyChanged?.Invoke();
    private void OnApplicationQuit() => shuttingDown = true;

    private void OnDestroy()
    {
        // Never let a later OnDisable/OnDestroy callback resurrect this singleton.
        if (instance == this) shuttingDown = true;
        if (boundPlayer != null) boundPlayer.OnMoneyChanged -= RaiseMoney;
        boundPlayer = null;
        ReleaseRuntimeData(mainGameRuntime);
        ReleaseRuntimeData(tutorialRuntime);
        ReleaseRuntimeData(roomRuntime);
        mainGameRuntime = tutorialRuntime = null;
        moneyChanged = null;
        if (instance == this) instance = null;
    }

    private static void ReleaseRuntimeData(LevelData data)
    {
        if (data == null) return;
        if (data.inventory != null)
        {
            data.inventory.BindItemAcquisition(null);
            Destroy(data.inventory);
        }
        if (data.player != null) Destroy(data.player);
        if (data.decomposition != null) Destroy(data.decomposition);
    }
    private static InventorySlotData Copy(InventorySlotData slot) => slot == null ? null : new InventorySlotData
    { item = slot.item, count = slot.count, ammoCount = slot.ammoCount, attackModeIndex = slot.attackModeIndex };
    private static InventorySlotData[] Copy(InventorySlotData[] slots)
    {
        var copy = new InventorySlotData[slots.Length];
        for (int i = 0; i < slots.Length; i++) copy[i] = Copy(slots[i]);
        return copy;
    }
    private static InventorySlotData At(InventorySlotData[] slots, int index) =>
        index >= 0 && index < slots.Length ? slots[index] : null;

    private static bool QuickTransfer(InventorySlotData[] source, int index, InventorySlotData[] destination, Func<int, bool> canMove)
    {
        InventorySlotData item = At(source, index);
        if (item == null || item.item == null || item.count <= 0) return false;
        bool moved = false;
        for (int pass = 0; pass < 2 && item.count > 0; pass++)
            for (int i = 0; i < destination.Length && item.count > 0; i++)
            {
                if (!canMove(i) || (pass == 0 ? destination[i].item != item.item : destination[i].item != null)) continue;
                moved |= InventorySlotData.TryStackInto(item, destination[i]);
            }
        return moved;
    }
    private static bool Split(InventorySlotData[] slots, int index)
    {
        InventorySlotData source = At(slots, index);
        foreach (InventorySlotData destination in slots)
            if (InventorySlotData.TrySplitHalf(source, destination)) return true;
        return false;
    }

    public sealed class PlayerAPI
    {
        private readonly GameDataManager owner;
        internal PlayerAPI(GameDataManager owner) { this.owner = owner; }
        private PlayerData Data => owner.Active.player;
        public int money => Data.money;
        public int killCount => Data.killCount;
        public int uniqueWeapon => Data.uniqueWeapon;
        public float currentHealth => Data.currentHealth;
        public float maxHealth => Data.maxHealth;
        public int currentMP => Data.currentMP;
        public int maxMP => Data.maxMP;
        public event Action OnMoneyChanged { add => owner.moneyChanged += value; remove => owner.moneyChanged -= value; }
        public bool HasAcquiredWeapon(WeaponSO weapon) => Data.HasAcquiredWeapon(weapon);
        public void AddKill() => Data.AddKill();
        public void RegisterItem(ItemSO item) => Data.RegisterItem(item);
        public void AddMoney(int amount) => Data.AddMoney(amount);
        public void SetMoney(int amount) => Data.SetMoney(amount);
        public void SetMaxHealth(float amount) => Data.SetMaxHealth(amount);
        public void ApplyDamage(float amount) => Data.ApplyDamage(amount);
        public void Heal(float amount) => Data.Heal(amount);
        public void SetMaxMP(int amount) => Data.SetMaxMP(amount);
        public void UseMP(int amount) => Data.UseMP(amount);
        public bool TryUseMP(int amount) => Data.TryUseMP(amount);
        public void RestoreMP(int amount) => Data.RestoreMP(amount);
    }

    public sealed class InventoryAPI
    {
        private readonly GameDataManager owner;
        internal InventoryAPI(GameDataManager owner) { this.owner = owner; }
        private InventorySO Data => owner.Active.inventory;
        // Slot reads are snapshots; all mutations go through the operations below.
        public InventorySlotData[] slots => GetSlotsForType(InventorySlotType.Universal);
        public InventorySlotData[] weaponSlots => GetSlotsForType(InventorySlotType.Weapon);
        public InventorySlotData[] armorSlots => GetSlotsForType(InventorySlotType.Armor);
        public InventorySlotData[] consumableSlots => GetSlotsForType(InventorySlotType.Consumable);
        public InventorySlotData[] GetSlotsForType(InventorySlotType type) { Data.EnsureDefaults(); return Copy(Data.GetSlotsForType(type)); }
        public InventorySlotData GetSlot(InventorySlotType type, int index)
        {
            Data.EnsureDefaults();
            return Copy(At(Data.GetSlotsForType(type), index));
        }
        public bool MatchesSlot(InventorySlotType type, int index, InventorySlotData snapshot)
        {
            Data.EnsureDefaults();
            InventorySlotData slot = At(Data.GetSlotsForType(type), index);
            return slot != null && snapshot != null && slot.item == snapshot.item && slot.count == snapshot.count &&
                slot.ammoCount == snapshot.ammoCount && slot.attackModeIndex == snapshot.attackModeIndex;
        }
        public void Clear() => Data.Clear();
        public bool TrySwapWeaponPickup(InventorySlotData incoming, int equippedIndex, out int selectedIndex, out InventorySlotData outgoing)
            => Data.TrySwapWeaponPickup(incoming, equippedIndex, out selectedIndex, out outgoing);
        public List<InventorySlotData> ExtractDeathDrops() => Data.ExtractDeathDrops();
        public int RecoverDeathDrop(InventorySlotData source) => Data.RecoverDeathDrop(source);
        public bool TryGiveItemInstance(InventorySlotData item)
        {
            if (item == null || item.item == null) return false;
            bool result = Data.TryGiveItem(item.item, InventorySlotType.Universal, out int given,
                Mathf.Max(1, item.count), item.ammoCount);
            if (given > 0 && item.item is MultiWeaponSO && item.attackModeIndex >= 0)
                foreach (InventorySlotData slot in Data.slots)
                    if (slot.item == item.item) slot.attackModeIndex = item.attackModeIndex;
            return result;
        }
        public void EnsureDefaults() => Data.EnsureDefaults();
        public void RegisterOwnedWeapons() => Data.RegisterOwnedWeapons();
        public void RemoveItemsWithNoCount() => Data.RemoveItemsWithNoCount();
        public bool CanGiveItem(ItemSO item, InventorySlotType type, int count = 1) => Data.CanGiveItem(item, type, count);
        public bool TryGiveItem(ItemSO item, InventorySlotType type, out int given, int count = 1, int ammoCount = 0) => Data.TryGiveItem(item, type, out given, count, ammoCount);
        public bool TryGiveWeaponInstance(InventorySlotData source, out int given) => Data.TryGiveWeaponInstance(source, out given);
        public bool TryExchangeItems(ItemSO currency, int price, ItemSO item, int count, int ammo = 0) => Data.TryExchangeItems(currency, price, item, count, ammo);
        public bool TryDropFromSlot(InventorySlotType type, int index) => Data.TryDropFromSlot(type, index);
        public int GetItemCount(ItemSO item) => Data.GetItemCount(item);
        public bool TryConsumeConsumable(int index) => Data.TryConsumeConsumable(index);
        public bool TryRemoveItemAmount(ItemSO item, int count) => Data.TryRemoveItemAmount(item, count);
        public bool TryQuickMove(InventorySlotType type, int index, out InventorySlotType to, out int destination) => Data.TryQuickMove(type, index, out to, out destination);
        public bool TrySplitUniversal(int index) => Data.TrySplitUniversal(index);
        public bool TrySwapSlots(InventorySlotType from, int index, InventorySlotType to, int destination) => Data.TrySwapSlots(from, index, to, destination);
        public bool TryConsumeWeaponAmmo(int index) => Data.TryConsumeWeaponAmmo(index);
        public bool TrySwitchWeaponAttackMode(int index) => Data.TrySwitchWeaponAttackMode(index);
        public bool CanPlaceItem(InventorySlotType type, ItemSO item) => Data.CanPlaceItem(type, item);
        public InventorySlotType GetPreferredSlotType(ItemSO item, InventorySlotType fallback) => Data.GetPreferredSlotType(item, fallback);
        public WeaponSO ResolveWeapon(int index) { Data.EnsureDefaults(); return At(Data.weaponSlots, index)?.ResolveWeapon(); }
        public bool ReloadWeapon(int index, WeaponSO weapon, int capacity)
        {
            Data.EnsureDefaults();
            InventorySlotData slot = At(Data.weaponSlots, index);
            if (slot == null || capacity <= 0 || slot.count <= 0 || slot.ResolveWeapon() != weapon) return false;
            slot.ammoCount = capacity;
            return true;
        }
        public void RestoreWeaponState(int index, int mode, int ammo)
        {
            InventorySlotData slot = At(Data.weaponSlots, index);
            if (slot != null) { slot.attackModeIndex = mode; slot.ammoCount = ammo; }
        }
        public InventorySlotData GetStorageSlot(StorageSO storage, bool side, int index)
        {
            if (storage == null) return null;
            storage.EnsureDefaults(); Data.EnsureDefaults();
            return Copy(At(side ? storage.slots : Data.slots, index));
        }
        public bool CanStorageMove(StorageSO storage, bool fromSide, int from, bool toSide, int to) =>
            storage != null && storage.CanMove(Data, fromSide, from, toSide, to);
        public bool MoveStorage(StorageSO storage, bool fromSide, int from, bool toSide, int to) =>
            storage != null && storage.TryMove(Data, fromSide, from, toSide, to);
        public bool QuickStorageMove(StorageSO storage, bool side, int index)
        {
            if (storage == null) return false;
            storage.EnsureDefaults(); Data.EnsureDefaults();
            return QuickTransfer(side ? storage.slots : Data.slots, index, side ? Data.slots : storage.slots,
                to => storage.CanMove(Data, side, index, !side, to));
        }
        public bool SplitStorage(StorageSO storage, bool side, int index)
        {
            if (storage == null) return false;
            storage.EnsureDefaults(); Data.EnsureDefaults();
            return Split(side ? storage.slots : Data.slots, index);
        }
    }

    public sealed class DecompositionAPI
    {
        private readonly GameDataManager owner;
        internal DecompositionAPI(GameDataManager owner) { this.owner = owner; }
        private DecompositionInventorySO Data => owner.Active.decomposition;
        private InventorySO Inventory => owner.Active.inventory;
        public InventorySlotData[] slots { get { Data.EnsureDefaults(); return Copy(Data.slots); } }
        public void EnsureDefaults() => Data.EnsureDefaults();
        public bool CanMove(bool side, int from, bool toSide, int to) => Data.CanMove(Inventory, side, from, toSide, to);
        public bool TryMove(bool side, int from, bool toSide, int to) => Data.TryMove(Inventory, side, from, toSide, to);
        public bool TryDecompose(ItemSO[] pieces) => Data.TryDecompose(pieces);
        public bool QuickMove(bool side, int index)
        {
            Data.EnsureDefaults(); Inventory.EnsureDefaults();
            return QuickTransfer(side ? Data.slots : Inventory.slots, index, side ? Inventory.slots : Data.slots,
                to => Data.CanMove(Inventory, side, index, !side, to));
        }
        public bool SplitStack(bool side, int index)
        {
            Data.EnsureDefaults(); Inventory.EnsureDefaults();
            return Split(side ? Data.slots : Inventory.slots, index);
        }
    }
}
