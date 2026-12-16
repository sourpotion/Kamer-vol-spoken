using UnityEngine;

public class HealingItem : MonoBehaviour
{
    [Header("Item Settings")]
    [Min(1)] public int healAmount = 25;

    [Header("Debug References")]
    [SerializeField] private PlayerHealth playerHealth;

    [Header("Debug Settings")]
    public bool debugLogs = true;

    // ========================================
    // ITEM ACTION
    // ========================================

    public bool UseItem(PlayerHealth target)
    {
        if (target == null)
            return false;

        if (target.Current <= 0)
            return false;

        if (target.Current >= target.Maximum)
        {
            if (debugLogs)
                Debug.Log("[HealingItem] Health already full.", this);

            return false;
        }

        if (healAmount <= 0)
            return false;

        int previousHealth = target.Current;

        target.Heal(healAmount);

        int restoredHealth = target.Current - previousHealth;

        if (debugLogs)
        {
            Debug.Log(
                "[HealingItem] Restored " + restoredHealth +
                " HP | Health: " + target.Current +
                "/" + target.Maximum,
                this
            );
        }

        return restoredHealth > 0;
    }

    // ========================================
    // DEBUG
    // ========================================

    [ContextMenu("Debug Use Item")]
    void DebugUseItem()
    {
        if (!Application.isPlaying)
            return;

        if (playerHealth == null)
        {
            Debug.LogWarning(
                "[HealingItem] No PlayerHealth assigned.",
                this
            );

            return;
        }

        UseItem(playerHealth);
    }
}
