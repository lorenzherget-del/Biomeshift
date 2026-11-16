using UnityEngine;
using UnityEngine.AI;
using Random = UnityEngine.Random;

namespace AI
{
    public class MinionAI : MonoBehaviour
    {
        private NavMeshAgent m_NavMeshAgent;
        
        private void Awake()
        {
            m_NavMeshAgent = GetComponent<NavMeshAgent>();

            m_NavMeshAgent.avoidancePriority = Random.Range(10, 65); 
            var radius = Random.Range(0.5f, 0.8f);
            m_NavMeshAgent.radius = Mathf.RoundToInt(radius * 10) * 0.1f;
        }
    }
}