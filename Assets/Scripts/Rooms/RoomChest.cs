using System.Collections.Generic;
using UnityEngine;

public class RoomChest : RoomTimedInteractable
{
    [SerializeField] private SpriteRenderer image;
    [SerializeField] private Sprite closedImage, openedImage;
    [SerializeField] private List<InventorySlotData> rewards = new List<InventorySlotData>();
    [SerializeField] private string openHint = "按下 {Interact} 開啟寶箱", resetHint = "按下 {Interact} 重新挑戰";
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
        (room.Progress.chestOpened || pickableItemPrefab != null);
    public override string GetHint() => FormatInteractionHint(room != null && room.Progress.chestOpened ? resetHint : openHint);
    protected override void Complete()
    {
        if (room.Progress.chestOpened) { room.Restart(); return; }
        if (room.Progress.pendingReward == null)
        {
            room.Progress.pendingReward = new List<InventorySlotData>();
            foreach (InventorySlotData reward in rewards)
                if (reward != null && reward.item != null && reward.count > 0)
                    room.Progress.pendingReward.Add(new InventorySlotData { item = reward.item, count = reward.count, ammoCount = reward.ammoCount, attackModeIndex = reward.attackModeIndex });
        }
        List<InventorySlotData> drops = room.Progress.pendingReward.FindAll(reward => reward != null && reward.item != null && reward.count > 0);
        for (int i = 0; i < drops.Count; i++)
        {
            InventorySlotData reward = drops[i];
            float angle = Mathf.PI * 2f * i / drops.Count;
            Vector3 target = transform.position + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * scatterRadius;
            PickableItem pickup = Instantiate(pickableItemPrefab, transform.position, Quaternion.identity);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(pickup.gameObject, gameObject.scene);
            pickup.SetItem(reward.item, reward.count, reward.ammoCount);
            pickup.gameObject.SetActive(true);
            pickup.gameObject.AddComponent<RoomRewardScatter>().Launch(pickup, target, scatterDuration, scatterHeight);
        }
        room.Progress.chestOpened = true;
        room.Progress.pendingReward = null;
        Initialize(room);
    }
}
