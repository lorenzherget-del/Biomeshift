using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

[ExecuteInEditMode]
public class JumpGizmoGuide : MonoBehaviour
{
    [Header("1. Jump Origin & Direction")]
    [SerializeField] private Vector3 offsetInMeters = new Vector3(0f, 0.5f, 1.25f);
    [SerializeField] [Range(0f, 360f)] private float worldYawAngle = 0f;

    [Header("2. Exact MovementController Physics")]
    [SerializeField] private float gravity = -28f;
    [SerializeField] private float fallGravityBoost = 1.15f;
    [SerializeField] private float maxJumpHeight = 1.35f;

    [Header("3. Capsule & Edge Glitch Compensation")]
    [Tooltip("Player capsule collider radius (default: 0.5)")]
    [SerializeField] private float capsuleRadius = 0.5f;

    [Tooltip("How far the player can extend over the edge while using coyote time at jump start (seconds, default ~0.045s)")]
    [SerializeField] [Range(0f, 0.08f)] private float effectiveCoyoteUse = 0.045f;

    [Tooltip("How far the feet may be UNDER the target ledge so the capsule rounding still clips over the edge (in meters)")]
    [SerializeField] [Range(0f, 0.40f)] private float ledgeGlitchToleranceY = 0.24f;

    [Tooltip("How far the front capsule belly reaches toward the ledge (fraction of radius)")]
    [SerializeField] [Range(0.1f, 1.0f)] private float capsuleForwardReachFactor = 0.72f;

    [Header("4. Speed Settings")]
    [SerializeField] private float walkSpeed = 4.5f;
    [SerializeField] private float runSpeed = 6.0f;
    [SerializeField] private float chainSpeed = 6.55f;

    [Header("5. Visualization")]
    [SerializeField] private bool showWalkJump = true;
    [SerializeField] private bool showSprintJump = true;
    [SerializeField] private bool showChainJump = true;
    [SerializeField] private LayerMask platformLayer = ~0;

    private Collider[] ignoredColliders;

    public Vector3 GetLaunchWorldPosition()
    {
        return transform.position + (transform.rotation * offsetInMeters);
    }

    public void SetLaunchWorldPosition(Vector3 newWorldPos)
    {
        offsetInMeters = Quaternion.Inverse(transform.rotation) * (newWorldPos - transform.position);
    }

    public void SetLaunchOffset(Vector3 localOffset)
    {
        offsetInMeters = localOffset;
    }

    public Quaternion GetLaunchWorldRotation()
    {
        return Quaternion.Euler(0f, worldYawAngle, 0f);
    }

    public void SetLaunchWorldRotation(Quaternion newWorldRot)
    {
        worldYawAngle = newWorldRot.eulerAngles.y;
    }

    private void Reset()
    {
        SnapToFrontEdge();
    }

    [ContextMenu("Snap To Exact Front Edge")]
    public void SnapToFrontEdge()
    {
        offsetInMeters = CalculateExactFrontEdge(transform);
        worldYawAngle = transform.eulerAngles.y;
    }

    public static Vector3 CalculateExactFrontEdge(Transform root)
    {
        BoxCollider box = root.GetComponent<BoxCollider>();
        if (box == null) box = root.GetComponentInChildren<BoxCollider>();

        if (box != null)
        {
            Vector3 localCorner = box.center + new Vector3(0f, box.size.y * 0.5f, box.size.z * 0.5f);
            Vector3 worldCorner = box.transform.TransformPoint(localCorner);
            return root.InverseTransformPoint(worldCorner);
        }

        MeshFilter mf = root.GetComponent<MeshFilter>();
        if (mf == null) mf = root.GetComponentInChildren<MeshFilter>();

        if (mf != null && mf.sharedMesh != null)
        {
            Bounds mb = mf.sharedMesh.bounds;
            Vector3 localMeshEdge = new Vector3(mb.center.x, mb.max.y, mb.max.z);
            Vector3 worldEdge = mf.transform.TransformPoint(localMeshEdge);
            return root.InverseTransformPoint(worldEdge);
        }

        return new Vector3(0f, 0.5f, 1.25f);
    }

