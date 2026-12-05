using UnityEngine;
using UnityEngine.Serialization;

public class DroppedItem : MonoBehaviour
{
    [SerializeField] private SpriteRenderer itemRenderer;
    [SerializeField, FormerlySerializedAs("interactionRange"), Min(0f)] private float collectionRange = 1.5f;
    [SerializeField, Min(0.05f)] private float collectionRetryInterval = 0.5f;
    [SerializeField, Min(0.01f)] private float collectionMoveDuration = 0.2f;
    public bool IsCollecting { get; private set; }
    private Vector3 collectionOrigin;
    private float collectionElapsed;
    private InventoryUIController inventoryUI;
    private Player player;
    private float nextCollectionAttempt;
    private ItemSO item;
    private int count;
    private Vector3 origin;
    private Vector3 scatter;
    private float elapsed;
    private float duration;
    private float height;

    public void Launch(ItemSO data, Vector3 position, float scatterRadius, float jumpHeight, float jumpDuration, int count = 1,
        Transform collector = null)
    {
        item = data;
        this.count = Mathf.Max(1, count);
        origin = position;
        scatter = (Vector3)(Random.insideUnitCircle * scatterRadius);
        duration = Mathf.Max(0.01f, jumpDuration);
        height = jumpHeight;
        elapsed = 0f;
        IsCollecting = false;
        collectionElapsed = 0f;
        nextCollectionAttempt = 0f;
        if (collector != null) player = collector.GetComponentInParent<Player>();
        transform.position = origin;
        if (itemRenderer == null) itemRenderer = GetComponentInChildren<SpriteRenderer>(true);
        if (itemRenderer == null)
        {
            var visual = new GameObject("Item Sprite");
            visual.transform.SetParent(transform, false);
            itemRenderer = visual.AddComponent<SpriteRenderer>();
        }
        itemRenderer.sprite = item.icon;
        itemRenderer.transform.localPosition = Vector3.zero;
        gameObject.SetActive(true);
    }

    private void Update()
    {
        if (IsCollecting)
        {
            UpdateCollectionMovement();
            return;
        }
        if (elapsed < duration)
        {
            elapsed = Mathf.Min(duration, elapsed + Time.deltaTime);
            float t = elapsed / duration;
            transform.position = origin + scatter * t;
            // Keep the pickup on the ground while the visual follows a coin-like arc.
            itemRenderer.transform.localPosition = Vector3.up * (4f * height * t * (1f - t));
            if (elapsed < duration) return;
        }
        TryAutoCollect();
    }

    private void TryAutoCollect()
    {
        if (item == null || count <= 0 || SceneLoader.IsLoading || Time.timeScale <= 0f ||
            Time.time < nextCollectionAttempt) return;

        if (player == null) player = FindFirstObjectByType<Player>();
        if (player == null)
        {
            nextCollectionAttempt = Time.time + Mathf.Max(0.05f, collectionRetryInterval);
            return;
        }
        if (!player.isActiveAndEnabled || player.IsDying ||
            ((Vector2)(player.transform.position - transform.position)).sqrMagnitude > collectionRange * collectionRange)
            return;

        // Capacity depends on the item (a full inventory can still accept matching stacks).
        // Retry periodically instead of scanning inventory every frame or caching a global full flag.
        nextCollectionAttempt = Time.time + Mathf.Max(0.05f, collectionRetryInterval);
        if (inventoryUI == null)
            inventoryUI = FindFirstObjectByType<InventoryUIController>(FindObjectsInactive.Include);
        if (inventoryUI == null ||
            !inventoryUI.GiveItem(item, InventorySlotType.Universal, out int given, count) || given <= 0)
            return;
        count -= given;
        // Grant once, then animate the feedback without risking another inventory transfer.
        collectionOrigin = transform.position;
        collectionElapsed = 0f;
        IsCollecting = true;
    }

    private void UpdateCollectionMovement()
    {
        if (SceneLoader.IsLoading || Time.timeScale <= 0f) return;
        if (player != null && player.isActiveAndEnabled)
        {
            collectionElapsed += Time.deltaTime;
            float t = Mathf.Clamp01(collectionElapsed / Mathf.Max(0.01f, collectionMoveDuration));
            transform.position = Vector3.Lerp(collectionOrigin, player.transform.position, t);
            if (t < 1f) return;
        }

        IsCollecting = false;
        if (count <= 0) gameObject.SetActive(false);
        else
        {
            // A partial stack stays where it dropped; only the collected portion flies away.
            transform.position = collectionOrigin;
        }
    }
}
