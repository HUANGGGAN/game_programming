using System.Collections.Generic;
using UnityEngine;

public class RoomChest : RoomTimedInteractable
{
    [SerializeField] private SpriteRenderer image;
    [SerializeField] private Sprite closedImage, openedImage;
    [SerializeField] private List<InventorySlotData> rewards = new List<InventorySlotData>();
    [System.Serializable]
    public class RandomReward
    {
        [Min(1)] public int rolls = 1;
        [Tooltip("Only weapons never acquired in this mode's current run. Also excludes weapons already selected in this opening.")]
        public bool unacquiredWeaponsOnly;
        public List<ItemDropChance> itemDrops = new List<ItemDropChance>();
        public List<ItemCategoryDropChance> categoryDrops = new List<ItemCategoryDropChance>();
    }
    [Header("Random Rewards (in addition to fixed rewards)")]
    [SerializeField] private ItemDatabaseSO itemDatabase;
    [SerializeField] private List<RandomReward> randomRewards = new List<RandomReward>();
    [SerializeField] private string openHint = "按下 {Interact} 開啟寶箱", resetHint = "按下 {Interact} 重新挑戰";
    [SerializeField] private string homeOpenedHint = "寶箱已開啟";
    private RoomController room;
    [Header("Reward Pickups")]
    [SerializeField] private PickableItem pickableItemPrefab;
    [SerializeField, Min(0f)] private float scatterRadius = 1.5f;
    [SerializeField, Min(0.01f)] private float scatterDuration = 0.4f;
    [SerializeField, Min(0f)] private float scatterHeight = 0.4f;
    public void Initialize(RoomController owner)
    {
        room = owner;
        if (image != null) image.sprite = owner.Progress.chestOpened ? openedImage : closedImage;
    }
    protected override bool Allowed => base.Allowed && room != null && room.State == RoomState.Discovered &&
        !(room.kind == RoomKind.Home && room.Progress.chestOpened) &&
        (room.Progress.chestOpened || (pickableItemPrefab != null &&
            (randomRewards == null || randomRewards.Count == 0 || itemDatabase != null)));
    public override string GetHint() => FormatInteractionHint(room != null && room.Progress.chestOpened
        ? room.kind == RoomKind.Home ? homeOpenedHint : resetHint : openHint);
    private void RollRandomRewards(List<InventorySlotData> result)
    {
        if (itemDatabase == null || randomRewards == null) return;
        var selected = new HashSet<WeaponSO>();
        foreach (InventorySlotData item in result) if (item.item is WeaponSO weapon) selected.Add(weapon);
        foreach (RandomReward reward in randomRewards)
        {
            if (reward == null) continue;
            System.Func<ItemSO, bool> eligible = null;
            if (reward.unacquiredWeaponsOnly)
                eligible = item => item is WeaponSO weapon && !selected.Contains(weapon) &&
                    GameDataManager.Instance != null && !GameDataManager.Instance.Player.HasAcquiredWeapon(weapon);
            for (int i = 0; i < Mathf.Max(1, reward.rolls); i++)
            {
                ItemSO item = itemDatabase.GetRandomDrop(reward.itemDrops, reward.categoryDrops, out int count, eligible);
                if (item == null) continue;
                result.Add(new InventorySlotData { item = item, count = count });
                if (item is WeaponSO weapon) selected.Add(weapon);
            }
        }
    }
    protected override void Complete()
    {
        if (room.Progress.chestOpened)
        {
            if (room.kind != RoomKind.Home) room.Restart();
            return;
        }
        if (room.Progress.pendingReward == null)
        {
            room.Progress.pendingReward = new List<InventorySlotData>();
            foreach (InventorySlotData reward in rewards)
                if (reward != null && reward.item != null && reward.count > 0)
                    room.Progress.pendingReward.Add(new InventorySlotData { item = reward.item, count = reward.count, ammoCount = reward.ammoCount, attackModeIndex = reward.attackModeIndex });
            RollRandomRewards(room.Progress.pendingReward);
        }
        List<InventorySlotData> drops = room.Progress.pendingReward.FindAll(reward => reward != null && reward.item != null && reward.count > 0);
        for (int i = 0; i < drops.Count; i++)
        {
            InventorySlotData reward = drops[i];
            float angle = Mathf.PI * 2f * i / drops.Count;
            Vector3 target = transform.position + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * scatterRadius;
            PickableItem pickup = Instantiate(pickableItemPrefab, transform.position, Quaternion.identity);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(pickup.gameObject, gameObject.scene);
            if (pickup is SwappableItem swappable) swappable.SetWeaponInstance(reward);
            else pickup.SetItem(reward.item, reward.count, reward.ammoCount);
            pickup.gameObject.SetActive(true);
            pickup.gameObject.AddComponent<RoomRewardScatter>().Launch(pickup, target, scatterDuration, scatterHeight);
        }
        room.Progress.chestOpened = true;
        room.Progress.pendingReward = null;
        Initialize(room);
    }
}
