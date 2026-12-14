using UnityEngine;

[System.Serializable]
public class InventorySlotData
{
    public ItemSO item;
    public int count;
    public int ammoCount;
    public int attackModeIndex = -1;

    public static bool TryStackInto(InventorySlotData source, InventorySlotData destination)
    {
        if (source == null || destination == null || source == destination || source.item == null || source.count <= 0)
            return false;
        bool empty = destination.item == null;
        if (!empty && (destination.item != source.item ||
            (source.item is MultiWeaponSO && (source.ammoCount != destination.ammoCount ||
                source.attackModeIndex != destination.attackModeIndex)))) return false;
        int capacity = Mathf.Max(1, source.item.maxStackSize);
        int amount = Mathf.Min(source.count, Mathf.Max(0, capacity - (empty ? 0 : destination.count)));
        if (amount <= 0) return false;
        if (empty)
        {
            destination.item = source.item;
            destination.count = 0;
            destination.ammoCount = source.ammoCount;
            destination.attackModeIndex = source.attackModeIndex;
        }
        destination.count += amount;
        source.count -= amount;
        if (source.count == 0)
        {
            source.item = null;
            source.ammoCount = 0;
            source.attackModeIndex = -1;
        }
        return true;
    }

    public static bool TrySplitHalf(InventorySlotData source, InventorySlotData destination)
    {
        if (source == null || destination == null || source == destination || source.item == null ||
            source.count <= 1 || destination.item != null) return false;
        int amount = source.count / 2;
        destination.item = source.item;
        destination.count = amount;
        destination.ammoCount = source.ammoCount;
        destination.attackModeIndex = source.attackModeIndex;
        source.count -= amount;
        return true;
    }

    public WeaponSO ResolveWeapon()
    {
        if (item is not MultiWeaponSO multi)
            return item as WeaponSO;
        if (multi.weapons == null || multi.weapons.Length == 0)
            return null;
        if (attackModeIndex < 0 || attackModeIndex >= multi.weapons.Length)
            attackModeIndex = 0;
        WeaponSO weapon = multi.weapons[attackModeIndex];
        // Nested multi-weapons have no independent slot state to resolve against.
        return weapon is MultiWeaponSO ? null : weapon;
    }
}

public enum InventorySlotType
{
    Universal,
    Weapon,
    Armor,
    Consumable
}




[CreateAssetMenu(fileName = "NewInventory", menuName = "Inventory/Inventory Storage")]
public class InventorySO : ScriptableObject
{
    private System.Action<ItemSO> itemAcquired;

    public void BindItemAcquisition(System.Action<ItemSO> callback)
    {
        itemAcquired = callback;
        RegisterOwnedWeapons();
    }

    public bool TrySwapWeaponPickup(InventorySlotData incoming, int equippedIndex, out int selectedIndex, out InventorySlotData outgoing)
    {
        selectedIndex = -1; outgoing = null;
        if (incoming == null || incoming.item is not WeaponSO || incoming.count <= 0 ||
            incoming.count > Mathf.Max(1, incoming.item.maxStackSize)) return false;
        EnsureDefaults();
        if (weaponSlots.Length == 0) return false;
        for (int i = 0; i < weaponSlots.Length; i++)
            if (weaponSlots[i].item == null || weaponSlots[i].count <= 0) { selectedIndex = i; break; }
        if (selectedIndex < 0) selectedIndex = equippedIndex >= 0 && equippedIndex < weaponSlots.Length ? equippedIndex : 0;
        InventorySlotData slot = weaponSlots[selectedIndex];
        if (slot.item != null && slot.count > 0)
            outgoing = new InventorySlotData { item = slot.item, count = slot.count, ammoCount = slot.ammoCount, attackModeIndex = slot.attackModeIndex };
        slot.item = incoming.item; slot.count = incoming.count; slot.ammoCount = incoming.ammoCount; slot.attackModeIndex = incoming.attackModeIndex;
        itemAcquired?.Invoke(incoming.item);
        return true;
    }

    public bool TryGiveWeaponInstance(InventorySlotData source, out int given)
    {
        given = 0;
        if (source == null || source.item is not WeaponSO || source.count <= 0) return false;
        EnsureDefaults();
        int originalCount = source.count;
        ItemSO acquired = source.item;
        InventorySlotType[] types = { InventorySlotType.Weapon, InventorySlotType.Universal };
        for (int pass = 0; pass < 2 && source.count > 0; pass++)
            foreach (InventorySlotType type in types)
                foreach (InventorySlotData slot in GetSlotsForType(type))
                {
                    if (source.count <= 0) break;
                    bool empty = slot.item == null || slot.count <= 0;
                    if (pass == 0 ? empty : !empty) continue;
                    InventorySlotData.TryStackInto(source, slot);
                }
        given = originalCount - source.count;
        if (given > 0) itemAcquired?.Invoke(acquired);
        return given > 0;
    }

