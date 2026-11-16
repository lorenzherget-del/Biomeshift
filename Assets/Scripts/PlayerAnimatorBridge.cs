using UnityEngine;

public class PlayerAnimatorBridge : MonoBehaviour
{
    [Header("Direct Assignment")]
    [SerializeField] private Animator animator;

    [Header("Ground Check")]
    [SerializeField] private float groundRayDistance = 1.35f;
    [SerializeField] private LayerMask groundMask = ~0;

    [Header("Optional: Attack animation on left click")]
    [SerializeField] private bool triggerAttackOnLeftClick = false;

    [Header("First-person view safety")]
    [SerializeField] private bool hideHeadInFirstPerson = true;

    private MovementController movementController;
    private Rigidbody rb;

    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
    private static readonly int AttackHash = Animator.StringToHash("Attack");

    private void Awake()
    {
        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>(true);
        }

        movementController = GetComponent<MovementController>();
        rb = GetComponent<Rigidbody>();

        if (animator != null)
        {
            animator.applyRootMotion = false;
        }
        else
        {
            Debug.LogWarning("PlayerAnimatorBridge: No Animator found on player or child objects!", this);
        }
    }

    private void Start()
    {
        if (hideHeadInFirstPerson && animator != null && animator.isHuman)
        {
            Transform headBone = animator.GetBoneTransform(HumanBodyBones.Head);
            if (headBone != null)
            {
                headBone.localScale = Vector3.zero;
            }
        }
    }

    private void Update()
    {
        if (animator == null || Time.timeScale == 0f) return;

        
        float currentHorizontalSpeed = 0f;
        if (rb != null)
        {
            Vector3 horizontalVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
            currentHorizontalSpeed = horizontalVelocity.magnitude;
        }
        animator.SetFloat(SpeedHash, currentHorizontalSpeed);

        
        bool grounded = movementController != null ? movementController.IsGrounded : true;
        animator.SetBool(IsGroundedHash, grounded);

        
        if (triggerAttackOnLeftClick && Input.GetMouseButtonDown(0))
        {
            animator.SetTrigger(AttackHash);
        }
    }
}