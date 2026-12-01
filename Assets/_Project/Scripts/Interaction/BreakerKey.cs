using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[DefaultExecutionOrder(110)]
public sealed class BreakerKey : XRGrabInteractable
{
    public Transform tip;
    [SerializeField] float radialTolerance = .03f, alignmentDegrees = 30, pullDistance = .09f, clockwiseTurn = 65;
    BreakerDoor door, candidate;
    Quaternion previousHand, seatedRotation;
    Vector3 previousTip;
    float angle, initialHandDepth;
    bool hasPrevious;
    GameSessionManager session;
    public bool Seated => door;
    void OnTriggerStay(Collider other)
    {
        var lockDoor = other.GetComponentInParent<BreakerDoor>();
        if (other.isTrigger && lockDoor && other.transform == lockDoor.socket) candidate = lockDoor;
    }
    void OnTriggerExit(Collider other) { if (candidate && other.transform == candidate.socket) candidate = null; }
    Transform Hand => firstInteractorSelecting.GetAttachTransform(this);
    protected override void Awake() { base.Awake(); session = FindAnyObjectByType<GameSessionManager>(); }
    protected override void OnSelectEntered(SelectEnterEventArgs args)
    {
        base.OnSelectEntered(args);
        hasPrevious = false;
        if (door) CaptureHand();
    }
    void CaptureHand()
    {
        previousHand = Hand.rotation;
        initialHandDepth = door.socket.InverseTransformPoint(Hand.position).z;
    }
    void LateUpdate()
    {
        if (session && session.State != GameSessionManager.Screen.Playing)
        {
            hasPrevious = false;
            if (door && isSelected) CaptureHand();
            return;
        }
        if (door)
        {
            if (isSelected)
            {
                if (initialHandDepth - door.socket.InverseTransformPoint(Hand.position).z > pullDistance)
                {
                    door.Occupant = null;
                    door = null;
                    trackPosition = trackRotation = throwOnDetach = true;
                    hasPrevious = false;
                    return;
                }
                var delta = Hand.rotation * Quaternion.Inverse(previousHand);
                var projected = Vector3.Dot(new Vector3(delta.x,delta.y,delta.z), door.socket.forward);
                angle = Mathf.Clamp(angle - Mathf.DeltaAngle(0, 2 * Mathf.Atan2(projected,delta.w) * Mathf.Rad2Deg), -10, 95);
                previousHand = Hand.rotation;
                if (angle >= clockwiseTurn) door.Unlock(this);
            }
            SeatPose();
            return;
        }
        if (isSelected && hasPrevious && candidate && !candidate.Occupant)
        {
            var socket = candidate.socket;
            var old = socket.InverseTransformPoint(previousTip);
            var now = socket.InverseTransformPoint(tip.position);
            var travel = now - old;
            if (old.z < 0 && now.z >= 0 && now.z < .06f && travel.z > 0 &&
                ((Vector2)Vector3.Lerp(old,now,-old.z/travel.z)).magnitude < radialTolerance &&
                Vector3.Angle(travel,Vector3.forward) < 50 && Vector3.Angle(tip.forward,socket.forward) < alignmentDegrees)
            {
                door = candidate;
                door.Occupant = this;
                angle = 0;
                seatedRotation = Quaternion.Inverse(tip.rotation) * transform.rotation;
                trackPosition = trackRotation = throwOnDetach = false;
                CaptureHand();
                SeatPose();
            }
        }
        previousTip = tip.position;
        hasPrevious = isSelected;
    }
    void SeatPose()
    {
        transform.rotation = door.socket.rotation * Quaternion.AngleAxis(-angle,Vector3.forward) * seatedRotation;
        transform.position += door.socket.position - tip.position;
    }
    protected override void SetupRigidbodyDrop(Rigidbody rb)
    {
        base.SetupRigidbodyDrop(rb);
        rb.isKinematic = Seated;
        rb.useGravity = !Seated;
    }
}
