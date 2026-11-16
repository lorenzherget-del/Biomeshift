using UnityEngine;
using UnityEngine.AI;

namespace Movement
{
    public class ClickToMove : MonoBehaviour
    {
        [SerializeField] private Camera playerCamera;
        [SerializeField] private NavMeshAgent agent;

        private void Awake()
        {
            if (playerCamera == null) playerCamera = Camera.main;
            if (agent == null) agent = GetComponent<NavMeshAgent>();
        }

        private void Update()
        {
            if (Input.GetMouseButtonDown(0))
            {
                var ray = playerCamera.ScreenPointToRay(Input.mousePosition);
                if (Physics.Raycast(ray, out var hit))
                    if (agent.isOnNavMesh && NavMesh.SamplePosition(hit.point, out var navHit, 2f, NavMesh.AllAreas))
                        agent.SetDestination(navHit.position);
            }
        }
    }
}