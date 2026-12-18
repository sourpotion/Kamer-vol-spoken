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
    public Vector3 PalmPosition { get; private set; }
    public bool HasPalm { get; private set; }
    Transform grip;

    public void SetGrip(Transform target)
    {
        grip = target;
        if (target) ShowGrip();
        else if (systems.Count > 0) UpdatePose(systems[0], default, default);
    }

    void ShowGrip()
    {
        float side = left ? -1 : 1;
        palm.SetPositionAndRotation(grip.TransformPoint(0, 0, -.035f), grip.rotation);
        thumb.position = grip.TransformPoint(-side * .035f, .022f, 0);
        index.position = grip.TransformPoint(-side * .018f, .032f, .021f);
        middle.position = grip.TransformPoint(-side * .021f, .011f, .024f);
        ring.position = grip.TransformPoint(-side * .021f, -.01f, .024f);
        little.position = grip.TransformPoint(-side * .016f, -.03f, .018f);
    }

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
        HasPalm = false;
    }
    void UpdatePose(XRHandSubsystem system, XRHandSubsystem.UpdateSuccessFlags flags, XRHandSubsystem.UpdateType step)
    {
        var hand = left ? system.leftHand : system.rightHand;
        HasPalm = hand.GetJoint(XRHandJointID.Palm).TryGetPose(out var raw);
        if (HasPalm) PalmPosition = trackingSpace.TransformPoint(raw.position);
        if (grip && HasPalm) { ShowGrip(); return; }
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
