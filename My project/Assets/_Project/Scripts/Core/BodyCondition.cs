using System;

namespace LowSignal.Core
{
    public enum BodyRegion
    {
        Face, LeftEar, RightEar, Neck, Torso, Abdomen, LowerBack,
        LeftArm, RightArm, LeftForearm, RightForearm, LeftThigh, RightThigh, LeftLeg, RightLeg
    }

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
        float pain, shock, lungs, lungTick, painkiller, stim;

        public BodyCondition(GameBalance tuning, float hpScale = 1f)
        {
            this.tuning = tuning;
            maximum = (float[])tuning.bodyRegionHp.Clone();
            for (int i = 0; i < maximum.Length; i++) maximum[i] *= hpScale;
            hp = (float[])maximum.Clone();
        }

        public bool Dead => hp[0] <= 0 || hp[3] <= 0 || hp[4] <= 0;
        public bool Pain => painkiller <= 0 && (pain > 0 || Array.Exists(fractured, value => value));
        public bool Painkillers => painkiller > 0;
        public bool Shock => shock > 0;
        public bool LungDamage => lungs > 0;
        public bool Bleeding => Array.Exists(bleeding, value => value);
        public float Hp(BodyRegion region) => hp[(int)region];
        public float Fraction(BodyRegion region) => Hp(region) / maximum[(int)region];
        public bool Fractured(BodyRegion region) => fractured[(int)region];
        public bool Wounded(BodyRegion region) => bleeding[(int)region];
        public float MovementMultiplier => painkiller <= 0 && (hp[11] <= 0 || hp[12] <= 0 || hp[13] <= 0 || hp[14] <= 0) ? tuning.injuredLegSpeed : 1;

        public float SwayMultiplier
        {
            get
            {
                if (painkiller > 0) return 1;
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
                if (painkiller > 0) return true;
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
            painkiller = Math.Max(0, painkiller - dt);
            if (stim > 0)
            {
                float heal = Math.Min(dt, stim) * tuning.hemoStimHealPerSecond;
                stim = Math.Max(0, stim - dt);
                for (int i = 0; i < hp.Length; i++)
                    if (hp[i] > 0) hp[i] = Math.Min(maximum[i], hp[i] + heal);
            }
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

        // Body-wide items (painkillers, Hemo-Stim) target the torso entry in the region list.
        public static bool BodyWide(MedicalKind kind) => kind == MedicalKind.Painkillers || kind == MedicalKind.HemoStim;

        public bool CanTreat(MedicalKind kind, BodyRegion region)
        {
            int index = (int)region;
            if (Dead) return false;
            if (BodyWide(kind)) return region == BodyRegion.Torso;
            return kind switch
            {
                MedicalKind.Bandage => bleeding[index],
                MedicalKind.Hemostatic => bleeding[index],
                MedicalKind.Splint => fractured[index] && hp[index] > 0,
                MedicalKind.Medkit => hp[index] > 0 && (hp[index] < maximum[index] || bleeding[index]),
                MedicalKind.Surgical => fractured[index] || hp[index] <= 0,
                _ => false
            };
        }

        public bool Treat(MedicalKind kind, BodyRegion region, float amount = 0)
        {
            if (!CanTreat(kind, region)) return false;
            int index = (int)region;
            switch (kind)
            {
                case MedicalKind.Bandage: bleeding[index] = false; break;
                case MedicalKind.Hemostatic:
                    bleeding[index] = false;
                    foreach (int neighbor in Neighbors[index]) bleeding[neighbor] = false;
                    break;
                case MedicalKind.Splint: fractured[index] = false; break;
                case MedicalKind.Medkit:
                    hp[index] = Math.Min(maximum[index], hp[index] + (amount > 0 ? amount : tuning.medkitHeal));
                    bleeding[index] = false;
                    break;
                case MedicalKind.Surgical:
                    fractured[index] = false;
                    if (hp[index] <= 0)
                    {
                        maximum[index] *= tuning.surgicalMaxHp;
                        hp[index] = maximum[index] * tuning.surgicalRestore;
                    }
                    break;
                case MedicalKind.Painkillers: painkiller = amount > 0 ? amount : tuning.painkillerSeconds; break;
                case MedicalKind.HemoStim:
                    Array.Clear(bleeding, 0, bleeding.Length);
                    stim = amount > 0 ? amount : 30;
                    break;
            }
            return true;
        }

        // The most urgent valid target for quick heal: bleeding first, then destroyed, fractured, most hurt.
        public BodyRegion? MostUrgent(MedicalKind kind)
        {
            BodyRegion? best = null;
            float bestScore = float.MinValue;
            for (int i = 0; i < hp.Length; i++)
            {
                var region = (BodyRegion)i;
                if (!CanTreat(kind, region)) continue;
                float score = (bleeding[i] ? 1000 : 0) + (hp[i] <= 0 ? 500 : 0) + (fractured[i] ? 200 : 0) + (1 - hp[i] / maximum[i]) * 100;
                if (score <= bestScore) continue;
                bestScore = score;
                best = region;
            }
            return best;
        }
    }
}
