using System;
using UnityEngine;

public interface IVariableMPCostAttackHandler
{
    bool TryPerformWithMPCost(WeaponSO weapon, Vector2 origin, Func<int, bool> tryConsumeResources, Player attacker);
}

public sealed class ExecutionWandAttack : IWeaponAttackHandler, IVariableMPCostAttackHandler
{
    private readonly Plane[] frustum = new Plane[6];
    public bool CanHandle(WeaponSO weapon) => weapon is WandSO { attackMode: 4 };

    public bool TryPerform(WeaponSO weapon, Vector2 origin, Vector2 direction, Func<bool> tryConsumeAmmo,
        Vector2? targetPosition = null, Player attacker = null)
        => TryPerformWithMPCost(weapon, origin, cost => attacker != null && attacker.TryUseMP(cost), attacker);

    public static int GetMPCost(float targetHealth, int availableMP, float hpPerMP = 50f)
        => availableMP <= 0 ? 0 : Mathf.Min(availableMP, Mathf.Max(1, Mathf.CeilToInt(targetHealth / Mathf.Max(0.01f, hpPerMP))));

    public bool TryPerformWithMPCost(WeaponSO weapon, Vector2 origin, Func<int, bool> tryConsumeResources, Player attacker)
    {
        if (weapon is not WandSO { attackMode: 4 } wand || wand.ghostPrefab == null ||
            attacker == null || attacker.IsDying || attacker.Data == null || attacker.Data.currentMP <= 0 ||
            tryConsumeResources == null || Camera.main == null) return false;

        Camera camera = Camera.main;
        GeometryUtility.CalculateFrustumPlanes(camera, frustum);
        EnemyChase target = null;
        float nearest = float.PositiveInfinity;
        foreach (EnemyChase enemy in UnityEngine.Object.FindObjectsByType<EnemyChase>(FindObjectsSortMode.None))
        {
            if (!enemy.CanBeExecuted || enemy.IsBoss) continue;
            Collider2D collider = enemy.GetComponent<Collider2D>();
            Bounds bounds = collider != null && collider.enabled ? collider.bounds : new Bounds(enemy.transform.position, Vector3.zero);
            if (!GeometryUtility.TestPlanesAABB(frustum, bounds)) continue;
            float distance = ((Vector2)enemy.transform.position - (Vector2)attacker.transform.position).sqrMagnitude;
            if (distance < nearest) { target = enemy; nearest = distance; }
        }
        if (target == null) return false;
        Vector3 position = target.transform.position;
        int cost = GetMPCost(target.CurrentHealth, attacker.Data.currentMP, wand.executionHPPerMP);
        if (!tryConsumeResources(cost) || !target.TryExecute()) return false;
        GhostPool.Spawn(wand.ghostPrefab, position);
        return true;
    }
}