    public void RegisterOwnedWeapons()
    {
        if (itemAcquired == null) return;
        EnsureDefaults();
        foreach (InventorySlotType type in System.Enum.GetValues(typeof(InventorySlotType)))
            foreach (InventorySlotData slot in GetSlotsForType(type))
                if (slot.count > 0) itemAcquired(slot.item);
    }

    public System.Collections.Generic.List<InventorySlotData> ExtractDeathDrops()
    {
        EnsureDefaults();
        var drops = new System.Collections.Generic.List<InventorySlotData>();
        foreach (InventorySlotType type in System.Enum.GetValues(typeof(InventorySlotType)))
            foreach (InventorySlotData slot in GetSlotsForType(type))
            {
                if (slot.item == null || slot.count <= 0 ||
                    (slot.item.tag != ItemTag.Drop && slot.item.tag != ItemTag.Chest)) continue;
                drops.Add(new InventorySlotData { item = slot.item, count = slot.count,
                    ammoCount = slot.ammoCount, attackModeIndex = slot.attackModeIndex });
                slot.item = null;
                slot.count = slot.ammoCount = 0;
                slot.attackModeIndex = -1;
            }
        return drops;
    }

    // Mutates the body's payload only by the amount actually returned to inventory.
    public int RecoverDeathDrop(InventorySlotData source)
    {
        if (source == null || source.item == null || source.count <= 0) return 0;
        EnsureDefaults();
        ItemSO item = source.item;
        int originalCount = source.count;
        for (int pass = 0; pass < 2 && source.count > 0; pass++)
            foreach (InventorySlotData destination in slots)
            {
                if (source.count <= 0) break;
                if (pass == 0 ? destination.item != item : destination.item != null) continue;
                InventorySlotData.TryStackInto(source, destination);
            }
        int recovered = originalCount - source.count;
        if (recovered > 0) itemAcquired?.Invoke(item);
        return recovered;
    }

    [SerializeField, Min(0)] private int universalCapacity = 12;
    public void SetUniversalCapacity(int capacity) { universalCapacity = Mathf.Max(0, capacity); EnsureDefaults(); }
    public const int universalSlotCount = 12;
    public const int weaponSlotCount = 3;
    public const int armorSlotCount = 4;
    public const int consumableSlotCount = 3;
    public InventorySlotData[] slots = new InventorySlotData[universalSlotCount];
    public InventorySlotData[] weaponSlots = new InventorySlotData[weaponSlotCount];
    public InventorySlotData[] armorSlots = new InventorySlotData[armorSlotCount];
    public InventorySlotData[] consumableSlots = new InventorySlotData[consumableSlotCount];

    private void OnEnable()
    {
        EnsureDefaults();
    }

    public void EnsureDefaults()
    {
        EnsureSlotState(ref slots, universalCapacity);
        EnsureSlotState(ref weaponSlots, weaponSlotCount);
        EnsureSlotState(ref armorSlots, armorSlotCount);
        EnsureSlotState(ref consumableSlots, consumableSlotCount);
    }

    public void Clear()
    {
        EnsureDefaults();
        foreach (InventorySlotType type in System.Enum.GetValues(typeof(InventorySlotType)))
        {
            foreach (InventorySlotData slot in GetSlotsForType(type))
            {
                slot.item = null;
                slot.count = 0;
                slot.ammoCount = 0;
                slot.attackModeIndex = -1;
            }
        }
    }

    private static void EnsureSlotState(ref InventorySlotData[] slotData, int capacity)
    {
        if (slotData == null)
        {
            slotData = new InventorySlotData[capacity];
        }
        else if (slotData.Length != capacity)
        {
            System.Array.Resize(ref slotData, capacity);
        }

        for (int i = 0; i < slotData.Length; i++)
        {
            if (slotData[i] == null)
                slotData[i] = new InventorySlotData();
        }
    }

    public InventorySlotData[] GetSlotsForType(InventorySlotType slotType)
    {
        switch (slotType)
        {
            case InventorySlotType.Universal:
                return slots;
            case InventorySlotType.Weapon:
                return weaponSlots;
            case InventorySlotType.Armor:
                return armorSlots;
            case InventorySlotType.Consumable:
                return consumableSlots;
            default:
                return slots;
        }
    }

