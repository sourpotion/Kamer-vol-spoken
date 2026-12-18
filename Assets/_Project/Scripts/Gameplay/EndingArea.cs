using System.Collections;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(BoxCollider))]
public sealed class EndingArea : MonoBehaviour
{
    public BoxCollider volume;
    [Tooltip("Optional doorway. Its forward axis points into the ending area.")]
    public Transform threshold;
    public CharacterController player;
    public GameSessionManager session;
    public CanvasGroup endingPanel;
    public Text label;
    public string message = "The End";
    [Min(.1f)] public float fadeSeconds = 1.5f;
    public bool Completed { get; private set; }

    Vector3 previous;
    bool armed;

    bool Contains(Vector3 point) => volume && volume.enabled &&
        new Bounds(volume.center, volume.size).Contains(volume.transform.InverseTransformPoint(point));

    public static bool IsDestination(Vector3 point)
    {
        foreach (var area in FindObjectsByType<EndingArea>(FindObjectsSortMode.None))
            if (area.enabled && area.Contains(point)) return true;
        return false;
    }

    void Reset()
    {
        volume = GetComponent<BoxCollider>();
        volume.isTrigger = true;
        session = FindAnyObjectByType<GameSessionManager>();
        if (session && session.head) player = session.head.root.GetComponent<CharacterController>();
    }

    Vector3 Center => player.transform.TransformPoint(player.center);
    void OnEnable()
    {
        if (player) previous = Center;
        armed = !threshold;
    }

    // Sample only the locomotion capsule's center, including teleports between physics steps.
    void LateUpdate()
    {
        if (Completed || !player || !player.enabled || !volume || !volume.enabled ||
            !session || session.State != GameSessionManager.Screen.Playing || !endingPanel) return;
        var current = Center;
        if (threshold)
        {
            float a = Vector3.Dot(previous - threshold.position, threshold.forward);
            float b = Vector3.Dot(current - threshold.position, threshold.forward);
            if (b <= 0) armed = false;
            else if (a <= 0)
            {
                var crossing = threshold.InverseTransformPoint(Vector3.Lerp(previous, current, -a / (b - a)));
                armed = Mathf.Abs(crossing.x) <= .5f && Mathf.Abs(crossing.y) <= .5f;
            }
        }
        previous = current;
        if (!armed || !Contains(current)) return;

        Completed = true;
        var head = session.head;
        var forward = Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized;
        if (forward.sqrMagnitude < .5f) forward = Vector3.forward;
        endingPanel.transform.SetPositionAndRotation(head.position + forward * 1.35f - Vector3.up * .08f,
            Quaternion.LookRotation(forward));
        if (label) label.text = message;
        endingPanel.alpha = 0;
        endingPanel.gameObject.SetActive(true);
        session.EndGame();
        StartCoroutine(Reveal());
    }

    IEnumerator Reveal()
    {
        for (float t = 0; t < 1; t += Time.unscaledDeltaTime / Mathf.Max(.1f, fadeSeconds))
        {
            endingPanel.alpha = Mathf.SmoothStep(0, 1, t);
            yield return null;
        }
        endingPanel.alpha = 1;
    }
}
