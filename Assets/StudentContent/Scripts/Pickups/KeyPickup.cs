using UnityEngine;

namespace Items
{
    public class KeyPickup : Pickup
    {
        [SerializeField] private KeyData keyDataData;

        protected override void Collect(GameObject player)
        {
            if (!player.TryGetComponent<Inventory>(out var inventory))
                return;

            inventory.AddItem(keyDataData);

            base.Collect(player);
        }
    }
}