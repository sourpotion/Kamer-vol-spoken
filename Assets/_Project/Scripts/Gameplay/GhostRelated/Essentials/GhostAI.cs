using UnityEngine;

public class GhostAI : MonoBehaviour
{
    public enum GhostState
    {
        Passive,
        Aggravated,
        Warning,
        Attacking,
        Retreating,
        Cooldown,
        Knockback,
        Wandering
    }

    [Header("Current State")]
    public GhostState currentState = GhostState.Passive;

    [Header("Shared References")]
    public Transform player;
    public PlayerHealth playerHealth;
    public Renderer ghostRenderer;
    public GhostWandering wandering;
    public GhostTerritory territory;
    [SerializeField] private LandlordGhost landlord;

    public bool IsImmortal =>
        landlord != null && landlord.IsImmortal;

    [Header("Materials")]
    public Material passiveMaterial;
    public Material aggravatedMaterial;
    public Material attackingMaterial;

    [Header("Health")]
    [Min(1f)]
    public float maxHealth = 100f;

    public float currentHealth;

    [Range(0.01f, 1f)]
    public float healthThreshold = 0.35f;

    [Header("Flashlight Effects")]
    [Range(0f, 1f)]
    public float flashlightSpeedMultiplier = 0.15f;

    public float invulnerabilityDuration = 3f;

    [Header("Combat Debug")]
    [SerializeField] private bool isExposedToLight;
    [SerializeField] private bool isInvulnerable;
    [SerializeField] private float invulnerabilityTimer;
    [SerializeField] private float nextHealthThreshold;

    [Header("Movement")]
    public float orbitDistance = 6f;
    public float passiveSpeed = 2f;
    public float aggravatedSpeed = 4f;
    public float orbitSpeed = 20f;
    public float rotationSpeed = 5f;

    [Header("Random Movement")]
    public float minBehaviourDuration = 2f;
    public float maxBehaviourDuration = 5f;
    public float minOrbitDistance = 4.5f;
    public float maxOrbitDistance = 8f;
    public float distanceChangeSpeed = 2f;

    [Range(0f, 1f)]
    public float stopChance = 0.25f;

    [Header("Floating")]
    public float floatAmplitude = 0.3f;
    public float floatFrequency = 1.5f;

    [Header("Aggravation")]
    public float aggravation = 0f;
    public float aggravationRadius = 4f;
    public float maxAggravation = 100f;
    public float aggravationRate = 10f;
    public float calmRate = 5f;

    [Header("Warning")]
    public float warningDuration = 2f;

    [Header("Attack")]
    public float chargeSpeed = 12f;
    public float chargeDuration = 2f;
    public float attackDistance = 1f;

    [Min(0)]
    public int attackDamage = 25;

    [Header("Retreat")]
    public float retreatSpeed = 6f;
    public float retreatDuration = 1f;

    [Range(0.5f, 0.99f)]
    public float retreatAggravation = 0.75f;

    public string repelTag = "GhostRepellent";

    [Header("Knockback")]
    public float knockbackSpeed = 10f;
    public float knockbackDuration = 0.3f;

    [Header("Cooldown")]
    public float cooldownDuration = 3f;

    [Header("Territory Debug")]
    [SerializeField] private bool simplifiedAI;
    [SerializeField] private bool playerDetected;

    [Header("Variant Debug")]
    [SerializeField] private ChaserAI chaser;
    [SerializeField] private bool usingChaserAI;
    [SerializeField] private MonoBehaviour activeModifier;

    [Header("Debug Settings")]
    public bool debugLogs = true;

    // ========================================
    // PRIVATE VARIABLES
    // ========================================

    private float orbitAngle;
    private float orbitDirection = 1f;

    private float currentOrbitDistance;
    private float targetOrbitDistance;

    private float behaviourTimer;
    private float stateTimer;

    private float baseHeight;
    private float floatOffset;

    private bool isObserving;
    private bool isDead;

    private Vector3 retreatDirection;
    private Vector3 knockbackDirection;

    private float lastLightHitTime = -Mathf.Infinity;

    // ========================================
    // PUBLIC PROPERTIES
    // ========================================

    public bool IsChaser => usingChaserAI;

