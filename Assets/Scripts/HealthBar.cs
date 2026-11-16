using UnityEngine;
using UnityEngine.UI;

public class HealthBarUI : MonoBehaviour
{
    [Header("Target & References")]
    [SerializeField] private Health playerHealth;
    [SerializeField] private Image fillImage;

    [Header("Optional Smooth Animation")]
    [SerializeField] private bool smoothTransition = true;
    [SerializeField] private float transitionSpeed = 10f;

    private float targetFill = 1f;

    private void Start()
    {
        
        if (playerHealth == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
            {
                playerHealth = playerObj.GetComponent<Health>();
            }
        }

  

        UpdateHealthInstant();
    }

    private void Update()
    {
        if (playerHealth == null || fillImage == null) return;

        targetFill = Mathf.Clamp01(playerHealth.CurrentHealth / playerHealth.MaxHealth);

        if (smoothTransition)
        {
            fillImage.fillAmount = Mathf.Lerp(fillImage.fillAmount, targetFill, Time.deltaTime * transitionSpeed);
        }
        else
        {
            fillImage.fillAmount = targetFill;
        }
    }

    public void UpdateHealthInstant()
    {
        if (playerHealth != null && fillImage != null)
        {
            targetFill = Mathf.Clamp01(playerHealth.CurrentHealth / playerHealth.MaxHealth);
            fillImage.fillAmount = targetFill;
        }
    }
}