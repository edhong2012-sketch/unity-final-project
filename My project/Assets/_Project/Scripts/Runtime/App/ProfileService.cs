using System;
using System.Collections.Generic;
using LowSignal.Core;
using UnityEngine;

namespace LowSignal
{
    // Loads and saves the single profile JSON in PlayerPrefs (IndexedDB on Web).
    public static class ProfileService
    {
        const string Key = "low-signal-profile-v2";
        const string LegacyKey = "low-signal-operations-v1";

        [Serializable]
        sealed class LegacyStorage
        {
            public int credits;
            public int completed;
            public List<string> stash;
        }

        static ProfileData current;

        public static ProfileData Load(GameBalance tuning)
        {
            if (current != null) return current;
            if (PlayerPrefs.HasKey(Key)) current = JsonUtility.FromJson<ProfileData>(PlayerPrefs.GetString(Key));
            else if (PlayerPrefs.HasKey(LegacyKey))
            {
                var old = JsonUtility.FromJson<LegacyStorage>(PlayerPrefs.GetString(LegacyKey));
                current = new ProfileData { schema = 1, credits = old.credits, completed = old.completed, stash = old.stash, loadout = null };
            }
            current ??= ProfileData.New(tuning);
            current.Migrate(tuning);
            return current;
        }

        public static void Save()
        {
            if (current == null) return;
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(current));
            PlayerPrefs.Save();
        }

        // Test helper: forget the cached profile so the next Load reads PlayerPrefs again.
        public static void Reset() => current = null;

        public static void Delete()
        {
            PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.DeleteKey(LegacyKey);
            current = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => current = null;
    }

    // Hands the deployed loadout to the hospital and settles the result back into the profile.
    public static class RaidSession
    {
        public static RaidMode Mode { get; private set; }
        public static Loadout Carried { get; private set; }
        public static bool DeploymentPending { get; private set; }
        public static string LastResult { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Mode = RaidMode.Mission;
            Carried = null;
            DeploymentPending = false;
            LastResult = null;
        }

        public static void Deploy(ProfileData profile, RaidMode mode)
        {
            Mode = mode;
            Carried = profile.loadout.Clone();
            // Deployed gear is at risk: it leaves the profile until the raid settles.
            profile.loadout = new Loadout();
            ProfileService.Save();
            DeploymentPending = true;
        }

        public static bool ConsumeDeployment()
        {
            bool pending = DeploymentPending;
            DeploymentPending = false;
            return pending;
        }

        public static void Complete(GameBalance tuning, HospitalResult result, int waves)
        {
            if (Carried == null) return;
            var profile = ProfileService.Load(tuning);
            int earned = RaidSettlement.Apply(profile, Carried, result, Mode, waves, tuning, ItemDatabase.Instance,
                new SeededRandom(Environment.TickCount));
            ProfileService.Save();
            LastResult = result switch
            {
                HospitalResult.Extracted when Mode == RaidMode.Survival => $"Survival complete. {waves} waves cleared.  +{earned:N0} cr",
                HospitalResult.Extracted => $"Clean Room complete. Sample secured.  +{earned:N0} cr",
                HospitalResult.MissingSample => "Mission failed. You extracted without the sample case. Gear kept.",
                _ => "Killed in action. Everything you carried is lost."
            };
            Carried = null;
        }
    }
}
