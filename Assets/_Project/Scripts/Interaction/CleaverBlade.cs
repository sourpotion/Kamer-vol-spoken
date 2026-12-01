using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// Sweep three points along the sharpened edge between tracked poses.
[DefaultExecutionOrder(110)]
public sealed class CleaverBlade : MonoBehaviour
{
    public XRGrabInteractable grip;
    public Transform heel, toe;
    [SerializeField] float minimumSpeed = .85f, edgeRadius = .012f;
    readonly Collider[] hits = new Collider[16];
    Vector3 previousHeel, previousToe;
    bool sampled;
    GameSessionManager session;
    void Start() => session = FindAnyObjectByType<GameSessionManager>();
    void LateUpdate()
    {
        bool held = grip.isSelected && (!session || session.State == GameSessionManager.Screen.Playing);
        if (held && sampled && Time.deltaTime > 0)
        {
            for (int i = 0; i < 3; i++)
            {
                var before = Vector3.Lerp(previousHeel, previousToe, i * .5f);
                var after = Vector3.Lerp(heel.position, toe.position, i * .5f);
                var velocity = (after - before) / Time.deltaTime;
                if (velocity.sqrMagnitude < minimumSpeed * minimumSpeed || (after-before).sqrMagnitude > .45f*.45f) continue;
                int count = Physics.OverlapCapsuleNonAlloc(before,after,edgeRadius,hits,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Collide);
                for (int j=0; j<count; j++)
                    if (hits[j].TryGetComponent<LinenCutTarget>(out var target))
                        target.TryCut(hits[j].ClosestPoint(after),velocity,minimumSpeed);
            }
        }
        sampled = held;
        previousHeel = heel.position;
        previousToe = toe.position;
    }
}
