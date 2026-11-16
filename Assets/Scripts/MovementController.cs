using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(CapsuleCollider))]
public class MovementController : MonoBehaviour
{
    [Header("1. Ground Movement (Minecraft Scale)")]
    [SerializeField] private float walkSpeed = 4.5f;
    [SerializeField] private float runSpeed = 6.0f;
    [SerializeField] private float groundAcceleration = 65f;
    [SerializeField] private float groundFriction = 55f;

    [Header("2. Crisp Jump & Gravity")]
    [SerializeField] private float targetJumpHeight = 1.35f;
    [SerializeField] private float customGravity = -28f;
    [SerializeField] private float fallGravityBoost = 1.15f;
    [SerializeField] private float maxFallSpeed = 35f;

    [Header("3. Sprint-Jump & Bhop Momentum (1-Step Chain)")]
    [SerializeField] private bool holdSpaceToAutoHop = true;
    [SerializeField] private float sprintJumpImpulse = 0f;
    [SerializeField] private float chainSpeedBonus = 0.55f;
    [SerializeField] private float maxChainSpeed = 6.55f;
    [SerializeField] private float airControl = 18f;
    [SerializeField] private float bhopGraceTime = 0.12f;

    [Header("4. Ground Detection")]
    [SerializeField] private LayerMask groundLayer = ~0;
    [SerializeField] private float coyoteTime = 0.08f;
    [SerializeField] private float jumpBufferTime = 0.12f;

    [Header("5. Camera, Aiming (ADS) & Game Feel")]
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private float mouseSensitivity = 6f;
    [SerializeField] private float aimSensitivityMultiplier = 0.55f;
    [SerializeField] private float maxLookAngle = 85f;
    [SerializeField] private float baseFOV = 65f;
    [SerializeField] private float sprintFOV = 73f;
    [SerializeField] private float iceFOV = 78f;
    [SerializeField] private float aimFOV = 42f;
    [SerializeField] private float fovSmoothSpeed = 10f;
    [SerializeField] private float landingDipAmount = 0.12f;
    [SerializeField] private float landingDipRecoverySpeed = 8f;

    [Header("6. Debug Fly-Mode")]
    [SerializeField] private bool enableDebugFlyMode = true;
    [SerializeField] private float flySpeed = 10f;
    [SerializeField] private float flySprintSpeed = 20f;
    [SerializeField] private float flyVerticalSpeed = 8f;
    private bool isFlying = false;

    private Rigidbody rb;
    private CapsuleCollider capsule;
    private Camera playerCamera;

    private Vector3 inputDir;
    private bool isRunning;
    private bool isAiming;
    private bool isGrounded;
    private bool wasGroundedLastFrame;
    public bool IsGrounded => isGrounded;

    
    private IceSurface currentIceSurface;
    private bool isOnIce => isGrounded && currentIceSurface != null;
    private float iceJumpPenaltyTimer = 0f;

    
    private float hitSlowTimer = 0f;
    private float currentHitSlowMultiplier = 1f;

    
    private float yawRotation = 0f;
    private float verticalRotation = 0f;
    private Vector3 initialCameraLocalPos;
    private float currentLandingDip = 0f;
    private float lastAirborneDownVelocity = 0f;

    private float coyoteTimer = 0f;
    private float jumpBufferTimer = 0f;
    private float jumpLockoutTimer = 0f;
    private float groundedTime = 0f;
    private float currentChainSpeed = 0f;

    private void Start()
    {
        rb = GetComponent<Rigidbody>();
        capsule = GetComponent<CapsuleCollider>();

        rb.useGravity = false;
        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

        yawRotation = transform.eulerAngles.y;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        if (cameraTransform == null && Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
        }

        if (cameraTransform != null)
        {
            initialCameraLocalPos = cameraTransform.localPosition;
            playerCamera = cameraTransform.GetComponent<Camera>();
            if (playerCamera != null)
            {
                playerCamera.fieldOfView = baseFOV;
            }
        }
    }

    
    
    
    public void ApplyHitSlow(float slowMultiplier = 0.6f, float duration = 0.5f)
    {
        currentChainSpeed = 0f;
        currentHitSlowMultiplier = Mathf.Clamp(slowMultiplier, 0.2f, 1f);
        hitSlowTimer = Mathf.Max(hitSlowTimer, duration);
    }

