using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
public class GunAmmo : MonoBehaviour
{
    [Header("Ammo Settings")]
    [Min(1)] public int maxCurrentAmmo = 8;
    [Min(0)] public int startingAmmo = 20;

    [Header("Ammo Debug")]
    [SerializeField] private int currentAmmo;
    [SerializeField] private int totalAmmo;

    [Header("Controls")]
    public Key reloadKey = Key.R;

    [Header("Debug Settings")]
    public bool debugLogs = true;

    public int CurrentAmmo => currentAmmo;
    public int MaxCurrentAmmo => maxCurrentAmmo;
    public int TotalAmmo => totalAmmo;

    public bool HasAmmo => currentAmmo > 0;

    void Awake()
    {
        maxCurrentAmmo = Mathf.Max(1, maxCurrentAmmo);

        currentAmmo = maxCurrentAmmo;
        totalAmmo = Mathf.Max(0, startingAmmo);
    }

    void Update()
    {
        if (Keyboard.current != null &&
            reloadKey != Key.None &&
            Keyboard.current[reloadKey].wasPressedThisFrame)
        {
            Reload();
        }
    }

    // ========================================
    // SHOOTING
    // ========================================

    public bool TryConsumeAmmo()
    {
        if (currentAmmo <= 0)
        {
            if (debugLogs)
                Debug.Log("[Gun] Empty magazine!", this);

            return false;
        }

        currentAmmo--;

        PrintAmmo();
        return true;
    }

    // ========================================
    // RELOADING
    // ========================================

    public void Reload()
    {
        if (currentAmmo >= maxCurrentAmmo)
            return;

        if (totalAmmo <= 0)
        {
            if (debugLogs)
                Debug.Log("[Gun] No reserve ammo!", this);

            return;
        }

        int ammoNeeded = maxCurrentAmmo - currentAmmo;

        int ammoToLoad = Mathf.Min(
            ammoNeeded,
            totalAmmo
        );

        currentAmmo += ammoToLoad;
        totalAmmo -= ammoToLoad;

        if (debugLogs)
            Debug.Log("[Gun] Reloaded!", this);

        PrintAmmo();
    }

    // ========================================
    // AMMO PICKUPS
    // ========================================

    public void AddAmmo(int amount)
    {
        if (amount <= 0)
            return;

        totalAmmo += amount;

        PrintAmmo();
    }

    // ========================================
    // DEBUG
    // ========================================

    void PrintAmmo()
    {
        if (!debugLogs)
            return;

        Debug.Log(
            "[Gun] Ammo: " +
            currentAmmo + "/" + maxCurrentAmmo +
            " | Reserve: " + totalAmmo,
            this
        );
    }

    [ContextMenu("Test Reload")]
    void TestReload()
    {
        if (Application.isPlaying)
            Reload();
    }

    [ContextMenu("Add 10 Ammo")]
    void TestAddAmmo()
    {
        if (Application.isPlaying)
            AddAmmo(10);
    }
}
