using UnityEngine;

namespace LowSignal.Core
{
    public enum ItemCategory { Weapon, Part, Magazine, Armor, Container, Medical, Grenade, Scanner, Key, Mission, Valuable, Furniture }

    // Base definition. Saves and inventories store the id, never the asset (TECH 3.4).
    [CreateAssetMenu(menuName = "LOW SIGNAL/Items/Item")]
    public class ItemDef : ScriptableObject
    {
        public string id;
        public string displayName;
        [TextArea] public string description;
        public ItemCategory category;
        public float weightKg = .2f;
        public int baseValue = 100;
        public bool freeKit;

        public virtual string Label => displayName;
    }
}
