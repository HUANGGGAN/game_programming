using UnityEngine;

/// <summary>Cosmetic ghost that rises along world +Y and fades, then destroys itself.</summary>
public class Ghost : MonoBehaviour
{
    [SerializeField] private SpriteRenderer image;
    [SerializeField, Min(0.01f)] private float duration = 2f;
    [SerializeField, Min(0f)] private float riseSpeed = 1f;
    private Color originalColor;
    private Vector3 start;
    private float elapsed;
    private bool initialized;

    private void OnEnable() => Restart();

    public void Launch(Vector3 position)
    {
        transform.position = position;
        Restart();
        gameObject.SetActive(true);
    }

    private void Restart()
    {
        if (!initialized)
        {
            if (image == null) image = GetComponentInChildren<SpriteRenderer>(true);
            originalColor = image != null ? image.color : Color.white;
            initialized = true;
        }
        if (image != null) image.color = originalColor;
        start = transform.position;
        elapsed = 0f;
    }

    private void Update()
    {
        elapsed = Mathf.Min(elapsed + Time.deltaTime, Mathf.Max(0.01f, duration));
        transform.position = start + Vector3.up * (Mathf.Max(0f, riseSpeed) * elapsed);
        if (image != null)
        {
            Color color = originalColor;
            color.a *= 1f - Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));
            image.color = color;
        }
        if (elapsed >= Mathf.Max(0.01f, duration)) gameObject.SetActive(false);
    }
}
