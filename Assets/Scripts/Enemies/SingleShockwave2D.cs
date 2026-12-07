using UnityEngine;

public class SingleShockwave2D : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SpriteRenderer spriteRenderer;

    [Header("Timing & Radius")]
    [SerializeField] private float duration = 0.25f;
    [SerializeField] private float startRadius = 0.05f;
    [SerializeField] private float endRadius = 0.9f;
    [SerializeField] private AnimationCurve radiusCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Header("Opacity & Color")]
    [SerializeField] private float startAlpha = 1f;
    [SerializeField] private float endAlpha = 0f;
    [SerializeField] private bool overrideColorOnTrigger = false;
    [SerializeField] private Color shockwaveColor = Color.cyan;

    // Match the Reference names in your Shader Graph Blackboard
    private static readonly int RadiusId = Shader.PropertyToID("_Radius");
    private static readonly int AlphaId = Shader.PropertyToID("_Alpha");
    private static readonly int ColorId = Shader.PropertyToID("_Color");

    private MaterialPropertyBlock propBlock;
    private float elapsed;
    private bool isPlaying;
    private bool reverse;
    private float playbackDuration;

    private void Awake()
    {
        EnsureInitialized();
        if (isPlaying) return;
        SetAlphaOnly(0f);
        gameObject.SetActive(false);
    }

    private void EnsureInitialized()
    {
        if (propBlock != null) return;
        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
        }

        propBlock = new MaterialPropertyBlock();
    }

    /// <summary>
    /// Call this whenever you want the single shockwave to play at a world position.
    /// </summary>
    public void Trigger(Vector3 worldPosition, float worldDiameter, Color? customColor = null,
        bool reverse = false, float? durationOverride = null)
    {
        EnsureInitialized();
        this.reverse = reverse;
        playbackDuration = Mathf.Max(0.0001f, durationOverride ?? duration);
        transform.position = worldPosition;
        transform.localScale = new Vector3(worldDiameter, worldDiameter, 1f);

        if (customColor.HasValue)
        {
            shockwaveColor = customColor.Value;
            overrideColorOnTrigger = true;
        }

        elapsed = 0f;
        isPlaying = true;
        gameObject.SetActive(true);
        ApplyValues(reverse ? endRadius : startRadius, startAlpha);
    }

    private void Update()
    {
        if (!isPlaying) return;

        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(elapsed / playbackDuration);

        float curvedT = radiusCurve.Evaluate(t);
        float currentRadius = reverse ? Mathf.Lerp(endRadius, startRadius, curvedT) : Mathf.Lerp(startRadius, endRadius, curvedT);
        float currentAlpha = Mathf.Lerp(startAlpha, endAlpha, t);

        ApplyValues(currentRadius, currentAlpha);

        if (t >= 1f)
        {
            isPlaying = false;
            ApplyValues(reverse ? startRadius : endRadius, 0f);
            gameObject.SetActive(false);
        }
    }

    private void ApplyValues(float radius, float alpha)
    {
        if (spriteRenderer == null) return;

        spriteRenderer.GetPropertyBlock(propBlock);
        propBlock.SetFloat(RadiusId, radius);
        propBlock.SetFloat(AlphaId, alpha);

        if (overrideColorOnTrigger)
        {
            propBlock.SetColor(ColorId, shockwaveColor);
        }

        spriteRenderer.SetPropertyBlock(propBlock);
    }

    private void SetAlphaOnly(float alpha)
    {
        if (spriteRenderer == null) return;

        spriteRenderer.GetPropertyBlock(propBlock);
        propBlock.SetFloat(AlphaId, alpha);
        spriteRenderer.SetPropertyBlock(propBlock);
    }
}
