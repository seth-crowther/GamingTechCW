using UnityEngine;

public class Enemy : MonoBehaviour
{
    public delegate void OnEnemyDeath(GameObject enemy);
    public OnEnemyDeath onEnemyDeath;

    [SerializeField] private float maxHealth = 100.0f;
    private float currentHealth;

    void Start()
    {
        currentHealth = maxHealth;
    }

    public void TakeDamage(float amount)
    {
        currentHealth -= amount;
        
        if (currentHealth <= 0)
        {
            onEnemyDeath?.Invoke(gameObject);
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        Projectile projectile = collision.gameObject.GetComponent<Projectile>();
        if (projectile != null)
        {
            TakeDamage(projectile.damage);
            Destroy(projectile.gameObject);
        }
    }
}
