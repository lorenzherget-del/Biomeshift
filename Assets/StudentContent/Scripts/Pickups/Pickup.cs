using System;
using Save;
using UnityEngine;

namespace Items
{
    public class Pickup : MonoBehaviour
    {
        [SerializeField] private string id;

        protected virtual void Awake()
        {
            if (SaveSystem.IsPickupCollected(id))
                Destroy(gameObject);
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (collision.transform.CompareTag("Player"))
                Collect(collision.gameObject);
        }

        protected virtual void Collect(GameObject player)
        {
            SaveSystem.MarkPickupCollected(id);
            Destroy(gameObject);
        }

        private void OnValidate()
        {
            if (id == "")
                id = Guid.NewGuid().ToString();
        }
    }
}