    public bool IsDead =>
        usingChaserAI && chaser != null
        ? chaser.IsDead
        : isDead;

    public bool IsInvulnerable =>
        usingChaserAI && chaser != null
        ? chaser.IsInvulnerable
        : isInvulnerable;

    public bool IsExposedToLight =>
        usingChaserAI
        ? Time.time - lastLightHitTime <= 0.1f
        : isExposedToLight;

    public float CurrentHealth =>
        usingChaserAI && chaser != null
        ? chaser.currentHealth
        : currentHealth;

    public float MaximumHealth =>
        usingChaserAI && chaser != null
        ? chaser.maxHealth
        : maxHealth;

    public bool HasActiveModifier =>
        activeModifier != null;

    public MonoBehaviour ActiveModifier =>
        activeModifier;

    public bool IsSimplified => simplifiedAI;

    public bool PlayerDetected => playerDetected;

    public bool PlayerWithinTerritory =>
        player != null &&
        (
            territory == null ||
            territory.ContainsPosition(player.position)
        );

    private float MovementMultiplier =>
        isExposedToLight && !isInvulnerable
        ? flashlightSpeedMultiplier
        : 1f;

    // ========================================
    // INITIALIZATION
    // ========================================

    void Awake()
    {
        ResolveSharedReferences();

        landlord = GetComponent<LandlordGhost>();

        chaser = GetComponent<ChaserAI>();
        usingChaserAI = chaser != null;

        maxHealth = Mathf.Max(1f, maxHealth);
        currentHealth = maxHealth;

        isDead = false;
        isInvulnerable = false;
        isExposedToLight = false;

        simplifiedAI = false;
        playerDetected = false;

        invulnerabilityTimer = 0f;
        lastLightHitTime = -Mathf.Infinity;

        activeModifier = null;

        healthThreshold = Mathf.Clamp(
            healthThreshold,
            0.01f,
            1f
        );

        nextHealthThreshold =
            maxHealth * (1f - healthThreshold);

        if (wandering != null)
            wandering.territory = territory;

        // Transfer references before Start runs.
        if (usingChaserAI)
        {
            ConfigureChaser();
        }
    }

    void Start()
    {
        if (usingChaserAI)
        {
            ConfigureChaser();

            // Only the Chaser handles movement.
            enabled = false;
            return;
        }

        ResolveSharedReferences();

        if (player == null && debugLogs)
        {
            Debug.LogWarning(
                "[GhostAI] No player assigned.",
                this
            );
        }

        if (playerHealth == null && debugLogs)
        {
            Debug.LogWarning(
                "[GhostAI] PlayerHealth not found.",
                this
            );
        }

        baseHeight = transform.position.y;

        floatOffset = Random.Range(
            0f,
            Mathf.PI * 2f
        );

        currentOrbitDistance = orbitDistance;
        targetOrbitDistance = orbitDistance;

        if (territory != null)
        {
            simplifiedAI =
                !territory.UpdateTerritory(player);
        }

        ChangeState(
            wandering != null || simplifiedAI
            ? GhostState.Wandering
            : GhostState.Passive
        );
    }

    // ========================================
    // SHARED REFERENCES
    // ========================================

