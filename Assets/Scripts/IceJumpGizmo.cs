using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

[ExecuteInEditMode]
public class IceJumpGizmo : MonoBehaviour
{
    [Header("1. Absprung-Punkt & Richtung (Im Scene-View steuerbar)")]
    [SerializeField] private Vector3 offsetInMeters = new Vector3(0f, 0.5f, 1.25f);
    [SerializeField] [Range(0f, 360f)] private float worldYawAngle = 0f;

    [Header("2. Exakte MovementController Physik")]
    [SerializeField] private float gravity = -28f;
    [SerializeField] private float fallGravityBoost = 1.15f;
    [SerializeField] private float maxJumpHeight = 1.35f;

    [Header("3. Realer Kapsel- & Kanten-Glitch-Ausgleich")]
    [SerializeField] private float capsuleRadius = 0.5f;
    [SerializeField] [Range(0f, 0.08f)] private float effectiveCoyoteUse = 0.045f;
    [SerializeField] [Range(0f, 0.40f)] private float ledgeGlitchToleranceY = 0.24f;
    [SerializeField] [Range(0.1f, 1.0f)] private float capsuleForwardReachFactor = 0.72f;

    [Header("4. Eis-Geschwindigkeiten")]
    [SerializeField] private float brokenIceJumpSpeed = 6.0f;
    [SerializeField] private float fullIceSlideSpeed = 8.0f;

    [Header("5. Visualisierung")]
    [SerializeField] private bool showNormalFallback = true;
    [SerializeField] private bool showFullIceJump = true;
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

        IceSurface ice = GetComponent<IceSurface>();
        if (ice != null)
        {
            fullIceSlideSpeed = ice.maxIceSpeed;
        }

        Vector3 edgePos = GetLaunchWorldPosition();
        Quaternion launchRot = GetLaunchWorldRotation();
        Vector3 launchDir = launchRot * Vector3.forward;

        Gizmos.color = new Color(0.2f, 0.9f, 1f, 1f);
        Gizmos.DrawWireCube(edgePos, Vector3.one * 0.16f);
        Gizmos.DrawLine(edgePos, edgePos + launchDir * 0.6f);

        float v0y = Mathf.Sqrt(2f * Mathf.Abs(gravity) * maxJumpHeight);

        if (showNormalFallback)
        {
            SimulateRealCapsuleJump(edgePos, launchDir, brokenIceJumpSpeed, v0y, new Color(0.85f, 0.85f, 0.85f, 0.8f));
        }

        if (showFullIceJump)
        {
            SimulateRealCapsuleJump(edgePos, launchDir, fullIceSlideSpeed, v0y, new Color(0f, 0.85f, 1f, 1f));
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
[CustomEditor(typeof(IceJumpGizmo))]
public class IceJumpGizmoEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        IceJumpGizmo gizmo = (IceJumpGizmo)target;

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
        IceJumpGizmo guide = (IceJumpGizmo)target;
        if (guide == null) return;

        Vector3 currentWorldPos = guide.GetLaunchWorldPosition();
        Quaternion currentWorldRot = guide.GetLaunchWorldRotation();

        EditorGUI.BeginChangeCheck();

        Vector3 newWorldPos = Handles.PositionHandle(currentWorldPos, Quaternion.identity);

        Handles.color = new Color(0f, 0.85f, 1f, 0.9f);
        float handleSize = HandleUtility.GetHandleSize(newWorldPos) * 1.15f;
        Quaternion newWorldRot = Handles.Disc(currentWorldRot, newWorldPos, Vector3.up, handleSize, false, 0f);

        if (EditorGUI.EndChangeCheck())
        {
            Undo.RecordObject(guide, "Adjust Ice Jump Gizmo");
            guide.SetLaunchWorldPosition(newWorldPos);
            guide.SetLaunchWorldRotation(newWorldRot);
            EditorUtility.SetDirty(guide);
        }
    }
}
#endif