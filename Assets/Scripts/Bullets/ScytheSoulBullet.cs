using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
public sealed class ScytheSoulBullet : MonoBehaviour
{
    [SerializeField] private SpriteRenderer image;
    [SerializeField] private Ghost ghostPrefab;
    [SerializeField, Min(0.01f)] private float lifetime = 1f;
    [SerializeField, Min(0f)] private float speed = 12f;
    [SerializeField, Min(1f)] private float endScale = 3f;
    [SerializeField, Min(0f)] private float bossDamage = 80f;
    private Rigidbody2D body;
    private Collider2D shape;
    private Vector3 baseScale;
    private Color baseColor;
    private float age;
    private Vector2 direction;
    private SpecialAttackContext context;
    private bool initialized;
    private readonly HashSet<EnemyChase> hit = new HashSet<EnemyChase>();
    private readonly List<RaycastHit2D> casts = new List<RaycastHit2D>();
    private readonly List<Collider2D> overlaps = new List<Collider2D>();

    public void Launch(SpecialAttackContext context)
    {
        if (!initialized)
        {
            body = GetComponent<Rigidbody2D>();
            shape = GetComponent<Collider2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.gravityScale = 0f;
            shape.isTrigger = true;
            if (image == null) image = GetComponentInChildren<SpriteRenderer>(true);
            baseScale = transform.localScale;
            baseColor = image != null ? image.color : Color.white;
            initialized = true;
        }
        this.context = context;
        direction = context.direction.sqrMagnitude > 0f ? context.direction.normalized : Vector2.right;
        transform.SetPositionAndRotation(context.origin, Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg));
        body.position = context.origin;
        transform.localScale = baseScale;
        if (image != null) image.color = baseColor;
        age = 0f;
        hit.Clear();
        gameObject.SetActive(true);
    }

    private void FixedUpdate()
    {
        if (!initialized) return;
        float dt = Mathf.Min(Time.fixedDeltaTime, Mathf.Max(0f, lifetime - age));
        age += dt;
        float progress = Mathf.Clamp01(age / Mathf.Max(0.01f, lifetime));
        transform.localScale = baseScale * Mathf.Lerp(1f, endScale, progress);
        if (image != null) { Color color = baseColor; color.a *= 1f - progress; image.color = color; }
        Physics2D.SyncTransforms();
        casts.Clear();
        body.Cast(direction, ContactFilter2D.noFilter, casts, speed * dt);
        foreach (RaycastHit2D cast in casts) Touch(cast.collider);
        body.position += direction * speed * dt;
        Physics2D.SyncTransforms();
        overlaps.Clear();
        shape.Overlap(ContactFilter2D.noFilter, overlaps);
        foreach (Collider2D area in overlaps) Touch(area);
        if (age >= lifetime) gameObject.SetActive(false);
    }

    private void Touch(Collider2D area)
    {
        EnemyChase enemy = EnemyChase.FindDamageTarget(area);
        if (enemy == null || enemy.CurrentHealth <= 0f || !enemy.isActiveAndEnabled || !hit.Add(enemy)) return;
        if (enemy.IsBoss)
            enemy.TakeDamage(bossDamage, direction, 0f, 0, lifetime, null, EnemyDamageKind.Projectile);
        else if (enemy.TryExecute())
        {
            GhostPool.Spawn(ghostPrefab, enemy.transform.position);
        }
    }
}
