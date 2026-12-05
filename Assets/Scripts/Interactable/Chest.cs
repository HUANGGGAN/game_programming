using UnityEngine;
using UnityEngine.UI;
//using AnnulusGames.UnityProgressBar;

public class Chest : Interactable
{
    [SerializeField, Tooltip("Globally unique ID for a map chest under MapObjectsRoot.")]
    private string chestID;
    public string ChestID => chestID;
    public bool IsOpened => completed;
    private MapObjectLoadManager progressManager;
    private bool restoredMapState;

    public void RestoreMapState(MapObjectLoadManager manager)
    {
        progressManager = manager;
        if (!manager.TryGetChest(chestID, out MapObjectLoadManager.ChestProgress saved)) return;
        restoredMapState = true;
        if (saved == MapObjectLoadManager.ChestProgress.Opened)
        {
            completed = true;
            gameObject.SetActive(false);
            return;
        }
        // An interrupted opening resumes as Closed, without consuming another key.
        state = saved == MapObjectLoadManager.ChestProgress.Locked ? ChestState.Locked : ChestState.Closed;
    }

    private void SaveMapProgress(MapObjectLoadManager.ChestProgress progress)
    {
        if (progressManager != null) progressManager.SaveChest(chestID, progress);
    }

    public enum ChestState { Locked, Closed, Opening }

    [SerializeField] private ItemSO requiredKey;
    [SerializeField, Min(0f)] private float openTime = 2f;
    [SerializeField] private PickableItem itemPrefab;
    [SerializeField, Tooltip("Item given by this chest. If unassigned, uses the pickup prefab's item.")]
    private ItemSO item;
    [Header("Random Item")]
    [SerializeField] private bool isRandom;
    [SerializeField] private ItemDatabaseSO itemDatabase;
    [SerializeField] private System.Collections.Generic.List<ItemDropChance> itemDrops = new System.Collections.Generic.List<ItemDropChance>();
    [SerializeField] private System.Collections.Generic.List<ItemCategoryDropChance> categoryDrops = new System.Collections.Generic.List<ItemCategoryDropChance>();
    [Header("UI")]
    [SerializeField] private InventoryUIController inventoryUI;
    [SerializeField] private GameObject progressBarPrefab;
    [SerializeField] private Vector3 progressBarOffset = new Vector3(0f, 0.8f, 0f);
    [SerializeField, Min(0f)] private float progressBarScale = 1f;

    private ChestState state;
    private Transform openingPlayer;
    private float elapsedOpenTime;
    private ProgressBar progressBar;
    private bool completed;

    public ChestState State => state;

    private void Awake()
    {
        if (restoredMapState) return;
        state = requiredKey != null ? ChestState.Locked : ChestState.Closed;
    }

    private void ResolveInventory()
    {
        if (inventoryUI == null)
            inventoryUI = FindFirstObjectByType<InventoryUIController>(FindObjectsInactive.Include);
    }

    private int KeyCount()
    {
        ResolveInventory();
        return inventoryUI != null ? inventoryUI.GetItemCount(requiredKey) : 0;
    }

    [Header("Hint Text")]
    [SerializeField, TextArea] private string lockedHint = "需要 {ItemName} 才能開啟（{KeyCount}/1）";
    [SerializeField, TextArea] private string openHint = "按下 {Interact} 開啟寶箱";

    public override string GetHint()
    {
        if (state == ChestState.Opening)
            return string.Empty;
        if (state == ChestState.Locked)
            return FormatInteractionHint(lockedHint).Replace("{ItemName}", requiredKey.itemName).Replace("{KeyCount}", KeyCount().ToString());
        return FormatInteractionHint(openHint);
    }

    public override Color GetHintColor()
    {
        return state == ChestState.Locked ? (KeyCount() > 0 ? Color.green : Color.red) : Color.white;
    }

    public override bool TryInteract()
    {
        if (completed || state == ChestState.Opening || !IsInRange(InteractionPlayer) || itemPrefab == null)
            return false;
        if (isRandom && itemDatabase == null)
            return false;

        if (state == ChestState.Locked)
        {
            ResolveInventory();
            if (inventoryUI == null || !inventoryUI.RemoveItemAmount(requiredKey, 1))
                return false;
            state = ChestState.Closed;
            SaveMapProgress(MapObjectLoadManager.ChestProgress.Closed);
        }

        openingPlayer = InteractionPlayer;
        elapsedOpenTime = 0f;
        state = ChestState.Opening;
        EnsureProgressBar();
        if (progressBar != null)
        {
            progressBar.SetProgress(0f);
            progressBar.SetVisible(true);
        }
        if (openTime <= 0f)
            CompleteOpening();
        return true;
    }

    private void Update()
    {
        if (state != ChestState.Opening || completed)
            return;

        if (openingPlayer == null || !openingPlayer.gameObject.activeInHierarchy || !IsInRange(openingPlayer))
        {
            CancelOpening();
            return;
        }

        elapsedOpenTime += Time.deltaTime;
        if (progressBar != null)
            progressBar.SetProgress(openTime <= 0f ? 1f : elapsedOpenTime / openTime);
        if (elapsedOpenTime >= openTime)
            CompleteOpening();
    }

    private void EnsureProgressBar()
    {
        if (progressBar != null || progressBarPrefab == null)
            return;

        GameObject canvasObject = new GameObject("Chest Progress Canvas", typeof(RectTransform), typeof(Canvas));
        canvasObject.transform.SetParent(transform, false);
        canvasObject.transform.localPosition = progressBarOffset;
        canvasObject.transform.localRotation = Quaternion.identity;
        canvasObject.transform.localScale = Vector3.one * (0.01f * progressBarScale);
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = short.MaxValue;
        GameObject visual = Instantiate(progressBarPrefab, canvasObject.transform, false);
        visual.transform.localPosition = Vector3.zero;
        visual.transform.localRotation = Quaternion.identity;
        visual.transform.localScale = Vector3.one;
        progressBar = visual.GetComponent<ProgressBar>();
        if (progressBar == null)
            progressBar = visual.AddComponent<ProgressBar>();
    }

    private void CancelOpening()
    {
        state = ChestState.Closed;
        openingPlayer = null;
        elapsedOpenTime = 0f;
        if (progressBar != null)
            progressBar.SetVisible(false);
    }

    protected override void OnDisable()
    {
        if (state == ChestState.Opening)
            CancelOpening();
        base.OnDisable();
    }

    private void CompleteOpening()
    {
        if (completed)
            return;

        completed = true;
        SaveMapProgress(MapObjectLoadManager.ChestProgress.Opened);
        int dropCount = 1;
        ItemSO selectedItem = isRandom
            ? itemDatabase.GetRandomDrop(itemDrops, categoryDrops, out dropCount) : item;
        if (!isRandom || selectedItem != null)
        {
            PickableItem spawnedItem = Instantiate(itemPrefab, transform.position, Quaternion.identity);
            if (isRandom)
                spawnedItem.SetItem(selectedItem, dropCount);
            else if (selectedItem != null)
                spawnedItem.SetItem(selectedItem);
            spawnedItem.gameObject.SetActive(true);
        }
        OnOpened(openingPlayer != null ? openingPlayer.GetComponentInParent<Player>() : null);
        gameObject.SetActive(false);
        Destroy(gameObject);
    }

    protected virtual void OnOpened(Player player) { }
}
