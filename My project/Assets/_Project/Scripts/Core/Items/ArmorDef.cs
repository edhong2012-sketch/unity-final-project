using UnityEngine;

namespace LowSignal.Core
{
    [CreateAssetMenu(menuName = "LOW SIGNAL/Items/Armor")]
    public sealed class ArmorDef : ItemDef
    {
        public ArmorSlot slot;
        public int armorClass = 1;
        public float maxDurability = 50;
        public bool fullVest;

        public ArmorPiece CreatePiece() => new ArmorPiece(id, slot, armorClass, maxDurability, fullVest);
    }
}
