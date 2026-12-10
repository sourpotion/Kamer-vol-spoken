using UnityEngine;

[RequireComponent(typeof(GhostAI))]
public class GhostTerritory : MonoBehaviour
{
    [Header("Allowed Rooms")]
    public RoomDefiner[] allowedRooms;

    [Header("Optimization")]
    [Min(0.05f)]
    public float simplifiedUpdateInterval = 0.2f;

    [Range(0f, 1f)]
    public float simplifiedWanderSpeed = 0.5f;

    [Header("Debug")]
    public bool debugLogs = true;

    [SerializeField]
    private bool playerInsideTerritory;

    [SerializeField]
    private bool simplifiedAI;

    private float simplifiedTimer;

    public bool PlayerInsideTerritory =>
        playerInsideTerritory;

    public bool IsSimplified =>
        simplifiedAI;

    public bool HasTerritory =>
        allowedRooms != null &&
        allowedRooms.Length > 0;

    public bool ContainsPosition(Vector3 position)
    {
        if (!HasTerritory)
            return true;

        foreach (RoomDefiner room in allowedRooms)
        {
            if (room == null)
                continue;

            if (room.ContainsPosition(position))
                return true;
        }

        return false;
    }

    // PLAYER TERRITORY CHECK

    public bool UpdateTerritory(Transform player)
    {
        bool wasSimplified = simplifiedAI;

        playerInsideTerritory =
            player != null &&
            ContainsPosition(player.position);

        simplifiedAI =
            HasTerritory &&
            !playerInsideTerritory;

        if (wasSimplified != simplifiedAI)
        {
            simplifiedTimer = 0f;

            if (debugLogs)
            {
                Debug.Log(
                    simplifiedAI
                    ? "[Territory] Simplified AI enabled."
                    : "[Territory] Full AI enabled.",
                    this
                );
            }
        }

        return !simplifiedAI;
    }

    // SIMPLIFIED UPDATE TIMING

    public bool ShouldUpdateSimplified(
        out float elapsedTime)
    {
        simplifiedTimer += Time.deltaTime;

        elapsedTime = 0f;

        if (simplifiedTimer <
            simplifiedUpdateInterval)
        {
            return false;
        }

        elapsedTime = simplifiedTimer;
        simplifiedTimer = 0f;

        return true;
    }

    // MOVEMENT RESTRICTION

    public Vector3 ConstrainMovement(
        Vector3 previousPosition,
        Vector3 desiredPosition)
    {
        if (!HasTerritory)
            return desiredPosition;

        // Ghosts must begin inside their territory.
        if (!ContainsPosition(previousPosition))
            return previousPosition;

        float reachable = 0f;

        // Extend the reachable movement segment
        // through connected allowed room volumes.
        for (int pass = 0;
             pass < allowedRooms.Length;
             pass++)
        {
            float before = reachable;

            foreach (RoomDefiner room in allowedRooms)
            {
                if (room == null)
                    continue;

                if (!room.GetSegmentInterval(
                    previousPosition,
                    desiredPosition,
                    out float enter,
                    out float exit))
                {
                    continue;
                }

                if (enter <= reachable + 0.000001f)
                {
                    reachable = Mathf.Max(
                        reachable,
                        exit
                    );
                }
            }

            if (reachable >= 1f)
                return desiredPosition;

            if (reachable <= before)
                break;
        }

        // Stop just inside the territory boundary.
        float distance = Vector3.Distance(
            previousPosition,
            desiredPosition
        );

        float margin = distance > 0.0001f
            ? 0.005f / distance
            : 0f;

        return Vector3.Lerp(
            previousPosition,
            desiredPosition,
            Mathf.Clamp01(reachable - margin)
        );
    }

    void Start()
    {
        if (HasTerritory &&
            !ContainsPosition(transform.position))
        {
            Debug.LogWarning(
                "[Territory] Ghost spawned outside " +
                "its allowed rooms!",
                this
            );
        }
    }

    void OnDrawGizmosSelected()
    {
        if (!HasTerritory) return;

        Gizmos.color = Color.magenta;

        foreach (RoomDefiner room in allowedRooms)
        {
            if (room == null)
                continue;

            Vector3 center =
                room.transform.TransformPoint(
                    room.RoomCollider.center
                );

            Gizmos.DrawLine(
                transform.position,
                center
            );
        }
    }
}