    void ResolveSharedReferences()
    {
        if (ghostRenderer == null)
        {
            ghostRenderer =
                GetComponentInChildren<Renderer>();
        }

        if (wandering == null)
        {
            wandering =
                GetComponent<GhostWandering>();
        }

        if (territory == null)
        {
            territory =
                GetComponent<GhostTerritory>();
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
    }

    // ========================================
    // CHASER INTEGRATION
    // ========================================

    void ConfigureChaser()
    {
        if (chaser == null)
            return;

        // GhostAI is the primary reference source.

        if (player != null)
            chaser.player = player;

        if (playerHealth != null)
            chaser.playerHealth = playerHealth;

        if (ghostRenderer != null)
            chaser.enemyRenderer = ghostRenderer;

        if (territory != null)
            chaser.territory = territory;

        // Reuse standard materials unless the
        // Chaser has its own materials assigned.

        if (chaser.passiveMaterial == null)
            chaser.passiveMaterial = passiveMaterial;

        if (chaser.enragedMaterial == null)
            chaser.enragedMaterial = aggravatedMaterial;

        if (chaser.attackingMaterial == null)
            chaser.attackingMaterial = attackingMaterial;

        // Reuse waypoints if the Chaser has none.
        if (wandering != null &&
            (chaser.waypoints == null ||
             chaser.waypoints.Length == 0))
        {
            chaser.waypoints = wandering.waypoints;
        }

        if (wandering != null)
            wandering.enabled = false;

        if (debugLogs)
        {
            Debug.Log(
                "[GhostAI] Chaser controller configured.",
                this
            );
        }
    }

    void SyncChaserHealth()
    {
        if (chaser != null)
            currentHealth = chaser.currentHealth;
    }

    // ========================================
    // MAIN UPDATE
    // ========================================

    void Update()
    {
        if (usingChaserAI || isDead)
            return;

        UpdateFlashlightStatus();

        bool fullAI = territory == null ||
            territory.UpdateTerritory(player);

        bool wasSimplified = simplifiedAI;

        simplifiedAI = !fullAI;

        // ====================================
        // SIMPLIFIED AI
        // ====================================

        if (simplifiedAI)
        {
            playerDetected = false;

            if (!wasSimplified)
            {
                activeModifier = null;

                if (wandering != null)
                    wandering.ResetDetection();

                if (currentState != GhostState.Retreating &&
                    currentState != GhostState.Knockback)
                {
                    ChangeState(GhostState.Wandering);
                }
            }

            if (currentState == GhostState.Retreating)
            {
                RetreatBehaviour();
                return;
            }

            if (currentState == GhostState.Knockback)
            {
                KnockbackBehaviour();
                return;
            }

            SimplifiedBehaviour();
            return;
        }

        // ====================================
        // FULL AI
        // ====================================

        playerDetected = wandering != null
            ? wandering.UpdateDetection(player)
            : player != null;

        if (currentState == GhostState.Retreating)
        {
            RetreatBehaviour();
            return;
        }

        if (currentState == GhostState.Knockback)
        {
            KnockbackBehaviour();
            return;
        }

        if (!playerDetected)
        {
            if (currentState != GhostState.Wandering)
                ChangeState(GhostState.Wandering);

            WanderingBehaviour();
            return;
        }

        if (player == null)
            return;

        if (currentState == GhostState.Wandering)
        {
            baseHeight = transform.position.y;

            ChangeState(
                aggravation >= maxAggravation * 0.5f
                ? GhostState.Aggravated
                : GhostState.Passive
            );
        }

        // ====================================
        // VARIANT MODIFIERS
        // ====================================

        if (activeModifier != null)
        {
            if (IsModifierActive(activeModifier))
            {
                FacePlayer();
                return;
            }

            EndModifier(activeModifier);
        }

        switch (currentState)
        {
            case GhostState.Passive:
                PassiveBehaviour();
                break;

            case GhostState.Aggravated:
                AggravatedBehaviour();
                break;

            case GhostState.Warning:
                WarningBehaviour();
                break;

            case GhostState.Attacking:
                AttackBehaviour();
                break;

            case GhostState.Cooldown:
                CooldownBehaviour();
                break;
        }
    }

    public bool TryExternalKnockback(Vector3 direction)
    {
        if (usingChaserAI ||
            isDead ||
            isInvulnerable ||
            currentState == GhostState.Retreating ||
            currentState == GhostState.Knockback)
        {
            return false;
        }

        ApplyKnockback(direction);

        return currentState == GhostState.Knockback;
    }

    // ========================================
    // SIMPLIFIED AI
    // ========================================

    void SimplifiedBehaviour()
    {
        if (currentState != GhostState.Wandering)
            ChangeState(GhostState.Wandering);

        aggravation = Mathf.MoveTowards(
            aggravation,
            0f,
            Mathf.Max(0f, calmRate) * Time.deltaTime
        );

        if (wandering == null)
            return;

        // Movement remains smooth while combat
        // and detection processing are skipped.

        float speedMultiplier = territory != null
            ? territory.simplifiedWanderSpeed
            : 0.5f;

        wandering.Wander(
            MovementMultiplier *
            Mathf.Max(0f, speedMultiplier)
        );
    }

    void WanderingBehaviour()
    {
        aggravation = Mathf.MoveTowards(
            aggravation,
            0f,
            Mathf.Max(0f, calmRate) * Time.deltaTime
        );

        if (wandering != null)
            wandering.Wander(MovementMultiplier);
    }

    // ========================================
    // MODIFIER SYSTEM
    // ========================================

    public bool TryStartModifier(MonoBehaviour modifier)
    {
        if (usingChaserAI ||
            modifier == null ||
            modifier == this ||
            modifier == wandering ||
            modifier == territory ||
            modifier.gameObject != gameObject ||
            !modifier.isActiveAndEnabled ||
            player == null ||
            !PlayerWithinTerritory ||
            simplifiedAI ||
            !playerDetected ||
            isDead ||
            isInvulnerable ||
            activeModifier != null ||
            currentState != GhostState.Aggravated)
        {
            return false;
        }

        activeModifier = modifier;

        if (debugLogs)
        {
            Debug.Log(
                "[GhostAI] Modifier started: " +
                modifier.GetType().Name,
                this
            );
        }

        return true;
    }

    public bool IsModifierActive(MonoBehaviour modifier)
    {
        return !usingChaserAI &&
               modifier != null &&
               modifier.isActiveAndEnabled &&
               activeModifier == modifier &&
               player != null &&
               PlayerWithinTerritory &&
               playerDetected &&
               !simplifiedAI &&
               !isDead &&
               !isInvulnerable &&
               currentState == GhostState.Aggravated;
    }

    public void EndModifier(MonoBehaviour modifier)
    {
        if (modifier == null ||
            activeModifier != modifier)
        {
            return;
        }

        activeModifier = null;

        if (!isDead &&
            currentState == GhostState.Aggravated &&
            PlayerWithinTerritory &&
            !simplifiedAI)
        {
            UpdateOrbitAngle();
            ChooseRandomBehaviour();
            UpdateMaterial();
        }

        if (debugLogs)
        {
            Debug.Log(
                "[GhostAI] Modifier ended: " +
                modifier.GetType().Name,
                this
            );
        }
    }

    // ========================================
    // STATE MACHINE
    // ========================================

    void ChangeState(GhostState newState)
    {
        if (usingChaserAI)
            return;

        if (newState != GhostState.Aggravated)
            activeModifier = null;

        currentState = newState;

        switch (newState)
        {
            case GhostState.Wandering:

                activeModifier = null;

                if (wandering != null)
                    wandering.BeginWandering();

                break;

            case GhostState.Passive:
            case GhostState.Aggravated:

                UpdateOrbitAngle();
                ChooseRandomBehaviour();
                break;

            case GhostState.Warning:

                stateTimer = warningDuration;
                break;

            case GhostState.Attacking:

                stateTimer = chargeDuration;
                break;

            case GhostState.Retreating:

                stateTimer = retreatDuration;
                break;

            case GhostState.Knockback:

                stateTimer = knockbackDuration;
                break;

            case GhostState.Cooldown:

                stateTimer = cooldownDuration;
                aggravation = 0f;

                UpdateOrbitAngle();
                ChooseRandomBehaviour();
                break;
        }

        UpdateMaterial();

        if (debugLogs)
        {
            Debug.Log(
                "[GhostAI] State: " + newState,
                this
            );
        }
    }

    // ========================================
    // MATERIAL SYSTEM
    // ========================================

    void UpdateMaterial()
    {
        if (usingChaserAI || ghostRenderer == null)
            return;

        Material targetMaterial = null;

        switch (currentState)
        {
            case GhostState.Wandering:
            case GhostState.Passive:
            case GhostState.Cooldown:

                targetMaterial = passiveMaterial;
                break;

            case GhostState.Aggravated:
            case GhostState.Retreating:
            case GhostState.Knockback:

                targetMaterial = aggravatedMaterial;
                break;

            case GhostState.Warning:
            case GhostState.Attacking:

                targetMaterial = attackingMaterial;
                break;
        }

        if (targetMaterial != null)
            ghostRenderer.sharedMaterial = targetMaterial;
    }

    // ========================================
    // TERRITORY RESTRICTED MOVEMENT
    // ========================================

    void MoveGhost(Vector3 desiredPosition)
    {
        if (territory != null)
        {
            desiredPosition =
                territory.ConstrainMovement(
                    transform.position,
                    desiredPosition
                );
        }

        transform.position = desiredPosition;
    }

    // ========================================
    // PASSIVE STATE
    // ========================================

    void PassiveBehaviour()
    {
        RandomMovement(passiveSpeed, orbitSpeed);

        UpdateAggravation();

        if (aggravation >= maxAggravation)
        {
            ChangeState(GhostState.Warning);
        }
        else if (aggravation >= maxAggravation * 0.5f)
        {
            ChangeState(GhostState.Aggravated);
        }
    }

    // ========================================
    // AGGRAVATED STATE
    // ========================================

    void AggravatedBehaviour()
    {
        RandomMovement(
            aggravatedSpeed,
            orbitSpeed * 1.5f
        );

        UpdateAggravation();

        if (aggravation >= maxAggravation)
        {
            ChangeState(GhostState.Warning);
        }
        else if (aggravation < maxAggravation * 0.5f)
        {
            ChangeState(GhostState.Passive);
        }
    }

    // ========================================
    // WARNING STATE
    // ========================================

    void WarningBehaviour()
    {
        if (!PlayerWithinTerritory)
        {
            ChangeState(GhostState.Wandering);
            return;
        }

        FacePlayer();

        stateTimer -= Time.deltaTime;

        if (stateTimer <= 0f)
            ChangeState(GhostState.Attacking);
    }

    // ========================================
    // ATTACKING STATE
    // ========================================

    void AttackBehaviour()
    {
        if (!PlayerWithinTerritory)
        {
            ChangeState(GhostState.Wandering);
            return;
        }

        stateTimer -= Time.deltaTime;

        FacePlayer();

        Vector3 desiredPosition =
            Vector3.MoveTowards(
                transform.position,
                player.position,
                chargeSpeed *
                MovementMultiplier *
                Time.deltaTime
            );

        MoveGhost(desiredPosition);

        float distance = Vector3.Distance(
            transform.position,
            player.position
        );

        if (distance <= attackDistance)
        {
            if (playerHealth != null)
            {
                int previousHealth =
                    playerHealth.Current;

                playerHealth.TakeDamage(attackDamage);

                if (debugLogs)
                {
                    Debug.Log(
                        "[GhostAI] Player hit!" +
                        " Damage: " +
                        (previousHealth - playerHealth.Current) +
                        " | Remaining HP: " +
                        playerHealth.Current,
                        this
                    );
                }
            }

            ChangeState(GhostState.Cooldown);
        }
        else if (stateTimer <= 0f)
        {
            ChangeState(GhostState.Cooldown);
        }
    }

    // ========================================
    // RETREATING STATE
    // ========================================

    void RetreatBehaviour()
    {
        float moveTime = Mathf.Min(
            Time.deltaTime,
            Mathf.Max(0f, stateTimer)
        );

        MoveGhost(
            transform.position +
            retreatDirection *
            retreatSpeed *
            moveTime
        );

        stateTimer -= Time.deltaTime;

        FacePlayer();

        if (stateTimer <= 0f)
        {
            aggravation =
                maxAggravation * retreatAggravation;

            if (isInvulnerable)
            {
                invulnerabilityTimer =
                    invulnerabilityDuration;
            }

            ResumeAfterDamageReaction();
        }
    }

    // ========================================
    // KNOCKBACK STATE
    // ========================================

    void KnockbackBehaviour()
    {
        float moveTime = Mathf.Min(
            Time.deltaTime,
            Mathf.Max(0f, stateTimer)
        );

        MoveGhost(
            transform.position +
            knockbackDirection *
            knockbackSpeed *
            moveTime
        );

        stateTimer -= Time.deltaTime;

        FacePlayer();

        if (stateTimer <= 0f)
        {
            aggravation =
                maxAggravation * retreatAggravation;

            ResumeAfterDamageReaction();
        }
    }

    void ResumeAfterDamageReaction()
    {
        if (simplifiedAI ||
            !PlayerWithinTerritory ||
            !playerDetected)
        {
            ChangeState(GhostState.Wandering);
        }
        else
        {
            ChangeState(GhostState.Aggravated);
        }
    }

    // ========================================
    // COOLDOWN STATE
    // ========================================

    void CooldownBehaviour()
    {
        stateTimer -= Time.deltaTime;

        RandomMovement(passiveSpeed, orbitSpeed);

        if (stateTimer <= 0f)
            ChangeState(GhostState.Passive);
    }

    // ========================================
    // AGGRAVATION
    // ========================================

    void UpdateAggravation()
    {
        if (!PlayerWithinTerritory)
            return;

        float distance = Vector3.Distance(
            transform.position,
            player.position
        );

        if (distance <= aggravationRadius)
        {
            aggravation +=
                aggravationRate * Time.deltaTime;
        }
        else
        {
            aggravation -=
                calmRate * Time.deltaTime;
        }

        aggravation = Mathf.Clamp(
            aggravation,
            0f,
            maxAggravation
        );
    }

    // ========================================
    // RANDOM MOVEMENT
    // ========================================

    void ChooseRandomBehaviour()
    {
        bool aggravated =
            currentState == GhostState.Aggravated;

        behaviourTimer = Random.Range(
            minBehaviourDuration,
            Mathf.Max(
                minBehaviourDuration,
                maxBehaviourDuration
            )
        );

        if (aggravated)
            behaviourTimer *= 0.5f;

        orbitDirection =
            Random.value < 0.5f ? -1f : 1f;

        float chance = aggravated
            ? stopChance * 0.4f
            : stopChance;

        isObserving = Random.value < chance;

        float minimumDistance = aggravated
            ? minOrbitDistance * 0.7f
            : minOrbitDistance;

        targetOrbitDistance = Random.Range(
            minimumDistance,
            Mathf.Max(
                minimumDistance,
                maxOrbitDistance
            )
        );
    }

    void RandomMovement(float speed, float angularSpeed)
    {
        behaviourTimer -= Time.deltaTime;

        if (behaviourTimer <= 0f)
            ChooseRandomBehaviour();

        if (isObserving)
        {
            Vector3 position = transform.position;

            position.y = Mathf.MoveTowards(
                position.y,
                GetFloatHeight(),
                speed *
                MovementMultiplier *
                Time.deltaTime
            );

            MoveGhost(position);
            UpdateOrbitAngle();
        }
        else
        {
            OrbitPlayer(speed, angularSpeed);
        }

        FacePlayer();
    }

    // ========================================
    // ORBIT MOVEMENT
    // ========================================

    void OrbitPlayer(float speed, float angularSpeed)
    {
        if (player == null)
            return;

        orbitAngle +=
            angularSpeed *
            orbitDirection *
            MovementMultiplier *
            Time.deltaTime;

        currentOrbitDistance = Mathf.MoveTowards(
            currentOrbitDistance,
            targetOrbitDistance,
            distanceChangeSpeed *
            MovementMultiplier *
            Time.deltaTime
        );

        float radians =
            orbitAngle * Mathf.Deg2Rad;

        Vector3 offset = new Vector3(
            Mathf.Cos(radians),
            0f,
            Mathf.Sin(radians)
        ) * currentOrbitDistance;

        Vector3 targetPosition =
            player.position + offset;

        targetPosition.y = GetFloatHeight();

        Vector3 desiredPosition =
            Vector3.MoveTowards(
                transform.position,
                targetPosition,
                speed *
                MovementMultiplier *
                Time.deltaTime
            );

        MoveGhost(desiredPosition);

        if ((transform.position - desiredPosition)
            .sqrMagnitude > 0.000001f)
        {
            orbitDirection *= -1f;

            UpdateOrbitAngle();

            targetOrbitDistance = Mathf.Max(
                0.5f,
                targetOrbitDistance * 0.8f
            );
        }
    }

    float GetFloatHeight()
    {
        return baseHeight + Mathf.Sin(
            Time.time * floatFrequency +
            floatOffset
        ) * floatAmplitude;
    }

    void UpdateOrbitAngle()
    {
        if (player == null)
            return;

        Vector3 offset =
            transform.position - player.position;

        orbitAngle = Mathf.Atan2(
            offset.z,
            offset.x
        ) * Mathf.Rad2Deg;
    }

    void FacePlayer()
    {
        if (player == null ||
            simplifiedAI ||
            !PlayerWithinTerritory)
        {
            return;
        }

        Vector3 direction =
            player.position - transform.position;

        direction.y = 0f;

        if (direction.sqrMagnitude < 0.001f)
            return;

        Quaternion targetRotation =
            Quaternion.LookRotation(direction);

        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            targetRotation,
            rotationSpeed * Time.deltaTime
        );
    }

