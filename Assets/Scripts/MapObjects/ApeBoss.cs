using System;
using System.Collections;
using UnityEngine;
using UnityEngine.AI;

/// <summary>Ape encounter actor. Movement and skills start after the entrance.</summary>
public partial class ApeBoss : EnemyChase
{
    public override bool IsBoss => true;
    public override bool CanBeExecuted => combatEnabled && !IsDead && base.CanBeExecuted;
    [SerializeField, Min(1f)] private float health = 500f;
    [SerializeField, Min(0f)] private float moveSpeed = 3f;
    [Header("Death Rewards and Presentation")]
    [SerializeField, Min(0)] private int deathMoney = 100;
    protected override bool GrantDeathRewards => false;
    public void SetDeathMoney(int amount) => deathMoney = Mathf.Max(0, amount);
    [SerializeField, Min(0f)] private float deathFadeDuration = 2f;
    [SerializeField, Min(0f)] private float deathShakeAmount = 0.15f;
    protected override EnemySO EnemyData => null;
    protected override float HealthCapacity => Mathf.Max(1f, health);
    protected override float MovementSpeed => spinActive ? CurrentSpinSpeed : CurrentBaseSpeed;
    protected override float EffectMovementMultiplier => 1f;
    protected override bool OwnsDamageCollider(Collider2D hit) => hit.GetComponentInParent<EnergyShieldGlow>() == null;
    protected override int MaxEffectLevel => 3;
    protected override bool DespawnWhenFarAway => false;
    protected override bool CanReceiveKnockback => false;
    protected override bool CancelAttackOnHit => false;
    protected override IEnemyAttackModule CreateAttackModule() => null;
    public override bool ShowWorldHealthBar => false;
    public bool IsDead { get; private set; }
    public event Action Died;
    private bool combatEnabled;
    private bool effectInterrupted;
    private int enteredStage = 1;
    private SpriteRenderer[] visuals;
    private Color[] originalColors;

    protected override void Awake()
    {
        base.Awake();
        if (EnemySprite != null && EnemySprite.transform == transform)
        {
            SpriteRenderer original = EnemySprite;
            var child = new GameObject("Ape Visual");
            child.transform.SetParent(transform, false);
            SpriteRenderer image = child.AddComponent<SpriteRenderer>();
            image.sprite = original.sprite;
            image.color = original.color;
            image.sharedMaterial = original.sharedMaterial;
            image.sortingLayerID = original.sortingLayerID;
            image.sortingOrder = original.sortingOrder;
            image.flipX = original.flipX;
            image.flipY = original.flipY;
            original.enabled = false;
            EnemySprite = image;
        }
    }

    protected override void OnEnable()
    {
        IsDead = false;
        combatEnabled = false;
        base.OnEnable();
        Agent.enabled = false;
        GetComponent<Rigidbody2D>().simulated = false;
        visuals = GetComponentsInChildren<SpriteRenderer>(true);
        originalColors = Array.ConvertAll(visuals, visual => visual.color);
        InitializeCombat();
    }