    private void CacheIgnoredColliders()
    {
        Transform rootPlatform = transform.parent != null ? transform.parent : transform;
        ignoredColliders = rootPlatform.GetComponentsInChildren<Collider>();
    }

    private void OnDrawGizmosSelected()
    {
        CacheIgnoredColliders();

        Vector3 edgePos = GetLaunchWorldPosition();
        Quaternion launchRot = GetLaunchWorldRotation();
        Vector3 launchDir = launchRot * Vector3.forward;

        
        Gizmos.color = new Color(0.2f, 1f, 0.2f, 1f);
        Gizmos.DrawWireCube(edgePos, Vector3.one * 0.16f);
        Gizmos.DrawLine(edgePos, edgePos + launchDir * 0.6f);

        float v0y = Mathf.Sqrt(2f * Mathf.Abs(gravity) * maxJumpHeight);

        
        if (showWalkJump)
        {
            SimulateRealCapsuleJump(edgePos, launchDir, walkSpeed, v0y, new Color(0.2f, 1f, 0.2f, 0.9f));
        }

        
        if (showSprintJump)
        {
            SimulateRealCapsuleJump(edgePos, launchDir, runSpeed, v0y, new Color(1f, 0.9f, 0.15f, 0.95f));
        }

        
        if (showChainJump)
        {
            SimulateRealCapsuleJump(edgePos, launchDir, chainSpeed, v0y, new Color(1f, 0.2f, 0.2f, 1f));
        }
    }

    private void SimulateRealCapsuleJump(Vector3 edgeOrigin, Vector3 forwardDir, float horizontalSpeed, float v0y, Color color)
    {
        Gizmos.color = color;

        
        float startOverhang = (capsuleRadius * 0.48f) + (horizontalSpeed * effectiveCoyoteUse);
        Vector3 realTakeoffPos = edgeOrigin + forwardDir * startOverhang;

        
        Gizmos.DrawLine(edgeOrigin, realTakeoffPos);

        Vector3 currentFootPos = realTakeoffPos;
        float currentVelY = v0y;
        float dt = 0.015f; 
        int maxSteps = 120;

        float forwardReach = capsuleRadius * capsuleForwardReachFactor;

        for (int step = 0; step < maxSteps; step++)
        {
            
            float stepGravity = currentVelY < 0f ? gravity * fallGravityBoost : gravity;
            float nextVelY = Mathf.Max(currentVelY + stepGravity * dt, -35f);

            Vector3 nextFootPos = currentFootPos + forwardDir * (horizontalSpeed * dt);
            nextFootPos.y += 0.5f * (currentVelY + nextVelY) * dt;

            
            if (nextVelY <= 1.5f)
            {
                
                Vector3 bellyTopCheck = nextFootPos + forwardDir * forwardReach + Vector3.up * 0.35f;
                float checkDownDist = 0.35f + ledgeGlitchToleranceY;

                RaycastHit[] downHits = Physics.RaycastAll(bellyTopCheck, Vector3.down, checkDownDist, platformLayer, QueryTriggerInteraction.Ignore);
                foreach (RaycastHit hit in downHits)
                {
                    if (IsIgnoredCollider(hit.collider)) continue;

                    
                    if (hit.normal.y > 0.70f)
                    {
                        
                        float heightDiffToFeet = hit.point.y - nextFootPos.y;
                        if (heightDiffToFeet <= ledgeGlitchToleranceY && heightDiffToFeet >= -0.35f)
                        {
                            
                            Gizmos.DrawLine(currentFootPos, hit.point);
                            DrawLandingMarker(hit.point, color, true);
                            return;
                        }
                    }
                }
            }

            
            Vector3 segDir = nextFootPos - currentFootPos;
            float segLen = segDir.magnitude;
            if (segLen > 0.0001f)
            {
                RaycastHit[] wallHits = Physics.RaycastAll(currentFootPos, segDir.normalized, segLen, platformLayer, QueryTriggerInteraction.Ignore);
                foreach (RaycastHit wallHit in wallHits)
                {
                    if (IsIgnoredCollider(wallHit.collider)) continue;

                    
                    Vector3 ledgeProbeOrigin = wallHit.point + forwardDir * 0.12f + Vector3.up * (ledgeGlitchToleranceY + 0.05f);
                    if (Physics.Raycast(ledgeProbeOrigin, Vector3.down, out RaycastHit topHit, ledgeGlitchToleranceY + 0.15f, platformLayer, QueryTriggerInteraction.Ignore))
                    {
                        if (!IsIgnoredCollider(topHit.collider) && topHit.normal.y > 0.70f && (topHit.point.y - wallHit.point.y) <= ledgeGlitchToleranceY)
                        {
                            Gizmos.DrawLine(currentFootPos, topHit.point);
                            DrawLandingMarker(topHit.point, color, true);
                            return;
                        }
                    }

                    
                    Gizmos.DrawLine(currentFootPos, wallHit.point);
                    DrawLandingMarker(wallHit.point, color, false);
                    return;
                }
            }

            Gizmos.DrawLine(currentFootPos, nextFootPos);
            currentFootPos = nextFootPos;
            currentVelY = nextVelY;
        }
    }