    // ========================================
    // FLASHLIGHT AND INVULNERABILITY
    // ========================================

    void UpdateFlashlightStatus()
    {
        if (isInvulnerable &&
            currentState != GhostState.Retreating)
        {
            invulnerabilityTimer -= Time.deltaTime;

            if (invulnerabilityTimer <= 0f)
            {
                invulnerabilityTimer = 0f;
                isInvulnerable = false;

                if (debugLogs)
                {
                    Debug.Log(
                        "[GhostAI] Vulnerable again.",
                        this
                    );
                }
            }
        }

        isExposedToLight =
            !isInvulnerable &&
            Time.time - lastLightHitTime <= 0.1f;
    }

    // ========================================
    // FLASHLIGHT DAMAGE ROUTING
    // ========================================

    public void ReceiveFlashlightDamage(float damage)
    {
        if (IsDead || damage <= 0f)
            return;

        // Forward damage to the Chaser.
        if (usingChaserAI && chaser != null)
        {
            lastLightHitTime = Time.time;

            chaser.ReceiveFlashlightDamage(damage);

            SyncChaserHealth();
            return;
        }

        if (isInvulnerable)
            return;

        lastLightHitTime = Time.time;
        isExposedToLight = true;

        if (landlord != null)
        {
            landlord.OnFlashlightHit();

            if (landlord.IsImmortal)
                return;
        }

        TakeDamage(damage);
    }

