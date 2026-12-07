using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "ScytheSpecialAttack", menuName = "Weapon/Special Attack/Scythe Souls")]
public sealed class ScytheSpecialAttackSO : SpecialAttackSO
{
    [Min(0)] public int kill_count_needed = 7;
    [SerializeField] private ScytheSoulBullet bulletPrefab;
    private readonly List<ScytheSoulBullet> pool = new List<ScytheSoulBullet>();
    public override bool CanPerform(SpecialAttackContext context) => base.CanPerform(context) &&
        context.weapon is MeleeSO { attackType: 3 } && bulletPrefab != null &&
        WeaponKillCounter.Count(context.player, context.weapon) > Mathf.Max(0, kill_count_needed);
    public override bool TryPerform(SpecialAttackContext context, Func<bool> tryConsumeResources)
    {
        if (!CanPerform(context) || tryConsumeResources == null) return false;
        pool.RemoveAll(bullet => bullet == null);
        ScytheSoulBullet projectile = pool.Find(bullet => !bullet.gameObject.activeSelf);
        if (projectile == null)
        {
            projectile = Instantiate(bulletPrefab);
            projectile.gameObject.SetActive(false);
            pool.Add(projectile);
        }
        if (!tryConsumeResources()) return false;
        WeaponKillCounter.ResetCount(context.player, context.weapon);
        projectile.Launch(context);
        return true;
    }
}
