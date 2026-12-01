using UnityEngine;

namespace LowSignal.Core
{
    public enum GrenadeKind { Blast, Shrapnel, Flash }

    [CreateAssetMenu(menuName = "LOW SIGNAL/Items/Grenade")]
    public sealed class GrenadeDef : ItemDef
    {
        public GrenadeKind kind;
        public float fuse = 3.5f, radius = 6, damage = 60;
        public int fragments = 80;
    }
}
