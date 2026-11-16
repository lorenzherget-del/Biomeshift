using UnityEngine;

namespace Gameplay
{
    public class DeathZone : MonoBehaviour
    {
        [SerializeField] private GameManager gameManager;

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Player"))
                gameManager.LooseGame();
        }
    }
}