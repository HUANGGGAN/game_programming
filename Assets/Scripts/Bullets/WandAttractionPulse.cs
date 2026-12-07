using System.Collections.Generic;
using UnityEngine;

/// <summary>Pooled, stationary pull. Independent of the normal bullet's movement and lifetime.</summary>
public sealed class WandAttractionPulse : MonoBehaviour
{
    private SingleShockwave2D wave, source;
    private float radius, duration, force, elapsed;
    private readonly List<Collider2D> overlaps = new List<Collider2D>();
    private readonly HashSet<EnemyChase> enemies = new HashSet<EnemyChase>();

    public void Prepare(SingleShockwave2D prefab)
    {
        if (wave != null && source == prefab) return;
        if (wave != null) Destroy(wave.gameObject);
        source = prefab;
        wave = Instantiate(prefab, transform);
    }

    public void Launch(Vector2 center, float radius, float duration, float force)
    {
        transform.position = center;
        this.radius = Mathf.Max(0.01f, radius);
        this.duration = Mathf.Max(0.01f, duration);
        this.force = Mathf.Max(0f, force);
        elapsed = 0f;
        gameObject.SetActive(true);
        wave.Trigger(center, this.radius * 2f, reverse: true, durationOverride: this.duration);
    }

    private void FixedUpdate()
    {
        float dt = Mathf.Min(Time.fixedDeltaTime, Mathf.Max(0f, duration - elapsed));
        elapsed += dt;
        overlaps.Clear();
        enemies.Clear();
        Physics2D.OverlapCircle(transform.position, radius, ContactFilter2D.noFilter, overlaps);
        foreach (Collider2D area in overlaps)
        {
            EnemyChase enemy = EnemyChase.FindDamageTarget(area);
            if (enemy == null || !enemy.isActiveAndEnabled || enemy.CurrentHealth <= 0f || !enemies.Add(enemy)) continue;
            enemy.PullToward(transform.position, force, dt);
        }
        if (elapsed >= duration) gameObject.SetActive(false);
    }

    private void OnDisable()
    {
        overlaps.Clear();
        enemies.Clear();
    }
}
