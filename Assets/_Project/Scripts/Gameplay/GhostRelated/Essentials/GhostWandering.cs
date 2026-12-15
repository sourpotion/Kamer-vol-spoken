using UnityEngine;

public class GhostWandering : MonoBehaviour
{
    [Header("Waypoints")]
    public Transform[] waypoints;
    public bool randomWaypoints = true;

    [Header("Wandering Movement")]
    public float wanderSpeed = 1.5f;
    [Min(0f)] public float turnSpeedDegrees = 720f;
    public float arrivalDistance = 0.3f;

    [Header("Waypoint Waiting")]
    public float minWaitTime = 1f;
    public float maxWaitTime = 3f;

    [Header("Player Detection")]
    public float detectionRadius = 12f;
    public float loseRadius = 18f;
    public float losePlayerDelay = 5f;
    [Range(0f, 360f)] public float fieldOfView = 360f;
    public bool strictDetection = false;
    [SerializeField] private bool playerVisible;

    public bool requireLineOfSight = true;
    public LayerMask obstructionLayers;

    [Header("References")]
    public Transform detectionOrigin;
    public Transform playerDetectionTarget;
    public GhostTerritory territory;

    [Header("Debug")]
    public bool debugLogs = true;

    [SerializeField] private bool playerDetected;
    [SerializeField] private int currentWaypoint = -1;
    [SerializeField] private float waitTimer;
    [SerializeField] private float lostPlayerTimer;
    [SerializeField] private bool waiting;

    public bool PlayerDetected => playerDetected;

    // ========================================
    // INITIALIZATION
    // ========================================

    void Awake()
    {
        if (detectionOrigin == null)
            detectionOrigin = transform;

        if (territory == null)
            territory = GetComponent<GhostTerritory>();

        ResetDetection();

        currentWaypoint = -1;
        waiting = false;
        waitTimer = 0f;
    }

    // ========================================
    // PLAYER DETECTION
    // ========================================

    public bool UpdateDetection(Transform player)
    {
        if (player == null)
        {
            ResetDetection();
            return false;
        }

        // Territory takes priority over detection.
        if (territory != null &&
            !territory.ContainsPosition(player.position))
        {
            ResetDetection();
            return false;
        }

        Transform target = playerDetectionTarget != null &&
            (playerDetectionTarget == player || playerDetectionTarget.IsChildOf(player))
            ? playerDetectionTarget
            : player;

        Transform origin = detectionOrigin != null
            ? detectionOrigin
            : transform;

        Vector3 direction =
            target.position - origin.position;

        float distance = direction.magnitude;

        float radius = playerDetected && !strictDetection
            ? Mathf.Max(detectionRadius, loseRadius)
            : detectionRadius;

        bool canSeePlayer = distance <= Mathf.Max(0f, radius);
        Vector3 flatDirection = Vector3.ProjectOnPlane(direction, Vector3.up);
        Vector3 flatForward = Vector3.ProjectOnPlane(origin.forward, Vector3.up);
        if (canSeePlayer && fieldOfView < 360f &&
            flatDirection.sqrMagnitude > 0.000001f && flatForward.sqrMagnitude > 0.000001f)
        {
            canSeePlayer = Vector3.Angle(flatForward, flatDirection) <= fieldOfView * 0.5f;
        }

        if (canSeePlayer &&
            requireLineOfSight &&
            distance > 0.001f)
        {
            canSeePlayer = !Physics.Raycast(
                origin.position,
                direction.normalized,
                distance,
                obstructionLayers,
                QueryTriggerInteraction.Ignore
            );
        }

        playerVisible = canSeePlayer;
        if (strictDetection && !canSeePlayer)
        {
            ResetDetection();
            return false;
        }

        if (canSeePlayer)
        {
            lostPlayerTimer = 0f;

            if (!playerDetected)
            {
                playerDetected = true;

                if (debugLogs)
                    Debug.Log(
                        "[GhostWandering] Player detected.",
                        this
                    );
            }
        }
        else if (playerDetected)
        {
            lostPlayerTimer += Time.deltaTime;

            if (lostPlayerTimer >= losePlayerDelay)
            {
                ResetDetection();
            }
        }

        return playerDetected;
    }

    public void ResetDetection()
    {
        if (playerDetected && debugLogs)
        {
            Debug.Log(
                "[GhostWandering] Player lost.",
                this
            );
        }

        playerVisible = false;
        playerDetected = false;
        lostPlayerTimer = 0f;
    }

    // ========================================
    // WAYPOINT VALIDATION
    // ========================================

    bool IsValidWaypoint(int index)
    {
        if (waypoints == null ||
            index < 0 ||
            index >= waypoints.Length ||
            waypoints[index] == null)
        {
            return false;
        }

        if (territory != null &&
            !territory.ContainsPosition(
                waypoints[index].position))
        {
            return false;
        }

        return true;
    }

    bool IsReachableWaypoint(int index)
    {
        if (!IsValidWaypoint(index))
            return false;

        if (territory == null)
            return true;

        Vector3 target = waypoints[index].position;

        Vector3 reachablePosition =
            territory.ConstrainMovement(
                transform.position,
                target
            );

        return (reachablePosition - target)
            .sqrMagnitude <= 0.0001f;
    }

    // ========================================
    // START WANDERING
    // ========================================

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
            if (!IsReachableWaypoint(i))
                continue;