    public bool TryQuickMove(InventorySlotType sourceType, int sourceIndex,
        out InventorySlotType destinationType, out int destinationIndex)
    {
        destinationType = InventorySlotType.Universal;
        destinationIndex = -1;
        EnsureDefaults();
        InventorySlotData[] sourceSlots = GetSlotsForType(sourceType);
        if (sourceIndex < 0 || sourceIndex >= sourceSlots.Length) return false;
        InventorySlotData source = sourceSlots[sourceIndex];
        if (source.item == null || source.count <= 0) return false;
        if (sourceType == InventorySlotType.Universal)
        {
            if (source.item is WeaponSO) destinationType = InventorySlotType.Weapon;
            else if (source.item is ConsumableSO) destinationType = InventorySlotType.Consumable;
            else return false;
        }
        InventorySlotData[] destinations = GetSlotsForType(destinationType);
        for (int i = 0; i < destinations.Length; i++)
        {
            if (destinations[i].item != null) continue;
            if (!TrySwapSlots(sourceType, sourceIndex, destinationType, i)) return false;
            destinationIndex = i;
            return true;
        }
        return false;
    }

    public bool TrySplitUniversal(int index)
    {
        EnsureDefaults();
        if (index < 0 || index >= slots.Length) return false;
        foreach (InventorySlotData destination in slots)
            if (InventorySlotData.TrySplitHalf(slots[index], destination)) return true;
        return false;
    }

    public bool TrySwapSlots(InventorySlotType typeA, int indexA, InventorySlotType typeB, int indexB)
    {
        EnsureDefaults();
        InventorySlotData[] slotsA = GetSlotsForType(typeA);
        InventorySlotData[] slotsB = GetSlotsForType(typeB);
        if (slotsA == null || slotsB == null)
            return false;

        if (indexA < 0 || indexA >= slotsA.Length || indexB < 0 || indexB >= slotsB.Length)
            return false;

        InventorySlotData slotA = slotsA[indexA];
        InventorySlotData slotB = slotsB[indexB];
        if (slotA == slotB)
            return false;

        if (slotA.item != null && slotA.item == slotB.item &&
            (slotA.item is not MultiWeaponSO ||
             (slotA.attackModeIndex == slotB.attackModeIndex && slotA.ammoCount == slotB.ammoCount)))
        {
            int maxStack = Mathf.Max(1, slotA.item.maxStackSize);
            int room = Mathf.Max(0, maxStack - slotB.count);
            bool eitherFull = slotA.count == maxStack || slotB.count == maxStack;
            if (!eitherFull && room > 0)
            {
                int transferred = Mathf.Min(Mathf.Max(0, slotA.count), room);
                if (transferred == 0)
                    return false;
                slotB.count += transferred;
                slotA.count -= transferred;
                if (slotA.count == 0)
                {
                    slotA.item = null;
                    slotA.ammoCount = 0;
                    slotA.attackModeIndex = -1;
                }
                return true;
            }
            if (!eitherFull)
                return false;
        }
        if (!CanPlaceItem(typeB, slotA.item) || !CanPlaceItem(typeA, slotB.item))
            return false;

        slotsA[indexA] = slotB;
        slotsB[indexB] = slotA;
        return true;
    }

    public bool TryConsumeConsumable(int slotIndex)
    {
        EnsureDefaults();
        if (slotIndex < 0 || slotIndex >= consumableSlots.Length)
            return false;
        InventorySlotData slot = consumableSlots[slotIndex];
        if (slot.item is not ConsumableSO || slot.count <= 0)
            return false;
        slot.count--;
        if (slot.count == 0)
        {
            slot.item = null;
            slot.ammoCount = 0;
            slot.attackModeIndex = -1;
        }
        return true;
    }

    public bool TrySwitchWeaponAttackMode(int slotIndex)
    {
        EnsureDefaults();
        if (slotIndex < 0 || slotIndex >= weaponSlots.Length)
            return false;
        InventorySlotData slot = weaponSlots[slotIndex];
        if (slot.count <= 0 || slot.item is not MultiWeaponSO multi || multi.weapons == null || multi.weapons.Length < 2)
            return false;
        slot.ResolveWeapon();
        int next = (slot.attackModeIndex + 1) % multi.weapons.Length;
        if (multi.weapons[next] == null || multi.weapons[next] is MultiWeaponSO)
            return false;
        slot.attackModeIndex = next;
        slot.ammoCount = 0;
        return true;
    }

