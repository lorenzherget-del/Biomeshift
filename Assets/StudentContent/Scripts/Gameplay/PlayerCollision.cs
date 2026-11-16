using UnityEngine;

namespace Gameplay
{
    public class PlayerCollision : MonoBehaviour
    {
        [SerializeField] private GameManager gameManager;
    
        private void OnCollisionEnter(Collision collision)
        {
            if (collision.gameObject.CompareTag("Wall"))
                gameManager.LooseGame();
        }
    }
}