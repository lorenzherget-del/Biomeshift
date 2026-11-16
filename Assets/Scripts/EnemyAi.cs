using System.Collections;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class EnemyAI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform player;

    [Header("Patrol Settings")]
    [SerializeField] private Transform[] waypoints;
    [SerializeField] private float autoPatrolRadius = 10f;
    [SerializeField] private float minPatrolDistance = 4f;
    [SerializeField] private float patrolSpeed = 2.5f;
    [SerializeField] private float chaseSpeed = 5.5f;
    [SerializeField] private float waypointWaitTime = 2.5f;

    [Header("Natural Movement & Look")]
    [SerializeField] private float patrolTurnSpeed = 4f;
    [SerializeField] private float scanAngle = 35f;
    [SerializeField] private float scanSpeed = 1.8f;
    [SerializeField] private float searchDuration = 3.5f;

    [Header("Vision Cone & Senses")]
    [SerializeField] private float baseViewDistance = 12f;
    [SerializeField] [Range(10f, 180f)] private float baseViewAngle = 60f;
    [SerializeField] private float searchAngleMultiplier = 1.55f;
    [SerializeField] private float searchDistanceMultiplier = 1.25f;
    [SerializeField] private float searchHearingRadius = 4.2f;
    [SerializeField] private int coneResolution = 40;
    [SerializeField] private float groundOffset = -0.9f;
    [SerializeField] private Color patrolColor = new Color(1f, 0.9f, 0f, 0.35f);
    [SerializeField] private Color searchColor = new Color(1f, 0.5f, 0f, 0.40f);
    [SerializeField] private Color alertColor = new Color(1f, 0f, 0f, 0.45f);
    [SerializeField] private LayerMask obstacleMask = ~0;

    [Header("Shooting Settings")]
    [SerializeField] private GameObject bulletPrefab;
    [SerializeField] private Transform firePoint;
    [SerializeField] private float shootRange = 8f;
    [SerializeField] private float fireCooldown = 1.2f;
    [SerializeField] private float aimRotationSpeed = 8f;

    [Header("Death Animation Fix")]
    [SerializeField] private float deathAnimSpeed = 2.0f;
    [SerializeField] private float deathSinkAmount = 0.75f;
    [SerializeField] private float deathSinkDuration = 0.45f;

    [Header("--- System 1: Hive-Mind Call ---")]
    [SerializeField] private bool enableHiveMind = true;
    [SerializeField] private float alertCallRadius = 18f;
    [SerializeField] private LayerMask enemyLayer = ~0;

    [Header("--- System 2: Hit-Tracking & Reposition ---")]
    [SerializeField] private bool enableHitTracking = true;
    [SerializeField] private bool turnInstantlyToHit = true;
    [SerializeField] private bool rushToShooterPosition = true;
    [SerializeField] private float hitAggroDuration = 4f;

    [Header("--- System 3: Distance Shield ---")]
    [SerializeField] private bool enableDistanceShield = true;
    [SerializeField] private float shieldMaxRange = 15f;
    [SerializeField] [Range(0f, 100f)] private float shieldBlockPercent = 75f;

    private enum AIState { Patrolling, WaitingAtPoint, Searching, Chasing }
    private AIState currentState = AIState.Patrolling;

    private NavMeshAgent agent;
    private Collider enemyCollider;
    private Animator animator;
    private Vector3 startPosition;
    private Vector3 lastKnownPlayerPos;
    private Quaternion waitBaseRotation;

    private Vector3 modelInitialLocalPos;
    private bool modelPosCached = false;
    private Coroutine sinkCoroutine;

    private int currentWaypointIndex = 0;
    private float stateTimer = 0f;
    private float stuckTimer = 0f;
    private float hitAlertTimer = 0f;
    private float nextFireTime = 0f;
    private bool isDead = false;

    private float currentEffectiveAngle;
    private float currentEffectiveDistance;

    private Mesh visionMesh;
    private MeshRenderer coneRenderer;
    private Material coneMaterial;

    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int AttackHash = Animator.StringToHash("Attack");
    private static readonly int DieHash = Animator.StringToHash("Die");

    private bool CanUseNavMesh => agent != null && agent.enabled && agent.isOnNavMesh;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        enemyCollider = GetComponent<Collider>();
        animator = GetComponentInChildren<Animator>();
        startPosition = transform.position;

        if (animator != null)
        {
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            modelInitialLocalPos = animator.transform.localPosition;
            modelPosCached = true;
        }

        if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 2.0f, NavMesh.AllAreas))
        {
            agent.updateRotation = false;
            agent.acceleration = 8f;
        }
        else
        {
            agent.enabled = false;
        }

        currentEffectiveAngle = baseViewAngle;
        currentEffectiveDistance = baseViewDistance;
    }

    private void Start()
    {
        if (player == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null) player = playerObj.transform;
            else
            {
                MovementController mc = Object.FindFirstObjectByType<MovementController>();
                if (mc != null) player = mc.transform;
            }
        }

        SetupVisionConeMesh();
        if (CanUseNavMesh)
        {
            SetNextPatrolDestination();
        }
        else
        {
            waitBaseRotation = transform.rotation;
            currentState = AIState.WaitingAtPoint;
        }
    }

    private void OnEnable()
    {
        isDead = false;
        stateTimer = 0f;
        stuckTimer = 0f;
        hitAlertTimer = 0f;
        currentEffectiveAngle = baseViewAngle;
        currentEffectiveDistance = baseViewDistance;

        if (sinkCoroutine != null)
        {
            StopCoroutine(sinkCoroutine);
            sinkCoroutine = null;
        }

        if (enemyCollider != null) enemyCollider.enabled = true;
        if (coneRenderer != null) coneRenderer.enabled = true;

        if (animator != null)
        {
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.speed = 1f;
            if (modelPosCached)
            {
                animator.transform.localPosition = modelInitialLocalPos;
            }
            animator.ResetTrigger(AttackHash);
            animator.ResetTrigger(DieHash);
            animator.SetFloat(SpeedHash, 0f);
            animator.Play(0, 0, 0f);
            animator.Update(0f);
        }

        if (CanUseNavMesh)
        {
            currentState = AIState.Patrolling;
            SetNextPatrolDestination();
        }
        else
        {
            waitBaseRotation = transform.rotation;
            currentState = AIState.WaitingAtPoint;
        }
    }

    public void OnEnemyDeath()
    {
        if (isDead) return;
        isDead = true;

        if (CanUseNavMesh)
        {
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
        }

        if (enemyCollider != null) enemyCollider.enabled = false;
        if (coneRenderer != null) coneRenderer.enabled = false;

        if (animator != null)
        {
            animator.speed = deathAnimSpeed;
            animator.SetFloat(SpeedHash, 0f);
            animator.ResetTrigger(AttackHash);
            animator.ResetTrigger(DieHash);
            animator.SetTrigger(DieHash);

            if (sinkCoroutine != null) StopCoroutine(sinkCoroutine);
            sinkCoroutine = StartCoroutine(SinkModelToGroundRoutine());
        }
    }

    private IEnumerator SinkModelToGroundRoutine()
    {
        if (animator == null || !modelPosCached) yield break;

        Transform modelTransform = animator.transform;
        Vector3 startPos = modelInitialLocalPos;
        Vector3 targetPos = modelInitialLocalPos - new Vector3(0f, deathSinkAmount, 0f);

        yield return new WaitForSeconds(0.12f);

        float elapsed = 0f;
        while (elapsed < deathSinkDuration && isDead)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / deathSinkDuration);
            modelTransform.localPosition = Vector3.Lerp(startPos, targetPos, t);
            yield return null;
        }

        sinkCoroutine = null;
    }

    private void SetupVisionConeMesh()
    {
        if (visionMesh != null) return;

        GameObject coneObj = new GameObject("VisionConeMesh");
        coneObj.transform.SetParent(transform, false);
        coneObj.transform.localPosition = new Vector3(0f, groundOffset, 0f);
        coneObj.transform.localRotation = Quaternion.identity;

        MeshFilter mf = coneObj.AddComponent<MeshFilter>();
        coneRenderer = coneObj.AddComponent<MeshRenderer>();

        visionMesh = new Mesh { name = "VisionCone" };
        mf.mesh = visionMesh;

        coneMaterial = new Material(Shader.Find("Sprites/Default"));
        coneMaterial.color = patrolColor;
        coneRenderer.material = coneMaterial;
        coneRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        coneRenderer.receiveShadows = false;
    }

    private void Update()
    {
        if (Time.timeScale == 0f || isDead) return;

        if (hitAlertTimer > 0f)
        {
            hitAlertTimer -= Time.deltaTime;
        }

        UpdateSensoryRange();
        DrawVisionCone();

        bool seesPlayer = CanSensePlayer();

        if (seesPlayer || hitAlertTimer > 0f)
        {
            if (seesPlayer && player != null)
            {
                lastKnownPlayerPos = player.position;
            }

            currentState = AIState.Chasing;

            if (seesPlayer && enableHiveMind && player != null)
            {
                AlertNearbyAllies(player.position);
            }
        }
        else if (currentState == AIState.Chasing)
        {
            currentState = AIState.Searching;
            stateTimer = 0f;
            stuckTimer = 0f;

            if (CanUseNavMesh)
            {
                agent.isStopped = false;
                Vector2 randomOffset = Random.insideUnitCircle * 2f;
                Vector3 searchTarget = lastKnownPlayerPos + new Vector3(randomOffset.x, 0f, randomOffset.y);
                agent.SetDestination(searchTarget);
            }
            else
            {
                waitBaseRotation = transform.rotation;
            }
        }

        switch (currentState)
        {
            case AIState.Patrolling:
                coneMaterial.color = patrolColor;
                UpdatePatrolMovement();
                break;

            case AIState.WaitingAtPoint:
                coneMaterial.color = patrolColor;
                UpdateWaitingAndScanning();
                break;

            case AIState.Searching:
                coneMaterial.color = searchColor;
                UpdateSearching();
                break;

            case AIState.Chasing:
                coneMaterial.color = alertColor;
                ChaseAndShootPlayer();
                break;
        }

        UpdateAnimatorLocomotion();
    }

    private void UpdateAnimatorLocomotion()
    {
        if (animator == null) return;

        float currentSpeed = CanUseNavMesh ? agent.velocity.magnitude : 0f;
        animator.SetFloat(SpeedHash, currentSpeed, 0.1f, Time.deltaTime);
    }

    public float ProcessIncomingDamage(float rawDamage, Vector3 attackerPos)
    {
        return ProcessIncomingDamage(rawDamage, attackerPos, out _);
    }

    public float ProcessIncomingDamage(float rawDamage, Vector3 attackerPos, out bool shieldWasTriggered)
    {
        shieldWasTriggered = false;

        if (!enableDistanceShield) return rawDamage;

        float distance = Vector3.Distance(transform.position, attackerPos);
        if (distance > shieldMaxRange)
        {
            shieldWasTriggered = true;
            float reductionMultiplier = Mathf.Clamp01(shieldBlockPercent / 100f);
            return rawDamage * (1f - reductionMultiplier);
        }

        return rawDamage;
    }

    public void OnHitReceived(Vector3 shooterPosition)
    {
        if (isDead) return;

        Vector3 targetPos = player != null ? player.position : shooterPosition;
        lastKnownPlayerPos = targetPos;

        if (enableHitTracking)
        {
            if (turnInstantlyToHit)
            {
                Vector3 toShooter = targetPos - transform.position;
                toShooter.y = 0f;
                if (toShooter.sqrMagnitude > 0.01f)
                {
                    transform.rotation = Quaternion.LookRotation(toShooter.normalized);
                }
            }

            if (rushToShooterPosition)
            {
                hitAlertTimer = hitAggroDuration;
                currentState = AIState.Chasing;

                if (CanUseNavMesh)
                {
                    agent.isStopped = false;
                    agent.speed = chaseSpeed;
                    agent.SetDestination(targetPos);
                }
            }
        }

        if (enableHiveMind)
        {
            AlertNearbyAllies(targetPos);
        }
    }

    private void AlertNearbyAllies(Vector3 threatPosition)
    {
        Collider[] nearbyColliders = Physics.OverlapSphere(transform.position, alertCallRadius, enemyLayer);
        foreach (Collider col in nearbyColliders)
        {
            EnemyAI ally = col.GetComponentInParent<EnemyAI>();
            if (ally != null && ally != this)
            {
                ally.ReceiveAllyAlert(threatPosition);
            }
        }
    }

    public void ReceiveAllyAlert(Vector3 threatPosition)
    {
        if (isDead) return;

        if (currentState != AIState.Chasing)
        {
            lastKnownPlayerPos = threatPosition;
            hitAlertTimer = hitAggroDuration * 0.75f;
            currentState = AIState.Chasing;

            if (CanUseNavMesh)
            {
                agent.isStopped = false;
                agent.speed = chaseSpeed;
                Vector2 offset = Random.insideUnitCircle * 1.8f;
                agent.SetDestination(threatPosition + new Vector3(offset.x, 0f, offset.y));
            }
        }
    }

    private void UpdateSensoryRange()
    {
        float targetAngle = baseViewAngle;
        float targetDistance = baseViewDistance;

        if (currentState == AIState.Searching || currentState == AIState.Chasing)
        {
            targetAngle = Mathf.Clamp(baseViewAngle * searchAngleMultiplier, 10f, 175f);
            targetDistance = baseViewDistance * searchDistanceMultiplier;
        }

        currentEffectiveAngle = Mathf.Lerp(currentEffectiveAngle, targetAngle, Time.deltaTime * 5f);
        currentEffectiveDistance = Mathf.Lerp(currentEffectiveDistance, targetDistance, Time.deltaTime * 5f);
    }

    private void UpdatePatrolMovement()
    {
        if (!CanUseNavMesh)
        {
            waitBaseRotation = transform.rotation;
            currentState = AIState.WaitingAtPoint;
            return;
        }

        agent.isStopped = false;
        SmoothMoveAndTurn(patrolSpeed, patrolTurnSpeed);

        if (!agent.pathPending && (!agent.hasPath || agent.remainingDistance <= 0.5f))
        {
            currentState = AIState.WaitingAtPoint;
            stateTimer = 0f;
            waitBaseRotation = transform.rotation;
            agent.isStopped = true;
        }
    }

    private void UpdateWaitingAndScanning()
    {
        stateTimer += Time.deltaTime;

        float lookOffset = Mathf.Sin(stateTimer * scanSpeed) * scanAngle;
        Quaternion targetRot = waitBaseRotation * Quaternion.Euler(0f, lookOffset, 0f);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * patrolTurnSpeed);

        if (stateTimer >= waypointWaitTime && CanUseNavMesh)
        {
            stateTimer = 0f;
            currentState = AIState.Patrolling;
            SetNextPatrolDestination();
        }
    }

    private void UpdateSearching()
    {
        if (!CanUseNavMesh)
        {
            stateTimer += Time.deltaTime;
            float lookOffset = Mathf.Sin(stateTimer * (scanSpeed * 2.2f)) * (scanAngle * 1.6f);
            Quaternion targetRot = waitBaseRotation * Quaternion.Euler(0f, lookOffset, 0f);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * (patrolTurnSpeed * 1.5f));

            if (stateTimer >= searchDuration)
            {
                stateTimer = 0f;
                currentState = AIState.WaitingAtPoint;
            }
            return;
        }

        if (agent.velocity.sqrMagnitude < 0.1f)
        {
            stuckTimer += Time.deltaTime;
        }
        else
        {
            stuckTimer = 0f;
        }

        bool reachedOrStuck = (!agent.pathPending && agent.remainingDistance <= 1.2f) || stuckTimer > 1.2f;

        if (!reachedOrStuck)
        {
            SmoothMoveAndTurn(patrolSpeed * 1.35f, patrolTurnSpeed * 1.8f);
            waitBaseRotation = transform.rotation;
        }
        else
        {
            agent.isStopped = true;
            stateTimer += Time.deltaTime;

            float lookOffset = Mathf.Sin(stateTimer * (scanSpeed * 2.2f)) * (scanAngle * 1.6f);
            Quaternion targetRot = waitBaseRotation * Quaternion.Euler(0f, lookOffset, 0f);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * (patrolTurnSpeed * 1.5f));

            if (stateTimer >= searchDuration)
            {
                stateTimer = 0f;
                stuckTimer = 0f;
                currentState = AIState.Patrolling;
                SetNextPatrolDestination();
            }
        }
    }

    private void SmoothMoveAndTurn(float maxSpeed, float turnSpeed)
    {
        if (!CanUseNavMesh) return;

        Vector3 steerDir = agent.steeringTarget - transform.position;
        steerDir.y = 0f;

        if (steerDir.sqrMagnitude > 0.01f)
        {
            Quaternion targetRot = Quaternion.LookRotation(steerDir.normalized);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * turnSpeed);

            float alignment = Vector3.Dot(transform.forward, steerDir.normalized);
            float speedFactor = Mathf.Clamp01((alignment - 0.2f) / 0.8f);
            agent.speed = maxSpeed * speedFactor;
        }
        else
        {
            agent.speed = maxSpeed;
        }
    }

    private void SetNextPatrolDestination()
    {
        if (!CanUseNavMesh) return;

        if (waypoints != null && waypoints.Length > 0 && waypoints[currentWaypointIndex] != null)
        {
            agent.SetDestination(waypoints[currentWaypointIndex].position);
            currentWaypointIndex = (currentWaypointIndex + 1) % waypoints.Length;
            return;
        }

        for (int attempt = 0; attempt < 12; attempt++)
        {
            Vector2 randomCircle = Random.insideUnitCircle * autoPatrolRadius;
            Vector3 candidatePos = startPosition + new Vector3(randomCircle.x, 0f, randomCircle.y);

            if (NavMesh.SamplePosition(candidatePos, out NavMeshHit hit, 3f, NavMesh.AllAreas))
            {
                float distToCurrent = Vector3.Distance(transform.position, hit.position);
                if (distToCurrent >= minPatrolDistance)
                {
                    agent.SetDestination(hit.position);
                    return;
                }
            }
        }
    }

    private void ChaseAndShootPlayer()
    {
        if (player == null) return;

        Vector3 targetPos = (hitAlertTimer > 0f || CanSensePlayer()) ? player.position : lastKnownPlayerPos;
        float distanceToTarget = Vector3.Distance(transform.position, targetPos);

        Vector3 lookDir = new Vector3(targetPos.x - transform.position.x, 0f, targetPos.z - transform.position.z);
        if (lookDir.sqrMagnitude > 0.01f)
        {
            Quaternion targetRot = Quaternion.LookRotation(lookDir);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * aimRotationSpeed);
        }

        if (CanUseNavMesh)
        {
            if (distanceToTarget <= shootRange && CanSensePlayer())
            {
                agent.isStopped = true;
            }
            else
            {
                agent.isStopped = false;
                agent.speed = chaseSpeed;
                agent.SetDestination(targetPos);
            }
        }

        if (distanceToTarget <= currentEffectiveDistance && CanSensePlayer() && Time.time >= nextFireTime)
        {
            TriggerAttackAnimation();
            nextFireTime = Time.time + fireCooldown;
        }
    }

    private void TriggerAttackAnimation()
    {
        if (animator != null)
        {
            animator.ResetTrigger(AttackHash);
            animator.SetTrigger(AttackHash);
        }
        else
        {
            SpawnBullet();
        }
    }

   public void SpawnBullet()
    {
        if (bulletPrefab == null || player == null) return;

        Vector3 spawnPos = firePoint != null
            ? firePoint.position
            : transform.position + transform.forward * 1.1f + Vector3.up * 0.2f;

        Vector3 aimTarget = player.position;
        Rigidbody playerRb = player.GetComponent<Rigidbody>();
        if (playerRb != null)
        {
            Vector3 horizontalVel = new Vector3(playerRb.linearVelocity.x, 0f, playerRb.linearVelocity.z);
            if (horizontalVel.magnitude > 4.5f)
            {
                float dist = Vector3.Distance(spawnPos, player.position);
                float bulletTime = dist / 40f;
                aimTarget += horizontalVel * (bulletTime * 0.75f);
            }
        }

        Vector3 shootDir = (aimTarget - spawnPos).normalized;
        GameObject bullet = Instantiate(bulletPrefab, spawnPos, Quaternion.LookRotation(shootDir));

        Collider bulletCollider = bullet.GetComponent<Collider>();
        if (bulletCollider != null && enemyCollider != null)
        {
            Physics.IgnoreCollision(bulletCollider, enemyCollider);
        }
    }

    private void DrawVisionCone()
    {
        int vertexCount = coneResolution + 2;
        Vector3[] vertices = new Vector3[vertexCount];
        int[] triangles = new int[coneResolution * 3];

        vertices[0] = Vector3.zero;
        float angleStep = currentEffectiveAngle / coneResolution;
        float currentAngle = -currentEffectiveAngle / 2f;

        for (int i = 0; i <= coneResolution; i++)
        {
            Vector3 localDir = Quaternion.Euler(0f, currentAngle, 0f) * Vector3.forward;
            Vector3 worldDir = transform.TransformDirection(localDir);
            float dist = currentEffectiveDistance;

            RaycastHit[] hits = Physics.RaycastAll(transform.position, worldDir, currentEffectiveDistance, obstacleMask);
            foreach (RaycastHit hit in hits)
            {
                if (hit.transform == transform || hit.transform.IsChildOf(transform)) continue;
                if (player != null && (hit.transform == player || hit.transform.IsChildOf(player))) continue;

                if (hit.distance < dist) dist = hit.distance;
            }

            int substeps = 6;
            for (int s = 1; s <= substeps; s++)
            {
                float testDist = (dist * s) / substeps;
                Vector3 testPos = transform.position + worldDir * testDist;

                if (Physics.Raycast(testPos + Vector3.up * 0.5f, Vector3.down, out RaycastHit groundHit, 4f, obstacleMask))
                {
                    if (transform.position.y - groundHit.point.y > 2.0f)
                    {
                        dist = Mathf.Max(0.5f, testDist - 0.15f);
                        break;
                    }
                }
                else
                {
                    dist = Mathf.Max(0.5f, testDist - 0.15f);
                    break;
                }
            }

            vertices[i + 1] = localDir * dist;

            if (i < coneResolution)
            {
                triangles[i * 3] = 0;
                triangles[i * 3 + 1] = i + 1;
                triangles[i * 3 + 2] = i + 2;
            }

            currentAngle += angleStep;
        }

        visionMesh.Clear();
        visionMesh.vertices = vertices;
        visionMesh.triangles = triangles;
        visionMesh.RecalculateNormals();
    }

    private bool CanSensePlayer()
    {
        if (player == null) return false;

        Vector3 eyePos = transform.position;
        Vector3 targetPos = new Vector3(player.position.x, eyePos.y, player.position.z);
        Vector3 dirToPlayer = targetPos - eyePos;
        float distanceToPlayer = dirToPlayer.magnitude;

        if (currentState == AIState.Searching && distanceToPlayer <= searchHearingRadius)
        {
            lastKnownPlayerPos = player.position;
            return true;
        }

        if (distanceToPlayer <= currentEffectiveDistance)
        {
            float angleBetween = Vector3.Angle(transform.forward, dirToPlayer.normalized);
            if (angleBetween <= currentEffectiveAngle / 2f)
            {
                RaycastHit[] hits = Physics.RaycastAll(eyePos, dirToPlayer.normalized, distanceToPlayer, obstacleMask);
                foreach (RaycastHit hit in hits)
                {
                    if (hit.transform == transform || hit.transform.IsChildOf(transform)) continue;
                    if (hit.transform == player || hit.transform.IsChildOf(player)) continue;

                    return false;
                }
                return true;
            }
        }
        return false;
    }
}