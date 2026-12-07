using UnityEngine;

[CreateAssetMenu(fileName = "NewWand", menuName = "Weapon/Wand")]
public class WandSO : WeaponSO, IProjectileWeapon, IChargedProjectileWeapon
{
    [Header("Wand Stats")]
    public BulletSO bulletData;
    public int attackMode; // 0: projectile, 1: meteorite, 2: tornado, 3: charged attraction, 4: execution
    [Min(0f)] public float meteoriteScatterRadius = 4f;
    public BulletSO ProjectileData => bulletData;
    [Header("Mode 3 - Charge (base damage and speed come from Bullet Data)")]
    [Min(0f)] public float maxChargeTime = 1f;
    [Min(0f)] public float attackMul = 3f;
    [Min(0f)] public float speedMul = 2f;
    [Min(0.01f)] public float sizeMul = 2f;
    [Min(0f)] public float attractionForceMul = 3f;
    [Header("Mode 3 - Attraction at Release Cursor")]
    public SingleShockwave2D attractionShockwavePrefab;
    [Min(0.01f)] public float attractionRadius = 5f;
    [Min(0.01f)] public float attractionDuration = 0.4f;
    [Min(0f)] public float attractionForce = 20f;
    [Header("Mode 4 - Execution")]
    public Ghost ghostPrefab;
    [Min(0.01f), Tooltip("Enemy current HP covered by 1 MP. Cost rounds up and cannot exceed the player's available MP.")]
    public float executionHPPerMP = 50f;

    public float BaseDamage => bulletData != null ? bulletData.damage : 0f;
    public float BaseSpeed => bulletData != null ? bulletData.speed : 0f;
    public float MaxChargeTime => maxChargeTime;
    public float AttackMultiplier => attackMul;
    public float SpeedMultiplier => speedMul;
    public float ProbabilityMultiplier => 1f;
    // Additional wand-specific stats can be added here
}
