using UnityEngine;

public class Hazard : MonoBehaviour
{
    [SerializeField] private float damage = 10.0f;

    private void OnCollisionStay(Collision collision)
    {
        Player player = collision.gameObject.GetComponent<Player>();
        if (player != null)
        {
            player.TryTakeDamage(damage);
        }
    }
}