    public void ResetMovementAndLook(Quaternion targetRotation)
    {
        yawRotation = targetRotation.eulerAngles.y;
        verticalRotation = 0f;

        currentChainSpeed = 0f;
        coyoteTimer = 0f;
        jumpBufferTimer = 0f;
        jumpLockoutTimer = 0f;
        groundedTime = 0f;
        iceJumpPenaltyTimer = 0f;
        hitSlowTimer = 0f;
        currentHitSlowMultiplier = 1f;
        currentLandingDip = 0f;
        lastAirborneDownVelocity = 0f;
        currentIceSurface = null;

        transform.rotation = Quaternion.Euler(0f, yawRotation, 0f);
        if (rb != null)
        {
            rb.rotation = Quaternion.Euler(0f, yawRotation, 0f);
        }

        if (cameraTransform != null)
        {
            cameraTransform.localRotation = Quaternion.identity;
            cameraTransform.localPosition = initialCameraLocalPos;
        }

        if (playerCamera != null)
        {
            playerCamera.fieldOfView = baseFOV;
        }
    }

    private void Update()
    {
        if (Time.timeScale == 0f || MenuManager.IsMenuOpen)
        {
            return;
        }

        if (enableDebugFlyMode && Input.GetKeyDown(KeyCode.P))
        {
            isFlying = !isFlying;
            rb.linearVelocity = Vector3.zero;
            currentChainSpeed = 0f;
            Debug.Log("Fly-Mode: " + (isFlying ? "AN" : "AUS"));
        }

        if (jumpLockoutTimer > 0f) jumpLockoutTimer -= Time.deltaTime;
        if (iceJumpPenaltyTimer > 0f) iceJumpPenaltyTimer -= Time.deltaTime;

        if (hitSlowTimer > 0f)
        {
            hitSlowTimer -= Time.deltaTime;
            if (hitSlowTimer <= 0f) currentHitSlowMultiplier = 1f;
        }

        ReadMouseInput();

        if (isFlying)
        {
            ReadPlayerInput();
            return;
        }

        UpdateGroundState();
        ReadPlayerInput();
        TryTriggerJump();
    }

    private void LateUpdate()
    {
        if (Time.timeScale == 0f || MenuManager.IsMenuOpen)
        {
            return;
        }

        ApplyCameraRotationAndDip();
        UpdateCameraFOV();
    }

    private void FixedUpdate()
    {
        if (Time.timeScale == 0f || MenuManager.IsMenuOpen)
        {
            return;
        }

        rb.MoveRotation(Quaternion.Euler(0f, yawRotation, 0f));

        if (isFlying)
        {
            ApplyFlyMovement();
            return;
        }

        ApplyHorizontalMovement();
        ApplyCustomGravity();
        PreventLedgeClimbing();
    }

    private void ApplyFlyMovement()
    {
        float currentFlySpeed = Input.GetKey(KeyCode.LeftShift) ? flySprintSpeed : flySpeed;
        Vector3 horizVel = inputDir * currentFlySpeed;

        float verticalVel = 0f;
        if (Input.GetKey(KeyCode.Space))
        {
            verticalVel = flyVerticalSpeed;
        }
        else if (Input.GetKey(KeyCode.R))
        {
            verticalVel = -flyVerticalSpeed;
        }

        rb.linearVelocity = new Vector3(horizVel.x, verticalVel, horizVel.z);
    }

