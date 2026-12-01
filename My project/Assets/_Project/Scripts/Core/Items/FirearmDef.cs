using System;
using UnityEngine;

namespace LowSignal.Core
{
    public enum WeaponClass { Pistol, Smg, Shotgun }
    public enum PartSlot { Barrel, Stock, Magazine, Optic, Muzzle, Underbarrel }

    [Serializable]
    public struct WeaponStats
    {
        public float damage, rpm, capacity, reload, emptyReload, adsTime, hipSpread, adsSpread,
            recoil, recoilSide, recovery, sway, range, maxRange, farDamage, loudness, weightKg;
        public int pellets;
        public bool automatic, shellByShell, light, laser;
    }

    [CreateAssetMenu(menuName = "LOW SIGNAL/Items/Firearm")]
    public sealed class FirearmDef : ItemDef
    {
        public WeaponClass weaponClass;
        public string calibre;
        public WeaponStats stats;
    }
}
