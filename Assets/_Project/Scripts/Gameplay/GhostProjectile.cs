using UnityEngine;

public class GhostProjectile : MonoBehaviour
{
    [Header("Projectile Settings")]
    [Min(0.01f)]
    public float speed = 30f;

    [Min(0f)]
    public float damage = 15f;

    [Min(0.01f)]
    public float lifetime = 5f;

    [Min(0.01f)]
    public float collisionRadius = 0.1f;

    [Header("Collision")]
    public LayerMask hitLayers;

    private bool hasHit;

    void Start()
    {
        Destroy(gameObject, lifetime);
    }

    void Update()
    {
        if (hasHit) return;

        // Detect colliders already overlapping the projectile.
        Collider[] overlaps = Physics.OverlapSphere(
            transform.position,
            collisionRadius,
            hitLayers,
            QueryTriggerInteraction.Collide
        );

        if (overlaps.Length > 0)
        {
            HandleHit(overlaps[0]);
            return;
        }

        Vector3 direction = transform.forward;

        float distance = speed * Time.deltaTime;

        // Prevent fast projectiles from passing through objects.
        if (Physics.SphereCast(
            transform.position,
            collisionRadius,
            direction,
            out RaycastHit hit,
            distance,
            hitLayers,
            QueryTriggerInteraction.Collide))
        {
            transform.position += direction * hit.distance;

            HandleHit(hit.collider);

            return;
        }

        transform.position += direction * distance;
    }

    void HandleHit(Collider other)
    {
        if (hasHit) return;

        hasHit = true;

        GhostAI ghost =
            other.GetComponentInParent<GhostAI>();

        if (ghost != null)
        {
            ghost.ReceiveProjectileDamage(
                damage,
                transform.forward
            );
        }

        // Add impact particles and sounds here later.

        Destroy(gameObject);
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
