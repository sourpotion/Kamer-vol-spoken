using UnityEngine;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class PlayerShoot : MonoBehaviour
{
    [Header("References")]
    public GameObject projectilePrefab;
    public Transform firePoint;
    public Camera playerCamera;

    [Header("Shooting")]
    [Min(0.01f)]
    public float fireCooldown = 0.5f;

    public float aimDistance = 100f;
    public LayerMask aimLayers;

    private float nextFireTime;

    void Awake()
    {
        if (playerCamera == null)
        {
            playerCamera = GetComponentInChildren<Camera>();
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

        if (shootPressed && Time.time >= nextFireTime)
        {
            Shoot();
        }
    }

    public void Shoot()
    {
        if (Time.time < nextFireTime)
            return;

        if (projectilePrefab == null ||
            firePoint == null ||
            playerCamera == null)
        {
            Debug.LogWarning(
                "PlayerShoot is missing a reference."
            );

            return;
        }

        nextFireTime = Time.time + fireCooldown;

        // Aim towards the centre of the screen.
        Ray ray = playerCamera.ViewportPointToRay(
            new Vector3(0.5f, 0.5f, 0f)
        );

        Vector3 targetPoint =
            ray.GetPoint(aimDistance);

        if (Physics.Raycast(
            ray,
            out RaycastHit hit,
            aimDistance,
            aimLayers,
            QueryTriggerInteraction.Collide))
        {
            targetPoint = hit.point;
        }

        Vector3 direction =
            targetPoint - firePoint.position;

        if (direction.sqrMagnitude < 0.001f)
        {
            direction = playerCamera.transform.forward;
        }

        Quaternion rotation =
            Quaternion.LookRotation(direction);

        Instantiate(
            projectilePrefab,
            firePoint.position,
            rotation
        );
    }
}
