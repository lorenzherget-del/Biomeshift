using UnityEngine;

public class KillPlane : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        
        if (other.CompareTag("Player") || other.GetComponent<MovementController>() != null)
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.RespawnAll();
            }
        }
    }
}