using UnityEngine;

/// <summary>Runs on the pickup so closing/resetting the chest cannot stop its scatter animation.</summary>
public class RoomRewardScatter : MonoBehaviour
{
    private PickableItem pickup;
    private Rigidbody2D body;
    private bool simulated;
    private Vector3 start, destination;
    private float duration, height, elapsed;

    public void Launch(PickableItem item, Vector3 target, float seconds, float arcHeight)
    {
        pickup = item;
        pickup.enabled = false;
        start = transform.position;
        destination = target;
        duration = Mathf.Max(0.01f, seconds);
        height = Mathf.Max(0f, arcHeight);
        body = GetComponent<Rigidbody2D>();
        if (body != null) { simulated = body.simulated; body.simulated = false; }
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(elapsed / duration);
        transform.position = Vector3.Lerp(start, destination, Mathf.SmoothStep(0f, 1f, t)) + Vector3.up * (4f * height * t * (1f - t));
        if (t < 1f) return;
        transform.position = destination;
        if (body != null) { body.position = destination; body.simulated = simulated; }
        if (pickup != null) pickup.enabled = true;
        Destroy(this);
    }
}
