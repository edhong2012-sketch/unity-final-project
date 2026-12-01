using UnityEngine;

namespace LowSignal.Core
{
    public enum MedicalKind { Bandage, Hemostatic, Splint, Medkit, Surgical, Painkillers, HemoStim }

    [CreateAssetMenu(menuName = "LOW SIGNAL/Items/Medical")]
    public sealed class MedicalDef : ItemDef
    {
        public MedicalKind kind;
        public float useSeconds = 3;
        public float amount;
    }
}
