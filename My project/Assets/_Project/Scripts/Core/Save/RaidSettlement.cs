using System.Collections.Generic;

namespace LowSignal.Core
{
    public enum RaidMode { Mission, Survival }

    // Applies the GDD 11.3 loss rules and 11.5 / 12 rewards to the profile after a raid.
    public static class RaidSettlement
    {
        public const string SampleCase = "mission.sample_case", Keycard = "key.lab_keycard";

        public static int MissionReward(GameBalance tuning, int completedBefore) =>
            completedBefore == 0 ? tuning.missionFirstCredits : tuning.missionReplayCredits;

        public static int SurvivalReward(GameBalance tuning, int waves)
        {
            int total = 0;
            for (int wave = 1; wave <= waves; wave++) total += wave * tuning.survivalWaveCredits;
            return total;
        }

        public static IEnumerable<string> Milestones(GameBalance tuning, int waves, IRandom random, ItemDatabase database)
        {
            var furniture = new List<ItemDef>(database.All<ItemDef>());
            furniture.RemoveAll(item => item.category != ItemCategory.Furniture);
            string[] rares = { "part.smg.mag_drum", "mag.9mm.ap", "med.surgical" };
            for (int wave = tuning.survivalMilestoneEvery; wave <= waves; wave += tuning.survivalMilestoneEvery)
            {
                if (furniture.Count > 0) yield return furniture[(int)(random.Value() * furniture.Count) % furniture.Count].id;
                yield return rares[(int)(random.Value() * rares.Length) % rares.Length];
            }
        }

        // Returns the credits earned. On extraction, equipment stays equipped and carried items go to
        // the stash; mission and key items are consumed. On KIA everything deployed is lost.
        public static int Apply(ProfileData profile, Loadout carried, HospitalResult result, RaidMode mode, int waves,
            GameBalance tuning, ItemDatabase database, IRandom random)
        {
            if (result == HospitalResult.Killed || result == HospitalResult.InProgress)
            {
                profile.loadout = new Loadout();
                return 0;
            }
            var kept = carried.Clone();
            kept.items.RemoveAll(key => key == SampleCase || key == Keycard);
            profile.stash.AddRange(kept.items);
            kept.items.Clear();
            profile.loadout = kept;

            int earned = 0;
            if (mode == RaidMode.Mission && result == HospitalResult.Extracted)
            {
                earned = MissionReward(tuning, profile.completed);
                profile.completed++;
            }
            else if (mode == RaidMode.Survival && result == HospitalResult.Extracted)
            {
                earned = SurvivalReward(tuning, waves);
                profile.stash.AddRange(Milestones(tuning, waves, random, database));
                if (waves > profile.survivalBest) profile.survivalBest = waves;
            }
            profile.credits += earned;
            return earned;
        }

        public static int SellPrice(ItemDatabase database, string key, GameBalance tuning)
        {
            var def = ItemKey.Def(database, key);
            if (!def || def.freeKit) return 0;
            int value = ItemKey.Value(database, key);
            return def.category == ItemCategory.Furniture || def.category == ItemCategory.Valuable
                ? value : value * tuning.sellPercent / 100;
        }
    }
}
