using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public sealed class BreakerDoor : MonoBehaviour
{
    public Transform hinge, socket;
    public XRSimpleInteractable handle;
    [SerializeField] float maximumOpening = 105f;
    public bool Unlocked { get; private set; }
    public BreakerKey Occupant { get; set; }
    public float Opening { get; private set; }
    Vector3 previousDirection;
    bool tracking;
    GameSessionManager session;
    void Start() => session = FindAnyObjectByType<GameSessionManager>();
    public void Unlock(BreakerKey key) { if (Occupant == key) Unlocked = true; }
    void LateUpdate()
    {
        if (!Unlocked || !handle.isSelected || (session && session.State != GameSessionManager.Screen.Playing))
        {
            tracking = false;
            return;
        }
        var hand = handle.firstInteractorSelecting.GetAttachTransform(handle);
        var direction = Vector3.ProjectOnPlane(hand.position - hinge.position, transform.up);
        if (direction.sqrMagnitude < .01f) { tracking = false; return; }
        if (tracking)
        {
            Opening = Mathf.Clamp(Opening - Vector3.SignedAngle(previousDirection, direction, transform.up), 0, maximumOpening);
            hinge.localRotation = Quaternion.Euler(0, -Opening, 0);
        }
        previousDirection = direction;
        tracking = true;
    }
}
