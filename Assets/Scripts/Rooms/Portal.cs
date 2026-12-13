using UnityEngine;

public class Portal : RoomTimedInteractable
{
    public RoomController destination;
    public Transform arrival;
    public RoomController Source { get; set; }
    [SerializeField, HideInInspector] private SpriteRenderer arrow; // Hide the old per-portal arrow.
    [Header("Idle Animation")]
    [SerializeField] private SpriteRenderer portalImage;
    [SerializeField, Range(0, 3), Tooltip("Index into RoomModeManager's four Portal Animations.")]
    private int portalKind;
    private float animationElapsed;
    public bool ShowSharedArrow => isActiveAndEnabled && IsShowingHint && Allowed;
    [SerializeField, TextArea] private string teleportHint = "按下 {Interact} 傳送";
    protected override bool Allowed => base.Allowed && destination != null && Source != null && Source.State == RoomState.Discovered;
    public override string GetHint() => FormatInteractionHint(teleportHint);
    protected override void Update()
    {
        base.Update();
        animationElapsed += Time.deltaTime;
        if (portalImage == null) portalImage = GetComponent<SpriteRenderer>();
        if (portalImage != null && RoomModeManager.Instance != null)
        {
            Sprite frame = RoomModeManager.Instance.GetPortalFrame(portalKind, animationElapsed);
            if (frame != null) portalImage.sprite = frame;
        }
    }
    protected override void OnEnable()
    {
        base.OnEnable();
        animationElapsed = 0f;
        if (arrow != null) arrow.gameObject.SetActive(false);
    }
    public override bool TryInteract()
    {
        if (!base.TryInteract() || RoomModeManager.Instance == null) return false;
        externalProgress = true;
        RoomModeManager.Instance.Travel(destination, arrival, InteractionTime, SetExternalProgress, FinishExternalProgress,
            () => isActiveAndEnabled && Allowed && IsInRange(InteractionPlayer));
        return true;
    }
    protected override void Complete() => RoomModeManager.Instance?.Travel(destination, arrival);
}
