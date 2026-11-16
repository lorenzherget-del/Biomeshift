using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class HiddenBlockActivator : MonoBehaviour
{
    [Header("Linked Blocks")]
    [Tooltip("All blocks using the RevealableBlock script that should become visible through this activator")]
    [SerializeField] private List<RevealableBlock> targetBlocks = new List<RevealableBlock>();

    [Header("Trigger Conditions")]
    [Tooltip("Only trigger when the player lands on top of the activator (not while sliding sideways)")]
    [SerializeField] private bool requireLandingOnTop = true;

    private Renderer[] ownRenderers;
    private bool isActivated = false;

    private void Start()
    {
        ownRenderers = GetComponentsInChildren<Renderer>(true);
        ResetActivator();
    }

    private void OnCollisionEnter(Collision collision)
    {
        TryActivate(collision.gameObject);
    }

    private void OnCollisionStay(Collision collision)
    {
        TryActivate(collision.gameObject);
    }

    private void TryActivate(GameObject other)
    {
        if (isActivated) return;

        if (other.CompareTag("Player") || other.GetComponentInParent<MovementController>() != null)
        {
            if (requireLandingOnTop && other.transform.position.y < transform.position.y - 0.2f)
            {
                return;
            }

            Activate();
        }
    }

    public void Activate()
    {
        isActivated = true;
        SetOwnVisibility(true);

        foreach (RevealableBlock block in targetBlocks)
        {
            if (block != null)
            {
                block.Reveal();
            }
        }
    }

    public void ResetActivator()
    {
        isActivated = false;
        SetOwnVisibility(false);

        foreach (RevealableBlock block in targetBlocks)
        {
            if (block != null)
            {
                block.ResetState();
            }
        }
    }

    private void SetOwnVisibility(bool visible)
    {
        if (ownRenderers == null) return;

        foreach (Renderer rend in ownRenderers)
        {
            if (rend == null) continue;

            if (rend.gameObject == gameObject && transform.Find("Ice_VisualMesh") != null)
            {
                rend.enabled = false;
                continue;
            }

            rend.enabled = visible;
        }
    }
}