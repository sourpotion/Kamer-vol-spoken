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
        Knockback
    }

    [Header("Current State")]
    public GhostState currentState = GhostState.Passive;

    [Header("References")]
    public Transform player;
    public PlayerHealth playerHealth;
    public Renderer ghostRenderer;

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
    public float aggravationRadius = 4f;
    public float aggravation = 0f;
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

    // Private variables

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

    private float MovementMultiplier =>
        isExposedToLight && !isInvulnerable
        ? flashlightSpeedMultiplier
        : 1f;

    // INITIALIZATION

    void Awake()
    {
        currentHealth = maxHealth;

        nextHealthThreshold =
            maxHealth * (1f - healthThreshold);

        if (ghostRenderer == null)
        {
            ghostRenderer =
                GetComponentInChildren<Renderer>();
        }
    }

    void Start()
    {
        if (player == null)
        {
            Debug.LogWarning(
                "Ghost AI has no player assigned."
            );

            return;
        }

        if (playerHealth == null)
        {
            playerHealth =
                player.GetComponentInParent<PlayerHealth>();

            if (playerHealth == null)
            {
                playerHealth =
                    player.GetComponentInChildren<PlayerHealth>();
            }
        }

        baseHeight = transform.position.y;

        floatOffset = Random.Range(
            0f, Mathf.PI * 2f
        );

        currentOrbitDistance = orbitDistance;
        targetOrbitDistance = orbitDistance;

        ChangeState(GhostState.Passive);
    }

    void Update()
    {
        if (player == null || isDead) return;

        UpdateFlashlightStatus();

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

            case GhostState.Retreating:
                RetreatBehaviour();
                break;

            case GhostState.Cooldown:
                CooldownBehaviour();
                break;

            case GhostState.Knockback:
                KnockbackBehaviour();
                break;
        }
    }

    // STATE MACHINE

    void ChangeState(GhostState newState)
    {
        currentState = newState;

        switch (newState)
        {
            case GhostState.Passive:
                UpdateOrbitAngle();
                ChooseRandomBehaviour();
                break;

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

        Debug.Log("Ghost state: " + newState);
    }

    // MATERIAL SYSTEM

    void UpdateMaterial()
    {
        if (ghostRenderer == null) return;

        Material targetMaterial = null;

        switch (currentState)
        {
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
        {
            ghostRenderer.sharedMaterial =
                targetMaterial;
        }
    }

    // PASSIVE STATE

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

    // AGGRAVATED STATE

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

    // WARNING STATE

    void WarningBehaviour()
    {
        FacePlayer();

        stateTimer -= Time.deltaTime;

        if (stateTimer <= 0f)
        {
            ChangeState(GhostState.Attacking);
        }
    }

    // ATTACKING STATE

    void AttackBehaviour()
    {
        stateTimer -= Time.deltaTime;

        FacePlayer();

        transform.position = Vector3.MoveTowards(
            transform.position,
            player.position,
            chargeSpeed
            * MovementMultiplier
            * Time.deltaTime
        );

        float distance = Vector3.Distance(
            transform.position,
            player.position
        );

        if (distance <= attackDistance)
        {
            if (playerHealth != null)
            {
                playerHealth.TakeDamage(attackDamage);

                Debug.Log(
                    "Ghost dealt " + attackDamage +
                    " damage! Player health: " +
                    playerHealth.Current
                );
            }

            ChangeState(GhostState.Cooldown);
        }
        else if (stateTimer <= 0f)
        {
            ChangeState(GhostState.Cooldown);
        }
    }

    // RETREATING STATE

    void RetreatBehaviour()
    {
        float moveTime = Mathf.Min(
            Time.deltaTime,
            Mathf.Max(0f, stateTimer)
        );

        transform.position += retreatDirection
                              * retreatSpeed
                              * moveTime;

        stateTimer -= Time.deltaTime;

        FacePlayer();

        if (stateTimer <= 0f)
        {
            aggravation =
                maxAggravation * retreatAggravation;

            // I-frames continue after retreating.
            if (isInvulnerable)
            {
                invulnerabilityTimer =
                    invulnerabilityDuration;
            }

            ChangeState(GhostState.Aggravated);
        }
    }

    // KNOCKBACK STATE

    void KnockbackBehaviour()
    {
        float moveTime = Mathf.Min(
            Time.deltaTime,
            Mathf.Max(0f, stateTimer)
        );

        transform.position += knockbackDirection
                              * knockbackSpeed
                              * moveTime;

        stateTimer -= Time.deltaTime;

        FacePlayer();

        if (stateTimer <= 0f)
        {
            aggravation =
                maxAggravation * retreatAggravation;

            ChangeState(GhostState.Aggravated);
        }
    }

    // COOLDOWN STATE

    void CooldownBehaviour()
    {
        stateTimer -= Time.deltaTime;

        RandomMovement(passiveSpeed, orbitSpeed);

        if (stateTimer <= 0f)
        {
            ChangeState(GhostState.Passive);
        }
    }

    // AGGRAVATION SYSTEM

    void UpdateAggravation()
    {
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

    // RANDOM BEHAVIOUR

    void ChooseRandomBehaviour()
    {
        bool aggravated =
            currentState == GhostState.Aggravated;

        behaviourTimer = Random.Range(
            minBehaviourDuration,
            maxBehaviourDuration
        );

        if (aggravated)
        {
            behaviourTimer *= 0.5f;
        }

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
            maxOrbitDistance
        );
    }

    void RandomMovement(float speed, float angularSpeed)
    {
        behaviourTimer -= Time.deltaTime;

        if (behaviourTimer <= 0f)
        {
            ChooseRandomBehaviour();
        }

        if (isObserving)
        {
            Vector3 position = transform.position;

            position.y = Mathf.MoveTowards(
                position.y,
                GetFloatHeight(),
                speed
                * MovementMultiplier
                * Time.deltaTime
            );

            transform.position = position;

            UpdateOrbitAngle();
        }
        else
        {
            OrbitPlayer(speed, angularSpeed);
        }

        FacePlayer();
    }

    // ORBIT MOVEMENT

    void OrbitPlayer(float speed, float angularSpeed)
    {
        orbitAngle += angularSpeed
                      * orbitDirection
                      * MovementMultiplier
                      * Time.deltaTime;

        currentOrbitDistance = Mathf.MoveTowards(
            currentOrbitDistance,
            targetOrbitDistance,
            distanceChangeSpeed
            * MovementMultiplier
            * Time.deltaTime
        );

        float radians = orbitAngle * Mathf.Deg2Rad;

        Vector3 offset = new Vector3(
            Mathf.Cos(radians),
            0f,
            Mathf.Sin(radians)
        ) * currentOrbitDistance;

        Vector3 targetPosition =
            player.position + offset;

        targetPosition.y = GetFloatHeight();

        transform.position = Vector3.MoveTowards(
            transform.position,
            targetPosition,
            speed
            * MovementMultiplier
            * Time.deltaTime
        );
    }

    float GetFloatHeight()
    {
        return baseHeight + Mathf.Sin(
            Time.time * floatFrequency + floatOffset
        ) * floatAmplitude;
    }

    void UpdateOrbitAngle()
    {
        Vector3 offset =
            transform.position - player.position;

        orbitAngle = Mathf.Atan2(
            offset.z,
            offset.x
        ) * Mathf.Rad2Deg;
    }

    void FacePlayer()
    {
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

    // FLASHLIGHT STATUS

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

                Debug.Log("Ghost is vulnerable again.");
            }
        }

        isExposedToLight =
            !isInvulnerable &&
            Time.time - lastLightHitTime <= 0.1f;
    }

    // FLASHLIGHT DAMAGE

    public void ReceiveFlashlightDamage(float damage)
    {
        if (isDead || isInvulnerable || damage <= 0f)
            return;

        lastLightHitTime = Time.time;
        isExposedToLight = true;

        TakeDamage(damage);
    }

    // PROJECTILE DAMAGE

    public void ReceiveProjectileDamage(
        float damage,
        Vector3 hitDirection)
    {
        if (isDead || isInvulnerable || damage <= 0f)
            return;

        bool wasAttacking =
            currentState == GhostState.Attacking;

        TakeDamage(damage);

        // Death and threshold retreats take priority.
        if (isDead || isInvulnerable)
            return;

        // Only interrupt the ghost while it is charging.
        if (wasAttacking)
        {
            ApplyKnockback(hitDirection);
        }
    }

    // SHARED DAMAGE SYSTEM

    public void TakeDamage(float damage)
    {
        if (isDead || isInvulnerable || damage <= 0f)
            return;

        float newHealth = Mathf.Max(
            0f,
            currentHealth - damage
        );

        // Prevent damage from skipping health phases.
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
        {
            Die();
        }
    }

    // HEALTH THRESHOLD RETREAT

    void TriggerDamageRetreat()
    {
        isInvulnerable = true;

        invulnerabilityTimer =
            invulnerabilityDuration;

        isExposedToLight = false;
        lastLightHitTime = -Mathf.Infinity;

        Repel();

        Debug.Log(
            "Ghost reached a health threshold! " +
            "Remaining health: " + currentHealth
        );
    }

    // PROJECTILE KNOCKBACK

    void ApplyKnockback(Vector3 direction)
    {
        if (isDead || isInvulnerable || player == null)
            return;

        direction.y = 0f;

        if (direction.sqrMagnitude < 0.001f)
        {
            direction = -transform.forward;
        }

        knockbackDirection = direction.normalized;

        ChangeState(GhostState.Knockback);

        Debug.Log("Ghost charge interrupted!");
    }

    // REPEL SYSTEM

    public void Repel()
    {
        if (isDead) return;

        if (currentState == GhostState.Retreating)
            return;

        retreatDirection = player != null
            ? transform.position - player.position
            : -transform.forward;

        retreatDirection.y = 0f;

        if (retreatDirection.sqrMagnitude < 0.001f)
        {
            retreatDirection = -transform.forward;
        }

        retreatDirection.Normalize();

        ChangeState(GhostState.Retreating);
    }

    void OnTriggerEnter(Collider other)
    {
        if (isDead || isInvulnerable) return;

        if (other.CompareTag(repelTag))
        {
            Repel();
        }
    }

    // DEATH

    void Die()
    {
        if (isDead) return;

        isDead = true;
        currentHealth = 0f;

        Debug.Log("Ghost has been destroyed!");

        // Add death particles, sounds or animations here.

        Destroy(gameObject);
    }

    // DEBUG GIZMOS

    void OnDrawGizmosSelected()
    {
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

        if (Application.isPlaying && isInvulnerable)
        {
            Gizmos.color = Color.magenta;

            Gizmos.DrawWireSphere(
                transform.position,
                1f
            );
        }
    }
}
