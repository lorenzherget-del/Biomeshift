using System;
using UnityEngine;

namespace Items
{
    public abstract class ItemData : ScriptableObject
    {
        public string itemId;
        public string itemName;
        public Sprite icon;

        private void OnValidate()
        {
            if (itemId == "")
                itemId = Guid.NewGuid().ToString();
        }
    }
}