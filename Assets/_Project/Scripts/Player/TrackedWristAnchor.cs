using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Hands;

public sealed class TrackedWristAnchor : MonoBehaviour
{
    public Transform origin;
    public Vector3 positionOffset, rotationOffset;
    readonly List<XRHandSubsystem> systems = new();
    void OnEnable()
    {
        SubsystemManager.GetSubsystems(systems);
        foreach(var system in systems) system.updatedHands += Track;
    }
    void OnDisable()
    {
        foreach(var system in systems) system.updatedHands -= Track;
        systems.Clear();
    }
    void Track(XRHandSubsystem system, XRHandSubsystem.UpdateSuccessFlags flags, XRHandSubsystem.UpdateType update)
    {
        if (system.leftHand.GetJoint(XRHandJointID.Wrist).TryGetPose(out var pose))
            transform.SetPositionAndRotation(origin.TransformPoint(pose.position + pose.rotation * positionOffset),
                origin.rotation * pose.rotation * Quaternion.Euler(rotationOffset));
    }
}