    public bool TryConsumeWeaponAmmo(int slotIndex)
    {
        EnsureDefaults();
        if (slotIndex < 0 || slotIndex >= weaponSlots.Length)
            return false;
        InventorySlotData slot = weaponSlots[slotIndex];
        WeaponSO weapon = slot.ResolveWeapon();
        if (weapon == null || slot.count <= 0)
            return false;
        if (!weapon.consumeAmmo)
            return true;
        if (weapon.hasLimitedAmmo)
        {
            slot.count--;
            if (slot.count == 0)
            {
                slot.item = null;
                slot.ammoCount = 0;
                slot.attackModeIndex = -1;
            }
            return true;
        }
        if (slot.ammoCount <= 0)
            return false;
        slot.ammoCount--;
        return true;
    }

    public InventorySlotType GetPreferredSlotType(ItemSO item, InventorySlotType fallbackType)
    {
        if (item == null)
            return fallbackType;

        if (item is WeaponSO)
            return InventorySlotType.Weapon;
        if (item is ArmorSO)
            return InventorySlotType.Armor;
        if (item is ConsumableSO)
            return InventorySlotType.Consumable;

        return InventorySlotType.Universal;
    }

    public bool CanGiveItem(ItemSO item, InventorySlotType preferredType, int count = 1)
    {
        return FindSlotForItem(item, preferredType, count) != null;
    }

    private InventorySlotData FindSlotForItem(ItemSO item, InventorySlotType preferredType, int count)
    {
        EnsureDefaults();
        if (item == null || count <= 0)
            return null;

        InventorySlotType[] allSlotTypes =
        {
            InventorySlotType.Universal,
            InventorySlotType.Weapon,
            InventorySlotType.Armor,
            InventorySlotType.Consumable
        };
        foreach (InventorySlotType type in allSlotTypes)
        {
            foreach (InventorySlotData slot in GetSlotsForType(type))
            {
                if (slot.item == item && slot.count < Mathf.Max(1, item.maxStackSize))
                    return slot;
            }
        }

        InventorySlotType[] slotPriority =
        {
            GetPreferredSlotType(item, preferredType),
            InventorySlotType.Universal
        };

        foreach (InventorySlotType type in slotPriority)
        {
            if (!CanPlaceItem(type, item))
                continue;

            InventorySlotData[] targetSlots = GetSlotsForType(type);
            if (targetSlots == null)
                continue;

            foreach (InventorySlotData slot in targetSlots)
            {
                if (slot.item == null)
                    return slot;
            }
        }

        return null;
    }

    public bool TryGiveItem(ItemSO item, InventorySlotType preferredType, int count = 1, int ammoCount = 0)
    {
        return TryGiveItem(item, preferredType, out _, count, ammoCount);
    }

    public bool TryGiveItem(ItemSO item, InventorySlotType preferredType, out int givenCount, int count = 1, int ammoCount = 0)
    {
        givenCount = 0;
        if (item == null || count <= 0)
            return false;

        int maxStack = Mathf.Max(1, item.maxStackSize);
        while (givenCount < count)
        {
            InventorySlotData slot = FindSlotForItem(item, preferredType, count - givenCount);
            if (slot == null)
                break;

            bool isExistingStack = slot.item == item;
            int existingCount = isExistingStack ? Mathf.Max(0, slot.count) : 0;
            int added = Mathf.Min(count - givenCount, maxStack - existingCount);
            slot.item = item;
            if (!isExistingStack)
                slot.attackModeIndex = -1;
            slot.count = existingCount + added;
            if (!isExistingStack || ammoCount > 0)
                slot.ammoCount = ammoCount;
            givenCount += added;
        }
        if (givenCount > 0 && itemAcquired != null) itemAcquired(item);
        return givenCount > 0;
    }

