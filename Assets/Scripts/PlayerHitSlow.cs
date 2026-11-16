using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class PlayerHitSlow : MonoBehaviour
{
    [Header("Momentum & Sprint Break")]
    [Tooltip("How much momentum is lost immediately on hit (0.35 = 65% speed loss at the moment of impact)")]
    [SerializeField] [Range(0.1f, 1f)] private float instantVelocityMultiplier = 0.35f;

    [Tooltip("Maximum running speed while slowed after a hit")]
    [SerializeField] private float slowedMaxSpeed = 4.0f;

    [Tooltip("How long the slowdown lasts after a hit (in seconds)")]
    [SerializeField] private float slowDuration = 1.25f;

    private Rigidbody rb;
    private float slowTimer = 0f;

    public bool IsSlowed => slowTimer > 0f;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    public void ApplyHitSlow()
    {
        slowTimer = slowDuration;

        if (rb != null)
        {
            Vector3 vel = rb.linearVelocity;
            vel.x *= instantVelocityMultiplier;
            vel.z *= instantVelocityMultiplier;
            rb.linearVelocity = vel;
        }
    }

    private void FixedUpdate()
    {
        if (slowTimer <= 0f) return;

        slowTimer -= Time.fixedDeltaTime;

        if (rb != null)
        {
            Vector3 flatVel = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
            if (flatVel.magnitude > slowedMaxSpeed)
            {
                Vector3 clampedFlat = flatVel.normalized * slowedMaxSpeed;
                rb.linearVelocity = new Vector3(clampedFlat.x, rb.linearVelocity.y, clampedFlat.z);
            }
        }
    }
}