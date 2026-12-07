using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Scene-level ID table. ID 0 is reserved; configure ID 1 with a BulletSpecialAttackSO for testing.</summary>
public sealed class SpecialAttackManager : MonoBehaviour
{
    [Serializable]
    private class Entry
    {
        [Min(1)] public int id = 1;
        public SpecialAttackSO action;
    }

    [SerializeField] private List<Entry> actions = new List<Entry>();

    public bool TryPerform(int id, SpecialAttackContext context, Func<bool> tryConsumeResources, out bool countsAsAttack)
    {
        countsAsAttack = false;
        if (id <= 0 || !isActiveAndEnabled) return false;
        SpecialAttackSO action = null;
        foreach (Entry entry in actions)
        {
            if (entry == null || entry.id != id) continue;
            if (action != null || entry.action == null) return false;
            action = entry.action;
        }
        if (action == null || !action.CanPerform(context)) return false;
        bool paid = false;
        bool PayOnce()
        {
            if (paid) return true;
            paid = tryConsumeResources != null && tryConsumeResources();
            return paid;
        }
        if (!action.TryPerform(context, PayOnce)) return false;
        countsAsAttack = action.CountsAsAttack;
        return true;
    }

    public SpecialAttackSO GetAction(int id)
    {
        SpecialAttackSO found = null;
        foreach (Entry entry in actions)
            if (entry != null && entry.id == id)
            {
                if (found != null) return null;
                found = entry.action;
            }
        return found;
    }

    private void OnValidate()
    {
        var ids = new HashSet<int>();
        foreach (Entry entry in actions)
            if (entry != null && (entry.id <= 0 || !ids.Add(entry.id)))
                Debug.LogWarning("SpecialAttackManager needs unique positive IDs. ID 0 is reserved.", this);
    }
}