    // Validate payment and the entire delivery on a separate inventory before committing.
    public bool TryExchangeItems(ItemSO currency, int currencyCount, ItemSO purchasedItem, int purchasedCount, int purchasedAmmoCount = 0)
    {
        if (currencyCount < 0 || purchasedCount <= 0 || purchasedAmmoCount < 0 || (currency == null && currencyCount > 0))
            return false;
        EnsureDefaults();
        InventorySO preview = CreateInstance<InventorySO>();
        try
        {
            preview.SetUniversalCapacity(slots.Length);
            preview.EnsureDefaults();
            CopySlotContents(slots, preview.slots);
            CopySlotContents(weaponSlots, preview.weaponSlots);
            CopySlotContents(armorSlots, preview.armorSlots);
            CopySlotContents(consumableSlots, preview.consumableSlots);
            if (currency != null && currencyCount > 0 && !preview.TryRemoveItemAmount(currency, currencyCount))
                return false;
            if (purchasedItem != null &&
                (!preview.TryGiveItem(purchasedItem, InventorySlotType.Universal, out int givenCount, purchasedCount, purchasedAmmoCount) ||
                 givenCount != purchasedCount))
                return false;

            CopySlotContents(preview.slots, slots);
            CopySlotContents(preview.weaponSlots, weaponSlots);
            CopySlotContents(preview.armorSlots, armorSlots);
            CopySlotContents(preview.consumableSlots, consumableSlots);
            if (itemAcquired != null) itemAcquired(purchasedItem);
            return true;
        }
        finally
        {
            Destroy(preview);
        }
    }

    private static void CopySlotContents(InventorySlotData[] source, InventorySlotData[] destination)
    {
        for (int i = 0; i < source.Length; i++)
        {
            destination[i].item = source[i].item;
            destination[i].count = source[i].count;
            destination[i].ammoCount = source[i].ammoCount;
            destination[i].attackModeIndex = source[i].attackModeIndex;
        }
    }

    public bool TryDropFromSlot(InventorySlotType slotType, int index)
    {
        EnsureDefaults();

        InventorySlotData[] targetSlots = GetSlotsForType(slotType);

        if (targetSlots == null)
            return false;

        if (index < 0 || index >= targetSlots.Length)
            return false;

        targetSlots[index].item = null;
        targetSlots[index].count = 0;
        targetSlots[index].ammoCount = 0;
        targetSlots[index].attackModeIndex = -1;
        return true;
    }

    public int GetItemCount(ItemSO item)
    {
        EnsureDefaults();
        if (item == null)
            return 0;

        int total = 0;
        InventorySlotData[][] groups = { slots, weaponSlots, armorSlots, consumableSlots };
        foreach (InventorySlotData[] group in groups)
        {
            foreach (InventorySlotData slot in group)
            {
                if (slot.item == item)
                    total += Mathf.Max(0, slot.count);
            }
        }
        return total;
    }

    public bool TryRemoveItemAmount(ItemSO item, int amount)
    {
        if (item == null || amount <= 0 || GetItemCount(item) < amount)
            return false;

        int remaining = amount;
        InventorySlotType[] slotTypes =
        {
            InventorySlotType.Universal,
            InventorySlotType.Weapon,
            InventorySlotType.Armor,
            InventorySlotType.Consumable
        };

        for (int s = 0; s < slotTypes.Length; s++)
        {
            InventorySlotData[] items = GetSlotsForType(slotTypes[s]);

            if (items == null)
                continue;

            for (int i = 0; i < items.Length && remaining > 0; i++)
            {
                if (items[i].item != item)
                    continue;

                int removeCount = Mathf.Min(items[i].count, remaining);
                items[i].count -= removeCount;
                remaining -= removeCount;

                if (items[i].count <= 0)
                {
                    items[i].item = null;
                    items[i].count = 0;
                    items[i].ammoCount = 0;
                    items[i].attackModeIndex = -1;
                }
            }

            if (remaining <= 0)
                break;
        }

        return remaining <= 0;
    }

    public void RemoveItemsWithNoCount()
    {
        RemoveItemsWithNoCount(slots);
        RemoveItemsWithNoCount(weaponSlots);
        RemoveItemsWithNoCount(armorSlots);
        RemoveItemsWithNoCount(consumableSlots);
    }

    private static void RemoveItemsWithNoCount(InventorySlotData[] slots)
    {
        for (int i = 0; i < slots.Length; i++)
        {
            if (slots[i].item == null)
            {
                slots[i].count = 0;
                slots[i].ammoCount = 0;
                slots[i].attackModeIndex = -1;
            }
            else if (slots[i].count <= 0)
            {
                slots[i].item = null;
                slots[i].count = 0;
                slots[i].ammoCount = 0;
                slots[i].attackModeIndex = -1;
            }
        }
    }

    public bool CanPlaceItem(InventorySlotType slotType, ItemSO item)
    {
        if (item == null)
            return true;

        switch (slotType)
        {
            case InventorySlotType.Universal:
                return true;
            case InventorySlotType.Weapon:
                return item is WeaponSO;
            case InventorySlotType.Armor:
                return item is ArmorSO;
            case InventorySlotType.Consumable:
                return item is ConsumableSO;
            default:
                return true;
        }
    }
}
