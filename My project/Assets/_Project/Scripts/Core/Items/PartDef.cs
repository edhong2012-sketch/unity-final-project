using System;
using UnityEngine;

namespace LowSignal.Core
{
    public enum WeaponStat { Damage, Rpm, Capacity, Reload, AdsTime, HipSpread, AdsSpread, Recoil, RecoilSide, Sway, Range, Loudness, Weight }

    [Serializable]
    public struct StatModifier
    {
        public WeaponStat stat;
        public bool multiply;
        public float value;
    }

    [CreateAssetMenu(menuName = "LOW SIGNAL/Items/Part")]
    public sealed class PartDef : ItemDef
    {
        public PartSlot slot;
        public WeaponClass[] fits;
        public StatModifier[] modifiers;
        public bool light, laser;

        public bool Fits(FirearmDef weapon) => weapon && Array.IndexOf(fits, weapon.weaponClass) >= 0;
    }
}
