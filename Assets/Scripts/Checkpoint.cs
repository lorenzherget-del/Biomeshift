using UnityEngine;

public class Checkpoint : MonoBehaviour
{
    [SerializeField] private int checkpointId;
    [SerializeField] private Transform respawnPoint;
    [SerializeField] private Transform player;
    [SerializeField] private GameManager manager;
    [SerializeField] private bool hideVisualsInHardcore = true;

    public int Id => checkpointId;
    public Transform RespawnPoint => respawnPoint;
    public event System.Action<Checkpoint> Reached;

    private void Start()
    {
        if (GameSettings.IsHardcoreMode && hideVisualsInHardcore)
        {
            
            foreach (Renderer r in GetComponentsInChildren<Renderer>())
            {
                r.enabled = false;
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (GameSettings.IsHardcoreMode) return;

        if (manager == null) manager = GameManager.Instance;
        if (manager == null || player == null) return;

        Transform owner = other.attachedRigidbody != null ? other.attachedRigidbody.transform : other.transform;
        if (owner == player || owner.IsChildOf(player))
        {
            Reached?.Invoke(this);
        }
    }
}