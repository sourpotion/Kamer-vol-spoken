using UnityEngine;

public class GhostWandering : MonoBehaviour
{
    [Header("Waypoints")]
    public Transform[] waypoints;

    public bool randomWaypoints = true;

    [Header("Wandering Movement")]
    public float wanderSpeed = 1.5f;
    public float rotationSpeed = 3f;
    public float arrivalDistance = 0.3f;

    [Header("Waypoint Waiting")]
    public float minWaitTime = 1f;
    public float maxWaitTime = 3f;

    [Header("Player Detection")]
    public float detectionRadius = 12f;
    public float loseRadius = 18f;
    public float losePlayerDelay = 5f;

    public bool requireLineOfSight = true;
    public LayerMask obstructionLayers;

    [Header("Detection References")]
    public Transform detectionOrigin;
    public Transform playerDetectionTarget;

    [Header("Debug")]
    public bool debugLogs = true;

    [SerializeField] private bool playerDetected;
    [SerializeField] private int currentWaypoint = -1;
    [SerializeField] private float waitTimer;
    [SerializeField] private float lostPlayerTimer;

    private bool waiting;

    public bool PlayerDetected => playerDetected;

    void Awake()
    {
        if (detectionOrigin == null)
            detectionOrigin = transform;

        playerDetected = false;
        lostPlayerTimer = 0f;
        currentWaypoint = -1;
        waiting = false;
    }

    // PLAYER DETECTION

    public bool UpdateDetection(Transform player)
    {
        if (player == null)
        {
            playerDetected = false;
            lostPlayerTimer = 0f;
            return false;
        }

        Transform target = playerDetectionTarget != null
            ? playerDetectionTarget
            : player;

        Vector3 direction =
            target.position - detectionOrigin.position;

        float distance = direction.magnitude;

        float radius = playerDetected
            ? Mathf.Max(detectionRadius, loseRadius)
            : detectionRadius;

        bool canSeePlayer = distance <= radius;

        if (canSeePlayer &&
            requireLineOfSight &&
            distance > 0.001f)
        {
            canSeePlayer = !Physics.Raycast(
                detectionOrigin.position,
                direction.normalized,
                distance,
                obstructionLayers,
                QueryTriggerInteraction.Ignore
            );
        }

        if (canSeePlayer)
        {
            lostPlayerTimer = 0f;

            if (!playerDetected)
            {
                playerDetected = true;

                if (debugLogs)
                    Debug.Log(
                        "[Ghost] Player detected!",
                        this
                    );
            }
        }
        else if (playerDetected)
        {
            lostPlayerTimer += Time.deltaTime;

            if (lostPlayerTimer >= losePlayerDelay)
            {
                playerDetected = false;
                lostPlayerTimer = 0f;

                if (debugLogs)
                    Debug.Log(
                        "[Ghost] Player lost.",
                        this
                    );
            }
        }

        return playerDetected;
    }

    // START WANDERING

    public void BeginWandering()
    {
        waiting = false;
        waitTimer = 0f;

        FindClosestWaypoint();
    }

    void FindClosestWaypoint()
    {
        currentWaypoint = -1;

        if (waypoints == null)
            return;

        float closestDistance = Mathf.Infinity;

        for (int i = 0; i < waypoints.Length; i++)
        {
            if (waypoints[i] == null)
                continue;

            float distance = Vector3.Distance(
                transform.position,
                waypoints[i].position
            );

            if (distance < closestDistance)
            {
                closestDistance = distance;
                currentWaypoint = i;
            }
        }
    }

    // WANDERING MOVEMENT

    public void Wander(float speedMultiplier = 1f)
    {
        if (waypoints == null ||
            waypoints.Length == 0)
        {
            return;
        }

        if (currentWaypoint < 0 ||
            currentWaypoint >= waypoints.Length ||
            waypoints[currentWaypoint] == null)
        {
            FindClosestWaypoint();

            if (currentWaypoint < 0)
                return;
        }

        if (waiting)
        {
            waitTimer -= Time.deltaTime;

            if (waitTimer <= 0f)
            {
                waiting = false;
                ChooseNextWaypoint();
            }

            return;
        }

        Vector3 targetPosition =
            waypoints[currentWaypoint].position;

        Vector3 direction =
            targetPosition - transform.position;

        Vector3 lookDirection = direction;
        lookDirection.y = 0f;

        if (lookDirection.sqrMagnitude > 0.001f)
        {
            Quaternion targetRotation =
                Quaternion.LookRotation(lookDirection);

            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                targetRotation,
                rotationSpeed * Time.deltaTime
            );
        }

        transform.position = Vector3.MoveTowards(
            transform.position,
            targetPosition,
            wanderSpeed
            * speedMultiplier
            * Time.deltaTime
        );

        if (Vector3.Distance(
            transform.position,
            targetPosition) <= arrivalDistance)
        {
            waiting = true;

            waitTimer = Random.Range(
                minWaitTime,
                Mathf.Max(minWaitTime, maxWaitTime)
            );
        }
    }

    // WAYPOINT SELECTION

    void ChooseNextWaypoint()
    {
        if (waypoints.Length <= 1)
            return;

        if (randomWaypoints)
        {
            int selected = -1;
            int validCount = 0;

            for (int i = 0; i < waypoints.Length; i++)
            {
                if (i == currentWaypoint ||
                    waypoints[i] == null)
                {
                    continue;
                }

                validCount++;

                if (Random.Range(0, validCount) == 0)
                    selected = i;
            }

            if (selected >= 0)
                currentWaypoint = selected;
        }
        else
        {
            for (int i = 1; i < waypoints.Length; i++)
            {
                int next =
                    (currentWaypoint + i)
                    % waypoints.Length;

                if (waypoints[next] != null)
                {
                    currentWaypoint = next;
                    break;
                }
            }
        }
    }

    // DEBUG GIZMOS

    void OnDrawGizmosSelected()
    {
        Vector3 origin = detectionOrigin != null
            ? detectionOrigin.position
            : transform.position;

        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(
            origin,
            detectionRadius
        );

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(
            origin,
            loseRadius
        );

        if (waypoints == null)
            return;

        Gizmos.color = Color.cyan;

        for (int i = 0; i < waypoints.Length; i++)
        {
            if (waypoints[i] == null)
                continue;

            Gizmos.DrawWireSphere(
                waypoints[i].position,
                0.3f
            );

            if (i + 1 < waypoints.Length &&
                waypoints[i + 1] != null)
            {
                Gizmos.DrawLine(
                    waypoints[i].position,
                    waypoints[i + 1].position
                );
            }
        }

        if (Application.isPlaying &&
            currentWaypoint >= 0 &&
            currentWaypoint < waypoints.Length &&
            waypoints[currentWaypoint] != null)
        {
            Gizmos.color = Color.yellow;

            Gizmos.DrawLine(
                transform.position,
                waypoints[currentWaypoint].position
            );
        }
    }
}
