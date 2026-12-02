using UnityEngine;

/// <summary>Enable this scene object from a stage's On Request event.</summary>
public class TutorialPickableItem : PickableItem
{
    [SerializeField, Min(1)] private int stageId = 2;

    public override bool TryInteract()
    {
        if (!base.TryInteract()) return false;
        TutorialStagesManager.Instance?.Finish(stageId);
        return true;
    }
}
