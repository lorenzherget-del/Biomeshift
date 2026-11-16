using System;
using UnityEngine;

namespace Items
{
    public class CoinPickup : Pickup
    {
        public static event Action onAnyCoinPickedUp;
        
        protected override void Collect(GameObject player)
        {
            onAnyCoinPickedUp?.Invoke();
            
            base.Collect(player);
        }
    }
}