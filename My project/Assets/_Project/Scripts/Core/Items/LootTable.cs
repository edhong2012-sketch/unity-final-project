using System;
using System.Collections.Generic;
using UnityEngine;

namespace LowSignal.Core
{
    [Serializable]
    public struct LootEntry
    {
        public string itemId;
        public float weight;
        public int min, max;
    }

    // Weighted rolls (TECH 3.4). Each roll picks one entry by weight and adds min..max copies.
    [CreateAssetMenu(menuName = "LOW SIGNAL/Items/Loot Table")]
    public sealed class LootTable : ScriptableObject
    {
        public string id;
        public int rollsMin = 1, rollsMax = 2;
        public LootEntry[] entries = Array.Empty<LootEntry>();

        public List<string> Roll(IRandom random)
        {
            var result = new List<string>();
            float total = 0;
            foreach (var entry in entries) total += Math.Max(0, entry.weight);
            if (total <= 0) return result;
            int rolls = rollsMin + (int)(random.Value() * (rollsMax - rollsMin + 1));
            rolls = Math.Min(rolls, rollsMax);
            for (int r = 0; r < rolls; r++)
            {
                float pick = random.Value() * total;
                foreach (var entry in entries)
                {
                    pick -= Math.Max(0, entry.weight);
                    if (pick > 0) continue;
                    int count = entry.min + (int)(random.Value() * (entry.max - entry.min + 1));
                    for (int i = 0; i < Math.Max(1, Math.Min(count, entry.max)); i++) result.Add(entry.itemId);
                    break;
                }
            }
            return result;
        }
    }
}
