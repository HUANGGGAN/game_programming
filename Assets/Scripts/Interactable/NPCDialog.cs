using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Interactable))]
public class NPCDialog : MonoBehaviour
{
    [Serializable] public class Line
    {
        public string who;
        [TextArea] public string content;
        public Sprite image;
    }
    [Serializable] public class Dialog { [Min(1)] public int id = 1; public List<Line> lines = new List<Line>(); }
    [SerializeField] private List<Dialog> dialogs = new List<Dialog>();
    [SerializeField] private bool enableMerchantDialog1OnStart = true;
    [SerializeField] private Sprite questionMark;
    [SerializeField] private Vector3 questionOffset = new Vector3(0f, 1f, 0f);
    [SerializeField, Min(0.01f)] private float questionScale = 1f;
    private GameObject question;
    private Interactable interactable;
    private DialogManager manager;
    private bool IsMainGame => GameDataManager.Instance != null && GameDataManager.Instance.ActiveLevel == GameplayLevel.MainGame;
    private IEnumerator Start()
    {
        interactable = GetComponent<Interactable>();
        while (SceneLoader.IsLoading) yield return null;
        if (enableMerchantDialog1OnStart && GetComponent<Merchant>() != null && IsMainGame) EnableDialog(1);
    }
    private DialogManager Manager
    {
        get
        {
            if (manager == null) manager = FindFirstObjectByType<DialogManager>(FindObjectsInactive.Include);
            return manager;
        }
    }
    public void EnableDialog(int id)
    {
        if (IsMainGame && Manager != null && id > 0) Manager.Data.EnableDialog(id);
    }
    private Dialog Pending()
    {
        if (!IsMainGame || Manager == null) return null;
        Dialog next = null;
        foreach (Dialog dialog in dialogs)
            if (dialog != null && dialog.id > 0 && Manager.Data.IsDialogPending(dialog.id) &&
                (next == null || dialog.id < next.id)) next = dialog;
        return next;
    }
    // True means a pending dialog owns the interaction, even if the UI was misconfigured.
    public bool TryOpenPending()
    {
        Dialog next = Pending();
        if (next == null) return false;
        Manager.Open(next);
        return true;
    }
    private void LateUpdate()
    {
        if (interactable == null) interactable = GetComponent<Interactable>();
        bool visible = Pending() != null && !interactable.IsShowingHint && !SceneLoader.IsLoading &&
            StateManager.Instance.IsGameplay && questionMark != null;
        if (visible && question == null)
        {
            question = new GameObject("Dialog Question Mark");
            question.transform.SetParent(transform, false);
            SpriteRenderer image = question.AddComponent<SpriteRenderer>();
            image.sprite = questionMark;
            image.sortingOrder = short.MaxValue;
        }
        if (question == null) return;
        question.SetActive(visible);
        question.transform.position = transform.position + questionOffset;
        question.transform.localScale = Vector3.one * questionScale;
    }
    private void OnDisable() { if (question != null) question.SetActive(false); }
}