    // ========================================
    // PROJECTILE DAMAGE ROUTING
    // ========================================

    public void ReceiveProjectileDamage(
     float damage,
     Vector3 hitDirection)
    {
        if (IsDead || damage <= 0f)
            return;

        if (usingChaserAI && chaser != null)
        {
            chaser.ReceiveProjectileDamage(
                damage,
                hitDirection
            );

            SyncChaserHealth();
            return;
        }

        if (isInvulnerable)
            return;

        // Landlord-specific projectile behaviour.
        if (landlord != null)
        {
            if (!landlord.IsImmortal)
                TakeDamage(damage);

            if (!IsDead && !IsInvulnerable)
                landlord.OnProjectileHit(hitDirection);

            return;
        }

        // Standard ghost behaviour.
        bool wasAttacking =
            currentState == GhostState.Attacking;

        float previousHealth = currentHealth;

        TakeDamage(damage);

        if (debugLogs)
        {
            Debug.Log(
                "[GhostAI] Projectile hit!" +
                " Damage: " +
                (previousHealth - currentHealth) +
                " | Remaining HP: " + currentHealth,
                this
            );
        }

        if (isDead || isInvulnerable)
            return;

        if (wasAttacking)
            ApplyKnockback(hitDirection);
    }

    // ========================================
    // SHARED DAMAGE SYSTEM
    // ========================================

