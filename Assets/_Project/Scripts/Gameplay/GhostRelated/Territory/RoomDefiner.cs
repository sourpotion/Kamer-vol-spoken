using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class RoomDefiner : MonoBehaviour
{
    [Header("Room Information")]
    public string roomName = "Room";

    [Header("Debug")]
    public Color roomColor = Color.cyan;
    public bool showRoomBounds = true;

    private BoxCollider roomCollider;

    public BoxCollider RoomCollider
    {
        get
        {
            if (roomCollider == null)
                roomCollider = GetComponent<BoxCollider>();

            return roomCollider;
        }
    }

    void Awake()
    {
        RoomCollider.isTrigger = true;
    }

    void Reset()
    {
        GetComponent<BoxCollider>().isTrigger = true;
    }

    public bool ContainsPosition(Vector3 position)
    {
        BoxCollider box = RoomCollider;

        Vector3 localPosition =
            transform.InverseTransformPoint(position)
            - box.center;

        Vector3 halfSize = box.size * 0.5f;

        return
            Mathf.Abs(localPosition.x) <= halfSize.x &&
            Mathf.Abs(localPosition.y) <= halfSize.y &&
            Mathf.Abs(localPosition.z) <= halfSize.z;
    }

    // Finds the portion of a movement segment
    // that lies inside this room.
    public bool GetSegmentInterval(
        Vector3 start,
        Vector3 end,
        out float enter,
        out float exit)
    {
        BoxCollider box = RoomCollider;

        Vector3 a =
            transform.InverseTransformPoint(start)
            - box.center;

        Vector3 b =
            transform.InverseTransformPoint(end)
            - box.center;

        Vector3 direction = b - a;
        Vector3 half = box.size * 0.5f;

        enter = 0f;
        exit = 1f;

        for (int axis = 0; axis < 3; axis++)
        {
            if (Mathf.Abs(direction[axis]) < 0.000001f)
            {
                if (Mathf.Abs(a[axis]) > half[axis])
                    return false;

                continue;
            }

            float t1 =
                (-half[axis] - a[axis])
                / direction[axis];

            float t2 =
                (half[axis] - a[axis])
                / direction[axis];

            enter = Mathf.Max(
                enter,
                Mathf.Min(t1, t2)
            );

            exit = Mathf.Min(
                exit,
                Mathf.Max(t1, t2)
            );

            if (enter > exit)
                return false;
        }

        return true;
    }

    void OnDrawGizmos()
    {
        if (!showRoomBounds) return;

        BoxCollider box = RoomCollider;

        if (box == null) return;

        Matrix4x4 previousMatrix = Gizmos.matrix;

        Gizmos.matrix = transform.localToWorldMatrix;

        Color fillColor = roomColor;
        fillColor.a = 0.08f;

        Gizmos.color = fillColor;

        Gizmos.DrawCube(
            box.center,
            box.size
        );

        Gizmos.color = roomColor;

        Gizmos.DrawWireCube(
            box.center,
            box.size
        );

        Gizmos.matrix = previousMatrix;
    }
}
