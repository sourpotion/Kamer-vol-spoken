using UnityEngine;

public class GhostProjectile : MonoBehaviour
{
    [Header("Projectile Settings")]
    [Min(0.01f)]
    public float speed = 30f;

    [Min(0f)]
    public float damage = 15f;

    public float lifetime = 5f;
    public float collisionRadius = 0.1f;

    [Header("Collision")]
    public LayerMask hitLayers;

    [Header("Impact Feedback")]
    public GameObject ghostHitEffect;
    public GameObject blockedHitEffect;
    public GameObject environmentHitEffect;

    public float effectLifetime = 2f;

    [Header("Debug")]
    public bool debugHits = true;
    public bool drawTrajectory = true;

    private bool hasHit;

    void Start()
    {
        Destroy(gameObject, lifetime);

        if (debugHits)
        {
            Debug.Log("[Projectile] Fired!", this);
        }
    }

    void Update()
    {
        if (hasHit) return;

        Collider[] overlaps = Physics.OverlapSphere(
            transform.position,
            collisionRadius,
            hitLayers,
            QueryTriggerInteraction.Collide
        );

        if (overlaps.Length > 0)
        {
            HandleHit(
                overlaps[0],
                transform.position,
                -transform.forward
            );

            return;
        }

        Vector3 direction = transform.forward;
        float distance = speed * Time.deltaTime;

        if (drawTrajectory)
        {
            Debug.DrawRay(
                transform.position,
                direction * distance,
                Color.yellow,
                2f
            );
        }

        if (Physics.SphereCast(
            transform.position,
            collisionRadius,
            direction,
            out RaycastHit hit,
            distance,
            hitLayers,
            QueryTriggerInteraction.Collide))
        {
            HandleHit(
                hit.collider,
                hit.point,
                hit.normal
            );

            return;
        }

        transform.position += direction * distance;
    }

    void HandleHit(
        Collider other,
        Vector3 hitPoint,
        Vector3 hitNormal)
    {
        if (hasHit) return;

        hasHit = true;

        GhostAI ghost =
            other.GetComponentInParent<GhostAI>();

        if (debugHits)
        {
            Debug.Log(
                "[Projectile] Hit: " + other.name +
                " | Layer: " +
                LayerMask.LayerToName(other.gameObject.layer),
                other
            );
        }

        if (ghost != null)
        {
            float previousHealth = ghost.currentHealth;

            ghost.ReceiveProjectileDamage(
                damage,
                transform.forward
            );

            float damageDealt = Mathf.Max(
                0f,
                previousHealth - ghost.currentHealth
            );

            bool successfulHit = damageDealt > 0f;

            if (successfulHit)
            {
                SpawnEffect(
                    ghostHitEffect,
                    hitPoint,
                    hitNormal
                );

                if (debugHits)
                {
                    Debug.Log(
                        "[Projectile] GHOST HIT! Damage: " +
                        damageDealt +
                        " | Remaining HP: " +
                        ghost.currentHealth,
                        ghost
                    );
                }
            }
            else
            {
                SpawnEffect(
                    blockedHitEffect,
                    hitPoint,
                    hitNormal
                );

                if (debugHits)
                {
                    Debug.LogWarning(
                        "[Projectile] Ghost hit, but no damage dealt.",
                        ghost
                    );
                }
            }

            GhostHitFeedback feedback =
                ghost.GetComponent<GhostHitFeedback>();

            if (feedback != null && ghost.currentHealth > 0f)
            {
                feedback.PlayHitFeedback(successfulHit);
            }

            if (drawTrajectory)
            {
                Debug.DrawRay(
                    hitPoint,
                    hitNormal,
                    successfulHit ? Color.green : Color.blue,
                    3f
                );
            }
        }
        else
        {
            SpawnEffect(
                environmentHitEffect,
                hitPoint,
                hitNormal
            );

            if (debugHits)
            {
                Debug.Log(
                    "[Projectile] Hit environment, not ghost."
                );
            }

            if (drawTrajectory)
            {
                Debug.DrawRay(
                    hitPoint,
                    hitNormal,
                    Color.red,
                    3f
                );
            }
        }

        Destroy(gameObject);
    }

    void SpawnEffect(
        GameObject effect,
        Vector3 position,
        Vector3 normal)
    {
        if (effect == null) return;

        Quaternion rotation =
            normal.sqrMagnitude > 0.001f
            ? Quaternion.LookRotation(normal)
            : Quaternion.identity;

        GameObject instance = Instantiate(
            effect,
            position,
            rotation
        );

        Destroy(instance, effectLifetime);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;

        Gizmos.DrawWireSphere(
            transform.position,
            collisionRadius
        );
    }
}
