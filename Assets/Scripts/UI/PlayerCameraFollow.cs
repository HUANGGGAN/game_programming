using Unity.Cinemachine;
using UnityEngine;

/// <summary>Movement look-ahead on the existing player tracking target, preserving warp notifications.</summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(CinemachineCamera), typeof(CinemachineFollow))]
public sealed class PlayerCameraFollow : CinemachineExtension
{
    [SerializeField, Min(0f)] private float predictionTime = 0.3f;
    [SerializeField, Min(0f)] private float maxLookAheadDistance = 1.5f;
    [SerializeField, Min(0.01f)] private float lookAheadSmoothTime = 0.2f;
    [SerializeField] private Vector2 followDamping = new Vector2(0.25f, 0.25f);

    private CinemachineFollow follow;
    private Transform trackingTarget;
    private Player player;
    private Vector3 originalOffset;
    private Vector3 originalDamping;
    private Vector2 offset, offsetVelocity;

    protected override void Awake()
    {
        follow = GetComponent<CinemachineFollow>();
        originalOffset = follow.FollowOffset;
        originalDamping = follow.TrackerSettings.PositionDamping;
        base.Awake();
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        GameOptions.Changed += ApplyOptions;
        ApplyOptions();
    }

    private void ApplyOptions()
    {
        if (follow == null) return;
        Vector3 damping = originalDamping;
        damping.x = GameOptions.FixedCamera ? 0f : Mathf.Max(0f, followDamping.x);
        damping.y = GameOptions.FixedCamera ? 0f : Mathf.Max(0f, followDamping.y);
        follow.TrackerSettings.PositionDamping = damping;
        if (GameOptions.FixedCamera)
        {
            ResetLookAhead();
            if (ComponentOwner != null) ComponentOwner.PreviousStateIsValid = false;
        }
    }

    public override void PrePipelineMutateCameraStateCallback(
        CinemachineVirtualCameraBase vcam, ref CameraState state, float deltaTime)
    {
        if (!Application.isPlaying || follow == null) return;
        if (trackingTarget != vcam.Follow)
        {
            trackingTarget = vcam.Follow;
            player = trackingTarget != null ? trackingTarget.GetComponentInParent<Player>() : null;
            ResetLookAhead();
        }
        if (deltaTime < 0f) { ResetLookAhead(); return; }
        if (GameOptions.FixedCamera) { ResetLookAhead(); return; }
        if (deltaTime <= 0f || Time.timeScale <= 0f || SceneLoader.IsLoading) return;

        Vector3 damping = originalDamping;
        damping.x = Mathf.Max(0f, followDamping.x);
        damping.y = Mathf.Max(0f, followDamping.y);
        follow.TrackerSettings.PositionDamping = damping;

        Vector2 movement = player != null && !player.IsDying && !player.IsMovementLocked
            ? player.CameraMovementVelocity : Vector2.zero;
        if (movement.sqrMagnitude > 0.0025f)
        {
            Vector2 desired = Vector2.ClampMagnitude(movement * predictionTime, maxLookAheadDistance);
            offset = Vector2.SmoothDamp(offset, desired, ref offsetVelocity,
                Mathf.Max(0.01f, lookAheadSmoothTime), Mathf.Infinity, deltaTime);
        }
        else
        {
            // Keep the last viewing offset when movement stops.
            offsetVelocity = Vector2.zero;
        }
        follow.FollowOffset = originalOffset + (Vector3)offset;
    }

    public override void OnTargetObjectWarped(
        CinemachineVirtualCameraBase vcam, Transform target, Vector3 positionDelta)
    {
        if (target == vcam.Follow) ResetLookAhead();
    }

    private void ResetLookAhead()
    {
        offset = offsetVelocity = Vector2.zero;
        if (follow != null) follow.FollowOffset = originalOffset;
    }

    private void OnDisable()
    {
        GameOptions.Changed -= ApplyOptions;
        ResetLookAhead();
        if (follow != null) follow.TrackerSettings.PositionDamping = originalDamping;
    }
}
