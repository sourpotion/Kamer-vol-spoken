using UnityEngine;

[RequireComponent(typeof(GhostAI))]
public class ChefGhost : MonoBehaviour
{
    public enum ChefState
    {
        Idle,
        PreparingThrow,
        Recovery
    }

    [Header("References")]
    public GhostAI ghost;
    public GameObject knifePrefab;
    public Transform throwOrigin;
    public Transform playerAimTarget;

    [Header("Throw Frequency")]
    [Min(0.1f)]
    public float minThrowInterval = 3f;

    [Min(0.1f)]
    public float maxThrowInterval = 6f;

    [Range(0f, 1f)]
    public float throwChance = 0.6f;

    [Header("Throw Settings")]
    public float maximumThrowDistance = 15f;
    public float warningDuration = 1.2f;
    public float recoveryDuration = 0.5f;
    public float spawnOffset = 0.6f;

    [Header("Line of Sight")]
    public LayerMask obstructionLayers;

    [Header("Warning Feedback")]
    public Material throwWarningMaterial;
    public GameObject warningEffect;

    [Header("Audio")]
    public AudioSource audioSource;
    public AudioClip warningSound;
    public AudioClip throwSound;

    [Header("Debug")]
    public bool debugLogs = true;

    [SerializeField]
    private ChefState chefState;

    [SerializeField]
    private float throwTimer;

    private float stateTimer;
    private GameObject activeWarningEffect;

    void Awake()
    {
        if (ghost == null)
            ghost = GetComponent<GhostAI>();

        if (throwOrigin == null)
            throwOrigin = transform;

        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();
    }

    void Start()
    {
        chefState = ChefState.Idle;
        ResetThrowTimer();
    }

    void Update()
    {
        if (ghost == null ||
            ghost.IsDead ||
            ghost.player == null)
        {
            if (chefState != ChefState.Idle)
                CancelThrow();

            return;
        }

        // Continue an existing throwing sequence.
        if (chefState != ChefState.Idle)
        {
            if (!ghost.IsModifierActive(this))
            {
                CancelThrow();
                return;
            }

            UpdateThrowSequence();
            return;
        }

        // Only throw knives while aggravated.
        if (ghost.currentState !=
            GhostAI.GhostState.Aggravated)
        {
            return;
        }

        if (ghost.IsInvulnerable ||
            ghost.HasActiveModifier)
        {
            return;
        }

        throwTimer -= Time.deltaTime;

        if (throwTimer <= 0f)
        {
            ResetThrowTimer();

            if (Random.value < throwChance &&
                CanThrowKnife())
            {
                BeginThrowWarning();
            }
        }
    }

    void ResetThrowTimer()
    {
        throwTimer = Random.Range(
            minThrowInterval,
            Mathf.Max(minThrowInterval, maxThrowInterval)
        );
    }

    Vector3 GetAimPosition()
    {
        if (playerAimTarget != null)
            return playerAimTarget.position;

        return ghost.player.position;
    }

    bool CanThrowKnife()
    {
        if (knifePrefab == null ||
            ghost.player == null)
        {
            return false;
        }

        Vector3 direction =
            GetAimPosition() - throwOrigin.position;

        float distance = direction.magnitude;

        if (distance > maximumThrowDistance ||
            distance < 0.001f)
        {
            return false;
        }

        // Prevent throwing through walls.
        if (Physics.Raycast(
            throwOrigin.position,
            direction.normalized,
            distance,
            obstructionLayers,
            QueryTriggerInteraction.Ignore))
        {
            return false;
        }

        return true;
    }

    // WARNING PHASE

    void BeginThrowWarning()
    {
        if (!ghost.TryStartModifier(this))
            return;

        chefState = ChefState.PreparingThrow;
        stateTimer = warningDuration;

        if (ghost.ghostRenderer != null)
        {
            Material warningMaterial =
                throwWarningMaterial != null
                ? throwWarningMaterial
                : ghost.attackingMaterial;

            if (warningMaterial != null)
            {
                ghost.ghostRenderer.sharedMaterial =
                    warningMaterial;
            }
        }

        if (warningEffect != null)
        {
            activeWarningEffect = Instantiate(
                warningEffect,
                throwOrigin.position,
                throwOrigin.rotation,
                throwOrigin
            );
        }

        PlaySound(warningSound);

        if (debugLogs)
        {
            Debug.Log(
                "[ChefGhost] Preparing to throw knife!",
                this
            );
        }
    }

    void UpdateThrowSequence()
    {
        stateTimer -= Time.deltaTime;

        switch (chefState)
        {
            case ChefState.PreparingThrow:

                if (stateTimer <= 0f)
                {
                    if (CanThrowKnife())
                        ThrowKnife();
                    else
                        CancelThrow();
                }

                break;

            case ChefState.Recovery:

                if (stateTimer <= 0f)
                    FinishThrow();

                break;
        }
    }

    // THROW PHASE

    void ThrowKnife()
    {
        ClearWarningEffect();

        Vector3 direction =
            GetAimPosition() - throwOrigin.position;

        if (direction.sqrMagnitude < 0.001f)
        {
            direction = transform.forward;
        }

        direction.Normalize();

        // Avoid spawning the knife beyond the player.
        float offset = Mathf.Min(
            spawnOffset,
            Vector3.Distance(
                throwOrigin.position,
                GetAimPosition()
            ) * 0.5f
        );

        Vector3 spawnPosition =
            throwOrigin.position +
            direction * offset;

        Quaternion rotation =
            Quaternion.LookRotation(direction);

        Instantiate(
            knifePrefab,
            spawnPosition,
            rotation
        );

        PlaySound(throwSound);

        chefState = ChefState.Recovery;
        stateTimer = recoveryDuration;

        if (debugLogs)
        {
            Debug.Log(
                "[ChefGhost] Butcher knife thrown!",
                this
            );
        }
    }

    // RECOVERY PHASE

    void FinishThrow()
    {
        ClearWarningEffect();

        chefState = ChefState.Idle;

        ghost.EndModifier(this);

        ResetThrowTimer();
    }

    void CancelThrow()
    {
        ClearWarningEffect();

        chefState = ChefState.Idle;

        if (ghost != null)
            ghost.EndModifier(this);

        ResetThrowTimer();

        if (debugLogs)
        {
            Debug.Log(
                "[ChefGhost] Knife throw cancelled.",
                this
            );
        }
    }

    void ClearWarningEffect()
    {
        if (activeWarningEffect != null)
        {
            Destroy(activeWarningEffect);
            activeWarningEffect = null;
        }
    }

    void PlaySound(AudioClip clip)
    {
        if (audioSource != null && clip != null)
        {
            audioSource.PlayOneShot(clip);
        }
    }

    void OnDisable()
    {
        if (chefState != ChefState.Idle)
            CancelThrow();
    }
}
