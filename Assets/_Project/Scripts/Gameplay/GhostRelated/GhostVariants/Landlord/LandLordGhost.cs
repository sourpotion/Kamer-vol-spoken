using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(GhostAI))]
public class LandlordGhost : MonoBehaviour
{
    [Header("Immortality")]
    [SerializeField] private bool conditionMet = false;

    [Header("Projectile Resistance")]
    public bool projectileKnockback = true;

    [Min(0f)]
    public float projectileKnockbackCooldown = 0.6f;

    [Header("Flashlight Resistance")]
    public bool flashlightKnockback = true;

    [Min(0.01f)]
    public float flashlightExposureRequired = 1.5f;

    [Min(0f)]
    public float flashlightKnockbackCooldown = 3f;

    [Min(0f)]
    public float exposureResetDelay = 0.2f;

    [Header("Debug")]
    public bool debugLogs = true;

    [SerializeField] private float flashlightExposure;
    [SerializeField] private float projectileCooldown;
    [SerializeField] private float flashlightCooldown;

    private GhostAI ghost;

    private float lastExposureTime = -Mathf.Infinity;
    private int lastExposureFrame = -1;

    public bool ConditionMet => conditionMet;

    public bool IsImmortal => !conditionMet;

    // ========================================
    // INITIALIZATION
    // ========================================

    void Awake()
    {
        ghost = GetComponent<GhostAI>();

        flashlightExposure = 0f;
        projectileCooldown = 0f;
        flashlightCooldown = 0f;
    }

    void Update()
    {
        if (ghost == null || ghost.IsDead)
            return;

        projectileCooldown = Mathf.Max(
            0f,
            projectileCooldown - Time.deltaTime
        );

        flashlightCooldown = Mathf.Max(
            0f,
            flashlightCooldown - Time.deltaTime
        );

        // Exposure must be continuous.
        if (Time.time - lastExposureTime >
            exposureResetDelay)
        {
            flashlightExposure = 0f;
        }
    }

    // ========================================
    // IMMORTALITY CONDITION
    // ========================================

    public void SetConditionMet(bool value)
    {
        if (conditionMet == value)
            return;

        conditionMet = value;

        if (debugLogs)
        {
            Debug.Log(
                conditionMet
                ? "[Landlord] Condition fulfilled. Now mortal."
                : "[Landlord] Immortality restored.",
                this
            );
        }
    }

    public void UnlockMortality()
    {
        SetConditionMet(true);
    }

    public bool CanReceiveHealthDamage()
    {
        return conditionMet;
    }

    // ========================================
    // PROJECTILE KNOCKBACK
    // ========================================

    public void OnProjectileHit(Vector3 hitDirection)
    {
        if (ghost == null ||
            ghost.IsDead ||
            !projectileKnockback ||
            projectileCooldown > 0f)
        {
            return;
        }

        bool knockedBack =
            ghost.TryExternalKnockback(hitDirection);

        if (!knockedBack)
            return;

        projectileCooldown =
            projectileKnockbackCooldown;

        if (debugLogs)
        {
            Debug.Log(
                "[Landlord] Projectile knockback.",
                this
            );
        }
    }

    // ========================================
    // FLASHLIGHT KNOCKBACK
    // ========================================

    public void OnFlashlightHit()
    {
        if (ghost == null ||
            ghost.IsDead ||
            !flashlightKnockback)
        {
            return;
        }

        // Prevent multiple colliders from counting
        // exposure more than once per frame.
        if (lastExposureFrame == Time.frameCount)
            return;

        lastExposureFrame = Time.frameCount;

        if (Time.time - lastExposureTime >
            exposureResetDelay)
        {
            flashlightExposure = 0f;
        }

        lastExposureTime = Time.time;

        if (flashlightCooldown > 0f)
        {
            flashlightExposure = 0f;
            return;
        }

        flashlightExposure += Time.deltaTime;

        if (flashlightExposure <
            flashlightExposureRequired)
        {
            return;
        }

        Vector3 direction = ghost.player != null
            ? transform.position - ghost.player.position
            : -transform.forward;

        bool knockedBack =
            ghost.TryExternalKnockback(direction);

        flashlightExposure = 0f;

        if (!knockedBack)
            return;

        flashlightCooldown =
            flashlightKnockbackCooldown;

        if (debugLogs)
        {
            Debug.Log(
                "[Landlord] Flashlight knockback.",
                this
            );
        }
    }

    // ========================================
    // DEBUG CONDITION CONTROLS
    // ========================================

    [ContextMenu("Fulfill Immortality Condition")]
    void TestFulfillCondition()
    {
        SetConditionMet(true);
    }

    [ContextMenu("Restore Immortality")]
    void TestRestoreImmortality()
    {
        SetConditionMet(false);
    }
}
