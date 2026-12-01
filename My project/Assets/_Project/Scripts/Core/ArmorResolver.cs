using System;

namespace LowSignal.Core
{
    public enum ArmorSlot { Helmet, Vest }

    [Serializable]
    public sealed class ArmorPiece
    {
        public string id;
        public ArmorSlot slot;
        public int armorClass;
        public float durability, maxDurability;
        public bool fullVest;

        public ArmorPiece(string id, ArmorSlot slot, int armorClass, float maxDurability, bool fullVest = false)
        {
            this.id = id;
            this.slot = slot;
            this.armorClass = armorClass;
            this.maxDurability = durability = maxDurability;
            this.fullVest = fullVest;
        }

        // Helmets cover the top of the head and both ears; a vest covers the upper torso,
        // and the lower torso too when it is a full vest (GDD 5.4). headTop separates
        // HeadTop hits from HeadFront hits, which both map to Face.
        public bool Covers(BodyRegion region, bool headTop) => slot switch
        {
            ArmorSlot.Helmet => (region == BodyRegion.Face && headTop) || region == BodyRegion.LeftEar || region == BodyRegion.RightEar,
            _ => region == BodyRegion.Torso || (fullVest && (region == BodyRegion.Abdomen || region == BodyRegion.LowerBack))
        };
    }

    public readonly struct ArmorResult
    {
        public readonly float Damage;
        public readonly bool Penetrated, Blunt;

        public ArmorResult(float damage, bool penetrated, bool blunt)
        {
            Damage = damage;
            Penetrated = penetrated;
            Blunt = blunt;
        }
    }

    public static class ArmorResolver
    {
        public static float PenetrationChance(float ammoPen, ArmorPiece armor, GameBalance tuning)
        {
            if (armor == null || armor.durability <= 0 || armor.maxDurability <= 0) return 1;
            float basis = (ammoPen - armor.armorClass * tuning.armorClassStep + tuning.armorPenOffset) / tuning.armorPenRange;
            float clamped = Math.Clamp(basis, 0f, 1f);
            return clamped * (float)Math.Sqrt(armor.durability / armor.maxDurability);
        }

        // Resolves one hit against armor and wears it down. A piece at 0 durability gives no protection.
        public static ArmorResult Resolve(float damage, float ammoPen, ArmorPiece armor, IRandom random, GameBalance tuning)
        {
            if (armor == null || armor.durability <= 0) return new ArmorResult(damage, true, false);
            bool penetrated = random.Value() < PenetrationChance(ammoPen, armor, tuning);
            if (penetrated)
            {
                armor.durability = Math.Max(0, armor.durability - damage * tuning.armorPenetratedWear);
                return new ArmorResult(damage * (1 - tuning.armorDamageReductionPerClass * armor.armorClass), true, false);
            }
            armor.durability = Math.Max(0, armor.durability - damage * tuning.armorBlockedWear);
            return new ArmorResult(damage * tuning.armorBluntFraction, false, true);
        }
    }
}
