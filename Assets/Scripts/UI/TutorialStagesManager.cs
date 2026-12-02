using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>Non-pausing objectives for the Tutorial scene. Other objects call Request/Finish.</summary>
public class TutorialStagesManager : MonoBehaviour
{
    [Serializable]
    public class Stage
    {
        [Min(0)] public int id;
        public string title;
        [TextArea] public string content;
        public Sprite image;
        public UnityEvent onRequest = new UnityEvent();
    }

    [Serializable]
    public class StageItem
    {
        public int id;
        public InventorySlotData item = new InventorySlotData();
    }
    [SerializeField] private List<StageItem> stageItems = new List<StageItem>();

    public static TutorialStagesManager Instance { get; private set; }
    [SerializeField] private TutorialSO tutorialData;
    [SerializeField] private List<Stage> stages = CreateDefaultStages();

    private static List<Stage> CreateDefaultStages() => new List<Stage>
    {
        new Stage { id = 0, title = "All done", content = "You may return to main menu and start a new game." },
        new Stage { id = 1, title = "Movement", content = "Try moving around with WASD (You can configure key bindings in pause menu)" },
        new Stage { id = 2, title = "Pickup an Item", content = "Pickup an item by pressing {Interact}" },
        new Stage { id = 3, title = "Equip", content = "Equip your weapon by pressing {Weapon1} / {Weapon2} / {Weapon3} or scrolling." },
        new Stage { id = 4, title = "Kill the slime", content = "Left click to attack." },
        new Stage { id = 5, title = "Open the chest", content = "Open the chest by pressing {Interact}, you can still move around while opening the chest." },
        new Stage { id = 6, title = "Reload", content = "Press {Reload} to reload." },
        new Stage { id = 7, title = "Kill the wolf", content = "Test your new gun, some weapons consume your MP." },
        new Stage { id = 8, title = "Potion", content = "Open your inventory by pressing {Inventory}, drag the potion to the hotbar. Use the potion by pressing {Consumable1} / {Consumable2} / {Consumable3}." },
        new Stage { id = 9, title = "Weakness", content = "Enemies have weaknesses, try both weapons on this slime." },
        new Stage { id = 10, title = "Merchant", content = "You can buy items or salvage weapons from the merchant. Try salvaging those wooden clubs and get a new weapon." },
        new Stage { id = 11, title = "Attack Mode", content = "Some weapons have multiple attack modes, switch them by pressing {ChangeAttackMode}." },
        new Stage { id = 12, title = "Finish the lava guard", content = "Use anything you learned!" }
    };
    [Header("UI (automatically found in Main if unassigned)")]
    [SerializeField] private RectTransform panel;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text contentText;
    [SerializeField] private Image tutorialImage;
    [SerializeField] private GameObject doneText;
    [Header("Animation (anchored Y, canvas units)")]
    [SerializeField] private float hiddenY = -300f;
    [SerializeField] private float shownY = 20f;
    [SerializeField] private float completionY = -20f;
    [SerializeField, Min(1f)] private float slideSpeed = 400f;
    [SerializeField, Min(0f)] private float completionDelay = 2f;

    private readonly Queue<int> pending = new Queue<int>();
    private readonly HashSet<int> queued = new HashSet<int>();
    private readonly HashSet<int> finished = new HashSet<int>();
    private int currentId = -1;
    private bool ready;
    private bool detecting;
    private int previousSibling;
    private bool capturedSibling;
    private InventoryUIController inventoryUI;
    public int CurrentStageId => currentId;

    private void Awake()
    {
        if (Instance != null && Instance != this) { enabled = false; return; }
        Instance = this;
        AddMissingStages();
    }

    private void OnValidate() => AddMissingStages();

    [ContextMenu("Add Missing Tutorial Stages")]
    private void AddMissingStages()
    {
        // Populate existing scene components without replacing their custom text/events.
        if (stages == null) stages = new List<Stage>();
        foreach (Stage stage in CreateDefaultStages())
            if (FindStage(stage.id) == null) stages.Add(stage);
    }

