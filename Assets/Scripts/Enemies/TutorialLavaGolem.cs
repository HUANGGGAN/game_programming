using UnityEngine;

/// <summary>Preserves LavaGolem behavior and completes a tutorial stage on death.</summary>
public class TutorialLavaGolem : LavaGolem
{
    [SerializeField, Min(1)] private int tutorialStageId = 12;

    protected override void Die()
    {
        base.Die();
        TutorialStagesManager.Instance?.Finish(tutorialStageId);
    }
}
