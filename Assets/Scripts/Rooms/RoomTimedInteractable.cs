using UnityEngine;

public abstract class RoomTimedInteractable : Interactable
{
    [SerializeField, Min(0f)] private float interactionTime = 2f;
    [SerializeField] private GameObject progressBarPrefab;
    [SerializeField] private Vector3 barOffset = new Vector3(0, 1, 0);
    [SerializeField, Min(0.01f)] private float progressBarScale = 1f;
    private ProgressBar bar;
    private Transform actor;
    private float elapsed;
    private bool working;
    protected bool externalProgress;
    protected float InteractionTime => interactionTime;
    protected void SetExternalProgress(float value) { if (bar != null) bar.SetProgress(value); }
    protected void FinishExternalProgress() { externalProgress = false; Cancel(); }
    protected virtual bool Allowed => RoomModeManager.IsRoomMode;
    public override bool TryInteract()
    {
        if (working || !Allowed || !IsInRange(InteractionPlayer) || !StateManager.Instance.IsGameplay) return false;
        actor = InteractionPlayer; elapsed = 0f; working = true;
        GameObject template = progressBarPrefab != null ? progressBarPrefab : RoomModeManager.Instance != null ? RoomModeManager.Instance.ProgressBarPrefab : null;
        if (bar == null && template != null)
        {
            var root = new GameObject("Room Progress Canvas", typeof(RectTransform), typeof(Canvas));
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, gameObject.scene);
            root.transform.SetParent(transform, false);
            root.transform.localPosition = barOffset;
            root.transform.localRotation = Quaternion.identity;
            root.transform.localScale = Vector3.one * (0.01f * progressBarScale);
            var canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.WorldSpace; canvas.sortingOrder = short.MaxValue;
            GameObject visual = Instantiate(template, root.transform, false);
            // The canvas supplies the offset and scale; discard the prefab's authored transform.
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = Vector3.one;
            bar = visual.GetComponent<ProgressBar>();
            if (bar == null) bar = visual.AddComponent<ProgressBar>();
        }
        if (bar != null) { bar.SetProgress(0); bar.SetVisible(true); }
        return true;
    }
    protected virtual void Update()
    {
        if (!working || externalProgress) return;
        if (!Allowed || actor == null || !IsInRange(actor) || actor.GetComponentInParent<Player>().IsDying || !StateManager.Instance.IsGameplay)
        { Cancel(); return; }
        elapsed += Time.deltaTime;
        if (bar != null) bar.SetProgress(interactionTime <= 0 ? 1 : elapsed / interactionTime);
        if (elapsed < interactionTime) return;
        Cancel(); Complete();
    }
    private void Cancel() { working = false; if (bar != null) bar.SetVisible(false); }
    protected override void OnDisable() { Cancel(); base.OnDisable(); }
    protected abstract void Complete();
}