    public void BeginFight()
    {
        combatEnabled = true;
        // This is an XY NavMesh: height offset must not lift the actor off its navigation plane.
        Agent.baseOffset = 0f;
        Agent.updatePosition = true;
        GetComponent<Rigidbody2D>().simulated = true;
        NavMeshQueryFilter filter = new NavMeshQueryFilter { agentTypeID = Agent.agentTypeID, areaMask = Agent.areaMask };
        if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 1f, filter))
        {
            transform.position = hit.position;
            Agent.enabled = true;
            Agent.Warp(hit.position);
        }
        else Debug.LogWarning("ApeBoss landing is outside its NavMesh; movement remains disabled.", this);
        jumpReady = spinReady = shieldReady = throwReady = Time.time + Mathf.Max(0.1f, initialSkillDelay);
        fightRoutine = StartCoroutine(FightLoop());
    }

    protected override void UpdateMovement()
    {
        // Positioning and skills own movement; do not directly chase the player.
    }

    protected override void Update()
    {
        base.Update();
        CheckStageTransition();
        if (combatEnabled && !IsDead && AttacksBlocked)
        {
            if (!effectInterrupted) InterruptCurrentSkill();
            effectInterrupted = true;
            StopMoving();
            return;
        }
        if (effectInterrupted)
        {
            effectInterrupted = false;
            if (combatEnabled && !IsDead && !shieldBreakStunned) fightRoutine = StartCoroutine(FightLoop());
        }
        if (combatEnabled && !IsDead && shieldBreakStunned)
        {
            StopMoving();
            GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
            if (Time.time < shieldBreakStunEndsAt) return;
            shieldBreakStunned = false;
            SetShieldBreakVisual(false);
            fightRoutine = StartCoroutine(FightLoop());
        }
        if (combatEnabled && !IsDead && HasIceShield && Time.time >= shieldExpiresAt)
            BreakIceShield(expired: true);
    }

    private void CheckStageTransition()
    {
        if (!combatEnabled || IsDead) return;
        int stage = IsThirdStage ? 3 : IsSecondStage ? 2 : 1;
        if (stage <= enteredStage) return;
        // A hit crossing both thresholds enters stage three with one stun.
        enteredStage = stage;
        BeginShieldBreakStun();
        if (stageTransitionShakeAmount > 0f)
            CameraShakeRequested?.Invoke(stageTransitionShakeAmount);
    }

    public void NotifyBlockedShieldAttack()
    {
        if (!combatEnabled || IsDead || !HasIceShield || shieldTutorialRequested) return;
        shieldTutorialRequested = true;
        Tutorial.RequestTutorial("ape-ice-shield", shieldTutorialText);
    }

    private void BreakIceShield(bool expired = false)
    {
        shieldHealth = 0f;
        shieldExpiresAt = float.PositiveInfinity;
        shieldReady = Time.time + Mathf.Max(0.1f, shieldCooldown);
        if (iceShield != null) iceShield.Break();
        if (!expired) BeginShieldBreakStun();
    }

    private void SetShieldBreakVisual(bool visible)
    {
        if (shieldBreakEffectVisual != null && shieldBreakEffectVisual != gameObject &&
            !transform.IsChildOf(shieldBreakEffectVisual.transform))
            shieldBreakEffectVisual.SetActive(visible);
    }

    private void InterruptCurrentSkill()
    {
        if (fightRoutine != null) StopCoroutine(fightRoutine);
        fightRoutine = null;
        // Cancel the current skill, including airborne movement and active hit areas.
        EndFlight(false);
        spinActive = false;
        if (spinCollider != null) spinCollider.enabled = false;
        throwIndicator?.Hide();
        if (jumpTelegraph != null) Destroy(jumpTelegraph);
        jumpTelegraph = null;
        StopMoving();
        Rigidbody2D body = GetComponent<Rigidbody2D>();
        body.linearVelocity = Vector2.zero;
        body.angularVelocity = 0f;
        RestoreNormalVisual();
    }

    private void BeginShieldBreakStun()
    {
        InterruptCurrentSkill();
        shieldBreakStunned = true;
        shieldBreakStunEndsAt = Time.time + Mathf.Max(0f, shieldBreakStunDuration);
        SetShieldBreakVisual(true);
    }

    public override bool TakeDamage(float amount, Vector2 direction, float force, int sourceId, float sourceDuration,
        int[] attributes = null, EnemyDamageKind damageKind = EnemyDamageKind.Other, bool isCritical = false)
    {
        if (!combatEnabled || IsDead) return false;
        if (HasIceShield)
        {
            if (amount <= 0f || (sourceId != 0 && !CanTakeDamageFromSource(sourceId, sourceDuration))) return false;
            bool fire = EnergyShieldGlow.IsFire(attributes);
            if (iceShield != null) iceShield.Flash(fire);
            float multiplier = EnergyShieldGlow.DamageMultiplier(attributes);
            if (multiplier <= 0f) return false;
            float lost = Mathf.Min(shieldHealth, amount * multiplier);
            shieldHealth -= lost;
            EnemyFeedbackPool.Damaged(this, lost, isCritical, attributes);
            if (shieldHealth <= 0f)
            {
                BreakIceShield();
            }
            return true;
        }
        bool damaged = base.TakeDamage(amount, direction, force, sourceId, sourceDuration, attributes, damageKind, isCritical);
        if (damaged) CheckStageTransition();
        return damaged;
    }

    public override void ApplyEffects(EffectDefinition[] effects, float probabilityMultiplier = 1f, Action<int, int> restoreAttacker = null)
    {
        if (HasIceShield || !combatEnabled || IsDead || effects == null) return;
        base.ApplyEffects(effects, probabilityMultiplier, restoreAttacker);
    }

    protected override void Die()
    {
        if (IsDead) return;
        IsDead = true;
        combatEnabled = false;
        StopCombat();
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
                if (visuals[i] != null) visuals[i].color = new Color(1f, 0f, 0f, originalColors[i].a * alpha);
            if (Time.deltaTime > 0f) transform.position = position + (Vector3)(UnityEngine.Random.insideUnitCircle * deathShakeAmount);
            yield return null;
            elapsed += Time.deltaTime;
        }
        transform.position = position;
        for (int i = 0; i < visuals.Length; i++)
            if (visuals[i] != null)
            {
                Color color = visuals[i].color;
                color.a = 0f;
                visuals[i].color = color;
            }
        EnemyFeedbackPool.RewardBoss(PlayerTarget != null ? PlayerTarget.GetComponentInParent<Player>() : null,
            position, deathMoney);
        gameObject.SetActive(false);
    }

    protected override void OnDisable()
    {
        StopCombat();
        base.OnDisable();
        if (visuals == null) return;
        for (int i = 0; i < visuals.Length; i++)
            if (visuals[i] != null) visuals[i].color = originalColors[i];
    }
}
