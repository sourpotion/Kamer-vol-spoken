using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class LaserScope : MonoBehaviour
{
    public float maxDistance = 100f;
    public LayerMask hitLayers = ~0;

    private LineRenderer line;

    void Awake()
    {
        line = GetComponent<LineRenderer>();
        line.positionCount = 2;
        line.useWorldSpace = true;
    }

    void LateUpdate()
    {
        Vector3 origin = transform.position;
        Vector3 direction = transform.forward;

        line.SetPosition(0, origin);

        if (Physics.Raycast(origin, direction,
            out RaycastHit hit, maxDistance, hitLayers))
        {
            line.SetPosition(1, hit.point);
        }
        else
        {
            line.SetPosition(1,
                origin + direction * maxDistance);
        }
    }
}