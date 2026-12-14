using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public partial class ApeBoss
{
    [Header("Skill Checklist (Testing)")]
    [SerializeField] private bool enableJump = true;
    [SerializeField] private bool enableSpin = true;
    [SerializeField] private bool enableIceShield = true;
    [SerializeField] private bool enableNormalThrow = true;

    [Header("Second Stage - Below Half Health")]
    [SerializeField, Min(0f), Tooltip("Camera shake amount when entering stage two or three. Shield breaks do not trigger this shake.")]
    private float stageTransitionShakeAmount = 0.1f;
    [SerializeField, Tooltip("Spin-finisher bullet used below half health. Falls back to the normal spin bullet when unassigned.")]
    private EnemyBulletSO secondStageSpinBullet;
    [SerializeField, Range(0f, 180f), Tooltip("Maximum random deviation in degrees on either side of the aim direction for each of the three normal-throw bullets.")]
    private float secondStageThrowSpreadAngle = 15f;
    public bool IsSecondStage => CurrentHealth < MaxHealth * 0.5f;
    private float StageSpeedMultiplier => IsSecondStage ? 1.2f : 1f;
    private float CurrentBaseSpeed => moveSpeed * StageSpeedMultiplier;
    private float CurrentSpinSpeed => spin.speed * StageSpeedMultiplier;
    private float CurrentHopChance => Mathf.Clamp01(evasiveHopChance * StageSpeedMultiplier);

    [Header("Third Stage - Below Quarter Health")]
    [SerializeField, Tooltip("Eight-direction burst after an attack jump. Uses Normal Throw Bullet when unassigned.")]
    private EnemyBulletSO thirdStageJumpBurstBullet;
    [SerializeField, Min(0f)] private float thirdStageJumpBurstDelay = 0.2f;
    public bool IsThirdStage => CurrentHealth < MaxHealth * 0.25f;

    [Serializable]
    public class JumpSettings
    {
        [Min(0.1f)] public float cooldown = 8f;
        [Min(0f)] public float preferredDistance = 5f;
        [Min(0.01f)] public float delay = 1f;
        [Min(0.01f)] public float flightTime = 0.65f;
        [Min(0f)] public float height = 4f;
        [Min(0f)] public float shakeAmount = 0.2f;
        [Min(0f)] public float damage = 20f;
        [Min(0f)] public float knockbackForce = 8f;
        public EffectDefinition[] effects;
        public Sprite jumpImage;
        public Sprite jump2Image;
        public Sprite landImage;
        [Min(0f)] public float landingPoseDuration = 0.2f;
        public GameObject circleIndicatorPrefab;
        public ApeIcePuddle puddlePrefab;
        public Sprite puddlePhase1, puddlePhase2, puddlePhase3, puddlePhase4;
        [Min(0.01f)] public float puddlePhase1Duration = 10f, puddlePhase2Duration = 10f;
        [Min(0.01f)] public float puddlePhase3Duration = 10f, puddlePhase4Duration = 10f;
    }
    [Serializable]
    public class SpinSettings
    {
        [Min(0.1f)] public float cooldown = 12f;
        [Min(0f)] public float preferredDistance = 4f;
        [Min(0.01f)] public float speed = 9f;
        [Min(0.01f)] public float duration = 5f;
        [Min(0f)] public float damage = 12f, knockbackForce = 6f;
        [Min(0.05f)] public float contactHitInterval = 0.5f;
        [Min(0.1f)] public float stuckTimeout = 1.25f;
        [Min(0.01f)] public float progressDistance = 0.2f;
        public Sprite spinImage, throwImage;
        [Tooltip("Looped in order while spinning. Leave empty to use Spin Image.")]
        public Sprite[] spinFrames = new Sprite[8];
        [Min(0.1f)] public float spinFramesPerSecond = 12f;
        public EnemyBulletSO bullet;
    }
    [Header("Skills - Jump")]
    [SerializeField] private JumpSettings jump = new JumpSettings();
    [Header("Skills - Spin and Throw")]
    [SerializeField] private SpinSettings spin = new SpinSettings();
    [SerializeField, Tooltip("Separate trigger child, enabled only during spin. Keep the normal hurtbox on the root.")]
    private Collider2D spinCollider;
    [SerializeField, Min(0.1f)] private float fallbackSpinRadius = 3f;
    [Header("Skills - Ice Shield")]
    [SerializeField] private EnergyShieldGlow iceShield;
    [SerializeField, Min(0.1f)] private float shieldCooldown = 18f;
    [SerializeField, Min(0.1f)] private float shieldDuration = 20f;
    [SerializeField, Min(0f)] private float shieldBreakStunDuration = 1f;
    [SerializeField, Tooltip("Image or sprite scene object shown during the shield-break stun. Keep it outside the Ice Shield object, as that object hides after breaking.")]
    private GameObject shieldBreakEffectVisual;
    private bool shieldBreakStunned;
    private float shieldBreakStunEndsAt;
    [SerializeField, TextArea] private string shieldTutorialText = "冰盾受到火屬性攻擊時承受完整傷害，其他攻擊只造成25%傷害，水／冰屬性攻擊無效。\n請使用火屬性武器擊破冰盾！";
    private float shieldExpiresAt = float.PositiveInfinity;
    private bool shieldTutorialRequested;
    [SerializeField, Min(1f)] private float shieldHP = 100f;
    [SerializeField] private Color shieldBarColor = Color.cyan;
    [SerializeField, Min(0.01f)] private float shieldActivationTime = 0.6f;
    [Header("Normal Throw")]
    [SerializeField] private EnemyBulletSO normalThrowBullet;
    [SerializeField] private AttackIndicator throwIndicator;
    [SerializeField, Min(0.01f)] private float throwWindup = 0.8f;
    [SerializeField, Min(0.1f)] private float throwCooldown = 2.5f;
    [SerializeField, Min(0.1f)] private float normalThrowRange = 12f;
    [SerializeField] private LayerMask throwObstacles;
    [Header("Positioning - Arena")]
    [SerializeField, Tooltip("Playable arena outline. Auto-finds a PolygonCollider2D named ApeBossArena when unassigned. Uses the circle only if no polygon is available.")]
    private PolygonCollider2D arenaBoundary;
    [SerializeField, Tooltip("Use BossManager's arena X center and banana Y position. Disable to use Arena Center manually.")]
    private bool useEncounterArenaCenter = true;
    [SerializeField] private Vector2 arenaCenter = new Vector2(110f, 0f);
    [SerializeField, Min(1f)] private float arenaRadius = 13f;
    [Header("Positioning - Rhythm")]
    [SerializeField, Min(0.1f)] private float repositionDuration = 1.5f;
    [SerializeField, Min(0.1f)] private float recoveryDuration = 0.7f;
    [SerializeField, Min(0f)] private float rangeTolerance = 2f;
    [SerializeField, Min(0.1f), Tooltip("Minimum time before casting after the entrance.")]
    private float initialSkillDelay = 2f;
    [Header("Positioning - Hops")]
    [SerializeField, Min(0.1f)] private float minimumHopDistance = 3f;
    [SerializeField, Min(0.01f)] private float hopDuration = 0.6f;
    [SerializeField, Min(0f)] private float hopHeight = 1.5f;
    [SerializeField, Range(0f, 1f)] private float evasiveHopChance = 0.35f;
    [Header("Resistance and Weakness")]
    [UnityEngine.Serialization.FormerlySerializedAs("effectResistances")]
    [SerializeField, Tooltip("Attribute IDs: attacks deal 25% damage and matching status effects are blocked.")]
    private int[] resistances = { 2, 5 };
    [SerializeField, Tooltip("Attribute IDs: matching attacks deal 250% damage.")]
    private int[] weaknesses = Array.Empty<int>();
    protected override int[] ResistanceAttributes => resistances;
    protected override int[] WeaknessAttributes => weaknesses;

    public bool HasIceShield => shieldHealth > 0f;
    public float ShieldHealth => shieldHealth;
    public float ShieldMaxHealth => Mathf.Max(1f, shieldHP);
    public Color ShieldBarColor => shieldBarColor;
    public event Action<float> CameraShakeRequested;
    private enum Skill { Jump, Spin, Shield }
    private Skill lastSkill;
    private bool hasLastSkill;
    private float jumpReady, spinReady, shieldReady, throwReady, shieldHealth;
    private Coroutine fightRoutine;
    private Sprite restImage;
    private GameObject jumpTelegraph;
    private readonly List<ApeIcePuddle> puddles = new List<ApeIcePuddle>();
    private readonly List<Collider2D> playerOverlaps = new List<Collider2D>();
    private readonly List<Skill> availableSkills = new List<Skill>();
    private NavMeshPath positionPath;
    private Vector3 visualRestPosition;
    private bool flightActive;
    private bool spinActive;
    private bool navigationWarningShown;
    private RigidbodyType2D flightBodyType;
    private Vector3 safeLanding;

    public void ConfigureEncounterArena(Vector2 center)
    {
        if (useEncounterArenaCenter) arenaCenter = center;
        ResolveArenaBoundary();
    }

    private void ResolveArenaBoundary()
    {
        if (arenaBoundary == null)
            foreach (PolygonCollider2D area in FindObjectsByType<PolygonCollider2D>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (area.name == "ApeBossArena") { arenaBoundary = area; break; }
        // This collider marks playable space, rather than filling it with a solid obstacle.
        if (arenaBoundary != null) arenaBoundary.isTrigger = true;
    }

    private Vector2 ArenaReference => arenaBoundary != null ? (Vector2)arenaBoundary.bounds.center : arenaCenter;

    private bool IsInsideArena(Vector2 point)
    {
        float clearance = Mathf.Max(0.05f, Agent.radius);
        if (arenaBoundary == null)
            return Vector2.Distance(point, arenaCenter) <= Mathf.Max(0.1f, arenaRadius - clearance);
        if (!arenaBoundary.OverlapPoint(point)) return false;
        for (int path = 0; path < arenaBoundary.pathCount; path++)
        {
            Vector2[] vertices = arenaBoundary.GetPath(path);
            for (int i = 0; i < vertices.Length; i++)
            {
                Vector2 a = arenaBoundary.transform.TransformPoint(vertices[i] + arenaBoundary.offset);
                Vector2 b = arenaBoundary.transform.TransformPoint(vertices[(i + 1) % vertices.Length] + arenaBoundary.offset);
                Vector2 edge = b - a;
                float t = edge.sqrMagnitude > 0f ? Mathf.Clamp01(Vector2.Dot(point - a, edge) / edge.sqrMagnitude) : 0f;
                if ((point - (a + edge * t)).sqrMagnitude < clearance * clearance) return false;
            }
        }
        return true;
    }

    private bool TryBoundPoint(Vector2 desired, out Vector2 bounded)
    {
        if (arenaBoundary == null)
        {
            bounded = arenaCenter + Vector2.ClampMagnitude(desired - arenaCenter, Mathf.Max(0.1f, arenaRadius - Agent.radius));
            return true;
        }
        bounded = desired;
        if (IsInsideArena(desired)) return true;
        Vector2 nearest = arenaBoundary.ClosestPoint(desired);
        float best = float.PositiveInfinity;
        // Search around the nearest boundary, validating the whole agent's clearance.
        // Testing all directions also handles concave outlines without assuming the center is inside.
        for (int ring = 1; ring <= 4; ring++)
            for (int i = 0; i < 24; i++)
            {
                float angle = i * Mathf.PI * 2f / 24f;
                Vector2 candidate = nearest + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * ((Agent.radius + 0.05f) * ring);
                float distance = (candidate - desired).sqrMagnitude;
                if (distance < best && IsInsideArena(candidate)) { bounded = candidate; best = distance; }
            }
        return !float.IsPositiveInfinity(best);
    }

    private bool IsPathInsideArena()
    {
        Vector3[] corners = positionPath.corners;
        for (int i = 0; i < corners.Length; i++)
        {
            if (!IsInsideArena(corners[i])) return false;
            Vector2 start = i == 0 ? (Vector2)transform.position : (Vector2)corners[i - 1];
            int steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(start, corners[i]) / 0.25f));
            for (int step = 1; step < steps; step++)
                if (!IsInsideArena(Vector2.Lerp(start, corners[i], (float)step / steps))) return false;
        }
        return true;
    }

    private void InitializeCombat()
    {
        effectInterrupted = false;
        enteredStage = 1;
        shieldBreakStunned = false;
        SetShieldBreakVisual(false);
        ResolveArenaBoundary();
        // NavMeshPath allocates a native Unity object; never create it in a field initializer.
        if (positionPath == null) positionPath = new NavMeshPath();
        restImage = EnemySprite != null ? EnemySprite.sprite : null;
        visualRestPosition = EnemySprite != null ? EnemySprite.transform.localPosition : Vector3.zero;
        float ready = Time.time + Mathf.Max(0.1f, initialSkillDelay);
        jumpReady = spinReady = shieldReady = throwReady = ready;
        hasLastSkill = false;
        shieldHealth = 0f;
        shieldExpiresAt = float.PositiveInfinity;
        shieldTutorialRequested = false;
        if (iceShield == null) iceShield = GetComponentInChildren<EnergyShieldGlow>(true);
        if (iceShield != null) { iceShield.Initialize(this); iceShield.Hide(); }
        if (spinCollider == null || spinCollider.transform == transform)
        {
            // Never disable the root hurtbox when no separate spin trigger was authored.
            GameObject area = new GameObject("Ape Spin Area");
            area.layer = gameObject.layer;
            area.transform.SetParent(transform, false);
            CircleCollider2D circle = area.AddComponent<CircleCollider2D>();
            circle.radius = Mathf.Max(0.1f, fallbackSpinRadius);
            spinCollider = circle;
        }
        spinCollider.isTrigger = true;
        spinCollider.enabled = false;
        if (spin.bullet == null) Debug.LogWarning("Ape spin will run, but its final throw needs Spin > Bullet assigned.", this);
        if (throwIndicator == null) throwIndicator = GetComponentInChildren<AttackIndicator>(true);
        throwIndicator?.Hide();
    }

    private IEnumerator FightLoop()
    {
        while (combatEnabled && !IsDead)
        {
            if (Time.timeScale <= 0f || SceneLoader.IsLoading || PlayerTarget == null) { yield return null; continue; }
            if (ChooseSkill(out Skill selected))
            {
                if (selected == Skill.Jump) { yield return JumpAttack(); jumpReady = Time.time + Mathf.Max(0.1f, jump.cooldown); }
                else if (selected == Skill.Spin) { yield return SpinAttack(); spinReady = Time.time + Mathf.Max(0.1f, spin.cooldown); }
                else
                {
                    StopMoving();
                    shieldHealth = ShieldMaxHealth;
                    shieldExpiresAt = Time.time + Mathf.Max(0.1f, shieldDuration);
                    shieldReady = float.PositiveInfinity;
                    iceShield.Activate();
                    yield return Wait(shieldActivationTime);
                }
                lastSkill = selected;
                hasLastSkill = true;
                StopMoving();
                SetImage(restImage);
                yield return Wait(recoveryDuration);
                yield return Reposition(PreferredDistance(selected));
            }
            else yield return Reposition(PreferredDistance(hasLastSkill ? lastSkill : Skill.Jump));
        }
    }

    private bool ChooseSkill(out Skill result)
    {
        availableSkills.Clear();
        if (enableJump && Time.time >= jumpReady && jump.circleIndicatorPrefab != null) availableSkills.Add(Skill.Jump);
        if (enableSpin && Time.time >= spinReady && spinCollider != null) availableSkills.Add(Skill.Spin);
        if (enableIceShield && Time.time >= shieldReady && !HasIceShield && iceShield != null) availableSkills.Add(Skill.Shield);
        if (availableSkills.Count > 1 && hasLastSkill) availableSkills.Remove(lastSkill);
        if (availableSkills.Count == 0) { result = default; return false; }
        float distance = Vector2.Distance(transform.position, PlayerTarget.position);
        float total = 0f;
        foreach (Skill skill in availableSkills) total += 1f / (1f + Mathf.Abs(distance - PreferredDistance(skill)) * 0.2f);
        float roll = UnityEngine.Random.value * total;
        result = availableSkills[availableSkills.Count - 1];
        foreach (Skill skill in availableSkills)
        {
            roll -= 1f / (1f + Mathf.Abs(distance - PreferredDistance(skill)) * 0.2f);
            if (roll <= 0f) { result = skill; break; }
        }
        return true;
    }
    private float PreferredDistance(Skill skill) => skill == Skill.Spin ? spin.preferredDistance : jump.preferredDistance;
    private IEnumerator Wait(float seconds)
    {
        float elapsed = 0f;
        while (elapsed < Mathf.Max(0.01f, seconds)) { yield return null; elapsed += Time.deltaTime; }
    }
    private void StopMoving()
    {
        if (Agent.enabled && Agent.isOnNavMesh) { Agent.ResetPath(); Agent.isStopped = true; Agent.velocity = Vector3.zero; }
    }
    private void SetImage(Sprite image)
    {
        if (EnemySprite != null && image != null) EnemySprite.sprite = image;
    }
    private bool TryPoint(Vector2 desired, out Vector3 point, bool requirePath = false)
    {
        point = transform.position;
        if (!TryBoundPoint(desired, out Vector2 bounded)) return false;
        var filter = new NavMeshQueryFilter { agentTypeID = Agent.agentTypeID, areaMask = Agent.areaMask };
        if (NavMesh.SamplePosition(bounded, out NavMeshHit hit, 1.5f, filter) &&
            IsInsideArena(hit.position))
        {
            point = hit.position;
            return !requirePath || (Agent.enabled && Agent.isOnNavMesh &&
                Agent.CalculatePath(point, positionPath) && positionPath.status == NavMeshPathStatus.PathComplete && IsPathInsideArena());
        }
        point = transform.position;
        return false;
    }
    private bool MoveTo(Vector3 point, float speed)
    {
        if (!Agent.enabled || !Agent.isOnNavMesh) return false;
        Agent.speed = Mathf.Max(0.01f, speed);
        Agent.stoppingDistance = 0.2f;
        Agent.isStopped = false;
        Agent.updatePosition = true;
        return Agent.SetDestination(point);
    }

    private IEnumerator Reposition(float preferred)
    {
        if (PlayerTarget == null) yield break;
        Vector2 playerPosition = PlayerTarget.position;
        Vector2 away = ((Vector2)transform.position - playerPosition).normalized;
        if (away.sqrMagnitude < 0.01f) away = Vector2.right;
        float distance = Vector2.Distance(transform.position, playerPosition);
        bool comfortable = distance >= Mathf.Max(0f, preferred - rangeTolerance * 1.5f) &&
            distance <= preferred + rangeTolerance;
        // A generous near tolerance lets melee players stay engaged rather than causing endless retreat.
        Vector2 direction = Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(-65f, 65f)) * away;
        if (comfortable && UnityEngine.Random.value < CurrentHopChance) direction = -away;
        float ringDistance = comfortable ? Mathf.Max(1f, distance) : Mathf.Max(1f, preferred);
        Vector3 point = transform.position;
        bool found = false;
        for (int attempt = 0; attempt < 8 && !found; attempt++)
        {
            Vector2 candidate = Quaternion.Euler(0f, 0f, attempt * 45f) * direction;
            found = TryPoint(playerPosition + candidate * ringDistance, out point, true);
        }
        if (found)
        {
            navigationWarningShown = false;
            bool hop = Vector2.Distance(transform.position, point) >= minimumHopDistance &&
                (distance > preferred + rangeTolerance * 2f || (comfortable && Vector2.Dot(direction, away) < 0f));
            if (hop)
            {
                yield return FlyTo(point, hopDuration, hopHeight);
                yield return Wait(jump.landingPoseDuration);
                RestoreNormalVisual();
            }
            else
            {
                MoveTo(point, CurrentBaseSpeed);
                float age = 0f;
                while (age < Mathf.Max(0.1f, repositionDuration) && Vector2.Distance(transform.position, point) > 0.4f)
                {
                    yield return null;
                    age += Time.deltaTime;
                }
            }
        }
        else if (!navigationWarningShown)
        {
            navigationWarningShown = true;
            Debug.LogWarning("Ape cannot find a reachable arena position. Check the arena center/radius, baked NavMesh and agent type; ensure the landing is on a connected NavMesh.", this);
        }
        StopMoving();
        if (enableNormalThrow && PlayerTarget != null && Vector2.Distance(transform.position, PlayerTarget.position) <= normalThrowRange &&
            Time.time >= throwReady && normalThrowBullet != null && throwIndicator != null)
            yield return NormalThrow();
        else yield return Wait(0.2f);
    }

    public void SetJumpVisual(float progress)
    {
        Sprite image = progress >= 0.25f && progress < 0.7f ? jump.jump2Image : jump.jumpImage;
        SetImage(image != null ? image : jump.jumpImage);
    }
    public void ShowLandingVisual() => SetImage(jump.landImage != null ? jump.landImage : restImage);
    public void RestoreNormalVisual() => SetImage(restImage);

    public void FaceJumpDirection(Vector2 direction)
    {
        // A vertical jump has no horizontal travel: face the player instead.
        if (Mathf.Abs(direction.x) <= 0.01f && PlayerTarget != null)
            direction = (Vector2)PlayerTarget.position - (Vector2)transform.position;
        FaceDirection(direction);
    }

    private IEnumerator FlyTo(Vector3 target, float seconds, float height)
    {
        StopMoving();
        Vector3 start = transform.position;
        FaceJumpDirection((Vector2)(target - start));
        safeLanding = target;
        Rigidbody2D body = GetComponent<Rigidbody2D>();
        flightBodyType = body.bodyType;
        flightActive = true;
        body.bodyType = RigidbodyType2D.Kinematic;
        body.linearVelocity = Vector2.zero;
        Agent.enabled = false;
        float elapsed = 0f;
        SetImage(jump.jumpImage);
        while (elapsed < Mathf.Max(0.01f, seconds))
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, seconds));
            SetJumpVisual(t);
            Vector3 position = Vector3.Lerp(start, target, Mathf.SmoothStep(0f, 1f, t));
            // Move the hurtbox along the ground; lift only the sprite so attacks can still hit the ape.
            body.position = position;
            transform.position = position;
            if (EnemySprite != null && EnemySprite.transform != transform)
                EnemySprite.transform.localPosition = visualRestPosition + Vector3.up * (4f * height * t * (1f - t));
            yield return null;
        }
        EndFlight();
        ShowLandingVisual();
    }
    private void EndFlight(bool complete = true)
    {
        if (!flightActive) return;
        flightActive = false;
        Rigidbody2D body = GetComponent<Rigidbody2D>();
        if (!complete) safeLanding = transform.position;
        body.position = safeLanding;
        transform.position = safeLanding;
        body.bodyType = flightBodyType;
        if (EnemySprite != null && EnemySprite.transform != transform) EnemySprite.transform.localPosition = visualRestPosition;
        if (isActiveAndEnabled && !IsDead) { Agent.enabled = true; Agent.Warp(safeLanding); }
    }
    private bool HitsPlayer(Collider2D area, out Player target)
    {
        target = PlayerTarget != null ? PlayerTarget.GetComponentInParent<Player>() : null;
        if (target == null || target.IsDying || area == null || !area.isActiveAndEnabled) return false;
        Physics2D.SyncTransforms();
        playerOverlaps.Clear();
        ContactFilter2D filter = ContactFilter2D.noFilter;
        filter.useTriggers = true;
        area.Overlap(filter, playerOverlaps);
        foreach (Collider2D hit in playerOverlaps)
            if (!hit.isTrigger && hit.GetComponentInParent<Player>() == target) return true;
        return false;
    }
    private void DamagePlayer(Player target, float damage, float force, EffectDefinition[] effects = null)
    {
        if (AttacksBlocked || target == null || !target.TakeDamage(damage)) return;
        Vector2 away = (Vector2)target.transform.position - (Vector2)transform.position;
        target.ApplyKnockback(away.sqrMagnitude > 0.001f ? away.normalized : Vector2.up, force);
        target.ApplyEffects(effects, RestoreEffectResource);
    }
    private IEnumerator JumpAttack()
    {
        StopMoving();
        if (PlayerTarget == null || !TryPoint(PlayerTarget.position, out Vector3 landing)) yield break;
        jumpTelegraph = Instantiate(jump.circleIndicatorPrefab, landing, Quaternion.identity);
        Transform fill = jumpTelegraph.transform.Find("FillPart");
        Vector3 full = fill != null ? fill.localScale : Vector3.one;
        CircleCollider2D circle = jumpTelegraph.GetComponent<CircleCollider2D>();
        if (circle == null)
        {
            Debug.LogError("Ape jump indicator requires a CircleCollider2D on its root.", this);
            Destroy(jumpTelegraph); jumpTelegraph = null; yield break;
        }
        circle.isTrigger = true;
        jumpTelegraph.SetActive(true);
        float age = 0f;
        while (age < Mathf.Max(0.01f, jump.delay))
        {
            if (fill != null) fill.localScale = full * Mathf.Clamp01(age / Mathf.Max(0.01f, jump.delay));
            yield return null; age += Time.deltaTime;
        }
        if (fill != null) fill.localScale = full;
        yield return FlyTo(landing, jump.flightTime, jump.height);
        CameraShakeRequested?.Invoke(jump.shakeAmount);
        ParticlePool.Instance?.Play("5", landing);
        if (HitsPlayer(circle, out Player target)) DamagePlayer(target, jump.damage, jump.knockbackForce, jump.effects);
        if (!combatEnabled || IsDead) yield break;
        Destroy(jumpTelegraph); jumpTelegraph = null;
        if (jump.puddlePrefab != null)
        {
            var puddle = Instantiate(jump.puddlePrefab, landing, Quaternion.identity);
            puddle.Configure(jump.puddlePhase1, jump.puddlePhase2, jump.puddlePhase1Duration, jump.puddlePhase2Duration,
                jump.puddlePhase3, jump.puddlePhase4, jump.puddlePhase3Duration, jump.puddlePhase4Duration);
            puddles.RemoveAll(entry => entry == null);
            puddles.Add(puddle);
        }
        yield return Wait(jump.landingPoseDuration);
        RestoreNormalVisual();
        if (IsThirdStage && combatEnabled && !IsDead)
            BulletPool.Instance?.ScheduleDeathBurst(thirdStageJumpBurstBullet != null ? thirdStageJumpBurstBullet : normalThrowBullet,
                landing, this, Mathf.Max(0f, thirdStageJumpBurstDelay), SpawnStatMultiplier);
    }
    private bool TrySpinDestination(out Vector3 destination)
    {
        Vector2 center = ArenaReference;
        Vector2 outward = (Vector2)transform.position - center;
        Vector2 across = outward.sqrMagnitude > 0.01f ? -outward.normalized : UnityEngine.Random.insideUnitCircle.normalized;
        if (across.sqrMagnitude < 0.01f) across = Vector2.right;
        float radius = arenaBoundary != null ? ((Vector2)arenaBoundary.bounds.extents).magnitude : Mathf.Max(0.1f, arenaRadius - Agent.radius);
        float jitter = UnityEngine.Random.Range(-15f, 15f);
        for (int attempt = 0; attempt < 7; attempt++)
        {
            float offset = attempt == 0 ? 0f : ((attempt + 1) / 2) * 15f * (attempt % 2 == 0 ? -1f : 1f);
            Vector2 direction = Quaternion.Euler(0f, 0f, jitter + offset) * across;
            if (TryPoint(center + direction * radius, out Vector3 candidate, true) &&
                Vector2.Distance(transform.position, candidate) >= radius * 0.6f && MoveTo(candidate, CurrentSpinSpeed))
            {
                destination = candidate;
                return true;
            }
        }
        // Retain an existing crossing if no new far-side path is available.
        destination = Agent.enabled && Agent.isOnNavMesh && Agent.hasPath ? Agent.destination : transform.position;
        return false;
    }

    private IEnumerator SpinAttack()
    {
        spinActive = true;
        SetSpinFrame(0f);
        spinCollider.enabled = true;
        float age = 0f, nextHit = 0f, stuckAge = 0f;
        Vector3 progressOrigin = transform.position;
        Vector3 destination = transform.position;
        TrySpinDestination(out destination);
        while (age < Mathf.Max(0.01f, spin.duration))
        {
            SetSpinFrame(age);
            if (Time.deltaTime > 0f && age >= nextHit && HitsPlayer(spinCollider, out Player target))
            {
                DamagePlayer(target, spin.damage, spin.knockbackForce);
                nextHit = age + Mathf.Max(0.05f, spin.contactHitInterval);
            }
            if (Time.deltaTime > 0f)
            {
                if (Vector2.Distance(transform.position, progressOrigin) >= Mathf.Max(0.01f, spin.progressDistance))
                {
                    progressOrigin = transform.position;
                    stuckAge = 0f;
                }
                else if (!Agent.enabled || !Agent.pathPending) stuckAge += Time.deltaTime;
                if (Vector2.Distance(transform.position, destination) < 0.7f || stuckAge >= Mathf.Max(0.1f, spin.stuckTimeout))
                {
                    TrySpinDestination(out destination);
                    progressOrigin = transform.position;
                    stuckAge = 0f;
                }
            }
            if (Agent.enabled && Agent.isOnNavMesh) Agent.speed = CurrentSpinSpeed;
            yield return null;
            age += Time.deltaTime;
        }
        spinCollider.enabled = false;
        spinActive = false;
        StopMoving();
        SetImage(spin.throwImage);
        yield return Wait(0.25f);
        Fire(IsSecondStage && secondStageSpinBullet != null ? secondStageSpinBullet : spin.bullet);
    }

    private void SetSpinFrame(float elapsed)
    {
        Sprite image = spin.spinImage;
        if (spin.spinFrames != null && spin.spinFrames.Length > 0)
        {
            int index = Mathf.FloorToInt(elapsed * Mathf.Max(0.1f, spin.spinFramesPerSecond)) % spin.spinFrames.Length;
            if (spin.spinFrames[index] != null) image = spin.spinFrames[index];
        }
        SetImage(image);
    }
    private IEnumerator NormalThrow()
    {
        StopMoving();
        Vector2 direction = (Vector2)PlayerTarget.position - (Vector2)transform.position;
        FaceDirection(direction);
        throwIndicator.Begin(direction.sqrMagnitude > 0f ? direction.normalized : Vector2.right);
        float age = 0f;
        while (age < Mathf.Max(0.01f, throwWindup))
        {
            throwIndicator.SetProgress(age / Mathf.Max(0.01f, throwWindup));
            yield return null; age += Time.deltaTime;
        }
        throwIndicator.SetProgress(1f);
        SetImage(spin.throwImage);
        Fire(normalThrowBullet, IsSecondStage ? 3 : 1, IsSecondStage ? secondStageThrowSpreadAngle : 0f);
        throwIndicator.Hide();
        throwReady = Time.time + Mathf.Max(0.1f, throwCooldown);
        yield return Wait(0.25f);
        SetImage(restImage);
    }
    private void Fire(EnemyBulletSO bullet, int count = 1, float spreadAngle = 0f)
    {
        if (AttacksBlocked || PlayerTarget == null || bullet == null || BulletPool.Instance == null) return;
        // Reuse the existing obstacle-clearance test, including projectile width and initial overlap.
        var check = new EnemyRangedAttackModule(this, Agent, null, normalThrowRange, 0f, 0f, FaceDirection, bullet, throwObstacles);
        if (!check.HasLineOfSight(PlayerTarget)) return;
        Vector2 origin = transform.position;
        Vector2 aim = (Vector2)PlayerTarget.position - origin;
        for (int i = 0; i < count; i++)
        {
            float angle = spreadAngle > 0f ? UnityEngine.Random.Range(-spreadAngle, spreadAngle) : 0f;
            Vector2 direction = Quaternion.Euler(0f, 0f, angle) * aim;
            EnemyBullet projectile = BulletPool.Instance.GetEnemyBullet(bullet);
            if (projectile != null)
                projectile.Launch(origin, direction, this, origin + direction, SpawnStatMultiplier);
        }
    }
    private void StopCombat()
    {
        effectInterrupted = false;
        shieldBreakStunned = false;
        SetShieldBreakVisual(false);
        combatEnabled = false;
        spinActive = false;
        if (fightRoutine != null) StopCoroutine(fightRoutine);
        fightRoutine = null;
        EndFlight(false);
        StopMoving();
        if (spinCollider != null) spinCollider.enabled = false;
        throwIndicator?.Hide();
        shieldHealth = 0f;
        if (iceShield != null) iceShield.Hide();
        if (jumpTelegraph != null) Destroy(jumpTelegraph);
        jumpTelegraph = null;
        foreach (ApeIcePuddle puddle in puddles) if (puddle != null) Destroy(puddle.gameObject);
        puddles.Clear();
        SetImage(restImage);
    }
}
