using System.Collections.Generic;
using UnityEngine;

/// <summary>Session-only recoverable death loot. Kept in the player's scene, outside streamed map chunks.</summary>
public class DeadBody : Interactable
{
    [SerializeField, TextArea] private string pickupHint = "按下 {Interact} 拾取";
    [SerializeField, TextArea] private string inventoryFullHint = "背包已滿";
    private readonly List<InventorySlotData> items = new List<InventorySlotData>();
    private static readonly HashSet<DeadBody> bodies = new HashSet<DeadBody>();
    private int money;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => bodies.Clear();

    protected override void OnEnable()
    {
        base.OnEnable();
        bodies.Add(this);
    }

    protected override void OnDisable()
    {
        bodies.Remove(this);
        base.OnDisable();
    }

    public void Initialize(int coins, List<InventorySlotData> droppedItems)
    {
        // Pending bodies are hidden until respawn, but must still be cleared on return to menu.
        bodies.Add(this);
        money = Mathf.Max(0, coins);
        items.Clear();
        if (droppedItems != null) items.AddRange(droppedItems);
    }

    public override string GetHint()
    {
        if (money > 0 || items.Count == 0) return FormatInteractionHint(pickupHint);
        GameDataManager data = GameDataManager.Instance;
        if (data != null)
            foreach (InventorySlotData item in items)
                if (data.Inventory.CanGiveItem(item.item, InventorySlotType.Universal))
                    return FormatInteractionHint(pickupHint);
        return inventoryFullHint;
    }

    public override bool TryInteract()
    {
        if (!IsInRange(InteractionPlayer) || SceneLoader.IsLoading) return false;
        Player player = InteractionPlayer.GetComponentInParent<Player>();
        StateManager state = StateManager.Instance;
        if (player == null || player.IsDying || state == null || !state.IsGameplay) return false;
        GameDataManager data = GameDataManager.Instance;
        if (data == null) return false;

        bool recovered = money > 0;
        if (money > 0) { data.Player.AddMoney(money); money = 0; }
        for (int i = items.Count - 1; i >= 0; i--)
        {
            recovered |= data.Inventory.RecoverDeathDrop(items[i]) > 0;
            if (items[i].item == null || items[i].count <= 0) items.RemoveAt(i);
        }
        if (recovered)
            FindFirstObjectByType<InventoryUIController>(FindObjectsInactive.Include)?.RefreshUI();
        if (items.Count == 0)
        {
            gameObject.SetActive(false);
            Destroy(gameObject);
            return true;
        }
        return recovered;
    }

    public static void ClearAll()
    {
        foreach (DeadBody body in new List<DeadBody>(bodies))
        {
            if (body == null) continue;
            body.gameObject.SetActive(false);
            Destroy(body.gameObject);
        }
        bodies.Clear();
    }
}
