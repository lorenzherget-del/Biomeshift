using UnityEngine;

namespace Gameplay
{
    public class WinZone : MonoBehaviour
    {
        [SerializeField] private GameManager gameManager;

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Player"))
                gameManager.WinGame();
        }
    }
}