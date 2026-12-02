using UnityEngine;

/// <summary>Preserves Wolf behavior and completes a tutorial stage on death.</summary>
public class TutorialWolf : Wolf
{
    [SerializeField, Min(1)] private int tutorialStageId = 7;

    protected override void Die()
    {
        base.Die();
        TutorialStagesManager.Instance?.Finish(tutorialStageId);
    }
}