            float distance = (
                transform.position -
                waypoints[i].position
            ).sqrMagnitude;

            if (distance < closestDistance)
            {
                closestDistance = distance;
                currentWaypoint = i;
            }
        }
    }

    // ========================================
    // WANDERING MOVEMENT
    // ========================================

    public void Wander(
        float speedMultiplier = 1f,
        float elapsedTime = -1f)
    {
        float dt = elapsedTime >= 0f
            ? elapsedTime
            : Time.deltaTime;

        if (waypoints == null ||
            waypoints.Length == 0)
        {
            return;
        }

        if (!IsValidWaypoint(currentWaypoint))
        {
            FindClosestWaypoint();

            if (currentWaypoint < 0)
                return;
        }

        if (waiting)
        {
            waitTimer -= dt;

            if (waitTimer <= 0f)
            {
                waiting = false;
                ChooseNextWaypoint();
            }

            return;
        }

        Vector3 targetPosition =
            waypoints[currentWaypoint].position;

        Vector3 previousPosition =
            transform.position;

        Vector3 desiredPosition =
            Vector3.MoveTowards(
                previousPosition,
                targetPosition,
                Mathf.Max(0f, wanderSpeed) *
                Mathf.Max(0f, speedMultiplier) *
                dt
            );

        // Prevent movement outside allowed rooms.
        if (territory != null)
        {
            desiredPosition =
                territory.ConstrainMovement(
                    previousPosition,
                    desiredPosition
                );
        }

        transform.position = desiredPosition;

        Vector3 movement = desiredPosition - previousPosition;
        movement.y = 0f;
        if (movement.sqrMagnitude > 0.00000001f)
        {
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation,
                Quaternion.LookRotation(movement),
                turnSpeedDegrees * dt
            );
        }


        float remainingDistance = Vector3.Distance(
            transform.position,
            targetPosition
        );

        if (remainingDistance <= arrivalDistance)
        {
            StartWaiting();
        }
        else if (
            speedMultiplier > 0f &&
            wanderSpeed > 0f &&
            dt > 0f &&
            (desiredPosition - previousPosition)
                .sqrMagnitude < 0.00000001f)
        {
            // A boundary may be blocking the waypoint.
            // Select another rather than pushing forever.
            ChooseNextWaypoint();
            StartWaiting();
        }
    }

    void StartWaiting()
    {
        waiting = true;

        waitTimer = Random.Range(
            Mathf.Max(0f, minWaitTime),
            Mathf.Max(
                0f,
                minWaitTime,
                maxWaitTime
            )
        );
    }

    // ========================================
    // WAYPOINT SELECTION
    // ========================================

    void ChooseNextWaypoint()
    {
        if (waypoints == null ||
            waypoints.Length == 0)
        {
            return;
        }

        if (randomWaypoints)
        {
            int selected = -1;
            int validCount = 0;

            for (int i = 0; i < waypoints.Length; i++)
            {
                if (i == currentWaypoint ||
                    !IsReachableWaypoint(i))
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
            int start = Mathf.Max(
                0,
                currentWaypoint
            );

            for (int i = 1; i <= waypoints.Length; i++)
            {
                int next =
                    (start + i) % waypoints.Length;

                if (!IsReachableWaypoint(next))
                    continue;

                currentWaypoint = next;
                break;
            }
        }
    }

    // ========================================
    // DEBUG GIZMOS
    // ========================================

    void DrawVisionSector(Vector3 origin, Vector3 forward, float radius, float angle)
    {
        forward = Vector3.ProjectOnPlane(forward, Vector3.up).normalized;
        if (forward.sqrMagnitude < 0.001f) forward = Vector3.forward;
        radius = Mathf.Max(0f, radius);
        angle = Mathf.Clamp(angle, 0f, 360f);
        Vector3 first = origin + Quaternion.AngleAxis(-angle * 0.5f, Vector3.up) * forward * radius;
        Vector3 previous = first;
        for (int i = 1; i <= 48; i++)
        {
            Vector3 next = origin + Quaternion.AngleAxis(-angle * 0.5f + angle * i / 48f, Vector3.up) * forward * radius;
            Gizmos.DrawLine(previous, next);
            previous = next;
        }
        if (angle < 360f)
        {
            Gizmos.DrawLine(origin, first);
            Gizmos.DrawLine(origin, previous);
        }
    }

    void OnDrawGizmosSelected()
    {
        Vector3 origin = detectionOrigin != null
            ? detectionOrigin.position
            : transform.position;

        Vector3 forward = detectionOrigin != null ? detectionOrigin.forward : transform.forward;
        Gizmos.color = Color.green;
        DrawVisionSector(origin, forward, detectionRadius, fieldOfView);
        if (!strictDetection)
        {
            Gizmos.color = Color.red;
            DrawVisionSector(origin, forward, Mathf.Max(detectionRadius, loseRadius), fieldOfView);
        }

        if (waypoints == null)
            return;

        for (int i = 0; i < waypoints.Length; i++)
        {
            if (waypoints[i] == null)
                continue;

            Gizmos.color = IsValidWaypoint(i)
                ? Color.cyan
                : Color.red;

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
            IsValidWaypoint(currentWaypoint))
        {
            Gizmos.color = Color.yellow;

            Gizmos.DrawLine(
                transform.position,
                waypoints[currentWaypoint].position
            );
        }
    }
}
