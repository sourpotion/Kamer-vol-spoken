using UnityEngine;


#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
[RequireComponent(typeof(GunAmmo))]
#endif

public class PlayerShoot : MonoBehaviour
{
    [Header("References")]
    public GameObject projectilePrefab;
    public Light flashlight;

    [Header("Shooting")]
    [Min(0.01f)]
    public float fireCooldown = 0.5f;

    public float spawnOffset = 0.2f;
    private GunAmmo ammo;

    private float nextFireTime;

    void Awake()
    {
        ammo = GetComponent<GunAmmo>();
        if (flashlight == null)
        {
            flashlight = GetComponentInChildren<Light>();
        }
    }

    void Update()
    {
        bool shootPressed = false;

#if ENABLE_INPUT_SYSTEM
        shootPressed = Mouse.current != null &&
            Mouse.current.leftButton.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
        shootPressed = Input.GetMouseButtonDown(0);
#endif

        if (shootPressed)
        {
            Shoot();
        }
    }

    public void Shoot()
    {
        if (Time.time < nextFireTime)
            return;

        if (projectilePrefab == null || flashlight == null)
        {
            Debug.LogWarning("PlayerShoot is missing a reference.");
            return;
        }

        if (!ammo.TryConsumeAmmo())
            return;

        Transform origin = flashlight.transform;

        Vector3 spawnPosition =
            origin.position +
            origin.forward * spawnOffset;

        Instantiate(
            projectilePrefab,
            spawnPosition,
            origin.rotation
        );

        nextFireTime = Time.time + fireCooldown;
    }
}
