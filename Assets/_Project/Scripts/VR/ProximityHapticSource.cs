using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class ProximityHapticSource : MonoBehaviour
{
    public enum ControllerTarget { Both, Left, Right }

    const float StrengthLimit = .35f;
    const float MinimumQuietGap = .20f;
    static readonly List<ProximityHapticSource> activeSources = new();

    [SerializeField, Min(0f), Tooltip("Headset distance in metres. A range of zero silences this source.")]
    float detectionRange = 3f;
    [SerializeField, Range(0f, StrengthLimit), Tooltip("Amplitude at the edge of the range.")]
    float minimumStrength = .06f;
    [SerializeField, Range(0f, StrengthLimit), Tooltip("Amplitude at the centre of the source.")]
    float maximumStrength = .25f;
    [SerializeField, Range(.01f, .15f), Tooltip("Length of one impulse in seconds.")]
    float pulseDuration = .06f;
    [SerializeField, Min(0f), Tooltip("Seconds between pulse starts at the centre. Leaves at least 0.20 seconds of silence.")]
    float nearPulseInterval = .55f;
    [SerializeField, Min(0f), Tooltip("Seconds between pulse starts at the edge of the range.")]
    float farPulseInterval = .85f;
    [SerializeField] ControllerTarget controllers = ControllerTarget.Both;

    internal ControllerTarget Controllers => controllers;
    internal float PulseDuration => pulseDuration;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetSources() => activeSources.Clear();

    void OnEnable()
    {
        ClampSettings();
        activeSources.Add(this);
    }

    void OnDisable() => activeSources.Remove(this);
    void OnValidate() => ClampSettings();

    void ClampSettings()
    {
        detectionRange = Mathf.Max(0f, detectionRange);
        maximumStrength = Mathf.Clamp(maximumStrength, 0f, StrengthLimit);
        minimumStrength = Mathf.Clamp(minimumStrength, 0f, maximumStrength);
        pulseDuration = Mathf.Clamp(pulseDuration, .01f, .15f);
        nearPulseInterval = Mathf.Max(nearPulseInterval, pulseDuration + MinimumQuietGap);
        farPulseInterval = Mathf.Max(farPulseInterval, nearPulseInterval);
    }

    internal static ProximityHapticSource FindStrongest(Vector3 headsetPosition, out float amplitude, out float interval)
    {
        ProximityHapticSource strongest = null;
        amplitude = 0f;
        interval = 0f;

        foreach (var source in activeSources)
        {
            float distance = Vector3.Distance(headsetPosition, source.transform.position);
            if (source.detectionRange <= 0f || distance > source.detectionRange) continue;

            float proximity = 1f - distance / source.detectionRange;
            float strength = Mathf.Lerp(source.minimumStrength, source.maximumStrength, proximity);
            if (strength <= amplitude) continue;

            strongest = source;
            amplitude = strength;
            interval = Mathf.Lerp(source.farPulseInterval, source.nearPulseInterval, proximity);
        }

        return strongest;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(.35f, .8f, 1f, .65f);
        Gizmos.DrawWireSphere(transform.position, detectionRange);
    }
}
