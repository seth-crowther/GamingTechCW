using UnityEngine;

public class SpellMagnet : MonoBehaviour
{
    [SerializeField] private float magnetForce = 10.0f;
    [SerializeField] private Transform centrePoint;

    private void OnTriggerStay(Collider other)
    {
        Projectile proj = other.GetComponent<Projectile>();
        if (proj == null) return;

        Vector3 centreVector = centrePoint.position - other.transform.position;
        // Multiply force by inverse square of distance
        proj.QueueForce(centreVector.normalized * magnetForce * (1.0f / centreVector.magnitude * centreVector.magnitude));
    }

    private void OnTriggerExit(Collider other)
    {
        Projectile proj = other.GetComponent<Projectile>();
        if (proj == null) return;

        // Remove added force once the object leaves the radius
        proj.RemoveForce();
    }
}
