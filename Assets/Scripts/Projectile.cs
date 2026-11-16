using UnityEngine;

[RequireComponent(typeof(Collider))]
public class Projectile : MonoBehaviour
{
    [Header("Projectile Settings")]
    [SerializeField] private float speed = 25f;
    [SerializeField] private float damage = 50f;
    [SerializeField] private float lifetime = 3f;

    private bool hasHit = false;
    private Vector3 spawnPosition;

    private void Start()
    {
        spawnPosition = transform.position;
        Destroy(gameObject, lifetime);
    }

    private void Update()
    {
        transform.Translate(Vector3.forward * speed * Time.deltaTime);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (hasHit) return;

        
        if (other.isTrigger && other.GetComponentInParent<Health>() == null) return;

        Health targetHealth = other.GetComponentInParent<Health>();

        if (targetHealth != null)
        {
            hasHit = true;
            GetComponent<Collider>().enabled = false;

            
            targetHealth.TakeDamage(damage, spawnPosition);
            targetHealth.GetComponentInParent<PlayerHitSlow>()?.ApplyHitSlow();

            Destroy(gameObject);
        }
        else if (!other.isTrigger)
        {
            hasHit = true;
            GetComponent<Collider>().enabled = false;
            Destroy(gameObject);
        }
    }
}