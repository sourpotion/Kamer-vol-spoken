using UnityEngine;

[DisallowMultipleComponent]
public sealed class GhostSpatialAudio : MonoBehaviour
{
    [SerializeField] AudioClip clip;
    [SerializeField, Range(0f, 1f)] float volume = .3f;
    [SerializeField, Min(.01f), Tooltip("Full volume up to this distance in metres.")]
    float nearDistance = 1f;
    [SerializeField, Min(.02f), Tooltip("The sound fades to silence at this distance in metres.")]
    float farDistance = 7f;
    [SerializeField, Tooltip("Play automatically in range. Disable for AI-controlled playback.")]
    bool periodicTest;
    [SerializeField, Min(.1f), Tooltip("Seconds between periodic playback attempts.")]
    float testInterval = 3f;

    static AudioSource playingGhost;
    AudioSource output;
    AudioListener listener;
    double nextTest;
    bool settingsChanged;

    void OnValidate()
    {
        nearDistance = Mathf.Max(.01f, nearDistance);
        farDistance = Mathf.Max(nearDistance + .01f, farDistance);
        testInterval = Mathf.Max(.1f, testInterval);
        settingsChanged = true;
    }

    void Update()
    {
        if (output && output == playingGhost)
        {
            if (!output.isPlaying || !clip || output.clip != clip || volume <= 0f || !InRange())
                StopPlayback();
            else if (settingsChanged)
                ApplySettings();
        }

        if (periodicTest && Time.timeAsDouble >= nextTest)
            TryPlay();
    }

    bool InRange()
    {
        if (!listener) listener = FindFirstObjectByType<AudioListener>();
        return listener && listener.isActiveAndEnabled &&
               (listener.transform.position - transform.position).sqrMagnitude < farDistance * farDistance;
    }

    // AI can request a single sound. Competing requests are dropped, never queued.
    public bool TryPlay()
    {
        if (!isActiveAndEnabled || !clip || volume <= 0f || !InRange()) return false;
        // A busy channel still consumes this test interval.
        nextTest = Time.timeAsDouble + testInterval;
        if (playingGhost && playingGhost.isPlaying) return false;

        if (!output)
        {
            // Own a separate voice so an existing AudioSource on the ghost stays independent.
            output = gameObject.AddComponent<AudioSource>();
            output.playOnAwake = false;
            output.spatialBlend = 1f;
            output.dopplerLevel = 0f;
            output.rolloffMode = AudioRolloffMode.Linear;
        }

        if (!output.isActiveAndEnabled) return false;
        ApplySettings();
        output.clip = clip;
        output.Play();
        playingGhost = output;
        return true;
    }

    void ApplySettings()
    {
        output.volume = volume;
        output.maxDistance = farDistance;
        output.minDistance = nearDistance;
        settingsChanged = false;
    }

    void StopPlayback()
    {
        if (!output || playingGhost != output) return;
        output.Stop();
        playingGhost = null;
    }

    void OnDisable()
    {
        StopPlayback();
        nextTest = 0;
    }

    void OnDestroy()
    {
        if (output) Destroy(output);
    }
}
