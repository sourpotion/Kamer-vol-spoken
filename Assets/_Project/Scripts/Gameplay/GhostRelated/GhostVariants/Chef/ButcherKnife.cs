using UnityEngine;

public class ButcherKnife : MonoBehaviour
{
    [Header("Projectile Settings")]
    [Min(0.01f)]
    public float speed = 12f;

    [Min(0)]
    public int damage = 15;

    public float lifetime = 5f;
    public float collisionRadius = 0.2f;

    [Header("Knife Visuals")]
    public Transform knifeVisual;

    public float spinSpeed = 720f;
    public Vector3 spinAxis = Vector3.right;

    [Header("Collision")]
    public LayerMask hitLayers;

    [Header("Impact Feedback")]
    public GameObject playerHitEffect;
    public GameObject environmentHitEffect;
    public float effectLifetime = 2f;

    [Header("Debug")]
    public bool debugHits = true;
    public bool drawTrajectory = true;

    private Vector3 travelDirection;
    private bool hasHit;

    void Awake()
    {
        travelDirection = transform.forward;
    }

    void Start()
    {
        Destroy(gameObject, lifetime);
    }

    void Update()
    {
        if (hasHit) return;

        RotateKnife();

        // Detect existing overlaps.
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
                -travelDirection
            );

            return;
        }

        float distance = speed * Time.deltaTime;

        if (drawTrajectory)
        {
            Debug.DrawRay(
                transform.position,
                travelDirection * distance,
                Color.magenta,
                2f
            );
        }

        // Prevent the knife from tunnelling
        // through the player or walls.
        if (Physics.SphereCast(
            transform.position,
            collisionRadius,
            travelDirection,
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

        transform.position +=
            travelDirection * distance;
    }

    void RotateKnife()
    {
        if (knifeVisual == null) return;

        knifeVisual.Rotate(
            spinAxis,
            spinSpeed * Time.deltaTime,
            Space.Self
        );
    }

    void HandleHit(
        Collider other,
        Vector3 hitPoint,
        Vector3 hitNormal)
    {
        if (hasHit) return;

        hasHit = true;

        PlayerHealth playerHealth =
            other.GetComponentInParent<PlayerHealth>();

        if (playerHealth != null)
        {
            int previousHealth = playerHealth.Current;

            playerHealth.TakeDamage(damage);

            int damageDealt =
                previousHealth - playerHealth.Current;

            SpawnEffect(
                playerHitEffect,
                hitPoint,
                hitNormal
            );

            if (debugHits)
            {
                Debug.Log(
                    "[ButcherKnife] PLAYER HIT!" +
                    " Damage: " + damageDealt +
                    " | Remaining HP: " +
                    playerHealth.Current,
                    playerHealth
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
                    "[ButcherKnife] Hit: " +
                    other.name,
                    other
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
        Gizmos.color = Color.magenta;

        Gizmos.DrawWireSphere(
            transform.position,
            collisionRadius
        );
    }
}
