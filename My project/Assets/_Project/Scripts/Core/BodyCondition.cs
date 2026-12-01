using System;

namespace LowSignal.Core
{
    public enum BodyRegion
    {
        Face, LeftEar, RightEar, Neck, Torso, Abdomen, LowerBack,
        LeftArm, RightArm, LeftForearm, RightForearm, LeftThigh, RightThigh, LeftLeg, RightLeg
    }

    public enum RaidItem { Bandage, Medkit, SurgicalKit, Ammunition, WeaponPart, Carbine, Grenade }

    public sealed class BodyCondition
    {
        static readonly int[][] Neighbors =
        {
            new[] {1, 2, 3}, new[] {0}, new[] {0}, new[] {0, 4},
            new[] {3, 5, 6, 7, 8}, new[] {4, 6, 11, 12}, new[] {4, 5, 11, 12},
            new[] {4, 9}, new[] {4, 10}, new[] {7}, new[] {8},
            new[] {5, 6, 13}, new[] {5, 6, 14}, new[] {11}, new[] {12}
        };
        static readonly int[] Overflow = {3, 0, 0, 4, 5, 4, 4, 4, 4, 7, 8, 5, 5, 11, 12};

        readonly GameBalance tuning;
        readonly float[] hp;
        readonly float[] maximum;
        readonly bool[] bleeding = new bool[15];
        readonly bool[] fractured = new bool[15];
        float pain, shock, lungs, lungTick;

        public BodyCondition(GameBalance tuning)
        {
            this.tuning = tuning;
            maximum = (float[])tuning.bodyRegionHp.Clone();
            hp = (float[])maximum.Clone();
        }

        public bool Dead => hp[0] <= 0 || hp[3] <= 0 || hp[4] <= 0;
        public bool Pain => pain > 0 || Array.Exists(fractured, value => value);
        public bool Shock => shock > 0;
        public bool LungDamage => lungs > 0;
        public bool Bleeding => Array.Exists(bleeding, value => value);
        public float Hp(BodyRegion region) => hp[(int)region];
        public float Fraction(BodyRegion region) => Hp(region) / maximum[(int)region];
        public bool Fractured(BodyRegion region) => fractured[(int)region];
        public bool Wounded(BodyRegion region) => bleeding[(int)region];
        public float MovementMultiplier => (hp[11] <= 0 || hp[12] <= 0 || hp[13] <= 0 || hp[14] <= 0) ? tuning.injuredLegSpeed : 1;

        public float SwayMultiplier
        {
            get
            {
                float multiplier = 1;
                for (int i = (int)BodyRegion.LeftArm; i <= (int)BodyRegion.RightForearm; i++)
                    if (fractured[i]) multiplier *= hp[i] <= 0 ? tuning.destroyedArmSway : tuning.fracturedArmSway;
                return multiplier;
            }
        }

        // Legs or lower torso destroyed, or a fractured leg: no sprint and no dive (GDD 5.1, 5.3).
        public bool CanSprint
        {
            get
            {
                for (int i = (int)BodyRegion.LeftThigh; i <= (int)BodyRegion.RightLeg; i++)
                    if (hp[i] <= 0 || fractured[i]) return false;
                return hp[(int)BodyRegion.Abdomen] > 0 && hp[(int)BodyRegion.LowerBack] > 0;
            }
        }

        public float ReloadMultiplier
        {
            get
            {
                for (int i = (int)BodyRegion.LeftArm; i <= (int)BodyRegion.RightForearm; i++)
                    if (hp[i] <= 0) return tuning.destroyedArmReload;
                return 1;
            }
        }

        // Ears destroyed: 0, 1 or 2. The audio layer muffles that side.
        public int EarsDestroyed => (hp[(int)BodyRegion.LeftEar] <= 0 ? 1 : 0) + (hp[(int)BodyRegion.RightEar] <= 0 ? 1 : 0);

        // Blunt damage (armor stopped the round) hurts without opening a wound.
        public void Hit(BodyRegion region, float damage, bool canBleed)
        {
            if (canBleed) Hit(region, damage);
            else if (damage > 0 && !Dead)
            {
                int index = (int)region;
                pain = tuning.painSeconds;
                if (hp[index] <= 0) Hurt(Overflow[index], damage * tuning.destroyedOverflow);
                else
                {
                    Hurt(index, damage);
                    foreach (int neighbor in Neighbors[index]) Hurt(neighbor, damage * tuning.bodyDamageSpread);
                }
            }
        }

        public void Hit(BodyRegion region, float damage)
        {
            if (damage <= 0 || Dead) return;
            int index = (int)region;
            pain = tuning.painSeconds;
            if (hp[index] <= 0)
            {
                Hurt(Overflow[index], damage * tuning.destroyedOverflow);
                return;
            }

            bleeding[index] = true;
            Hurt(index, damage);
            foreach (int neighbor in Neighbors[index]) Hurt(neighbor, damage * tuning.bodyDamageSpread);
        }

        void Hurt(int index, float damage)
        {
            hp[index] = Math.Max(0, hp[index] - damage);
            if (index >= (int)BodyRegion.LeftArm && (hp[index] <= 0 || damage >= tuning.fractureDamage))
                fractured[index] = true;
        }

        public void ReceiveShock() => shock = tuning.shockSeconds;

        public void Blast(float damage)
        {
            if (Dead || damage <= 0) return;
            pain = tuning.painSeconds;
            for (int i = 0; i < hp.Length; i++) Hurt(i, damage);
        }

        public bool Tick(float dt, bool gas)
        {
            if (dt <= 0 || Dead) return false;
            pain = Math.Max(0, pain - dt);
            shock = Math.Max(0, shock - dt);
            if (gas) lungs = tuning.lungAfterExposure;
            float exposure = gas ? dt : Math.Min(dt, lungs);
            if (!gas) lungs = Math.Max(0, lungs - dt);

            bool damage = false;
            for (int i = 0; i < hp.Length; i++)
            {
                if (!bleeding[i] || hp[i] <= 0) continue;
                Hurt(i, dt * tuning.woundHpPerSecond);
                damage = true;
            }

            lungTick += exposure;
            while (lungTick >= 1)
            {
                int torso = (int)BodyRegion.Torso;
                if (hp[torso] > tuning.lungHpFloor)
                {
                    hp[torso] = Math.Max(tuning.lungHpFloor, hp[torso] - tuning.lungDamagePerSecond);
                    damage = true;
                }
                lungTick -= 1;
            }
            if (!LungDamage) lungTick = 0;
            return damage;
        }

        public bool CanTreat(RaidItem item, BodyRegion region)
        {
            int index = (int)region;
            return !Dead && (item switch
            {
                RaidItem.Bandage => bleeding[index],
                RaidItem.Medkit => hp[index] > 0 && hp[index] < maximum[index],
                RaidItem.SurgicalKit => fractured[index],
                _ => false
            });
        }

        public bool Treat(RaidItem item, BodyRegion region)
        {
            if (!CanTreat(item, region)) return false;
            int index = (int)region;
            switch (item)
            {
                case RaidItem.Bandage: bleeding[index] = false; break;
                case RaidItem.Medkit:
                    hp[index] = Math.Min(maximum[index], hp[index] + tuning.medkitHeal);
                    break;
                case RaidItem.SurgicalKit:
                    fractured[index] = false;
                    if (hp[index] == 0)
                    {
                        maximum[index] *= tuning.surgicalMaxHp;
                        hp[index] = maximum[index] * tuning.surgicalRestore;
                    }
                    break;
            }
            return true;
        }
    }
}
