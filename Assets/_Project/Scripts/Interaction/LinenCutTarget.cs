using UnityEngine;

public sealed class LinenCutTarget : MonoBehaviour
{
    public Renderer cloth;
    public Collider[] blockers;
    public ParticleSystem dust;
    public bool Cut { get; private set; }

    public bool TryCut(Vector3 contact, Vector3 velocity, float minimumSpeed)
    {
        if (Cut || Vector3.ProjectOnPlane(velocity, cloth.transform.forward).magnitude < minimumSpeed) return false;
        Cut = true;
        foreach (var blocker in blockers) blocker.enabled = false;
        cloth.enabled = false;
        dust.transform.position = contact;
        dust.Play();
        return true;
    }
}
