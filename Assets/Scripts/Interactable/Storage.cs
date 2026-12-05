using UnityEngine;

public class Storage : Interactable
{
    [SerializeField] private StorageManager storageManager;

    [SerializeField, TextArea] private string storageHint = "按下 {Interact} 開啟儲物箱";

    public override string GetHint() => FormatInteractionHint(storageHint);

    public override bool TryInteract()
    {
        if (!IsInRange(InteractionPlayer) || StateManager.Instance.CurrentState != GameState.Playing)
            return false;
        if (storageManager == null)
            storageManager = FindFirstObjectByType<StorageManager>(FindObjectsInactive.Include);
        if (storageManager == null)
            return false;
        bool opened = storageManager.Open();
        if (opened) Interactable.ClearSelection();
        return opened;
    }
}
