using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
public class PlayerConsumables : MonoBehaviour
{
    [SerializeField] private InventoryUIController inventoryUI;
    private Player player;
    private float nextUseTime;
    private float cooldownDuration;

    private static readonly Dictionary<int, Action<Player>> handlers = new Dictionary<int, Action<Player>>
    {
        { 101, target => target.Data.Heal(20f) },
        { 102, target => target.Data.Heal(50f) },
        { 103, target => target.Data.Heal(target.Data.maxHealth) },
        { 201, target => target.Data.RestoreMP(30) },
        { 202, target => target.Data.RestoreMP(70) },
        { 203, target => target.Data.RestoreMP(target.Data.maxMP) },
        { 301, target => target.ClearPositiveEffects() },
        { 302, target => { target.ClearPositiveEffects(); target.Data.Heal(20f); target.Data.RestoreMP(20); } },
        { 303, target => { target.ClearPositiveEffects(); target.Data.Heal(target.Data.maxHealth); target.Data.RestoreMP(target.Data.maxMP); } },
        { 401, target => ApplyResistance(target, EffectRuntime.Fire, 1, 60f) },
        { 402, target => ApplyResistance(target, EffectRuntime.Fire, 2, 60f) },
        { 403, target => ApplyResistance(target, EffectRuntime.Fire, 4, 60f) },
        { 501, target => ApplyResistance(target, EffectRuntime.Freeze, 1, 60f) },
        { 502, target => ApplyResistance(target, EffectRuntime.Freeze, 2, 60f) },
        { 503, target => ApplyResistance(target, EffectRuntime.Freeze, 4, 60f) },
        { 311, target => target.PreventPositiveEffects(10f) },
        { 321, target => { target.PreventPositiveEffects(60f); target.Data.Heal(target.Data.maxHealth); target.Data.RestoreMP(target.Data.maxMP); } }
    };

    private static void ApplyResistance(Player target, int effectID, int level, float duration)
    {
        target.ApplyEffects(new[] { new EffectDefinition { effectID = -effectID, level = level, duration = duration } });
    }

    private void Awake()
    {
        player = GetComponent<Player>();
        ResolveInventory();
    }

    private void ResolveInventory()
    {
        if (inventoryUI == null)
            inventoryUI = FindFirstObjectByType<InventoryUIController>(FindObjectsInactive.Include);
    }

    private void Update()
    {
        UpdateCooldownUI();
        if (Time.timeScale == 0f || Keyboard.current == null)
            return;
        if (GameInput.Pressed(GameBinding.Consumable1))
            TryUseSlot(0);
        if (GameInput.Pressed(GameBinding.Consumable2))
            TryUseSlot(1);
        if (GameInput.Pressed(GameBinding.Consumable3))
            TryUseSlot(2);
    }

    public bool TryUseSlot(int slotIndex)
    {
        if (!isActiveAndEnabled || Time.timeScale == 0f || player == null || !player.isActiveAndEnabled ||
            player.Data == null || player.Data.currentHealth <= 0f || Time.time < nextUseTime)
            return false;
            

        ResolveInventory();
        if (inventoryUI == null)
            return false;
        InventorySlotData slot = inventoryUI.GetSlotData(InventorySlotType.Consumable, slotIndex);
        if (slot == null || slot.count <= 0 || slot.item is not ConsumableSO consumable ||
            !handlers.TryGetValue(consumable.id, out Action<Player> handler))
            return false;

        if (!inventoryUI.TryConsumeConsumable(slotIndex))
            return false;
        handler(player);
        player.UpdatePlayerBarsFromData();
        cooldownDuration = Mathf.Max(0f, consumable.cooldown);
        nextUseTime = Time.time + cooldownDuration;
        UpdateCooldownUI();
        return true;
    }

    private void UpdateCooldownUI()
    {
        ResolveInventory();
        inventoryUI?.SetConsumableCooldown(Mathf.Max(0f, nextUseTime - Time.time), cooldownDuration);
    }

    private void OnDisable()
    {
        inventoryUI?.SetConsumableCooldown(0f, 0f);
    }
}
