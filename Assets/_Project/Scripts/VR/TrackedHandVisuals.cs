using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Hands;

// Replace this visual subtree to skin the rig without changing its interactors.
public sealed class TrackedHandVisuals : MonoBehaviour
{
    public bool left;
    public Transform trackingSpace;
    public Transform palm, thumb, index, middle, ring, little;
    readonly List<XRHandSubsystem> systems = new();

    void Awake()
    {
        // The sample can toggle its skinned meshes when tracking changes.
        foreach (var mesh in transform.parent.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            mesh.forceRenderingOff = true;
    }

    void OnEnable()
    {
        SubsystemManager.GetSubsystems(systems);
        foreach (var system in systems) system.updatedHands += UpdatePose;
    }
    void OnDisable()
    {
        foreach (var system in systems) system.updatedHands -= UpdatePose;
        systems.Clear();
    }
    void UpdatePose(XRHandSubsystem system, XRHandSubsystem.UpdateSuccessFlags flags, XRHandSubsystem.UpdateType step)
    {
        var hand = left ? system.leftHand : system.rightHand;
        Place(palm,hand.GetJoint(XRHandJointID.Palm));
        Place(thumb,hand.GetJoint(XRHandJointID.ThumbTip));
        Place(index,hand.GetJoint(XRHandJointID.IndexTip));
        Place(middle,hand.GetJoint(XRHandJointID.MiddleTip));
        Place(ring,hand.GetJoint(XRHandJointID.RingTip));
        Place(little,hand.GetJoint(XRHandJointID.LittleTip));
    }
    void Place(Transform marker, XRHandJoint joint)
    {
        bool tracked = joint.TryGetPose(out var pose);
        if (marker.gameObject.activeSelf != tracked) marker.gameObject.SetActive(tracked);
        if (tracked) marker.SetPositionAndRotation(trackingSpace.TransformPoint(pose.position),trackingSpace.rotation * pose.rotation);
    }
}