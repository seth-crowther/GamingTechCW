using System;
using UnityEngine;

public class Projectile : MonoBehaviour
{
    public delegate void OnLifetimeExpired(GameObject spell);
    public OnLifetimeExpired onDespawn;

    public float damage = 10.0f;
    public float shootForce = 10.0f;
    public float mass = 1.0f;
    public SpellManager.Spell spellType = SpellManager.Spell.FIRE;

    private float lifetimeSeconds = 0.0f;
    private DateTime shootTime;

    private bool isInitialised = false;

    private Vector3 forceToApplyNextFixedUpdate;

    private Vector3 startingPosition;
    private Quaternion startingRotation;
    private Vector3 startingScale;
    private Transform startingParent;

    public void QueueForce(Vector3 force) { forceToApplyNextFixedUpdate = force; }

    public void RemoveForce() { forceToApplyNextFixedUpdate = Vector3.zero; }

    public void Initialise(float lifetimeSeconds)
    {
        this.lifetimeSeconds = lifetimeSeconds;
        shootTime = DateTime.Now;

        isInitialised = true;
    }

    void Update()
    {
        if (!isInitialised) return;

        TimeSpan elapsedTime = DateTime.Now - shootTime;
        if (elapsedTime.TotalSeconds > lifetimeSeconds)
        {
            onDespawn?.Invoke(gameObject);
        }
    }

    private void FixedUpdate()
    {
        if (!isInitialised) return;

        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb == null) return;

        rb.AddForce(forceToApplyNextFixedUpdate);
    }

    public void Reset()
    {
        isInitialised = false;
        Destroy(GetComponent<Rigidbody>());
        transform.parent = startingParent;
        transform.localPosition = startingPosition;
        transform.localRotation = startingRotation;
        transform.localScale = startingScale;
        RemoveForce();
    }

    private void OnEnable()
    {
        startingPosition = transform.localPosition;
        startingRotation = transform.localRotation;
        startingScale = transform.localScale;
        startingParent = transform.parent;
    }
}
