using UnityEngine;

public class AnimationEventForwarder : MonoBehaviour
{
    private EnemyAI enemyAI;

    private void Awake()
    {
        enemyAI = GetComponentInParent<EnemyAI>();
    }


    public void SpawnBullet()
    {
        if (enemyAI != null)
        {
            enemyAI.SpawnBullet();
        }
    }
}