using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Health : MonoBehaviour
{
    [Header("Health Settings")]
    [SerializeField] private float maxHealth = 100f;
    [SerializeField] private float deathDespawnDelay = 3.53f; 
    private float currentHealth;
    private bool isDying = false;

    [Header("Player Hit Slow (Stops Bhop Rush on Hit)")]
    [SerializeField] private float playerHitSlowMultiplier = 0.55f;
    [SerializeField] private float playerHitSlowDuration = 0.55f;

    [Header("Hit Flash Feedback")]
    [SerializeField] private bool enableHitFlash = true;
    [SerializeField] private Color hitColor = new Color(1f, 0.15f, 0.15f, 1f);     
    [SerializeField] private Color shieldColor = new Color(0f, 0.85f, 1f, 1f);     
    [SerializeField] private float flashDuration = 0.18f;

    private List<RendererMaterialData> originalRenderers = new List<RendererMaterialData>();
    private Coroutine flashCoroutine;
    private Coroutine deathCoroutine;
    private EnemyAI attachedEnemyAI;
    private MovementController playerMovement;

    private struct RendererMaterialData
    {
        public Renderer renderer;
        public string colorPropertyName;
        public Color originalColor;
    }

    public float CurrentHealth => currentHealth;
    public float MaxHealth => maxHealth;

    private void Awake()
    {
        attachedEnemyAI = GetComponent<EnemyAI>();
        playerMovement = GetComponent<MovementController>();
        CacheRenderers();
    }

    private void CacheRenderers()
    {
        originalRenderers.Clear();
        Renderer[] renderers = GetComponentsInChildren<Renderer>(true);

        foreach (Renderer rend in renderers)
        {
            if (rend.gameObject.name == "VisionConeMesh") continue;
            if (rend.material == null) continue;

            if (rend.material.HasProperty("_BaseColor"))
            {
                originalRenderers.Add(new RendererMaterialData
                {
                    renderer = rend,
                    colorPropertyName = "_BaseColor",
                    originalColor = rend.material.GetColor("_BaseColor")
                });
            }
            else if (rend.material.HasProperty("_Color"))
            {
                originalRenderers.Add(new RendererMaterialData
                {
                    renderer = rend,
                    colorPropertyName = "_Color",
                    originalColor = rend.material.GetColor("_Color")
                });
            }
        }
    }

    private void Start()
    {
        currentHealth = maxHealth;
    }

    private void OnEnable()
    {
        isDying = false;
        if (deathCoroutine != null)
        {
            StopCoroutine(deathCoroutine);
            deathCoroutine = null;
        }
    }

    public void TakeDamage(float amount)
    {
        TakeDamage(amount, Vector3.zero);
    }

    public void TakeDamage(float amount, Vector3 attackerPosition)
    {
        if (isDying) return;

        if (attackerPosition == Vector3.zero)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) attackerPosition = p.transform.position;
        }

        bool shieldTriggered = false;
        float actualDamage = amount;

        
        if (attachedEnemyAI != null && attackerPosition != Vector3.zero)
        {
            actualDamage = attachedEnemyAI.ProcessIncomingDamage(amount, attackerPosition, out shieldTriggered);
        }

        
        currentHealth = Mathf.Clamp(currentHealth - actualDamage, 0f, maxHealth);

        
        if (playerMovement != null && currentHealth > 0f)
        {
            playerMovement.ApplyHitSlow(playerHitSlowMultiplier, playerHitSlowDuration);
        }

        
        if (enableHitFlash && gameObject.activeInHierarchy)
        {
            if (flashCoroutine != null) StopCoroutine(flashCoroutine);
            Color flashCol = shieldTriggered ? shieldColor : hitColor;
            flashCoroutine = StartCoroutine(FlashRoutine(flashCol));
        }

        if (currentHealth <= 0f)
        {
            Die();
        }
        else if (attachedEnemyAI != null && attackerPosition != Vector3.zero)
        {
            
            attachedEnemyAI.OnHitReceived(attackerPosition);
        }
    }

    private IEnumerator FlashRoutine(Color targetColor)
    {
        foreach (var data in originalRenderers)
        {
            if (data.renderer != null)
            {
                data.renderer.material.SetColor(data.colorPropertyName, targetColor);
            }
        }

        yield return new WaitForSeconds(flashDuration);
        ResetColors();
    }

    public void ResetColors()
    {
        foreach (var data in originalRenderers)
        {
            if (data.renderer != null)
            {
                data.renderer.material.SetColor(data.colorPropertyName, data.originalColor);
            }
        }
    }

    public void ResetHealth()
    {
        isDying = false;
        if (flashCoroutine != null)
        {
            StopCoroutine(flashCoroutine);
            flashCoroutine = null;
        }
        if (deathCoroutine != null)
        {
            StopCoroutine(deathCoroutine);
            deathCoroutine = null;
        }

        currentHealth = maxHealth;
        ResetColors();
    }

    private void Die()
    {
        if (isDying) return;
        isDying = true;

        if (flashCoroutine != null)
        {
            StopCoroutine(flashCoroutine);
            flashCoroutine = null;
        }
        ResetColors();

        if (CompareTag("Player") || playerMovement != null)
        {
            isDying = false;
            if (GameManager.Instance != null)
            {
                GameManager.Instance.RespawnAll();
            }
            else
            {
                ResetHealth();
            }
        }
        else
        {
            if (attachedEnemyAI != null)
            {
                attachedEnemyAI.OnEnemyDeath();
                deathCoroutine = StartCoroutine(DelayedDespawnRoutine());
            }
            else
            {
                gameObject.SetActive(false);
            }
        }
    }

    private IEnumerator DelayedDespawnRoutine()
    {
        yield return new WaitForSeconds(deathDespawnDelay);
        deathCoroutine = null;
        gameObject.SetActive(false);
    }
}