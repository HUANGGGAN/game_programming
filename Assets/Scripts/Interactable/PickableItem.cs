using UnityEngine;

public class PickableItem : Interactable
{
    [SerializeField, Tooltip("Globally unique ID for a map-placed pickup under MapObjectsRoot. Leave blank on spawned loot prefabs.")]
    private string pickableItemID;
    public string PickableItemID => pickableItemID;
    private MapObjectLoadManager progressManager;
    protected virtual bool MapTrapTriggered { get => false; set { } }

    public void RestoreMapState(MapObjectLoadManager manager)
    {
        progressManager = manager;
        if (!manager.TryGetPickup(pickableItemID, out MapObjectLoadManager.PickupState saved)) return;
        count = saved.remaining;
        MapTrapTriggered = saved.trapTriggered;
        if (count <= 0) gameObject.SetActive(false);
    }

    // Used by Choose without granting an item or replaying pickup events/traps.
    public void MarkPickedUpForMap()
    {
        count = 0;
        SaveMapProgress();
    }

    protected void SaveMapProgress()
    {
        if (progressManager != null) progressManager.SavePickup(pickableItemID, count, MapTrapTriggered);
    }

    public event System.Action<PickableItem> PickedUp;
    [SerializeField] protected ItemSO item;
    [SerializeField] protected int count = 1;
    [SerializeField] protected int ammoCount = 0;
    [SerializeField, TextArea] private string pickupHint = "按下 {Interact} 拾取";
    [SerializeField, TextArea] private string inventoryFullHint = "背包已滿";
    [SerializeField] private InventoryUIController inventoryUI;
    [SerializeField, Tooltip("SpriteRenderer on a child object. Automatically found if unassigned.")]
    private SpriteRenderer itemSpriteRenderer;

    protected override void OnEnable()
    {
        base.OnEnable();
        UpdateItemSprite();
    }

    public void SetItem(ItemSO itemData)
    {
        item = itemData;
        UpdateItemSprite();
    }

    public void SetItem(ItemSO itemData, int itemCount)
    {
        count = Mathf.Max(1, itemCount);
        SetItem(itemData);
    }

    public void SetItem(ItemSO itemData, int itemCount, int itemAmmoCount)
    {
        ammoCount = Mathf.Max(0, itemAmmoCount);
        SetItem(itemData, itemCount);
    }

    private void UpdateItemSprite()
    {
        if (itemSpriteRenderer != null &&
            (itemSpriteRenderer.transform == transform || !itemSpriteRenderer.transform.IsChildOf(transform)))
            itemSpriteRenderer = null;

        if (itemSpriteRenderer == null)
        {
            foreach (SpriteRenderer childRenderer in GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (childRenderer.transform == transform)
                    continue;

                itemSpriteRenderer = childRenderer;
                break;
            }
        }

        if (itemSpriteRenderer != null && item != null)
            itemSpriteRenderer.sprite = item.icon;
    }

    private void ResolveInventory()
    {
        if (inventoryUI == null)
            inventoryUI = FindFirstObjectByType<InventoryUIController>(FindObjectsInactive.Include);
    }

    public override string GetHint()
    {
        ResolveInventory();
        return inventoryUI != null && inventoryUI.CanGiveItem(item, InventorySlotType.Universal, count)
            ? FormatInteractionHint(pickupHint)
            : inventoryFullHint;
    }

    public override bool TryInteract()
    {
        ResolveInventory();
        if (inventoryUI == null || !inventoryUI.GiveItem(item, InventorySlotType.Universal, out int givenCount, count, ammoCount))
            return false;

        count -= givenCount;
        SaveMapProgress();
        PickedUp?.Invoke(this);
        if (count > 0)
            return true;

        gameObject.SetActive(false);
        Destroy(gameObject);
        return true;
    }
}
