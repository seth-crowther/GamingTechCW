using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static SpellManager;

public class SpellManager : MonoBehaviour
{
    public enum Spell
    {
        FIRE,
        ICE,
        BOWLING_BALL
    }

    [Header("Spell Config")]
    [SerializeField] private float spellCooldown = 1.0f;
    [SerializeField] private Transform gunTransform;
    [SerializeField] private float spellLifetime = 5.0f;

    [Header("Spell Prefabs")]
    [SerializeField] private GameObject fireballPrefab;
    [SerializeField] private GameObject iceCubePrefab;
    [SerializeField] private GameObject bowlingBallPrefab;

    private GameObject currentReadyProjectile;

    private List<GameObject> spellPrefabs = new List<GameObject>();
    private List<Queue<GameObject>> spellPools = new List<Queue<GameObject>>();
    private Spell currentSelectedSpell;

    private bool muzzleBlocked = false;
    public void SetMuzzleBlocked(bool value) {  muzzleBlocked = value; }
    public Projectile GetCurrentProjectile() { return currentReadyProjectile?.GetComponent<Projectile>(); }

    void Start()
    {
        currentSelectedSpell = Spell.FIRE;

        spellPrefabs.Insert((int)Spell.FIRE, fireballPrefab);
        spellPrefabs.Insert((int)Spell.ICE, iceCubePrefab);
        spellPrefabs.Insert((int)Spell.BOWLING_BALL, bowlingBallPrefab);

        spellPools.Add(new Queue<GameObject>());
        spellPools.Add(new Queue<GameObject>());
        spellPools.Add(new Queue<GameObject>());

        currentReadyProjectile = RetrieveFromPoolOrSpawn(currentSelectedSpell);
    }

    public void CycleSpell()
    {
        if (currentReadyProjectile == null) return;

        MoveToPool(currentReadyProjectile);

        int newIndex = ((int)currentSelectedSpell + 1) % spellPrefabs.Count;
        currentSelectedSpell = (Spell)newIndex;

        currentReadyProjectile = RetrieveFromPoolOrSpawn(currentSelectedSpell);
    }

    public void TryShoot()
    {
        TryShoot(gunTransform.up);
    }

    public void TryShoot(Vector3 direction)
    {
        if (currentReadyProjectile == null) return;
        if (muzzleBlocked) return;

        // Enforce lifetime
        Projectile projectile = currentReadyProjectile.GetComponent<Projectile>();
        projectile.Initialise(spellLifetime);

        // Change layer of projectiles if it's an enemy projectile
        if (TryGetComponent(out Enemy comp))
        {
            projectile.gameObject.layer = 10;
        }

        // Shoot projectile
        currentReadyProjectile.transform.parent = null;
        Rigidbody rb = currentReadyProjectile.AddComponent<Rigidbody>();
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
        rb.mass = projectile.mass;
        rb.AddForce(direction * projectile.shootForce, ForceMode.Impulse);

        // Forget about projectile
        currentReadyProjectile = null;

        StartCoroutine(Reload());
    }

    private IEnumerator Reload()
    {
        yield return new WaitForSeconds(spellCooldown);
        currentReadyProjectile = RetrieveFromPoolOrSpawn(currentSelectedSpell);
    }

    GameObject RetrieveFromPoolOrSpawn(Spell spell)
    {
        Queue<GameObject> pool = spellPools[(int)spell];
        if (pool.Count > 0) // If a spell exists in the pool, use that one
        {
            GameObject nextSpell = pool.Dequeue();
            nextSpell.SetActive(true);
            return nextSpell;
        }
        else // Otherwise spawn a new one
        {
            GameObject newSpell = Instantiate(spellPrefabs[(int)spell], gunTransform);
            Projectile proj = newSpell.GetComponent<Projectile>();
            if (proj != null)
            {
                proj.onDespawn += MoveToPool;
            }

            return newSpell;
        }
    }

    void MoveToPool(GameObject spell)
    {
        Projectile proj = spell.GetComponent<Projectile>();
        proj.Reset();
        spell.SetActive(false);
        spellPools[(int)proj.spellType].Enqueue(spell);
    }
}
