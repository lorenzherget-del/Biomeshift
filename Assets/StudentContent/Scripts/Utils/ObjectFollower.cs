using UnityEngine;

namespace Utils
{
    public class ObjectFollower : MonoBehaviour
    {
        [SerializeField] private Transform objectToFollow;
        
        private Vector3 m_PositionOffset;

        private void Start()
        {
            m_PositionOffset = transform.position - objectToFollow.position;
        }

        private void LateUpdate()
        {
            transform.position = objectToFollow.position + m_PositionOffset;
        }
    }
}