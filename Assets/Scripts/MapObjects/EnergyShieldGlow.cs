using UnityEngine;

/// <summary>Trigger and rim feedback for the Ape's shield. Player projectile casts query this explicitly.</summary>
public class EnergyShieldGlow : MonoBehaviour
{
    [SerializeField] private SpriteRenderer rimRenderer;
    [SerializeField, Min(0f)] private float pulseSpeed = 3f;
    [SerializeField, Range(0f, 0.2f)] private float scaleAmount = 0.04f;
    [SerializeField] private Color normalColor = Color.cyan;
    [SerializeField] private Color blockedColor = Color.white;
    [SerializeField] private Color fireHitColor = new Color(1f, 0.4f, 0.1f);
    [SerializeField] private Color brokenColor = new Color(0.5f, 0.9f, 1f, 0f);
    [SerializeField, Min(0.01f)] private float flashDuration = 0.18f;
    [SerializeField, Min(0.01f)] private float breakDuration = 0.35f;
    private Vector3 baseScale;
    private bool initialized;
    private float flashRemaining, breakRemaining;
    private Color flashColor;
    private Collider2D[] areas;
    public ApeBoss Owner { get; private set; }
    public bool IsBlocking => Owner != null && Owner.HasIceShield && isActiveAndEnabled;
    public void Initialize(ApeBoss owner)
    {
        Owner = owner;
        if (initialized) return;
        initialized = true;
        baseScale = transform.localScale;
        if (rimRenderer == null) rimRenderer = GetComponentInChildren<SpriteRenderer>(true);
        areas = GetComponentsInChildren<Collider2D>(true);
        foreach (Collider2D area in areas) area.isTrigger = true;
    }
    public static bool IsFire(int[] attributes) => attributes != null && System.Array.IndexOf(attributes, 1) >= 0;
    public static float DamageMultiplier(int[] attributes)
    {
        if (attributes != null && System.Array.IndexOf(attributes, 5) >= 0) return 0f;
        return IsFire(attributes) ? 1f : 0.25f;
    }
    public bool Blocks(int[] attributes) => IsBlocking && DamageMultiplier(attributes) == 0f;
    public void Activate()
    {
        flashRemaining = breakRemaining = 0f;
        transform.localScale = baseScale;
        foreach (Collider2D area in areas) area.enabled = true;
        gameObject.SetActive(true);
    }
    public void Flash(bool fire)
    {
        if (!fire && Owner != null) Owner.NotifyBlockedShieldAttack();
        flashColor = fire ? fireHitColor : blockedColor;
        flashRemaining = flashDuration;
    }
    public void Break()
    {
        breakRemaining = breakDuration;
        flashRemaining = 0f;
        foreach (Collider2D area in areas) area.enabled = false;
    }
    public void Hide()
    {
        gameObject.SetActive(false);
        if (initialized) transform.localScale = baseScale;
    }
    private void Update()
    {
        if (breakRemaining > 0f)
        {
            breakRemaining = Mathf.Max(0f, breakRemaining - Time.deltaTime);
            float t = 1f - breakRemaining / Mathf.Max(0.01f, breakDuration);
            transform.localScale = baseScale * (1f + t * 0.25f);
            if (rimRenderer != null) rimRenderer.color = Color.Lerp(normalColor, brokenColor, t);
            if (breakRemaining <= 0f) Hide();
            return;
        }
        flashRemaining = Mathf.Max(0f, flashRemaining - Time.deltaTime);
        float wave = Mathf.Sin(Time.time * pulseSpeed);
        transform.localScale = baseScale * (1f + wave * scaleAmount);
        if (rimRenderer != null)
        {
            Color color = Color.Lerp(normalColor, flashColor, flashRemaining / Mathf.Max(0.01f, flashDuration));
            color.a *= 0.8f + wave * 0.15f;
            rimRenderer.color = color;
        }
    }
}
