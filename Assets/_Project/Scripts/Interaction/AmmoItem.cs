using UnityEngine;

public class AmmoItem : MonoBehaviour
{
    [Header("Item Settings")]
    [Min(1)] public int ammoAmount = 8;

    [Header("Debug References")]
    [SerializeField] private GunAmmo gunAmmo;

    [Header("Debug Settings")]
    public bool debugLogs = true;

    // ========================================
    // ITEM ACTION
    // ========================================

    public bool UseItem(GunAmmo target)
    {
        if (target == null || ammoAmount <= 0)
            return false;

        int previousAmmo = target.TotalAmmo;

        target.AddAmmo(ammoAmount);

        int addedAmmo = target.TotalAmmo - previousAmmo;

        if (debugLogs)
        {
            Debug.Log(
                "[AmmoItem] Added " + addedAmmo +
                " rounds | Reserve Ammo: " +
                target.TotalAmmo,
                this
            );
        }

        return addedAmmo > 0;
    }

    // ========================================
    // DEBUG
    // ========================================

    [ContextMenu("Debug Use Item")]
    void DebugUseItem()
    {
        if (!Application.isPlaying)
            return;

        if (gunAmmo == null)
        {
            Debug.LogWarning(
                "[AmmoItem] No GunAmmo assigned.",
                this
            );

            return;
        }

        UseItem(gunAmmo);
    }
}
