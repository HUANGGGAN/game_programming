using UnityEngine;

/// <summary>Optional nine-frame warning animation. Additional child images remain part of the pooled object.</summary>
public class SpawnMarker : MonoBehaviour
{
    [SerializeField] private SpriteRenderer image;
    [SerializeField] private Sprite[] frames = new Sprite[9];
    private float elapsed, duration;

    public void Show(Vector3 position, float seconds)
    {
        transform.position = position;
        duration = Mathf.Max(0.01f, seconds);
        elapsed = 0f;
        if (image == null) image = GetComponentInChildren<SpriteRenderer>(true);
        gameObject.SetActive(true);
        UpdateImage();
    }
    private void Update()
    {
        elapsed += Time.deltaTime;
        UpdateImage();
    }
    private void UpdateImage()
    {
        if (image == null || frames == null || frames.Length == 0) return;
        int frame = Mathf.Min(frames.Length - 1, Mathf.FloorToInt(Mathf.Clamp01(elapsed / duration) * frames.Length));
        if (frames[frame] != null) image.sprite = frames[frame];
    }
}
