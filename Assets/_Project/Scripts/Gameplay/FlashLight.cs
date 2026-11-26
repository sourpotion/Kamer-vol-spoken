using UnityEngine;
using System.Collections.Generic;

public class FlashLight : MonoBehaviour
{
    [Header("References")]
    public Light flashlight;

    [Header("Damage")]
    public float damagePerSecond = 20f;

    [Header("Detection")]
    public LayerMask ghostLayer;
    public LayerMask obstructionLayers;

    [Header("Debug")]
    public bool drawDebugRays = true;

    private HashSet<GhostAI> damagedGhosts =
        new HashSet<GhostAI>();

    void Awake()
    {
        if (flashlight == null)
        {
            flashlight = GetComponent<Light>();
        }
    }

    void Update()
    {
        if (flashlight == null) return;

        if (!flashlight.isActiveAndEnabled) return;

        if (flashlight.intensity <= 0f) return;

        if (flashlight.type != LightType.Spot) return;

        DetectGhosts();
    }

    void DetectGhosts()
    {
        Vector3 origin =
            flashlight.transform.position;

        Vector3 forward =
            flashlight.transform.forward;

        float range = flashlight.range;
        float halfAngle = flashlight.spotAngle * 0.5f;

        Collider[] targets = Physics.OverlapSphere(
            origin,
            range,
            ghostLayer,
            QueryTriggerInteraction.Collide
        );

        damagedGhosts.Clear();

        foreach (Collider target in targets)
        {
            GhostAI ghost =
                target.GetComponentInParent<GhostAI>();

            if (ghost == null) continue;

            if (damagedGhosts.Contains(ghost))
                continue;

            Vector3 targetPosition =
                target.bounds.center;

            Vector3 direction =
                targetPosition - origin;

            float distance = direction.magnitude;

            if (distance > range) continue;

            float angle = Vector3.Angle(
                forward,
                direction
            );

            // Check if the ghost is inside the beam.
            if (angle > halfAngle) continue;

            // Check if an object is blocking the beam.
            if (Physics.Raycast(
                origin,
                direction.normalized,
                distance,
                obstructionLayers,
                QueryTriggerInteraction.Ignore))
            {
                if (drawDebugRays)
                {
                    Debug.DrawLine(
                        origin,
                        targetPosition,
                        Color.red
                    );
                }

                continue;
            }

            // Apply continuous damage.
            ghost.ReceiveFlashlightDamage(
                damagePerSecond * Time.deltaTime
            );

            // Prevent duplicate damage from multiple colliders.
            damagedGhosts.Add(ghost);

            if (drawDebugRays)
            {
                Debug.DrawLine(
                    origin,
                    targetPosition,
                    Color.green
                );
            }
        }
    }
}
