using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Connect BeginMonitoring to the movement stage's On Request event.</summary>
public class TutorialMovementObjective : MonoBehaviour
{
    [SerializeField, Min(1)] private int stageId = 1;
    [SerializeField, Min(0.01f)] private float requiredDistance = 3f;
    private Coroutine monitoring;

    public void BeginMonitoring()
    {
        if (monitoring != null) StopCoroutine(monitoring);
        monitoring = StartCoroutine(MonitorMovement());
    }

    private IEnumerator MonitorMovement()
    {
        Player player = null;
        while (player == null)
        {
            player = FindFirstObjectByType<Player>();
            if (player == null) yield return null;
        }
        while (TutorialStagesManager.Instance != null &&
               TutorialStagesManager.Instance.CurrentStageId == stageId &&
               !TutorialStagesManager.Instance.IsStageActive(stageId)) yield return null;
        float travelled = 0f;
        Vector2 previous = player.transform.position;
        while (player != null && TutorialStagesManager.Instance != null &&
               TutorialStagesManager.Instance.IsStageActive(stageId))
        {
            yield return new WaitForFixedUpdate();
            if (player == null) break;
            Vector2 position = player.transform.position;
            float distance = Vector2.Distance(previous, position);
            previous = position;
            // Require movement input and actual travel: pressing into a wall does not count.
            // Ignore teleport jumps and movement while a menu pauses gameplay.
            Keyboard keyboard = Keyboard.current;
            bool arrowHeld = keyboard != null &&
                (keyboard.upArrowKey.isPressed || keyboard.downArrowKey.isPressed ||
                 keyboard.leftArrowKey.isPressed || keyboard.rightArrowKey.isPressed);
            if (SceneLoader.IsLoading || Time.timeScale == 0f || distance > 1f ||
                !(GameInput.Held(GameBinding.Up) || GameInput.Held(GameBinding.Down) ||
                  GameInput.Held(GameBinding.Left) || GameInput.Held(GameBinding.Right) || arrowHeld)) continue;
            travelled += distance;
            if (travelled < Mathf.Max(0.01f, requiredDistance)) continue;
            TutorialStagesManager.Instance.Finish(stageId);
            break;
        }
        monitoring = null;
    }

    private void OnDisable()
    {
        if (monitoring != null) StopCoroutine(monitoring);
        monitoring = null;
    }
}
