using System;
using System.Collections.Generic;

namespace LowSignal.Core
{
    [Serializable]
    public sealed class SettingsData
    {
        public float sensitivity = 1, fov = 75, vhs = .8f, master = 1, sfx = 1, music = .7f, voice = 1;
        public bool invertY, headBob = true;
        public int quality = -1;
    }

    // The whole persistent profile, stored as one JSON string (TECH 8). Ids only, no asset references.
    [Serializable]
    public sealed class ProfileData
    {
        public const int CurrentSchema = 2;
        public int schema = CurrentSchema;
        public int credits;
        public int completed;
        public int survivalBest;
        public List<string> stash = new();
        public Loadout loadout = new();
        public SettingsData settings = new();

        public static ProfileData New(GameBalance tuning) => new ProfileData
        {
            credits = tuning.startingCredits,
            loadout = InventoryRules.BasicKit()
        };

        // Schema 1 (P03) stored credits, completed and a flat stash of enum names.
        public void Migrate(GameBalance tuning)
        {
            stash ??= new List<string>();
            for (int i = 0; i < stash.Count; i++) stash[i] = ItemKey.Migrate(stash[i]);
            loadout ??= new Loadout();
            loadout.Migrate();
            settings ??= new SettingsData();
            if (schema < 2 && loadout.Empty) loadout = InventoryRules.BasicKit();
            schema = CurrentSchema;
        }
    }
}
