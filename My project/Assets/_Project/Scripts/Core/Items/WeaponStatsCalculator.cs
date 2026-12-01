using System.Collections.Generic;

namespace LowSignal.Core
{
    public static class WeaponStatsCalculator
    {
        // Applies part modifiers to a gun's base stats: all additions first, then multipliers.
        public static WeaponStats Compose(FirearmDef weapon, IEnumerable<PartDef> parts)
        {
            var stats = weapon.stats;
            var list = new List<PartDef>();
            if (parts != null)
                foreach (var part in parts)
                    if (part && part.Fits(weapon)) list.Add(part);
            foreach (bool multiply in new[] { false, true })
                foreach (var part in list)
                    foreach (var modifier in part.modifiers)
                        if (modifier.multiply == multiply) Apply(ref stats, modifier);
            foreach (var part in list)
            {
                stats.light |= part.light;
                stats.laser |= part.laser;
                stats.weightKg += part.weightKg;
            }
            stats.capacity = (float)System.Math.Round(stats.capacity);
            return stats;
        }

        static void Apply(ref WeaponStats stats, StatModifier modifier)
        {
            float Change(float current) => modifier.multiply ? current * modifier.value : current + modifier.value;
            switch (modifier.stat)
            {
                case WeaponStat.Damage: stats.damage = Change(stats.damage); break;
                case WeaponStat.Rpm: stats.rpm = Change(stats.rpm); break;
                case WeaponStat.Capacity: stats.capacity = Change(stats.capacity); break;
                case WeaponStat.Reload: stats.reload = Change(stats.reload); stats.emptyReload = Change(stats.emptyReload); break;
                case WeaponStat.AdsTime: stats.adsTime = Change(stats.adsTime); break;
                case WeaponStat.HipSpread: stats.hipSpread = Change(stats.hipSpread); break;
                case WeaponStat.AdsSpread: stats.adsSpread = Change(stats.adsSpread); break;
                case WeaponStat.Recoil: stats.recoil = Change(stats.recoil); break;
                case WeaponStat.RecoilSide: stats.recoilSide = Change(stats.recoilSide); break;
                case WeaponStat.Sway: stats.sway = Change(stats.sway); break;
                case WeaponStat.Range: stats.range = Change(stats.range); stats.maxRange = Change(stats.maxRange); break;
                case WeaponStat.Loudness: stats.loudness = Change(stats.loudness); break;
                case WeaponStat.Weight: stats.weightKg = Change(stats.weightKg); break;
            }
        }


        public static float Value(FirearmDef weapon, IEnumerable<PartDef> parts)
        {
            float value = weapon.baseValue;
            if (parts != null)
                foreach (var part in parts)
                    if (part) value += part.baseValue;
            return value;
        }
    }
}