    private void ReadMouseInput()
    {
        float sensMultiplier = isAiming ? aimSensitivityMultiplier : 1f;
        float currentSens = GameSettings.MouseSensitivity * sensMultiplier;

        float mouseX = Input.GetAxisRaw("Mouse X") * currentSens * 2f;
        float mouseY = Input.GetAxisRaw("Mouse Y") * currentSens * 2f;

        yawRotation += mouseX;
        verticalRotation = Mathf.Clamp(verticalRotation - mouseY, -maxLookAngle, maxLookAngle);
    }

    private void ApplyCameraRotationAndDip()
    {
        transform.rotation = Quaternion.Euler(0f, yawRotation, 0f);

        if (cameraTransform != null)
        {
            cameraTransform.localRotation = Quaternion.Euler(verticalRotation, 0f, 0f);

            
            currentLandingDip = Mathf.Lerp(currentLandingDip, 0f, landingDipRecoverySpeed * Time.deltaTime);
            cameraTransform.localPosition = initialCameraLocalPos + Vector3.down * currentLandingDip;
        }
    }

    private void ReadPlayerInput()
    {
        float x = Input.GetAxisRaw("Horizontal");
        float z = Input.GetAxisRaw("Vertical");

        Quaternion lookYaw = Quaternion.Euler(0f, yawRotation, 0f);
        Vector3 forward = lookYaw * Vector3.forward;
        Vector3 right = lookYaw * Vector3.right;
        inputDir = (right * x + forward * z).normalized;

        isAiming = Input.GetMouseButton(1);
        isRunning = Input.GetKey(KeyCode.LeftShift) && !isAiming && (z > 0.1f || isFlying);

        if (!isRunning || inputDir.sqrMagnitude < 0.01f)
        {
            currentChainSpeed = 0f;
        }

        if (isFlying) return;

        bool jumpPressed = Input.GetKeyDown(KeyCode.Space) || (holdSpaceToAutoHop && Input.GetKey(KeyCode.Space) && isGrounded);

        if (jumpPressed && !isAiming)
        {
            jumpBufferTimer = jumpBufferTime;
        }
        else
        {
            jumpBufferTimer -= Time.deltaTime;
        }
    }

    private void UpdateGroundState()
    {
        wasGroundedLastFrame = isGrounded;

        if (!isGrounded && rb.linearVelocity.y < 0f)
        {
            lastAirborneDownVelocity = rb.linearVelocity.y;
        }

        if (jumpLockoutTimer > 0f)
        {
            isGrounded = false;
            currentIceSurface = null;
            coyoteTimer = 0f;
            return;
        }

        float footOffset = capsule.center.y - (capsule.height * 0.5f);
        Vector3 footCenter = transform.position + Vector3.up * (footOffset + 0.12f);

        bool centerHit = Physics.Raycast(footCenter, Vector3.down, out RaycastHit centerHitInfo, 0.28f, groundLayer, QueryTriggerInteraction.Ignore);

        float radius = capsule.radius * 0.48f;
        Vector3 sphereOrigin = transform.position + capsule.center + Vector3.down * (capsule.height * 0.5f - radius - 0.02f);
        bool sphereHit = Physics.SphereCast(sphereOrigin, radius, Vector3.down, out RaycastHit sphereHitInfo, 0.18f, groundLayer, QueryTriggerInteraction.Ignore);

        RaycastHit effectiveHit = centerHit ? centerHitInfo : sphereHitInfo;
        bool hasHit = centerHit || sphereHit;

        if (hasHit && effectiveHit.normal.y > 0.72f)
        {
            isGrounded = true;
            currentIceSurface = effectiveHit.collider.GetComponentInParent<IceSurface>();

            
            if (!wasGroundedLastFrame && lastAirborneDownVelocity < -4f)
            {
                float impactFactor = Mathf.InverseLerp(-4f, -22f, lastAirborneDownVelocity);
                currentLandingDip = landingDipAmount * impactFactor;
                lastAirborneDownVelocity = 0f;
            }

            coyoteTimer = coyoteTime;
            groundedTime += Time.deltaTime;

            if (groundedTime > bhopGraceTime)
            {
                float frictionToUse = isOnIce ? currentIceSurface.iceFriction : groundFriction;
                currentChainSpeed = Mathf.MoveTowards(currentChainSpeed, 0f, frictionToUse * Time.deltaTime);
            }
        }
        else
        {
            isGrounded = false;
            currentIceSurface = null;
            coyoteTimer -= Time.deltaTime;
            groundedTime = 0f;
        }
    }

