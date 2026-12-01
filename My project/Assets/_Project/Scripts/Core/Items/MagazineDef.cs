using UnityEngine;

namespace LowSignal.Core
{
    // A loaded magazine (or a handful of shells) of one ammo type. It fits every gun of its calibre
    // and refills the gun to that gun's current capacity.
    [CreateAssetMenu(menuName = "LOW SIGNAL/Items/Magazine")]
    public sealed class MagazineDef : ItemDef
    {
        public string calibre;
        public float penetration = 15, damageMultiplier = 1, bleedMultiplier = 1;
        public int pellets = 1;
        public float pelletDamage;
    }
}
