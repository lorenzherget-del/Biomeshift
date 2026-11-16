using Unity.AI.Navigation;
using UnityEngine;

namespace AI
{
    [RequireComponent(typeof(NavMeshSurface))]
    public class NavMeshBuilder : MonoBehaviour
    {
        private NavMeshSurface m_NavMeshSurface;

        private void Awake()
        {
            m_NavMeshSurface = GetComponent<NavMeshSurface>();
        }

        private void Start()
        {
            CreateNavMesh();
        }

        private void CreateNavMesh()
        {
            m_NavMeshSurface.BuildNavMesh();
        }

        [ContextMenu("Update NavMesh")]
        private void UpdateNavMesh()
        {
            m_NavMeshSurface.UpdateNavMesh(m_NavMeshSurface.navMeshData);
        }
    }
}