    public void TakeDamage(float damage)
    {
        if (IsDead || damage <= 0f)
            return;

        if (usingChaserAI && chaser != null)
        {
            chaser.TakeDamage(damage);

            SyncChaserHealth();
            return;
        }

        if (isInvulnerable)
            return;

        // All health damage is blocked until
        // the Landlord's condition is fulfilled.
        if (IsImmortal)
            return;

        float newHealth = Mathf.Max(
            0f,
            currentHealth - damage
        );

        if (nextHealthThreshold > 0.001f &&
            newHealth <= nextHealthThreshold)
        {
            currentHealth = nextHealthThreshold;

            nextHealthThreshold = Mathf.Max(
                0f,
                nextHealthThreshold -
                maxHealth * healthThreshold
            );

            TriggerDamageRetreat();
            return;
        }

        currentHealth = newHealth;

        if (currentHealth <= 0f)
            Die();
    }

    // ========================================
    // HEALTH THRESHOLD RETREAT
    // ========================================

    void TriggerDamageRetreat()
    {
        if (usingChaserAI)
            return;

        isInvulnerable = true;

        invulnerabilityTimer =
            invulnerabilityDuration;

        isExposedToLight = false;
        lastLightHitTime = -Mathf.Infinity;

        activeModifier = null;

        Repel();

        if (debugLogs)
        {
            Debug.Log(
                "[GhostAI] Health threshold reached!" +
                " Remaining HP: " + currentHealth,
                this
            );
        }
    }

