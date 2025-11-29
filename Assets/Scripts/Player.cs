using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class Player : MonoBehaviour
{
    private SpellManager spellManager;

    private float maxHealth = float.MaxValue;
    private float currentHealth;

    [Header("Movement Config")]
    public float moveSpeed = 5.0f;
    [SerializeField] private float lookSpeed = 5.0f;
    [SerializeField] private float jumpForce = 10.0f;
    [SerializeField] private LayerMask groundCollisionMask;

    private Vector2 currentInputDir;
    private Vector2 currentLookDir;

    [Header("Damage config")]
    [SerializeField] private float damageCooldown = 1.0f;
    [SerializeField] private Shader flashShader;
    private Shader originalShader;
    private DateTime lastDamageDealt;

    private Rigidbody rb;

    private void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        currentHealth = maxHealth;

        rb = GetComponent<Rigidbody>();
        spellManager = GetComponent<SpellManager>();

        originalShader = GetComponent<MeshRenderer>().material.shader;
    }

    private void FixedUpdate()
    {
        UpdateHorizontalMovement();
        UpdateLookDirection();
    }

    public void TryTakeDamage(float amount)
    {
        if (currentHealth <= 0) return;

        TimeSpan timeSinceLastDamage = DateTime.Now - lastDamageDealt;
        if (timeSinceLastDamage.TotalSeconds < damageCooldown) return;

        lastDamageDealt = DateTime.Now;
        currentHealth -= amount;

        StartCoroutine(Flash(damageCooldown, 4));

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    private void Die()
    {
        Debug.Log("Player died");
    }

    public void OnMove(InputAction.CallbackContext context)
    {
        currentInputDir = context.ReadValue<Vector2>();
    }

    public void OnLook(InputAction.CallbackContext context)
    {
        currentLookDir = context.ReadValue<Vector2>();
    }

    public void OnJump(InputAction.CallbackContext context)
    {
        if (context.phase == InputActionPhase.Started)
        {
            TryJump();
        }
    }

    public void OnCycleSpell(InputAction.CallbackContext context)
    {
        if (context.phase == InputActionPhase.Started)
        {
            spellManager.CycleSpell();
        }
    }

    public void OnShoot(InputAction.CallbackContext context)
    {
        if (context.phase == InputActionPhase.Started)
        {
            spellManager.TryShoot();
        }
    }

    public void UpdateHorizontalMovement()
    {
        if (currentInputDir.magnitude > 0.1f)
        {
            Vector3 camForward = Camera.main.transform.forward;
            camForward.y = 0;
            camForward.Normalize();

            Vector3 camRight = Camera.main.transform.right;
            camRight.y = 0;
            camRight.Normalize();

            Vector3 moveDirection = camForward * currentInputDir.y + camRight * currentInputDir.x;
            moveDirection.Normalize();

            Vector3 moveVector = moveDirection * moveSpeed * Time.fixedDeltaTime;
            rb.MovePosition(transform.position + moveVector);
        }
    }

    public void UpdateLookDirection()
    {
        if (currentLookDir.magnitude > 0.1f)
        {
            // Yaw
            transform.Rotate(Vector3.up, currentLookDir.x * lookSpeed * Time.fixedDeltaTime);

            // Pitch
            Transform cameraTransform = Camera.main.transform;
            Vector3 currentEuler = cameraTransform.eulerAngles;
            float pitch = currentEuler.x;

            // Convert euler angles to -180...180 range
            if (pitch > 180.0f) pitch -= 360.0f;

            pitch -= currentLookDir.y * lookSpeed * Time.fixedDeltaTime;
            pitch = Mathf.Clamp(pitch, -80.0f, 80.0f);

            cameraTransform.eulerAngles = new Vector3(pitch, currentEuler.y, currentEuler.z);
        }
    }

    public bool CheckGrounded()
    {
        CapsuleCollider collider = GetComponent<CapsuleCollider>();
        if (Physics.CheckCapsule(transform.position + Vector3.up * 0.4f, transform.position + Vector3.down * 0.7f, collider.radius - 0.1f, groundCollisionMask))
        {
            return true;
        }

        return false;
    }

    public void TryJump()
    {
        if (CheckGrounded())
        {
            rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
        }
    }

    private IEnumerator Flash(float duration, float frequency)
    {
        float elapsedTime = 0.0f;
        float flashPeriod = 1.0f / frequency;
        bool isFlashing = false;
        while (elapsedTime < duration || isFlashing)
        {
            if (!isFlashing)
            {
                foreach (MeshRenderer mr in transform.GetComponentsInChildren<MeshRenderer>())
                {
                    if (mr.TryGetComponent(out Projectile proj)) continue; // Don't change the projectile

                    mr.material.shader = flashShader;
                }
                isFlashing = true;
            }
            else
            {
                foreach (MeshRenderer mr in transform.GetComponentsInChildren<MeshRenderer>())
                {
                    if (mr.TryGetComponent(out Projectile proj)) continue; // Don't change the projectile

                    mr.material.shader = originalShader;
                }
                isFlashing = false;
            }

            yield return new WaitForSeconds(flashPeriod);
            elapsedTime += flashPeriod;
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        Projectile projectile = collision.gameObject.GetComponent<Projectile>();
        if (projectile != null)
        {
            TryTakeDamage(projectile.damage);
            projectile.onDespawn?.Invoke(projectile.gameObject);
        }
    }
}
