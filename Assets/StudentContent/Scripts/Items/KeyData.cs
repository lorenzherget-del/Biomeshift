using UnityEngine;

namespace Items
{
    [CreateAssetMenu(fileName = "Key", menuName = "Create New Key", order = 0)]
    public class KeyData : ItemData
    {
        public LockType lockType;
    }
    
    public enum LockType
    {
        Red,
        Blue,
        Green,
        Yellow,
    }
}