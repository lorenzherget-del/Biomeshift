using System.Collections.Generic;
using UnityEngine;

namespace Items
{
    public class Inventory : MonoBehaviour
    {
        private readonly List<ItemData> m_Items = new();

        public void AddItem(ItemData itemData)
        {
            if (itemData == null) return;

            m_Items.Add(itemData);
            
            
        }

        public bool RemoveItem(ItemData itemData)
        {
            return m_Items.Remove(itemData);
        }

        public bool HasItem(ItemData itemData)
        {
            return m_Items.Contains(itemData);
        }

        [ContextMenu("PrintAllItems")]
        public void PrintAllItems()
        {
            foreach (var item in m_Items) Debug.Log("Item: " + item.itemName);
        }
    }
}