using System;
using UnityEngine;

[CreateAssetMenu(fileName = "BulletSpecialAttack", menuName = "Weapon/Special Attack/Bullet")]
public sealed class BulletSpecialAttackSO : SpecialAttackSO
{
    [SerializeField] private BulletSO bullet;

    public override bool CanPerform(SpecialAttackContext context) => base.CanPerform(context) &&
        bullet != null && BulletPool.Instance != null && BulletPool.Instance.isActiveAndEnabled &&
        (bullet is not RandomBulletSO random || random.HasValidBullets);

    public override bool TryPerform(SpecialAttackContext context, Func<bool> tryConsumeResources)
    {
        if (!CanPerform(context) || tryConsumeResources == null) return false;
        BulletSO data = bullet;
        if (bullet is RandomBulletSO random && !random.TryPickBullet(out data)) return false;
        Bullet2D projectile = BulletPool.Instance.GetBullet(data);
        if (projectile == null || !tryConsumeResources()) return false;

        Vector2 direction = context.direction.sqrMagnitude > Mathf.Epsilon ? context.direction.normalized : Vector2.right;
        if (context.targetPosition.HasValue && ((data.bulletMode == 1 && data.isExplosive) ||
            (data.bulletMode == 0 && data.bulletId == "1")))
            direction = (context.targetPosition.Value - context.origin).normalized;
        float damage = CriticalAttack.RollDamage(data.damage, data.critRate, data.critMul, out bool critical);
        projectile.transform.position = context.origin;
        projectile.Attacker = context.player;
        projectile.IsCritical = critical;
        projectile.Launch(direction, damage, data.speed, 1f, context.targetPosition);
        return true;
    }
}
