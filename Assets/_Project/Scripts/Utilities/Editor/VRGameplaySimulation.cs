using System.Collections;
using UnityEditor;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
using Unity.XR.CoreUtils;

public static class VRGameplaySimulation
{
    [MenuItem("Tools/VR/Test gameplay with simulated controllers", true)]
    static bool Available() => Application.isPlaying && Object.FindAnyObjectByType<PlayerHealth>();

    [MenuItem("Tools/VR/Test gameplay with simulated controllers")]
    public static void Run()
    {
        var session = Object.FindAnyObjectByType<GameSessionManager>();
        session.StartCoroutine(Exercise(session));
    }

    static IEnumerator Exercise(GameSessionManager s)
    {
        var rig = s.head.GetComponentInParent<XROrigin>();
        var simulator = Object.FindAnyObjectByType<XRInteractionSimulator>();
        if (simulator) simulator.gameObject.SetActive(false);
        var routing = InputSystem.settings.editorInputBehaviorInPlayMode;
        InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        var headset = InputSystem.AddDevice<XRSimulatedHMD>();
        var left = InputSystem.AddDevice<XRSimulatedController>();
        var right = InputSystem.AddDevice<XRSimulatedController>();
        InputSystem.SetDeviceUsage(left, CommonUsages.LeftHand);
        InputSystem.SetDeviceUsage(right, CommonUsages.RightHand);
        // Keep mock-runtime pointer devices out of this synthetic input test.
        var actions = s.move.leftHandMoveInput.inputActionReference.action.actionMap.asset;
        var previousDevices = actions.devices;
        actions.devices = new InputDevice[] { headset, left, right };
        var originalWalk = s.move.enabled;
        var originalStrength = s.strength.value;
        // Simulated device poses are local to Camera Offset. It already supplies
        // eye height when running without a floor-tracking XR display.
        var offset = rig.CameraFloorOffsetObject.transform.localPosition;
        var leftState = new XRSimulatedControllerState {isTracked=true, trackingState=3,
            deviceRotation=Quaternion.identity, devicePosition=new Vector3(-.2f,1.15f,.3f) - offset};
        var rightState = leftState;
        rightState.devicePosition.x = .2f;
        // Aim at open floor behind the tool plinth.
        rightState.deviceRotation = Quaternion.Euler(48,130,0);
        try
        {
            InputSystem.QueueStateEvent(left,leftState);
            InputSystem.QueueStateEvent(right,rightState);
            var eyePosition = Vector3.up * 1.65f - offset;
            var pose = new XRSimulatedHMDState {isTracked=true, trackingState=3,
                deviceRotation=Quaternion.identity, centerEyeRotation=Quaternion.identity,
                devicePosition=eyePosition, centerEyePosition=eyePosition};
            InputSystem.QueueStateEvent(headset,pose);
            InputSystem.Update();
            yield return new WaitForSecondsRealtime(.3f);
            var watch = s.watches[0].transform;
            var poke = System.Array.Find(rig.GetComponentsInChildren<XRPokeInteractor>(),
                p => p.handedness == InteractorHandedness.Right);
            if (poke)
            {
                var tracking = rig.CameraFloorOffsetObject.transform;
                var finger = poke.GetAttachTransform(null);
                var testPose = rightState;
                testPose.deviceRotation = Quaternion.Inverse(tracking.rotation) * watch.rotation;
                InputSystem.QueueStateEvent(right,testPose);
                InputSystem.Update();
                yield return null;
                foreach(float depth in new[]{-.08f,-.035f,-.016f,-.008f,-.002f,.004f,.008f,-.008f,-.035f,-.08f})
                {
                    var target = watch.position + watch.forward * depth;
                    testPose.devicePosition += tracking.InverseTransformVector(target-finger.position);
                    InputSystem.QueueStateEvent(right,testPose);
                    InputSystem.Update();
                    yield return null;
                    yield return null;
                }
            }
            Check(s.State == GameSessionManager.Screen.Paused,"right controller physical watch tap");
            if(s.State == GameSessionManager.Screen.Playing) s.Toggle();
            s.configure.onClick.Invoke();
            s.walk.onClick.Invoke();
            var headStart=s.head.localPosition;
            pose.devicePosition.x+=.12f;
            pose.centerEyePosition=pose.devicePosition;
            InputSystem.QueueStateEvent(headset,pose);
            InputSystem.Update();
            yield return null;
            yield return null;
            Check(s.head.localPosition.x-headStart.x>.10f,"head tracking during pause");
            s.strength.value = 0;
            Check(!s.vignette.gameObject.activeSelf && !s.move.isActiveAndEnabled, "paused settings");
            s.done.onClick.Invoke();
            var start = rig.transform.position;
            leftState.primary2DAxis = Vector2.up;
            InputSystem.QueueStateEvent(left,leftState);
            InputSystem.Update();
            yield return new WaitForSeconds(.4f);
            Check(Vector3.ProjectOnPlane(rig.transform.position-start,Vector3.up).magnitude>.14f,"left-stick movement");
            leftState.primary2DAxis = Vector2.zero;
            InputSystem.QueueStateEvent(left,leftState);
            InputSystem.Update();
            var facing = rig.transform.eulerAngles.y;
            rightState.primary2DAxis = Vector2.right;
            InputSystem.QueueStateEvent(right,rightState);
            InputSystem.Update();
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
            InputSystem.Update();
            yield return new WaitForSeconds(.3f);
            InputSystem.QueueStateEvent(right,rightState.WithButton(ControllerButton.PrimaryButton,false));
            InputSystem.Update();
            yield return new WaitForSeconds(.6f);
            Check(Vector3.ProjectOnPlane(rig.transform.position-start,Vector3.up).magnitude>.15f,"teleport release");
            Debug.Log("VR prototype simulation finished.");
        }
        finally
        {
            actions.devices = previousDevices;
            InputSystem.RemoveDevice(headset);
            InputSystem.RemoveDevice(left);
            InputSystem.RemoveDevice(right);
            InputSystem.settings.editorInputBehaviorInPlayMode = routing;
            if (simulator) simulator.gameObject.SetActive(true);
            if(s.State==GameSessionManager.Screen.Playing) s.Toggle();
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
