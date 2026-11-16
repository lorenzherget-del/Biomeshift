using UnityEngine;
using UnityEngine.AI;
using Random = UnityEngine.Random;

namespace AI
{
    public class WaspAI : MonoBehaviour
    {
        public float moveSpeed;
        public float flyingHeight;

        public float maxHeight;
        public float minHeight;
        
        private NavMeshAgent m_Agent;
        private Transform m_Target;

        private void Start()
        {
            m_Agent = GetComponent<NavMeshAgent>();
            m_Target = GameObject.FindGameObjectWithTag("Player").transform;
            
            
            var randomSpeed = Random.Range(0.1f, 1f);
            
            m_Agent.speed = randomSpeed * moveSpeed;
            m_Agent.baseOffset = maxHeight;
        }

        private void Update()
        {
            MoveToTarget();
        }

        private void MoveToTarget()
        {
            m_Agent.destination = m_Target.position;
        }
    }
}