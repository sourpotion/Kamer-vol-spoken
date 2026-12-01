using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Hands;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;

// Middle pinch aims the teleport ray. Index pinch remains available for normal UI selection.
[DefaultExecutionOrder(-150)]
public sealed class HandTeleportGesture : MonoBehaviour
{
    public GameSessionManager session;
    public XRRayInteractor ray;
    readonly List<XRHandSubsystem> systems = new();
    bool aiming, releasing;
    void OnEnable() => SubsystemManager.GetSubsystems(systems);
    void OnDisable() { Cancel(); systems.Clear(); }
    void Cancel()
    {
        if (ray) ray.gameObject.SetActive(false);
        aiming = releasing = false;
    }
    void Update()
    {
        if (!session.teleport.isActiveAndEnabled || systems.Count == 0) { Cancel(); return; }
        var hand = systems[0].leftHand;
        if (!hand.isTracked || !hand.GetJoint(XRHandJointID.ThumbTip).TryGetPose(out var thumb) ||
            !hand.GetJoint(XRHandJointID.MiddleTip).TryGetPose(out var middle) ||
            !hand.GetJoint(XRHandJointID.RingTip).TryGetPose(out var ring)) { Cancel(); return; }
        if (Vector3.Distance(thumb.position,ring.position) < .021f) { Cancel(); return; }
        if (releasing) { Cancel(); return; }
        float distance = Vector3.Distance(thumb.position,middle.position);
        if (!aiming && distance < .019f)
        {
            aiming = true;
            ray.selectInput.inputSourceMode = XRInputButtonReader.InputSourceMode.ManualValue;
            ray.selectInput.manualPerformed = true;
            ray.gameObject.SetActive(true);
        }
        else if (aiming && distance > .032f)
        {
            ray.selectInput.manualPerformed = false;
            releasing = true;
        }
    }
}