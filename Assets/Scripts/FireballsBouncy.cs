using UnityEngine;

public class FireballsBouncy : MonoBehaviour
{
    [SerializeField] private PhysicsMaterial fireballPhysicsMat;

    private void Start()
    {
        fireballPhysicsMat.bounciness = 0.0f;
    }

    private void OnCollisionEnter(Collision collision)
    {
        Player player = collision.gameObject.GetComponent<Player>();
        if (player != null)
        {
            fireballPhysicsMat.bounciness = 0.9f;
        }
    }
}
