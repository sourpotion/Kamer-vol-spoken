using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;

[DisallowMultipleComponent]
public sealed class ProximityHaptics : MonoBehaviour
{
    [SerializeField] GameSessionManager session;
    [SerializeField] HapticImpulsePlayer leftController;
    [SerializeField] HapticImpulsePlayer rightController;

    // The deadline belongs to the player, so changing sources cannot restart a pulse.
    double nextPulseTime;

    void LateUpdate()
    {
        double now = Time.unscaledTimeAsDouble;
        if (now < nextPulseTime || !session || session.State != GameSessionManager.Screen.Playing || !session.head)
            return;

        var source = ProximityHapticSource.FindStrongest(session.head.position, out float amplitude, out float interval);
        if (!source) return;

        nextPulseTime = now + interval;
        if (leftController && source.Controllers != ProximityHapticSource.ControllerTarget.Right)
            leftController.SendHapticImpulse(amplitude, source.PulseDuration);
        if (rightController && source.Controllers != ProximityHapticSource.ControllerTarget.Left)
            rightController.SendHapticImpulse(amplitude, source.PulseDuration);
    }
}
