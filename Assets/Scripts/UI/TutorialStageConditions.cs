using UnityEngine;

/// <summary>Stage-only polling, kept outside player and combat logic.</summary>
public static class TutorialStageConditions
{
    public static bool IsComplete(int id, TutorialStagesManager stages, ref InventoryUIController ui)
    {
        GameDataManager data = GameDataManager.Instance;
        if (data == null || data.ActiveLevel != GameplayLevel.Tutorial) return false;
        if (ui == null) ui = Object.FindFirstObjectByType<InventoryUIController>(FindObjectsInactive.Include);
        switch (id)
        {
            case 3:
                return ui != null && ui.GetWeaponAtSlot(ui.GetEquippedWeaponIndex()) != null;
            case 6:
                foreach (InventorySlotType type in new[] { InventorySlotType.Universal, InventorySlotType.Weapon })
                    foreach (InventorySlotData slot in data.Inventory.GetSlotsForType(type))
                        if (slot != null && slot.count > 0 && slot.ResolveWeapon() is GunSO && slot.ammoCount > 0) return true;
                return false;
            case 8:
                foreach (InventorySlotType type in new[] { InventorySlotType.Universal, InventorySlotType.Weapon, InventorySlotType.Armor, InventorySlotType.Consumable })
                    foreach (InventorySlotData slot in data.Inventory.GetSlotsForType(type))
                        if (slot != null && slot.count > 0 && slot.item is ConsumableSO) return false;
                return true;
            case 10:
                ItemSO target = stages.GetStageItem(13);
                return target != null && data.Inventory.GetItemCount(target) > 0;
            case 11:
                if (ui == null) return false;
                InventorySlotData equipped = data.Inventory.GetSlot(InventorySlotType.Weapon, ui.GetEquippedWeaponIndex());
                return equipped != null && equipped.count > 0 && equipped.item is MultiWeaponSO &&
                    equipped.attackModeIndex == 1;
            default: return false;
        }
    }
}
