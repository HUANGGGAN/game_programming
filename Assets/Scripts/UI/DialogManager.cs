using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Keep active outside DialogPanel in Main. NPCs find this controller across scenes.</summary>
public class DialogManager : MonoBehaviour
{
    [SerializeField] private GameObject dialogPanel;
    [SerializeField] private TMP_Text whoText;
    [SerializeField] private TMP_Text contentText;
    [SerializeField] private TMP_Text hintText;
    [SerializeField] private Image dialogImage;
    [SerializeField] private string continueHint = "按下{Interact}繼續";
    private TutorialSO data;
    private NPCDialog.Dialog current;
    private System.Action completed;
    private bool recordProgress;
    private StateManager states;
    private int index, openedFrame;
    public TutorialSO Data
    {
        get
        {
            if (data == null) data = SceneLoader.Instance != null ? SceneLoader.Instance.GetTutorialData() :
                Tutorial.Instance != null ? Tutorial.Instance.Data : ScriptableObject.CreateInstance<TutorialSO>();
            return data;
        }
    }
    private void Awake()
    {
        ResolveUI();
        if (dialogPanel != null) dialogPanel.SetActive(false);
    }
    private void ResolveUI()
    {
        if (dialogPanel == null)
            foreach (Canvas canvas in FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                foreach (Transform child in canvas.GetComponentsInChildren<Transform>(true))
                    if (child.name == "DialogPanel") { dialogPanel = child.gameObject; break; }
        if (dialogPanel == null) return;
        if (whoText == null) whoText = dialogPanel.transform.Find("Who")?.GetComponent<TMP_Text>();
        if (contentText == null) contentText = dialogPanel.transform.Find("Content")?.GetComponent<TMP_Text>();
        if (hintText == null) hintText = dialogPanel.transform.Find("Hint")?.GetComponent<TMP_Text>();
        if (dialogImage == null) dialogImage = dialogPanel.transform.Find("Image")?.GetComponent<Image>();
    }
    public bool OpenRepeatable(System.Collections.Generic.List<NPCDialog.Line> lines)
        => Open(new NPCDialog.Dialog { id = 0, lines = lines }, recordRead: false);

    public bool Open(NPCDialog.Dialog dialog, System.Action onCompleted = null, bool recordRead = true)
    {
        if (current != null || dialog == null) return false;
        ResolveUI();
        if (dialogPanel == null || whoText == null || contentText == null || hintText == null ||
            dialog.lines == null || dialog.lines.Count == 0)
        {
            Debug.LogWarning("Assign DialogPanel's Who, Content, Hint and at least one dialog line.", this);
            return false;
        }
        states = StateManager.Instance;
        if (!states.RequestState(GameState.Dialog)) return false;
        current = dialog;
        completed = onCompleted;
        recordProgress = recordRead;
        index = 0;
        openedFrame = Time.frameCount;
        GameInput.Consume();
        Interactable.ClearSelection();
        dialogPanel.SetActive(true);
        Display();
        return true;
    }
    private void Display()
    {
        NPCDialog.Line line = current.lines[index];
        whoText.text = line?.who ?? string.Empty;
        contentText.text = line?.content ?? string.Empty;
        if (dialogImage != null)
        {
            dialogImage.sprite = line?.image;
            dialogImage.gameObject.SetActive(line?.image != null);
        }
        hintText.text = continueHint.Replace("{Interact}", GameInput.Label(GameBinding.Interact));
    }
    private void LateUpdate()
    {
        if (current == null || states == null || openedFrame == Time.frameCount) return;
        if (SceneLoader.IsLoading) { Close(); return; }
        if (states.CurrentState != GameState.Dialog) return;
        hintText.text = continueHint.Replace("{Interact}", GameInput.Label(GameBinding.Interact));
        if (GameInput.Pressed(GameBinding.Inventory) || GameInput.Pressed(GameBinding.Leave))
        {
            GameInput.Consume(); Close(); return;
        }
        if (!GameInput.Pressed(GameBinding.Interact)) return;
        GameInput.Consume();
        index++;
        if (index >= current.lines.Count)
        {
            if (recordProgress) Data.MarkDialogRead(current.id);
            System.Action callback = completed;
            // Restore gameplay before invoking actions such as starting a boss encounter.
            Close();
            callback?.Invoke();
        }
        else Display();
    }
    public void Close()
    {
        current = null;
        completed = null;
        recordProgress = false;
        if (dialogPanel != null) dialogPanel.SetActive(false);
        if (states != null) states.CloseState(GameState.Dialog);
    }
    private void OnDisable() => Close();
}
