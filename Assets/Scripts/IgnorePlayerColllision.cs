using UnityEngine;

public class IgnorePlayerCollision : MonoBehaviour
{
    private void Awake()
    {
        Transform playerTransform = FindPlayerTransform();
        if (playerTransform == null) return;

        
        Collider[] bulletColliders = GetComponentsInChildren<Collider>(true);
        Collider[] playerColliders = playerTransform.GetComponentsInChildren<Collider>(true);

        foreach (Collider bCol in bulletColliders)
        {
            if (bCol == null) continue;
            foreach (Collider pCol in playerColliders)
            {
                if (pCol != null)
                {
                    Physics.IgnoreCollision(bCol, pCol, true);
                }
            }
        }

        
        int bulletLayer = gameObject.layer;
        int playerLayer = playerTransform.gameObject.layer;

        
        
        if (bulletLayer == playerLayer)
        {
            bulletLayer = 2; 
            SetLayerRecursively(gameObject, bulletLayer);
        }

        Physics.IgnoreLayerCollision(bulletLayer, playerLayer, true);
    }

    private void SetLayerRecursively(GameObject obj, int newLayer)
    {
        obj.layer = newLayer;
        foreach (Transform child in obj.transform)
        {
            SetLayerRecursively(child.gameObject, newLayer);
        }
    }

    private Transform FindPlayerTransform()
    {
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null) return playerObj.transform;

        MovementController mc = Object.FindFirstObjectByType<MovementController>();
        if (mc != null) return mc.transform;

        return null;
    }
}