using UnityEngine;

public class RevealableBlock : MonoBehaviour
{
    private Renderer[] cachedRenderers;
    private Collider[] cachedColliders;
    private BreakableIceSurface breakableIce;
    private bool isInitialized = false;

    private void Start()
    {
        InitializeComponents();
        ResetState();
    }

    private void InitializeComponents()
    {
        if (isInitialized) return;

        cachedRenderers = GetComponentsInChildren<Renderer>(true);
        cachedColliders = GetComponentsInChildren<Collider>(true);
        breakableIce = GetComponent<BreakableIceSurface>();
        isInitialized = true;
    }

    public void Reveal()
    {
        InitializeComponents();
        SetBlockActive(true);
    }

    public void ResetState()
    {
        InitializeComponents();

        
        
        if (breakableIce != null)
        {
            breakableIce.ResetBlock();
        }

        SetBlockActive(false);
    }

    private void SetBlockActive(bool active)
    {
        if (cachedRenderers != null)
        {
            foreach (Renderer rend in cachedRenderers)
            {
                if (rend == null) continue;

                
                if (rend.gameObject == gameObject && transform.Find("Ice_VisualMesh") != null)
                {
                    rend.enabled = false;
                    continue;
                }

                rend.enabled = active;
            }
        }

        if (cachedColliders != null)
        {
            foreach (Collider col in cachedColliders)
            {
                if (col != null)
                {
                    col.enabled = active;
                }
            }
        }
    }
}