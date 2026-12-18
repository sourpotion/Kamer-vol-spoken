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
        // A curved ray can clear a leaf or hit the floor through a gap.
        // Check the body path independently of the ray and landing volume.
        if (player)
        {
            var start = player.transform.TransformPoint(player.center);
            var path = (upper + lower) * .5f - start;
            // A sphere cast alone misses a leaf when starting in contact with it.
            if (Physics.Linecast(start, start + path, obstacles, QueryTriggerInteraction.Ignore) ||
                Physics.SphereCast(start, player.radius, path.normalized, out _, path.magnitude,
                obstacles, QueryTriggerInteraction.Ignore)) return false;
        }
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
        if (!EndingArea.IsDestination(hit.point + Vector3.up * (player ? player.height * .5f : .85f)))
            session.BeginTeleportFade();
        return true;
    }
}
