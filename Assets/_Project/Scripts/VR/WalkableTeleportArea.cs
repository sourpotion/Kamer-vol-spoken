using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

public sealed class WalkableTeleportArea : TeleportationArea
{
    public LayerMask obstacles = 1;
    [SerializeField, Min(.05f)] float minimumRadius = .25f;
    public CharacterController player;
    public GameSessionManager session;

    bool IsClear(RaycastHit hit)
    {
        if (!session || !session.teleport.isActiveAndEnabled || hit.normal.y < .85f) return false;
        float radius = player ? Mathf.Max(minimumRadius, player.radius) : minimumRadius;
        float height = Mathf.Max(2 * radius, player ? player.height : 1.8f);
        var lower = hit.point + Vector3.up * (radius + .02f);
        var upper = hit.point + Vector3.up * (height - radius + .02f);
        return !Physics.CheckCapsule(lower, upper, radius, obstacles, QueryTriggerInteraction.Ignore);
    }

    public override bool IsHoverableBy(IXRHoverInteractor interactor)
    {
        return base.IsHoverableBy(interactor) && interactor is XRRayInteractor ray &&
            ray.TryGetCurrent3DRaycastHit(out var hit) && IsClear(hit);
    }

    protected override bool GenerateTeleportRequest(IXRInteractor interactor, RaycastHit hit, ref TeleportRequest request)
    {
        if (!IsClear(hit) || !base.GenerateTeleportRequest(interactor, hit, ref request)) return false;
        session.BeginTeleportFade();
        return true;
    }
}