    private void PreventLedgeClimbing()
    {
        if (isGrounded || isFlying) return;

        float shinHeight = capsule.center.y - (capsule.height * 0.5f) + 0.22f;
        Vector3 rayOrigin = transform.position + Vector3.up * shinHeight;

        Vector3 horizVel = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
        Vector3 checkDir = horizVel.sqrMagnitude > 0.01f ? horizVel.normalized : transform.forward;
        float checkDist = capsule.radius + 0.15f;

        if (Physics.Raycast(rayOrigin, checkDir, out RaycastHit wallHit, checkDist, groundLayer, QueryTriggerInteraction.Ignore))
        {
            if (Mathf.Abs(wallHit.normal.y) < 0.25f)
            {
                Vector3 vel = rb.linearVelocity;
                Vector3 wallNormalHoriz = new Vector3(wallHit.normal.x, 0f, wallHit.normal.z).normalized;

                float pushIntoWall = Vector3.Dot(vel, -wallNormalHoriz);
                if (pushIntoWall > 0f)
                {
                    vel -= (-wallNormalHoriz) * pushIntoWall;
                }

                if (vel.y > 0f)
                {
                    vel.y = 0f;
                }

                rb.linearVelocity = vel;
            }
        }
    }

    private void OnCollisionStay(Collision collision)
    {
        if (isGrounded || isFlying) return;

        foreach (ContactPoint contact in collision.contacts)
        {
            if (contact.normal.y > 0.05f && contact.normal.y < 0.72f)
            {
                Vector3 vel = rb.linearVelocity;
                if (vel.y > 0f) vel.y = 0f;

                Vector3 normalHoriz = new Vector3(contact.normal.x, 0f, contact.normal.z).normalized;
                float intoNormal = Vector3.Dot(vel, -normalHoriz);
                if (intoNormal > 0f)
                {
                    vel -= (-normalHoriz) * intoNormal;
                }
                rb.linearVelocity = vel;
                break;
            }
        }
    }

    private void TryTriggerJump()
    {
        if (jumpBufferTimer > 0f && coyoteTimer > 0f)
        {
            PerformJump();
            jumpBufferTimer = 0f;
            coyoteTimer = 0f;
            jumpLockoutTimer = 0.12f;
        }
    }

    private void PerformJump()
    {
        float exactJumpVelocity = Mathf.Sqrt(2f * Mathf.Abs(customGravity) * targetJumpHeight);

        Vector3 vel = rb.linearVelocity;
        vel.y = exactJumpVelocity;

        if (currentIceSurface != null)
        {
            currentChainSpeed = 0f;
            iceJumpPenaltyTimer = 0.35f;
        }
        else if (isRunning && inputDir.sqrMagnitude > 0.01f && hitSlowTimer <= 0f)
        {
            if (groundedTime <= bhopGraceTime && currentChainSpeed < (maxChainSpeed - runSpeed))
            {
                currentChainSpeed = Mathf.Min(currentChainSpeed + chainSpeedBonus, maxChainSpeed - runSpeed);
            }
            else if (sprintJumpImpulse > 0f && currentChainSpeed < sprintJumpImpulse)
            {
                currentChainSpeed = sprintJumpImpulse;
            }

            float totalJumpSpeed = (runSpeed + currentChainSpeed) * currentHitSlowMultiplier;
            vel.x = inputDir.x * totalJumpSpeed;
            vel.z = inputDir.z * totalJumpSpeed;
        }

        rb.linearVelocity = vel;
        isGrounded = false;
        currentIceSurface = null;
        groundedTime = 0f;
    }

