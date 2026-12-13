using System;
using System.Collections;
using UnityEngine;

public partial class TreeBoss : EnemyChase
{
    public override bool IsBoss => true;
    public override bool CanBeExecuted => combatEnabled && !IsDead && base.CanBeExecuted;
    [Header("Health")]
    [SerializeField, Min(1f)] private float health = 500f;
    [Header("Resistance and Weakness")]
    [SerializeField, Tooltip("Attribute IDs: attacks deal 25% damage and matching status effects are blocked.")]
    private int[] resistances = Array.Empty<int>();
    [SerializeField, Tooltip("Attribute IDs: matching attacks deal 250% damage.")]
    private int[] weaknesses = Array.Empty<int>();
    protected override int[] ResistanceAttributes => resistances;
    protected override int[] WeaknessAttributes => weaknesses;
    protected override EnemySO EnemyData => null;
    protected override float HealthCapacity => Mathf.Max(1f, health);
    protected override int MaxEffectLevel => 3;
    [Header("Death Presentation")]
    [SerializeField, Min(0)] private int deathMoney = 100;
    protected override bool GrantDeathRewards => false;
    public void SetDeathMoney(int amount) => deathMoney = Mathf.Max(0, amount);
    [SerializeField, Min(0f)] private float deathFadeDuration = 2f;
    [SerializeField, Min(0f)] private float deathShakeAmount = 0.15f;
    private SpriteRenderer[] visuals;
    private Color[] originalColors;
    private bool combatEnabled;
    public bool IsDead { get; private set; }
    public override bool ShowWorldHealthBar => false;
    public event Action Died;
    public event Action CheckpointReached;

    protected override bool DespawnWhenFarAway => false;
    protected override bool CanReceiveKnockback => false;
    protected override bool CancelAttackOnHit => false;
    protected override bool OwnsDamageCollider(Collider2D hit)
        => skillRoot == null || !hit.transform.IsChildOf(skillRoot);
    protected override IEnemyAttackModule CreateAttackModule() => null;
    protected override void UpdateMovement() { }
    protected override void UpdateSpriteFacing() { }

    protected override void OnEnable()
    {
        IsDead = false;
        combatEnabled = false;
        base.OnEnable();
        Agent.enabled = false;
        visuals = Array.FindAll(GetComponentsInChildren<SpriteRenderer>(true),
            visual => skillRoot == null || !visual.transform.IsChildOf(skillRoot));
        originalColors = new Color[visuals.Length];
        for (int i = 0; i < visuals.Length; i++) originalColors[i] = visuals[i].color;
        InitializeSkills();
    }

    public void BeginFight() => combatEnabled = true;

    protected override void Update()
    {
        base.Update();
        if (combatEnabled && !IsDead && !AttacksBlocked && Time.deltaTime > 0f) TickSkills(Time.deltaTime);
    }

    protected override void OnDisable()
    {
        StopSkills();
        SetPresentationAlpha(1f);
        base.OnDisable();
    }

    public void SetPresentationAlpha(float alpha)
    {
        if (visuals == null) return;
        for (int i = 0; i < visuals.Length; i++)
        {
            if (visuals[i] == null) continue;
            Color color = originalColors[i];
            color.a *= Mathf.Clamp01(alpha);
            visuals[i].color = color;
        }
    }

    public override bool TakeDamage(float amount, Vector2 direction, float force, int sourceId,
        float sourceDuration, int[] attributes = null, EnemyDamageKind damageKind = EnemyDamageKind.Other, bool isCritical = false)
    {
        if (!combatEnabled || IsDead) return false;
        return base.TakeDamage(amount, direction, force, sourceId, sourceDuration, attributes, damageKind, isCritical);
    }

    protected override void Die()
    {
        if (IsDead) return;
        IsDead = true;
        StopSkills();
        base.Die();
        Died?.Invoke();
    }

    protected override IEnumerator DeactivateAfterDeath()
    {
        Vector3 position = transform.position;
        float elapsed = 0f;
        while (elapsed < deathFadeDuration)
        {
            float alpha = 1f - elapsed / deathFadeDuration;
            for (int i = 0; i < visuals.Length; i++)
                if (visuals[i] != null)
                    visuals[i].color = new Color(1f, 0f, 0f, originalColors[i].a * alpha);
            if (Time.deltaTime > 0f)
                transform.position = position + (Vector3)(UnityEngine.Random.insideUnitCircle * deathShakeAmount);
            yield return null;
            elapsed += Time.deltaTime;
        }
        transform.position = position;
        SetPresentationAlpha(0f);
        EnemyFeedbackPool.RewardBoss(PlayerTarget != null ? PlayerTarget.GetComponentInParent<Player>() : null,
            position, deathMoney);
        gameObject.SetActive(false);
    }
}
