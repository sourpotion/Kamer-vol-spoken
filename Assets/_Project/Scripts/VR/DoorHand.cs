using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

// Read the unsnapped tracking pose. Only the rendered shell/markers follow the grip.
public sealed class DoorHand : MonoBehaviour
{
    public Transform shell;
    public TrackedHandVisuals fingers;
    public Transform head;
    public NearFarInteractor input;
    public Vector3 Position => fingers ? fingers.PalmPosition : transform.position;
    public bool Tracked => isActiveAndEnabled && (!input || input.isActiveAndEnabled)
        && (!fingers || fingers.HasPalm);
    Vector3 previous, restPosition;
    Quaternion restRotation;
    bool sampling;
    Transform grip;

    void Awake()
    {
        if (!shell) return;
        restPosition = shell.localPosition;
        restRotation = shell.localRotation;
    }

    void Update()
    {
        var current = Position;
        bool free = Tracked && !grip && (!input || !input.hasSelection) && Time.timeScale > 0;
        if (free && sampling && (current - previous).sqrMagnitude < .09f)
            SwingDoor.Push(previous, current);
        previous = current;
        sampling = free;
    }

    public void Snap(Transform target)
    {
        grip = target;
        sampling = false;
        if (fingers) fingers.SetGrip(target);
        if (!shell) return;
        if (target) shell.SetPositionAndRotation(target.position, target.rotation * restRotation);
        else shell.SetLocalPositionAndRotation(restPosition, restRotation);
    }

    // The controller pose driver can move again after LateUpdate.
    void OnEnable() => Application.onBeforeRender += AlignShell;
    void AlignShell()
    {
        if (shell && grip) shell.SetPositionAndRotation(grip.position, grip.rotation * restRotation);
    }
    void OnDisable()
    {
        Application.onBeforeRender -= AlignShell;
        Snap(null);
    }
}