    // ========================================
    // PROJECTILE KNOCKBACK
    // ========================================

    void ApplyKnockback(Vector3 direction)
    {
        if (usingChaserAI ||
            isDead ||
            isInvulnerable)
        {
            return;
        }

        direction.y = 0f;

        if (direction.sqrMagnitude < 0.001f)
        {
            direction = -transform.forward;
            direction.y = 0f;
        }

        knockbackDirection = direction.normalized;

        ChangeState(GhostState.Knockback);

        if (debugLogs)
        {
            Debug.Log(
                "[GhostAI] Charge interrupted!",
                this
            );
        }
    }

    // ========================================
    // REPEL SYSTEM
    // ========================================

    public void Repel()
    {
        // Chasers cannot be repelled.
        if (usingChaserAI ||
            isDead ||
            currentState == GhostState.Retreating)
        {
            return;
        }

        retreatDirection = player != null
            ? transform.position - player.position
            : -transform.forward;

        retreatDirection.y = 0f;

        if (retreatDirection.sqrMagnitude < 0.001f)
        {
            retreatDirection = -transform.forward;
            retreatDirection.y = 0f;
        }

        retreatDirection.Normalize();

        ChangeState(GhostState.Retreating);
    }

    void OnTriggerEnter(Collider other)
    {
        if (usingChaserAI ||
            isDead ||
            isInvulnerable)
        {
            return;
        }

        if (string.IsNullOrEmpty(repelTag))
            return;

        if (other.gameObject.tag == repelTag)
            Repel();
    }

