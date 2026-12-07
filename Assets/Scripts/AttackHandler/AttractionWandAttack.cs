using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Wand mode 3 reuses charged projectiles and adds a cursor-centered pull on release.</summary>
public sealed class AttractionWandAttack : IWeaponAttackHandler, IChargedAttackHandler
{
    private readonly List<WandAttractionPulse> pulses = new List<WandAttractionPulse>();
    public bool CanHandle(WeaponSO weapon) => weapon is WandSO { attackMode: 3 };

    public bool TryPerform(WeaponSO weapon, Vector2 origin, Vector2 direction, Func<bool> tryConsumeAmmo,
        Vector2? targetPosition = null, Player attacker = null)
        => TryPerformCharged(weapon, origin, direction, 0f, tryConsumeAmmo, targetPosition, attacker);

    public bool TryPerformCharged(WeaponSO weapon, Vector2 origin, Vector2 direction, float chargeRatio,
        Func<bool> tryConsumeAmmo, Vector2? targetPosition = null, Player attacker = null)
    {
        if (weapon is not WandSO { attackMode: 3 } wand || !targetPosition.HasValue ||
            BulletPool.Instance == null || wand.attractionShockwavePrefab == null ||
            wand.bulletData == null || wand.bulletData.bulletId != "0" || wand.bulletData.bulletMode != 0)
            return false;

        pulses.RemoveAll(pulse => pulse == null);
        WandAttractionPulse pulse = pulses.Find(entry => !entry.gameObject.activeSelf);
        if (pulse == null)
        {
            var root = new GameObject("Wand Attraction Pulse");
            root.SetActive(false);
            root.transform.SetParent(BulletPool.Instance.transform, false);
            pulse = root.AddComponent<WandAttractionPulse>();
            pulses.Add(pulse);
        }
        pulse.Prepare(wand.attractionShockwavePrefab);
        float charge = Mathf.Clamp01(chargeRatio);
        if (!ProjectileAttackExecutor.TryPerform(wand, origin, direction, charge, tryConsumeAmmo, targetPosition, attacker))
            return false;
        pulse.Launch(targetPosition.Value, wand.attractionRadius, wand.attractionDuration,
            wand.attractionForce * Mathf.Lerp(1f, wand.attractionForceMul, charge));
        return true;
    }
}
