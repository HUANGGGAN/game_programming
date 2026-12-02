using UnityEngine;

/// <summary>An enemy used for tutorial objectives instead of the standard EnemyChase component.</summary>
public class TutorialEnemy : EnemyChase
{
    [SerializeField, Min(1)] private int tutorialStageId = 4;

    protected override void Die()
    {
        base.Die();
        TutorialStagesManager.Instance?.Finish(tutorialStageId);
    }
}