    private void ApplyHorizontalMovement()
    {
        Vector3 currentHoriz = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);

        if (isOnIce)
        {
            float targetIceSpeed = walkSpeed;
            if (isAiming)
            {
                targetIceSpeed = walkSpeed * 0.55f;
            }
            else if (isRunning)
            {
                targetIceSpeed = (iceJumpPenaltyTimer > 0f) ? runSpeed : currentIceSurface.maxIceSpeed;
            }

            targetIceSpeed *= currentHitSlowMultiplier;
            Vector3 targetHoriz = inputDir * targetIceSpeed;
            float rate = inputDir.sqrMagnitude > 0.01f ? currentIceSurface.iceAcceleration : currentIceSurface.iceFriction;
            Vector3 nextHoriz = Vector3.MoveTowards(currentHoriz, targetHoriz, rate * Time.fixedDeltaTime);
            rb.linearVelocity = new Vector3(nextHoriz.x, rb.linearVelocity.y, nextHoriz.z);
            return;
        }

        float normalTargetSpeed = isAiming ? walkSpeed * 0.55f : (isRunning ? runSpeed + currentChainSpeed : walkSpeed);
        normalTargetSpeed *= currentHitSlowMultiplier;
        Vector3 normalTargetHoriz = inputDir * normalTargetSpeed;

        if (isGrounded)
        {
            float rate = inputDir.sqrMagnitude > 0.01f ? groundAcceleration : groundFriction;
            Vector3 nextHoriz = Vector3.MoveTowards(currentHoriz, normalTargetHoriz, rate * Time.fixedDeltaTime);
            rb.linearVelocity = new Vector3(nextHoriz.x, rb.linearVelocity.y, nextHoriz.z);
        }
        else
        {
            if (inputDir.sqrMagnitude > 0.01f)
            {
                float preservedSpeed = Mathf.Max(currentHoriz.magnitude, normalTargetSpeed);
                Vector3 desiredAirVel = inputDir * preservedSpeed;
                Vector3 nextHoriz = Vector3.MoveTowards(currentHoriz, desiredAirVel, airControl * Time.fixedDeltaTime);
                rb.linearVelocity = new Vector3(nextHoriz.x, rb.linearVelocity.y, nextHoriz.z);
            }
        }
    }

    private void ApplyCustomGravity()
    {
        if (isGrounded && rb.linearVelocity.y <= 0f)
        {
            rb.linearVelocity = new Vector3(rb.linearVelocity.x, -0.5f, rb.linearVelocity.z);
            return;
        }

        float gravityToApply = customGravity;
        if (rb.linearVelocity.y < 0f)
        {
            gravityToApply *= fallGravityBoost;
        }

        float nextY = rb.linearVelocity.y + gravityToApply * Time.fixedDeltaTime;
        nextY = Mathf.Max(nextY, -maxFallSpeed);

        rb.linearVelocity = new Vector3(rb.linearVelocity.x, nextY, rb.linearVelocity.z);
    }

    private void UpdateCameraFOV()
    {
        if (playerCamera == null) return;

        float horizSpeed = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z).magnitude;

        float targetFOV = baseFOV;
        if (isAiming)
        {
            targetFOV = aimFOV;
        }
        else if (horizSpeed > runSpeed + 0.6f)
        {
            float iceT = Mathf.InverseLerp(runSpeed, 8.0f, horizSpeed);
            targetFOV = Mathf.Lerp(sprintFOV, iceFOV, iceT);
        }
        else if (isRunning)
        {
            float sprintT = Mathf.InverseLerp(walkSpeed - 0.5f, runSpeed, horizSpeed);
            targetFOV = Mathf.Lerp(baseFOV, sprintFOV, sprintT);
        }

        playerCamera.fieldOfView = Mathf.Lerp(playerCamera.fieldOfView, targetFOV, fovSmoothSpeed * Time.deltaTime);
    }
}