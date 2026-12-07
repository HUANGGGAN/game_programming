using System.Collections.Generic;
using UnityEngine;

/// <summary>Repeatable sign text displayed through the shared dialog panel, without saved dialog progress.</summary>
public class SignBoard : Interactable
{
    [SerializeField] private string readHint = "按下{Interact}查看";
    [SerializeField] private List<NPCDialog.Line> lines = new List<NPCDialog.Line>();
    [SerializeField, Tooltip("Optional; automatically found across loaded scenes.")]
    private DialogManager dialogManager;

    public override bool HandlesOwnDialog => true;
    public override string GetHint() => FormatInteractionHint(readHint);

    public override bool TryInteract()
    {
        if (!IsInRange(InteractionPlayer) || SceneLoader.IsLoading) return false;
        StateManager states = StateManager.Instance;
        if (states == null || !states.IsGameplay) return false;
        if (dialogManager == null)
            dialogManager = FindFirstObjectByType<DialogManager>(FindObjectsInactive.Include);
        return dialogManager != null && dialogManager.isActiveAndEnabled && dialogManager.OpenRepeatable(lines);
    }
}
