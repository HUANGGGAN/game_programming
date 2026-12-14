using UnityEngine;

/// <summary>Room-mode weapon pickup. Exchanges the complete weapon instance, including ammo and attack mode.</summary>
public class SwappableItem : PickableItem
{
    [SerializeField] private int attackModeIndex = -1;
    [SerializeField] private string takeHint = "按下 {Interact} 拾取並裝備";
    [SerializeField] private string swapHint = "按下 {Interact} 替換目前武器";
    private InventoryUIController ui;

    public void SetWeaponInstance(InventorySlotData data)
    {
        attackModeIndex = data.attackModeIndex;
        SetItem(data.item, data.count, data.ammoCount);
    }

    public override string GetHint()
    {
        if (!RoomModeManager.IsRoomMode || item is not WeaponSO) return base.GetHint();
        foreach (InventorySlotData slot in GameDataManager.Instance.Inventory.weaponSlots)
            if (slot.item == null || slot.count <= 0) return FormatInteractionHint(takeHint);
        return FormatInteractionHint(swapHint);
    }

    public override bool TryInteract()
    {
        if (!RoomModeManager.IsRoomMode || item is not WeaponSO) return base.TryInteract();
        if (!IsInRange(InteractionPlayer) || !StateManager.Instance.IsGameplay) return false;
        if (ui == null) ui = FindFirstObjectByType<InventoryUIController>(FindObjectsInactive.Include);
        if (ui == null) return false;
        var incoming = new InventorySlotData { item = item, count = count, ammoCount = ammoCount, attackModeIndex = attackModeIndex };
        if (!GameDataManager.Instance.Inventory.TrySwapWeaponPickup(incoming, ui.GetEquippedWeaponIndex(), out int index, out InventorySlotData outgoing)) return false;
        ui.RefreshUI();
        ui.SetEquippedWeapon(index);
        if (outgoing != null) SetWeaponInstance(outgoing);
        else { gameObject.SetActive(false); Destroy(gameObject); }
        return true;
    }
}
