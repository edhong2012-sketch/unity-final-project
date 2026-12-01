using UnityEngine;

namespace LowSignal.Core
{
    public enum ContainerKind { Rig, Backpack }

    [CreateAssetMenu(menuName = "LOW SIGNAL/Items/Container")]
    public sealed class ContainerDef : ItemDef
    {
        public ContainerKind kind;
        public int slots = 4;
    }
}
