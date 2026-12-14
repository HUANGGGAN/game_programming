using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "PlayerData", menuName = "Game/Player Data")]
public class PlayerData : ScriptableObject
{
    public int money;
    public int killCount;
    public int uniqueWeapon => acquiredWeapons.Count;
    [SerializeField] private List<WeaponSO> acquiredWeapons = new List<WeaponSO>();

    public bool HasAcquiredWeapon(WeaponSO weapon) => weapon != null && acquiredWeapons.Contains(weapon);
    public void AddKill() => killCount++;

    public void RegisterItem(ItemSO item)
    {
        RegisterWeapon(item);
        Tutorial.NotifyItemObtained(item);
    }

    public void RegisterWeapon(ItemSO item)
    {
        if (item is WeaponSO weapon && !acquiredWeapons.Contains(weapon)) acquiredWeapons.Add(weapon);
    }

    public float currentHealth;
    public float maxHealth = 100f;
    public int currentMP;
    public int maxMP = 250;
    public float initialMaxHealth = 100f;
    public int initialMaxMP = 250;

    public event Action OnMoneyChanged;


    public void Reset(PlayerData initialSettings = null)
    {
        // Runtime copies may predate an Inspector edit or a profile reassignment.
        // New games should always use the selected template's initial values.
        if (initialSettings != null)
        {
            initialMaxHealth = initialSettings.initialMaxHealth;
            initialMaxMP = initialSettings.initialMaxMP;
        }
        killCount = 0;
        maxHealth = initialMaxHealth;
        maxMP = initialMaxMP;
        acquiredWeapons.Clear();
        money = 0;
        currentHealth = maxHealth;
        currentMP = maxMP;
        OnMoneyChanged?.Invoke();
    }


    public void AddMoney(int amount)
    {
        money += amount;
        OnMoneyChanged?.Invoke();
    }

    public void SetMoney(int amount)
    {
        money = amount;
        OnMoneyChanged?.Invoke();
    }

    public void SetMaxHealth(float amount)
    {
        maxHealth = Mathf.Max(0f, amount);
        currentHealth = Mathf.Clamp(currentHealth, 0f, maxHealth);
    }

    public void ApplyDamage(float amount)
    {
        currentHealth = Mathf.Max(0f, currentHealth - amount);
    }

    public void Heal(float amount)
    {
        currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
    }

    public void SetMaxMP(int amount)
    {
        maxMP = Mathf.Max(0, amount);
        currentMP = Mathf.Clamp(currentMP, 0, maxMP);
    }

    public void UseMP(int amount)
    {
        currentMP = Mathf.Max(0, currentMP - Mathf.Max(0, amount));
    }

    public bool TryUseMP(int amount)
    {
        amount = Mathf.Max(0, amount);
        if (currentMP < amount)
            return false;

        if (amount > 0)
            UseMP(amount);
        return true;
    }

    public void RestoreMP(int amount)
    {
        currentMP = Mathf.Min(maxMP, currentMP + amount);
    }
}