    private void DrawLandingMarker(Vector3 point, Color color, bool successOnTop)
    {
        Gizmos.color = color;
        if (successOnTop)
        {
            
            Gizmos.DrawWireSphere(point, 0.22f);
            Gizmos.DrawWireCube(point + Vector3.up * 0.05f, new Vector3(0.45f, 0.08f, 0.45f));
        }
        else
        {
            
            Gizmos.DrawWireSphere(point, 0.10f);
        }
    }

    private bool IsIgnoredCollider(Collider col)
    {
        if (col == null || ignoredColliders == null) return false;
        for (int i = 0; i < ignoredColliders.Length; i++)
        {
            if (ignoredColliders[i] == col) return true;
        }
        return false;
    }
}

#if UNITY_EDITOR
[CustomEditor(typeof(JumpGizmoGuide))]
public class JumpGizmoGuideEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        JumpGizmoGuide gizmo = (JumpGizmoGuide)target;

        EditorGUILayout.Space(10);
        GUI.backgroundColor = new Color(0.3f, 1f, 0.4f);
        if (GUILayout.Button("🎯 Snap To Exact Front Edge", GUILayout.Height(32)))
        {
            Undo.RecordObject(gizmo, "Snap To Exact Edge");
            gizmo.SnapToFrontEdge();
            EditorUtility.SetDirty(gizmo);
            SceneView.RepaintAll();
        }
        GUI.backgroundColor = Color.white;
    }

    private void OnSceneGUI()
    {
        JumpGizmoGuide guide = (JumpGizmoGuide)target;
        if (guide == null) return;

        Vector3 currentWorldPos = guide.GetLaunchWorldPosition();
        Quaternion currentWorldRot = guide.GetLaunchWorldRotation();

        EditorGUI.BeginChangeCheck();

        Vector3 newWorldPos = Handles.PositionHandle(currentWorldPos, Quaternion.identity);

        Handles.color = new Color(0.2f, 1f, 0.2f, 0.9f);
        float handleSize = HandleUtility.GetHandleSize(newWorldPos) * 1.15f;
        Quaternion newWorldRot = Handles.Disc(currentWorldRot, newWorldPos, Vector3.up, handleSize, false, 0f);

        if (EditorGUI.EndChangeCheck())
        {
            Undo.RecordObject(guide, "Adjust Jump Gizmo");
            guide.SetLaunchWorldPosition(newWorldPos);
            guide.SetLaunchWorldRotation(newWorldRot);
            EditorUtility.SetDirty(guide);
        }
    }
}
#endif