    private IEnumerator Start()
    {
        // Main and Tutorial are loaded additively, so their initialization order can differ.
        while (!ResolveUI() || SceneLoader.IsLoading) yield return null;
        if (SceneLoader.Instance != null) tutorialData = SceneLoader.Instance.GetTutorialData(tutorialData);
        else if (tutorialData == null && Tutorial.Instance != null) tutorialData = Tutorial.Instance.Data;
        if (tutorialData == null) tutorialData = ScriptableObject.CreateInstance<TutorialSO>();
        panel.gameObject.SetActive(false);
        SetY(hiddenY);
        ready = true;
        RequestNext();
        while (true)
        {
            if (pending.Count == 0) { yield return null; continue; }
            int id = pending.Dequeue();
            queued.Remove(id);
            Stage stage = FindStage(id);
            if (stage == null || (id > 0 && tutorialData.HasFinishedStage(id))) continue;
            currentId = id;
            titleText.text = stage.title ?? string.Empty;
            contentText.text = FormatContent(stage.content);
            titleText.gameObject.SetActive(true);
            contentText.gameObject.SetActive(true);
            if (tutorialImage != null)
            {
                tutorialImage.sprite = stage.image;
                tutorialImage.gameObject.SetActive(stage.image != null);
            }
            doneText.SetActive(false);
            SetY(hiddenY);
            SetCompletionSorting(false);
            panel.gameObject.SetActive(true);
            PrepareStage(id);
            stage.onRequest?.Invoke();
            yield return Slide(shownY);
            detecting = true;
            while (!finished.Contains(id))
            {
                if (TutorialStageConditions.IsComplete(id, this, ref inventoryUI)) Finish(id);
                yield return null;
            }
            detecting = false;
            SetCompletionSorting(true);
            // Only DoneText remains visible while confirming completion.
            foreach (Transform child in panel) child.gameObject.SetActive(child.gameObject == doneText);
            float elapsed = 0f;
            while (elapsed < completionDelay) { elapsed += Time.unscaledDeltaTime; yield return null; }
            SetY(completionY);
            yield return Slide(hiddenY);
            panel.gameObject.SetActive(false);
            SetCompletionSorting(false);
            tutorialData.FinishStage(id);
            finished.Remove(id);
            currentId = -1;
            RequestNext();
        }
    }

    public void Request(int id)
    {
        if (id < 0 || FindStage(id) == null || currentId == id || queued.Contains(id) ||
            (tutorialData != null && id > 0 && tutorialData.HasFinishedStage(id))) return;
        queued.Add(id);
        pending.Enqueue(id);
    }

    public bool IsStageActive(int id) => detecting && currentId == id && !finished.Contains(id);

    public void Finish(int id)
    {
        // Completion is saved only after the confirmation animation. ID 0 is a persistent reminder.
        if (id > 0 && FindStage(id) != null && IsStageActive(id)) finished.Add(id);
    }

    private void RequestNext()
    {
        int next = int.MaxValue;
        foreach (Stage stage in stages)
            if (stage != null && stage.id > 0 && !tutorialData.HasFinishedStage(stage.id)) next = Mathf.Min(next, stage.id);
        Request(next == int.MaxValue ? 0 : next);
    }

    private Stage FindStage(int id) => stages.Find(stage => stage != null && stage.id == id);
    private static string FormatContent(string value)
    {
        string text = value ?? string.Empty;
        foreach (GameBinding binding in Enum.GetValues(typeof(GameBinding)))
            text = text.Replace("{" + binding + "}", GameInput.Label(binding));
        return text;
    }

    public ItemSO GetStageItem(int id) => stageItems.Find(entry => entry != null && entry.id == id)?.item?.item;

