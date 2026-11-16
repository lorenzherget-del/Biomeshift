using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(BoxCollider))]
public class IcePortal : MonoBehaviour
{
    [SerializeField] private string targetSceneName = "Icegrounds";

    private bool isTransitioning = false;

    private void Awake()
    {
        GetComponent<BoxCollider>().isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (isTransitioning) return;

        if (other.CompareTag("Player") ||
            other.GetComponent<MovementController>() != null ||
            other.GetComponentInParent<MovementController>() != null)
        {
            isTransitioning = true;
            LoadNextScene();
        }
    }

    private void LoadNextScene()
    {
        Time.timeScale = 1f;

        if (Application.CanStreamedLevelBeLoaded(targetSceneName))
        {
            SceneManager.LoadScene(targetSceneName);
        }
        else
        {
            Debug.LogError($"Szene '{targetSceneName}' ist noch nicht in den Build Settings (Scene List) eingetragen!");
            isTransitioning = false;
        }
    }
}