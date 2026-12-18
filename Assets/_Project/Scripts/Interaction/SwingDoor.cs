using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

[RequireComponent(typeof(Rigidbody))]
public sealed class SwingDoor : XRSimpleInteractable
{
    public BoxCollider leaf;
    public Transform frontGrip, backGrip;
    public LinenCutTarget barrier;
    [Range(60, 110)] public float limit = 98;
    [Range(.08f, .25f)] public float reach = .18f;
    public float Angle { get; private set; }

    static readonly List<SwingDoor> doors = new();
    Quaternion closed;
    DoorHand hand;
    Transform grip;
    Vector3 previous;
    bool CanMove => Time.timeScale > 0 && (!barrier || barrier.Cut);
    Vector3 Normal => -frontGrip.forward;

    protected override void Awake()
    {
        base.Awake();
        closed = transform.localRotation;
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        doors.Add(this);
    }

    protected override void OnDisable()
    {
        doors.Remove(this);
        base.OnDisable();
        Release();
    }

    void Turn(Vector3 from, Vector3 to)
    {
        var axis = transform.up;
        var a = Vector3.ProjectOnPlane(from - transform.position, axis);
        var b = Vector3.ProjectOnPlane(to - transform.position, axis);
        if (a.sqrMagnitude < .01f || b.sqrMagnitude < .01f) return;
        float delta = Vector3.SignedAngle(a, b, axis);
        Angle = Mathf.Clamp(Angle + Mathf.Clamp(delta, -24, 24), -limit, limit);
        transform.localRotation = closed * Quaternion.AngleAxis(Angle, Vector3.up);
    }

    // Only motion into the leaf transfers to it. Moving a hand away never pulls it.
    public static void Push(Vector3 from, Vector3 to)
    {
        foreach (var door in doors)
        {
            if (door.isSelected || !door.CanMove || (door.transform.position - to).sqrMagnitude > 3) continue;
            var center = door.transform.TransformPoint(door.leaf.center);
            var normal = door.Normal;
            float before = Vector3.Dot(from - center, normal);
            float after = Vector3.Dot(to - center, normal);
            if (before * (after - before) >= 0 || before * after > 0 && Mathf.Abs(after) > .09f) continue;
            var contact = Vector3.Lerp(from, to, Mathf.Clamp01(before / (before - after)));
            if ((door.leaf.ClosestPoint(contact) - contact).sqrMagnitude > .0064f) continue;
            door.Turn(from, to);
        }
    }

    Transform AccessibleGrip(IXRInteractor interactor)
    {
        if (!CanMove || !(interactor is NearFarInteractor || interactor is XRDirectInteractor)) return null;
        var source = interactor.transform.GetComponentInParent<DoorHand>();
        if (!source || !source.Tracked || (source.input && source.input != (interactor as NearFarInteractor))) return null;
        Vector3 p = source.Position;
        float side = Vector3.Dot(p - transform.position, Normal);
        var target = side > 0 ? frontGrip : backGrip;
        if (Mathf.Abs(side) < .035f || (p - target.position).sqrMagnitude > reach * reach) return null;
        if (source.head && Vector3.Dot(source.head.position - transform.position, Normal) * side < 0) return null;
        return target;
    }

    public override bool IsHoverableBy(IXRHoverInteractor interactor) =>
        base.IsHoverableBy(interactor) && (interactor == firstInteractorSelecting || AccessibleGrip(interactor));

    public override bool IsSelectableBy(IXRSelectInteractor interactor) =>
        base.IsSelectableBy(interactor) && (interactor == firstInteractorSelecting
            ? hand && hand.Tracked && CanMove && (hand.Position - grip.position).sqrMagnitude < .36f
            : AccessibleGrip(interactor) != null);

    protected override void OnSelectEntering(SelectEnterEventArgs args)
    {
        base.OnSelectEntering(args);
        grip = AccessibleGrip(args.interactorObject);
        if (!grip) return;
        hand = args.interactorObject.transform.GetComponentInParent<DoorHand>();
        previous = hand.Position;
        hand.Snap(grip);
    }

    void LateUpdate()
    {
        if (!hand) return;
        if (!hand.Tracked || !CanMove || (hand.Position - grip.position).sqrMagnitude >= .36f)
        {
            interactionManager.CancelInteractableSelection((IXRSelectInteractable)this);
            return;
        }
        var current = hand.Position;
        Turn(previous, current);
        previous = current;
        hand.Snap(grip);
    }

    protected override void OnSelectExiting(SelectExitEventArgs args)
    {
        Release();
        base.OnSelectExiting(args);
    }

    void Release()
    {
        if (hand) hand.Snap(null);
        hand = null;
        grip = null;
    }
}