    public void EnsureItem(int id)
    {
        GameDataManager data = GameDataManager.Instance;
        StageItem entry = stageItems.Find(value => value != null && value.id == id);
        if (data == null || data.ActiveLevel != GameplayLevel.Tutorial || entry?.item?.item == null) return;
        if (data.Inventory.GetItemCount(entry.item.item) > 0) return;
        data.Inventory.TryGiveItemInstance(entry.item);
        RefreshInventory();
    }

    private void PrepareStage(int id)
    {
        GameDataManager data = GameDataManager.Instance;
        if (data == null || data.ActiveLevel != GameplayLevel.Tutorial) return;
        switch (id)
        {
            case 3: case 4: EnsureItem(3); break;
            case 6: case 7: EnsureItem(6); break;
            case 8:
                data.Player.ApplyDamage(data.Player.currentHealth);
                data.Player.Heal(Mathf.Max(0f, data.Player.maxHealth - 20f));
                data.Player.UseMP(data.Player.currentMP);
                data.Player.RestoreMP(Mathf.Max(0, data.Player.maxMP - 30));
                EnsureItem(8); EnsureItem(9); break;
            case 9:
                data.Inventory.Clear(); EnsureItem(10); EnsureItem(11); break;
            case 10:
                data.Inventory.Clear(); EnsureItem(12); data.Player.SetMoney(200); break;
            case 11: EnsureItem(13); break;
        }
        RefreshInventory();
    }

    private void RefreshInventory()
    {
        if (inventoryUI == null) inventoryUI = FindFirstObjectByType<InventoryUIController>(FindObjectsInactive.Include);
        inventoryUI?.RefreshUI();
        Player player = FindFirstObjectByType<Player>();
        player?.UpdatePlayerBarsFromData();
    }

    private void SetCompletionSorting(bool showingDone)
    {
        if (panel == null) return;
        if (!capturedSibling)
        {
            previousSibling = panel.GetSiblingIndex();
            capturedSibling = true;
            // A Canvas left from the previous implementation must follow hierarchy order too.
            Canvas panelCanvas = panel.GetComponent<Canvas>();
            if (panelCanvas != null) panelCanvas.overrideSorting = false;
        }
        if (showingDone) panel.SetAsLastSibling();
        else panel.SetAsFirstSibling();
    }

    private void RestorePanelSorting()
    {
        if (capturedSibling && panel != null) panel.SetSiblingIndex(previousSibling);
    }
    private void SetY(float y)
    {
        Vector2 position = panel.anchoredPosition;
        position.y = y;
        panel.anchoredPosition = position;
    }
    private IEnumerator Slide(float y)
    {
        while (!Mathf.Approximately(panel.anchoredPosition.y, y))
        {
            SetY(Mathf.MoveTowards(panel.anchoredPosition.y, y, Mathf.Max(1f, slideSpeed) * Time.unscaledDeltaTime));
            yield return null;
        }
    }

    private bool ResolveUI()
    {
        if (panel == null)
            foreach (Canvas canvas in FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (canvas.gameObject.scene.name != "Main") continue;
                foreach (RectTransform child in canvas.GetComponentsInChildren<RectTransform>(true))
                    if (child.name == "TopTutorialPanel") { panel = child; break; }
                if (panel != null) break;
            }
        if (panel == null) return false;
        if (titleText == null) titleText = panel.Find("TutorialTitle")?.GetComponent<TMP_Text>();
        if (contentText == null) contentText = panel.Find("TutorialContent")?.GetComponent<TMP_Text>();
        if (tutorialImage == null) tutorialImage = panel.Find("TutorialImage")?.GetComponent<Image>();
        if (doneText == null) doneText = panel.Find("DoneText")?.gameObject;
        return titleText != null && contentText != null && doneText != null;
    }

    private void OnDestroy()
    {
        RestorePanelSorting();
        if (ready && panel != null) panel.gameObject.SetActive(false);
        if (Instance == this) Instance = null;
    }
}
