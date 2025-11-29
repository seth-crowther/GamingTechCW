using UnityEngine;

public class LaserGateButton : MonoBehaviour
{
    [SerializeField] private Collider laserGateCollider;
    [SerializeField] Material laserMaterial;

    private void OnCollisionEnter(Collision collision)
    {
        laserGateCollider.enabled = false;
        ChangeLaserGateColor(false);
    }

    private void OnCollisionExit(Collision collision)
    {
        laserGateCollider.enabled = true;
        ChangeLaserGateColor(true);
    }

    void ChangeLaserGateColor(bool locked)
    {
        foreach (MeshRenderer mr in laserGateCollider.GetComponentsInChildren<MeshRenderer>())
        {
            mr.sharedMaterial.SetInt("_locked", locked ? 1 : 0);
        }
    }
}
