using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class BreakableIceSurface : IceSurface
{
    [Header("Break & Timing")]
    [Tooltip("Time in seconds after first contact before the ice breaks")]
    [SerializeField] private float breakDelay = 3.0f;

    [Tooltip("Should the block respawn after some time?")]
    [SerializeField] private bool enableRespawn = true;
    [SerializeField] private float respawnTime = 4.0f;

    [Header("Vibration Feedback")]
    [Tooltip("Initial vibration strength")]
    [SerializeField] private float startShakeIntensity = 0.015f;

    [Tooltip("Maximum intensity right before breaking")]
    [SerializeField] private float maxShakeIntensity = 0.09f;

    [Tooltip("How quickly the ice vibrates")]
    [SerializeField] private float shakeSpeed = 45f;

    [Tooltip("Optional: color shortly before break")]
    [SerializeField] private bool tintBeforeBreak = true;
    [SerializeField] private Color warningColor = new Color(1f, 0.35f, 0.35f, 1f);

    private Transform visualChild;
    private Vector3 initialVisualLocalPos;
    private Renderer visualRenderer;
    private Collider[] blockColliders;

    private Color originalColor;
    private string colorProperty = "_BaseColor";
    private bool isBreaking = false;
    private bool isBroken = false;

    private void Awake()
    {
        blockColliders = GetComponentsInChildren<Collider>();
        SetupIsolatedVisualMesh();
    }

    
    
    
    
    private void SetupIsolatedVisualMesh()
    {
        MeshFilter mf = GetComponent<MeshFilter>();
        MeshRenderer mr = GetComponent<MeshRenderer>();

        if (mf != null && mr != null)
        {
            GameObject visualObj = new GameObject("Ice_VisualMesh");
            visualObj.transform.SetParent(transform, false);
            visualObj.transform.localPosition = Vector3.zero;
            visualObj.transform.localRotation = Quaternion.identity;
            visualObj.transform.localScale = Vector3.one;

            MeshFilter childMf = visualObj.AddComponent<MeshFilter>();
            childMf.sharedMesh = mf.sharedMesh;

            visualRenderer = visualObj.AddComponent<MeshRenderer>();
            visualRenderer.sharedMaterials = mr.sharedMaterials;
            visualRenderer.shadowCastingMode = mr.shadowCastingMode;
            visualRenderer.receiveShadows = mr.receiveShadows;

            
            mr.enabled = false;
            visualChild = visualObj.transform;
        }
        else
        {
            
            visualRenderer = GetComponentInChildren<Renderer>();
            if (visualRenderer != null && visualRenderer.transform != transform)
            {
                visualChild = visualRenderer.transform;
            }
        }

        if (visualChild != null)
        {
            initialVisualLocalPos = visualChild.localPosition;
        }

        if (visualRenderer != null && visualRenderer.material != null)
        {
            if (visualRenderer.material.HasProperty("_BaseColor"))
            {
                colorProperty = "_BaseColor";
                originalColor = visualRenderer.material.GetColor("_BaseColor");
            }
            else if (visualRenderer.material.HasProperty("_Color"))
            {
                colorProperty = "_Color";
                originalColor = visualRenderer.material.GetColor("_Color");
            }
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        TryTriggerBreak(collision.gameObject);
    }

    private void OnCollisionStay(Collision collision)
    {
        TryTriggerBreak(collision.gameObject);
    }

    private void TryTriggerBreak(GameObject other)
    {
        if (isBreaking || isBroken) return;

        
        if (other.CompareTag("Player") || other.GetComponent<MovementController>() != null)
        {
            if (other.transform.position.y >= transform.position.y - 0.2f)
            {
                StartCoroutine(BreakRoutine());
            }
        }
    }

    private IEnumerator BreakRoutine()
    {
        isBreaking = true;
        float elapsed = 0f;

        while (elapsed < breakDelay)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / breakDelay); 

            
            float currentIntensity = Mathf.Lerp(startShakeIntensity, maxShakeIntensity, progress * progress);

            if (visualChild != null)
            {
                
                Vector3 parentScale = transform.lossyScale;
                float scaleX = Mathf.Max(0.05f, Mathf.Abs(parentScale.x));
                float scaleZ = Mathf.Max(0.05f, Mathf.Abs(parentScale.z));

                float offsetX = Mathf.Sin(Time.time * shakeSpeed) * (currentIntensity / scaleX);
                float offsetZ = Mathf.Cos(Time.time * (shakeSpeed * 1.15f)) * (currentIntensity / scaleZ);

                
                visualChild.localPosition = initialVisualLocalPos + new Vector3(offsetX, 0f, offsetZ);
            }

            if (tintBeforeBreak && visualRenderer != null)
            {
                visualRenderer.material.SetColor(colorProperty, Color.Lerp(originalColor, warningColor, progress));
            }

            yield return null;
        }

        
        ShatterBlock();

        if (enableRespawn)
        {
            yield return new WaitForSeconds(respawnTime);
            ResetBlock();
        }
    }

    private void ShatterBlock()
    {
        isBroken = true;
        isBreaking = false;

        if (visualChild != null)
        {
            visualChild.localPosition = initialVisualLocalPos;
        }

        if (visualRenderer != null)
        {
            visualRenderer.enabled = false;
        }

        foreach (Collider col in blockColliders)
        {
            if (col != null) col.enabled = false;
        }
    }

    public void ResetBlock()
    {
        StopAllCoroutines();
        isBroken = false;
        isBreaking = false;

        if (visualChild != null)
        {
            visualChild.localPosition = initialVisualLocalPos;
        }

        if (visualRenderer != null)
        {
            visualRenderer.enabled = true;
            if (tintBeforeBreak)
            {
                visualRenderer.material.SetColor(colorProperty, originalColor);
            }
        }

        foreach (Collider col in blockColliders)
        {
            if (col != null) col.enabled = true;
        }
    }
}