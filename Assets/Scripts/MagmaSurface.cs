using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class MagmaSurface : MonoBehaviour
{
    [Header("Damage & Timing")]
    [Tooltip("Damage per tick")]
    [SerializeField] private float damageAmount = 25f;

    [Tooltip("Time between damage ticks in seconds (1.0 = once per second)")]
    [SerializeField] private float damageInterval = 1.0f;

    [Tooltip("Grace period before the first damage. Prevents damage when jumping away immediately with bhop.")]
    [SerializeField] private float graceTime = 0.15f;

    [Header("Height Check")]
    [Tooltip("Prevent damage when only jumping sideways into the wall")]
    [SerializeField] private bool requireStandingOnTop = true;

    private Coroutine damageCoroutine;
    private Health targetHealth;
    private bool playerOnBlock = false;

    
    private void OnCollisionEnter(Collision collision) => HandleEnter(collision.gameObject);
    private void OnCollisionStay(Collision collision) => HandleStay(collision.gameObject);
    private void OnCollisionExit(Collision collision) => HandleExit(collision.gameObject);

    
    private void OnTriggerEnter(Collider other) => HandleEnter(other.gameObject);
    private void OnTriggerStay(Collider other) => HandleStay(other.gameObject);
    private void OnTriggerExit(Collider other) => HandleExit(other.gameObject);

    private void HandleEnter(GameObject obj)
    {
        if (playerOnBlock) return;
        TryStartDamage(obj);
    }

    private void HandleStay(GameObject obj)
    {
        if (!playerOnBlock)
        {
            TryStartDamage(obj);
        }
    }

    private void HandleExit(GameObject obj)
    {
        if (targetHealth != null && (obj == targetHealth.gameObject || obj.transform.IsChildOf(targetHealth.transform)))
        {
            StopDamage();
        }
    }

    private void TryStartDamage(GameObject obj)
    {
        
        if (obj.CompareTag("Player") || obj.GetComponentInParent<MovementController>() != null)
        {
            
            if (requireStandingOnTop && obj.transform.position.y < transform.position.y - 0.2f)
            {
                return;
            }

            Health hp = obj.GetComponent<Health>();
            if (hp == null) hp = obj.GetComponentInParent<Health>();

            if (hp != null)
            {
                targetHealth = hp;
                playerOnBlock = true;

                if (damageCoroutine != null) StopCoroutine(damageCoroutine);
                damageCoroutine = StartCoroutine(DamageRoutine());
            }
        }
    }

    private void StopDamage()
    {
        playerOnBlock = false;
        targetHealth = null;

        if (damageCoroutine != null)
        {
            StopCoroutine(damageCoroutine);
            damageCoroutine = null;
        }
    }

    private IEnumerator DamageRoutine()
    {
        
        yield return new WaitForSeconds(graceTime);

        
        while (playerOnBlock && targetHealth != null)
        {
            targetHealth.TakeDamage(damageAmount, transform.position);
            yield return new WaitForSeconds(damageInterval);
        }

        damageCoroutine = null;
    }

    private void OnDisable()
    {
        StopDamage();
    }
}