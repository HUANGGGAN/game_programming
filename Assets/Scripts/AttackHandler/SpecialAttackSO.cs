using System;
using UnityEngine;

public readonly struct SpecialAttackContext
{
    public readonly WeaponSO weapon;
    public readonly Player player;
    public readonly Vector2 origin, direction;
    public readonly Vector2? targetPosition;

    public SpecialAttackContext(WeaponSO weapon, Player player, Vector2 origin, Vector2 direction, Vector2? targetPosition)
    {
        this.weapon = weapon;
        this.player = player;
        this.origin = origin;
        this.direction = direction;
        this.targetPosition = targetPosition;
    }
}

/// <summary>Settings and additional requirements for one kind of right-click action.</summary>
public abstract class SpecialAttackSO : ScriptableObject
{
    [SerializeField, Tooltip("Notify combat and facing logic on success. Disable for actions that aren't attacks.")]
    private bool countsAsAttack = true;
    public bool CountsAsAttack => countsAsAttack;

    public virtual bool CanPerform(SpecialAttackContext context) => context.weapon != null &&
        context.player != null && !context.player.IsDying;

    // Validate and prepare before calling this callback exactly once, immediately before the action commits.
    public abstract bool TryPerform(SpecialAttackContext context, Func<bool> tryConsumeResources);
}
