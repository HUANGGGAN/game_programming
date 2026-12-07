using UnityEngine;

public class ApeBossBanana : Interactable
{
    [SerializeField] private BossManager bossManager;
    [SerializeField] private string hint = "?";
    [SerializeField] private NPCDialog.Dialog entranceDialog = new NPCDialog.Dialog { id = 2 };
    private DialogManager dialogManager;
    private bool available = true;
    public override bool HandlesOwnDialog => true;
    public override string GetHint() => available ? hint : string.Empty;
    public void Initialize(BossManager manager) => bossManager = manager;
    public void SetAvailable(bool value)
    {
        available = value;
        enabled = value;
    }
    public override bool TryInteract()
    {
        if (!available || bossManager == null || !IsInRange(InteractionPlayer)) return false;
        if (bossManager.State != BossManager.EncounterState.Sleeping) return false;
        if (dialogManager == null)
            dialogManager = FindFirstObjectByType<DialogManager>(FindObjectsInactive.Include);
        if (dialogManager == null)
        {
            Debug.LogWarning("The banana needs an active DialogManager in Main.", this);
            return false;
        }
        return dialogManager.Open(entranceDialog, OnDialogCompleted);
    }

    private void OnDialogCompleted()
    {
        if (this == null || !isActiveAndEnabled || !available || bossManager == null || SceneLoader.IsLoading) return;
        bossManager.ActivateEncounter();
    }
}