    // ========================================
    // DEATH
    // ========================================

    void Die()
    {
        if (isDead)
            return;

        isDead = true;
        currentHealth = 0f;

        activeModifier = null;

        if (debugLogs)
        {
            Debug.Log(
                "[GhostAI] Ghost destroyed!",
                this
            );
        }

        Destroy(gameObject);
    }

    // ========================================
    // DEBUG TOOLS
    // ========================================

    [ContextMenu("Test Damage")]
    void TestDamage()
    {
        if (!Application.isPlaying)
            return;

        float previousHealth = CurrentHealth;

        TakeDamage(15f);

        Debug.Log(
            "[GhostAI] Test Damage: " +
            previousHealth + " -> " +
            CurrentHealth,
            this
        );
    }

    [ContextMenu("Test Repel")]
    void TestRepel()
    {
        if (Application.isPlaying)
            Repel();
    }

    void OnDrawGizmosSelected()
    {
        // Avoid drawing standard ghost gizmos
        // over the Chaser's own detection gizmos.
        if (GetComponent<ChaserAI>() != null)
            return;

        Gizmos.color = Color.yellow;

        Gizmos.DrawWireSphere(
            transform.position,
            aggravationRadius
        );

        Gizmos.color = Color.red;

        Gizmos.DrawWireSphere(
            transform.position,
            attackDistance
        );

        if (player != null)
        {
            Gizmos.color = Color.cyan;

            Gizmos.DrawWireSphere(
                player.position,
                minOrbitDistance
            );

            Gizmos.color = Color.blue;

            Gizmos.DrawWireSphere(
                player.position,
                maxOrbitDistance
            );
        }

        if (Application.isPlaying &&
            isInvulnerable)
        {
            Gizmos.color = Color.magenta;

            Gizmos.DrawWireSphere(
                transform.position,
                1f
            );
        }
    }
}
