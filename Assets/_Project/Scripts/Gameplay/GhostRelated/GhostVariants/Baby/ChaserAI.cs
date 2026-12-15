using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class ChaserAI : MonoBehaviour
{
    public enum ChaserState
    {
        Patrolling,
        Chasing,
        Attacking,
        Searching
    }

    [Header("Current State")]
    public ChaserState currentState =
        ChaserState.Patrolling;

    [Header("References")]
    public Transform player;
    public PlayerHealth playerHealth;
    public Transform eyes;
    public Transform playerAimTarget;
    public GhostTerritory territory;
    public Renderer enemyRenderer;

    [Header("Materials")]
    public Material passiveMaterial;
    public Material enragedMaterial;
    public Material attackingMaterial;

    [Header("Health")]
    [Min(1f)]
    public float maxHealth = 150f;
    public float currentHealth;

    [Header("Patrolling")]
    public Transform[] waypoints;
    public bool randomWaypoints = true;
    public float patrolSpeed = 2f;
    public float waypointWaitTime = 2f;
    public float waypointArrivalDistance = 0.4f;

    [Header("Detection")]
    public float detectionRadius = 12f;

    [Range(0f, 360f)]
    public float fieldOfView = 120f;

    public LayerMask obstructionLayers;
    public float detectionInterval = 0.1f;
    public float loseSightDelay = 2f;

    [Header("Chasing")]
    public float chaseSpeed = 5f;
    [Min(0f)] public float turnSpeedDegrees = 720f;
    public float repathInterval = 0.15f;

    [Header("Searching")]
    public float searchDuration = 5f;

    [Header("Attacking")]
    public float attackDistance = 1.5f;
    public float attackWindup = 0.5f;
    public float attackCooldown = 1.2f;
    public int attackDamage = 20;

    [Header("Flashlight")]
    [Range(0f, 1f)]
    public float flashlightSpeedMultiplier = 0.8f;

    [Header("Optimization")]
    public float simplifiedPatrolMultiplier = 0.5f;
    public float simplifiedDecisionInterval = 0.3f;

    [Header("Debug")]
    public bool debugLogs = true;

    [SerializeField] private bool playerVisible;
    [SerializeField] private bool simplifiedAI;
    [SerializeField] private bool exposedToLight;
    [SerializeField] private int currentWaypoint = -1;
    [SerializeField] private Vector3 lastKnownPosition;

    private NavMeshAgent agent;
    private NavMeshPath reusablePath;

    private float detectionTimer;
    private float repathTimer;
    private float lostSightTimer;
    private float searchTimer;
    private float attackTimer;
    private float cooldownTimer;
    private float waypointTimer;
    private float simplifiedTimer;

    private float lastLightHitTime = -Mathf.Infinity;

    private bool waitingAtWaypoint;
    private bool isDead;

    public bool IsDead => isDead;

    // The Chaser does not have I-frames.
    public bool IsInvulnerable => false;

    private float MovementMultiplier =>
        exposedToLight
        ? flashlightSpeedMultiplier
        : 1f;

    private bool AgentReady =>
        agent != null &&
        agent.enabled &&
        agent.isOnNavMesh;

    private bool PlayerWithinTerritory =>
        player != null &&
        (
            territory == null ||
            territory.ContainsPosition(player.position)
        );

    // ========================================
    // INITIALIZATION
    // ========================================

    void Awake()
    {

        agent = GetComponent<NavMeshAgent>();
        reusablePath = new NavMeshPath();

        currentHealth = Mathf.Max(1f, maxHealth);

        if (territory == null)
            territory = GetComponent<GhostTerritory>();

        if (enemyRenderer == null)
            enemyRenderer =
                GetComponentInChildren<Renderer>();

        if (eyes == null)
            eyes = transform;

        // NavMesh handles navigation.
        // We apply its movement ourselves so that
        // territory boundaries can be enforced.
        agent.updatePosition = false;
        agent.updateRotation = false;
    }

    void Start()
    {
        // Disable the standard ghost controller.
        // It remains available as a weapon adapter.
        GhostAI standardGhost = GetComponent<GhostAI>();

        if (standardGhost != null)
        {
            if (player == null)
                player = standardGhost.player;

            standardGhost.enabled = false;
        }

        if (player != null && playerHealth == null)
        {
            playerHealth =
                player.GetComponentInParent<PlayerHealth>();

            if (playerHealth == null)
            {
                playerHealth =
                    player.GetComponentInChildren<PlayerHealth>();
            }
        }

        if (!AgentReady)
        {
            Debug.LogWarning(
                "[Chaser] Agent is not on a baked NavMesh.",
                this
            );

            return;
        }

        agent.nextPosition = transform.position;

        ChangeState(ChaserState.Patrolling);
    }

    // ========================================
    // MAIN UPDATE
    // ========================================

    void Update()
    {
        if (isDead || !AgentReady)
            return;

        UpdateFlashlightStatus();

        cooldownTimer = Mathf.Max(
            0f,
            cooldownTimer - Time.deltaTime
        );

        bool fullAI = territory == null ||
            territory.UpdateTerritory(player);

        bool wasSimplified = simplifiedAI;

        simplifiedAI = !fullAI;

        // Immediately disengage outside territory.
        if (simplifiedAI || player == null)
        {
            playerVisible = false;
            lostSightTimer = 0f;

            if (currentState != ChaserState.Patrolling)
            {
                ChangeState(ChaserState.Patrolling);
            }

            SimplifiedPatrol();
            return;
        }

        // Force a new detection check on reentry.
        if (wasSimplified)
            detectionTimer = 0f;

        UpdateDetection();

        switch (currentState)
        {
            case ChaserState.Patrolling:
                PatrolBehaviour();
                break;

            case ChaserState.Chasing:
                ChaseBehaviour();
                break;

            case ChaserState.Attacking:
                AttackBehaviour();
                break;

            case ChaserState.Searching:
                SearchBehaviour();
                break;
        }
    }

    // ========================================
    // NAVMESH MOVEMENT
    // ========================================

    void LateUpdate()
    {
        if (isDead || !AgentReady)
            return;

        Vector3 previousPosition =
            transform.position;

        Vector3 desiredPosition =
            agent.nextPosition;

        if (territory != null)
        {
            desiredPosition =
                territory.ConstrainMovement(
                    previousPosition,
                    desiredPosition
                );
        }

        transform.position = desiredPosition;

        // Keep the agent synchronized with
        // the actual restricted position.
        agent.nextPosition = desiredPosition;

        Vector3 movement =
            desiredPosition - previousPosition;

        movement.y = 0f;

        if (movement.sqrMagnitude > 0.00000001f &&
            currentState != ChaserState.Attacking)
        {
            RotateTowards(movement);
        }
    }

    bool SetDestination(Vector3 destination)
    {
        if (!AgentReady)
            return false;

        // Find a nearby position on the NavMesh.
        if (!NavMesh.SamplePosition(
            destination,
            out NavMeshHit hit,
            1.5f,
            agent.areaMask))
        {
            return false;
        }

        if (territory != null &&
            !territory.ContainsPosition(hit.position))
        {
            return false;
        }

        if (!agent.CalculatePath(
            hit.position,
            reusablePath))
        {
            return false;
        }

        if (reusablePath.status !=
            NavMeshPathStatus.PathComplete)
        {
            return false;
        }

        // Reject paths that cross unauthorized rooms.
        if (territory != null)
        {
            Vector3 previous = transform.position;

            foreach (Vector3 corner in reusablePath.corners)
            {
                Vector3 constrained =
                    territory.ConstrainMovement(
                        previous,
                        corner
                    );

                if ((constrained - corner)
                    .sqrMagnitude > 0.0001f)
                {
                    return false;
                }

                previous = corner;
            }
        }

        agent.isStopped = false;

        return agent.SetPath(reusablePath);
    }

    void StopMovement()
    {
        if (!AgentReady)
            return;

        agent.isStopped = true;
        agent.ResetPath();
    }

    void RotateTowards(Vector3 direction)
    {
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.00000001f)
            return;

        Quaternion rotation =
            Quaternion.LookRotation(direction);

        transform.rotation = Quaternion.RotateTowards(
            transform.rotation,
            rotation,
            turnSpeedDegrees * Time.deltaTime
        );
    }

    void FacePlayer()
    {
        if (player != null)
        {
            RotateTowards(
                player.position - transform.position
            );
        }
    }

    // ========================================
    // STATE MACHINE
    // ========================================

    void ChangeState(ChaserState newState)
    {
        currentState = newState;

        StopMovement();

        switch (newState)
        {
            case ChaserState.Patrolling:

                waitingAtWaypoint = false;
                waypointTimer = 0f;
                currentWaypoint = -1;
                simplifiedTimer = 0f;

                ChooseNextWaypoint();
                break;

            case ChaserState.Chasing:

                repathTimer = 0f;
                if (playerVisible) lostSightTimer = 0f;
                break;

            case ChaserState.Attacking:

                attackTimer = attackWindup;
                break;

            case ChaserState.Searching:

                searchTimer = searchDuration;

                SetDestination(lastKnownPosition);
                break;
        }

        UpdateMaterial();

        if (debugLogs)
        {
            Debug.Log(
                "[Chaser] State: " + newState,
                this
            );
        }
    }

    // ========================================
    // PLAYER DETECTION
    // ========================================

    void UpdateDetection()
    {
        detectionTimer -= Time.deltaTime;

        if (detectionTimer > 0f)
            return;

        detectionTimer = Mathf.Max(
            0.02f,
            detectionInterval
        );

        playerVisible = CanSeePlayer(true);

        if (playerVisible)
        {
            lastKnownPosition = player.position;
            lostSightTimer = 0f;
        }
    }

    bool CanSeePlayer(bool checkFieldOfView)
    {
        if (!PlayerWithinTerritory)
            return false;

        Transform target = playerAimTarget != null &&
            (playerAimTarget == player || playerAimTarget.IsChildOf(player))
            ? playerAimTarget
            : player;

        Vector3 origin = eyes != null
            ? eyes.position
            : transform.position;

        Vector3 direction =
            target.position - origin;

        float distance = direction.magnitude;

        if (distance > detectionRadius)
            return false;

        if (checkFieldOfView)
        {
            Vector3 horizontalDirection = direction;
            horizontalDirection.y = 0f;

            if (horizontalDirection.sqrMagnitude > 0.001f &&
                Vector3.Angle(
                    Vector3.ProjectOnPlane(eyes != null ? eyes.forward : transform.forward, Vector3.up),
                    horizontalDirection
                ) > fieldOfView * 0.5f)
            {
                return false;
            }
        }

        if (distance > 0.001f &&
            Physics.Raycast(
                origin,
                direction.normalized,
                distance,
                obstructionLayers,
                QueryTriggerInteraction.Ignore))
        {
            return false;
        }

        return true;
    }

    // ========================================
    // PATROLLING
    // ========================================

    void PatrolBehaviour()
    {
        if (playerVisible)
        {
            ChangeState(ChaserState.Chasing);
            return;
        }

        agent.speed =
            patrolSpeed * MovementMultiplier;

        UpdatePatrol(Time.deltaTime);
    }

    void SimplifiedPatrol()
    {
        // Movement remains smooth.
        // Only waypoint decisions are throttled.
        agent.speed =
            patrolSpeed *
            simplifiedPatrolMultiplier *
            MovementMultiplier;

        simplifiedTimer += Time.deltaTime;

        if (simplifiedTimer <
            simplifiedDecisionInterval)
        {
            return;
        }

        float elapsedTime = simplifiedTimer;
        simplifiedTimer = 0f;

        UpdatePatrol(elapsedTime);
    }

    void UpdatePatrol(float dt)
    {
        if (waitingAtWaypoint)
        {
            waypointTimer -= dt;

            if (waypointTimer <= 0f)
            {
                waitingAtWaypoint = false;
                ChooseNextWaypoint();
            }

            return;
        }

        if (currentWaypoint < 0)
        {
            ChooseNextWaypoint();
            return;
        }

        if (agent.pathPending)
            return;

        if (!agent.hasPath ||
            agent.pathStatus != NavMeshPathStatus.PathComplete ||
            agent.remainingDistance <=
            Mathf.Max(
                waypointArrivalDistance,
                agent.stoppingDistance
            ))
        {
            StopMovement();

            waitingAtWaypoint = true;
            waypointTimer = waypointWaitTime;
        }
    }

    void ChooseNextWaypoint()
    {
        if (waypoints == null ||
            waypoints.Length == 0)
        {
            currentWaypoint = -1;
            return;
        }

        int start = randomWaypoints
            ? Random.Range(0, waypoints.Length)
            : (currentWaypoint + 1) % waypoints.Length;

        for (int i = 0; i < waypoints.Length; i++)
        {
            int index =
                (start + i) % waypoints.Length;

            if (waypoints[index] == null)
                continue;

            if (index == currentWaypoint &&
                waypoints.Length > 1)
            {
                continue;
            }

            if (SetDestination(
                waypoints[index].position))
            {
                currentWaypoint = index;
                return;
            }
        }

        // Retry later if no valid path exists.
        currentWaypoint = -1;
        waitingAtWaypoint = true;
        waypointTimer = waypointWaitTime;
    }

    // ========================================
    // CHASING
    // ========================================

    void ChaseBehaviour()
    {
        agent.speed =
            chaseSpeed * MovementMultiplier;

        if (playerVisible)
        {
            lostSightTimer = 0f;
        }
        else
        {
            lostSightTimer += Time.deltaTime;

            if (lostSightTimer >= loseSightDelay)
            {
                ChangeState(ChaserState.Searching);
                return;
            }
        }

        if (cooldownTimer <= 0f &&
            IsWithinAttackDistance() &&
            CanSeePlayer(true))
        {
            ChangeState(ChaserState.Attacking);
            return;
        }

        repathTimer -= Time.deltaTime;

        if (repathTimer <= 0f)
        {
            repathTimer = Mathf.Max(
                0.05f,
                repathInterval
            );

            // Never track the player's real position
            // while they are hidden.
            if (!SetDestination(lastKnownPosition))
            {
                StopMovement();
            }
        }
    }

    // ========================================
    // ATTACKING
    // ========================================

    bool IsWithinAttackDistance()
    {
        if (player == null)
            return false;

        return Vector3.Distance(
            transform.position,
            player.position
        ) <= attackDistance;
    }

    void AttackBehaviour()
    {
        // Cancel the attack if the player escapes.
        if (!IsWithinAttackDistance() ||
            !CanSeePlayer(true))
        {
            ChangeState(ChaserState.Chasing);
            return;
        }

        FacePlayer();
        attackTimer -= Time.deltaTime;

        if (attackTimer > 0f)
            return;

        if (playerHealth != null)
        {
            playerHealth.TakeDamage(attackDamage);

            if (debugLogs)
            {
                Debug.Log(
                    "[Chaser] Player hit! Damage: " +
                    attackDamage +
                    " | Player HP: " +
                    playerHealth.Current,
                    this
                );
            }
        }

        cooldownTimer = attackCooldown;

        ChangeState(ChaserState.Chasing);
    }

    // ========================================
    // SEARCHING
    // ========================================

    void SearchBehaviour()
    {
        if (playerVisible)
        {
            ChangeState(ChaserState.Chasing);
            return;
        }

        agent.speed =
            patrolSpeed * MovementMultiplier;

        searchTimer -= Time.deltaTime;

        if (searchTimer <= 0f)
        {
            ChangeState(ChaserState.Patrolling);
            return;
        }

        if (!agent.pathPending &&
            agent.remainingDistance <=
            waypointArrivalDistance)
        {
            StopMovement();

            // Look around the last known location.
            transform.Rotate(
                0f,
                90f * Time.deltaTime,
                0f
            );
        }
    }

    // ========================================
    // FLASHLIGHT
    // ========================================

    void UpdateFlashlightStatus()
    {
        exposedToLight =
            Time.time - lastLightHitTime <= 0.1f;
    }

    public void ReceiveFlashlightDamage(float damage)
    {
        if (isDead || damage <= 0f)
            return;

        lastLightHitTime = Time.time;
        exposedToLight = true;

        TakeDamage(damage);
    }

    // ========================================
    // PROJECTILE DAMAGE
    // ========================================

    public void ReceiveProjectileDamage(
        float damage,
        Vector3 hitDirection)
    {
        if (isDead || damage <= 0f)
            return;

        // Hit direction is intentionally ignored.
        // Projectiles cannot knock the Chaser back.
        TakeDamage(damage);

        if (debugLogs)
        {
            Debug.Log(
                "[Chaser] Projectile hit!" +
                " | Remaining HP: " + currentHealth,
                this
            );
        }
    }

    // ========================================
    // HEALTH
    // ========================================

    public void TakeDamage(float damage)
    {
        if (isDead || damage <= 0f)
            return;

        currentHealth = Mathf.Max(
            0f,
            currentHealth - damage
        );

        if (currentHealth <= 0f)
            Die();
    }

    void Die()
    {
        if (isDead)
            return;

        isDead = true;

        StopMovement();

        if (debugLogs)
        {
            Debug.Log(
                "[Chaser] Destroyed.",
                this
            );
        }

        Destroy(gameObject);
    }

    // ========================================
    // MATERIALS
    // ========================================

    void UpdateMaterial()
    {
        if (enemyRenderer == null)
            return;

        Material material = null;

        switch (currentState)
        {
            case ChaserState.Patrolling:
                material = passiveMaterial;
                break;

            case ChaserState.Chasing:
            case ChaserState.Searching:
                material = enragedMaterial;
                break;

            case ChaserState.Attacking:
                material = attackingMaterial;
                break;
        }

        if (material != null)
            enemyRenderer.sharedMaterial = material;
    }

    // ========================================
    // DEBUG
    // ========================================

    [ContextMenu("Test Damage")]
    void TestDamage()
    {
        if (Application.isPlaying)
            TakeDamage(15f);
    }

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
        Vector3 origin = eyes != null
            ? eyes.position
            : transform.position;

        Gizmos.color = Color.green;
        DrawVisionSector(origin, eyes != null ? eyes.forward : transform.forward, detectionRadius, fieldOfView);

        Gizmos.color = Color.red;

        Gizmos.DrawWireSphere(
            transform.position,
            attackDistance
        );

        if (Application.isPlaying)
        {
            Gizmos.color = Color.yellow;

            Gizmos.DrawWireSphere(
                lastKnownPosition,
                0.3f
            );
        }

        if (waypoints == null)
            return;

        Gizmos.color = Color.cyan;

        foreach (Transform waypoint in waypoints)
        {
            if (waypoint != null)
            {
                Gizmos.DrawWireSphere(
                    waypoint.position,
                    0.3f
                );
            }
        }
    }
}
