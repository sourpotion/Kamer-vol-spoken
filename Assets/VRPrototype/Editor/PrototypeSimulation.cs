using System.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
using Unity.XR.CoreUtils;

public static class PrototypeSimulation
{
    [MenuItem("Tools/VR Prototype/Test gameplay with simulated controllers", true)]
    static bool Available() => Application.isPlaying && Object.FindAnyObjectByType<PlayerHealth>();

    [MenuItem("Tools/VR Prototype/Test gameplay with simulated controllers")]
    public static void Run()
    {
        var session = Object.FindAnyObjectByType<PrototypeSession>();
        session.StartCoroutine(Exercise(session));
    }

    static IEnumerator Exercise(PrototypeSession s)
    {
        var rig = s.head.GetComponentInParent<XROrigin>();
        var headset = InputSystem.AddDevice<XRSimulatedHMD>();
        var left = InputSystem.AddDevice<XRSimulatedController>();
        var right = InputSystem.AddDevice<XRSimulatedController>();
        InputSystem.SetDeviceUsage(left, CommonUsages.LeftHand);
        InputSystem.SetDeviceUsage(right, CommonUsages.RightHand);
        var originalWalk = s.move.enabled;
        var originalStrength = s.strength.value;
        var leftState = new XRSimulatedControllerState {isTracked=true, trackingState=3,
            deviceRotation=Quaternion.identity, devicePosition=new Vector3(-.2f,1.15f,.3f)};
        var rightState = leftState;
        rightState.devicePosition.x = .2f;
        rightState.deviceRotation = Quaternion.Euler(24,0,0);
        try
        {
            InputSystem.QueueStateEvent(left,leftState);
            InputSystem.QueueStateEvent(right,rightState);
            var pose = new XRSimulatedHMDState {isTracked=true, trackingState=3,
                deviceRotation=Quaternion.identity, centerEyeRotation=Quaternion.identity,
                devicePosition=Vector3.up*1.65f, centerEyePosition=Vector3.up*1.65f};
            InputSystem.QueueStateEvent(headset,pose);
            yield return new WaitForSecondsRealtime(.3f);
            s.Toggle();
            s.configure.onClick.Invoke();
            s.walk.onClick.Invoke();
            var headStart=s.head.localPosition;
            pose.devicePosition.x+=.12f;
            pose.centerEyePosition=pose.devicePosition;
            InputSystem.QueueStateEvent(headset,pose);
            yield return null;
            yield return null;
            Check(s.head.localPosition.x-headStart.x>.10f,"head tracking during pause");
            s.strength.value = 0;
            Check(!s.vignette.gameObject.activeSelf && !s.move.isActiveAndEnabled, "paused settings");
            s.done.onClick.Invoke();
            var start = rig.transform.position;
            leftState.primary2DAxis = Vector2.up;
            InputSystem.QueueStateEvent(left,leftState);
            yield return new WaitForSeconds(.4f);
            Check(Vector3.ProjectOnPlane(rig.transform.position-start,Vector3.up).magnitude>.14f,"left-stick movement");
            leftState.primary2DAxis = Vector2.zero;
            InputSystem.QueueStateEvent(left,leftState);
            var facing = rig.transform.eulerAngles.y;
            rightState.primary2DAxis = Vector2.right;
            InputSystem.QueueStateEvent(right,rightState);
            yield return new WaitForSeconds(.12f);
            Check(Mathf.Abs(Mathf.Abs(Mathf.DeltaAngle(facing,rig.transform.eulerAngles.y))-30)<1,"right-stick snap turn");
            rightState.primary2DAxis = Vector2.zero;
            InputSystem.QueueStateEvent(right,rightState);
            s.Toggle();
            s.configure.onClick.Invoke();
            s.hop.onClick.Invoke();
            s.done.onClick.Invoke();
            start = rig.transform.position;
            InputSystem.QueueStateEvent(right,rightState.WithButton(ControllerButton.PrimaryButton));
            yield return new WaitForSeconds(.3f);
            InputSystem.QueueStateEvent(right,rightState);
            yield return new WaitForSeconds(.6f);
            Check(Vector3.ProjectOnPlane(rig.transform.position-start,Vector3.up).magnitude>.15f,"teleport release");
            Debug.Log("VR prototype simulation finished.");
        }
        finally
        {
            InputSystem.RemoveDevice(headset);
            InputSystem.RemoveDevice(left);
            InputSystem.RemoveDevice(right);
            if(s.State==PrototypeSession.Screen.Playing) s.Toggle();
            s.configure.onClick.Invoke();
            (originalWalk?s.walk:s.hop).onClick.Invoke();
            s.strength.value=originalStrength;
            s.done.onClick.Invoke();
        }
    }
    static void Check(bool pass,string test)
    {
        if(pass) Debug.Log("VR simulation passed: "+test);
        else Debug.LogError("VR simulation failed: "+test);
    }
}