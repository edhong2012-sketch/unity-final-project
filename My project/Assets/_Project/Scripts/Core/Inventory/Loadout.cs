using System;
using System.Collections.Generic;

namespace LowSignal.Core
{
    public enum EquipSlot { Primary, Sidearm, Helmet, Vest, Rig, Backpack, Scanner }

    // What the player deploys with (GDD 11.4): equipment slots plus carried items.
    [Serializable]
    public sealed class Loadout
    {
        public string primary, sidearm, helmet, vest, rig, backpack, scanner;
        public List<string> items = new();

        public string Get(EquipSlot slot) => slot switch
        {
            EquipSlot.Primary => primary,
            EquipSlot.Sidearm => sidearm,
            EquipSlot.Helmet => helmet,
            EquipSlot.Vest => vest,
            EquipSlot.Rig => rig,
            EquipSlot.Backpack => backpack,
            _ => scanner
        };

        public void Set(EquipSlot slot, string key)
        {
            switch (slot)
            {
                case EquipSlot.Primary: primary = key; break;
                case EquipSlot.Sidearm: sidearm = key; break;
                case EquipSlot.Helmet: helmet = key; break;
                case EquipSlot.Vest: vest = key; break;
                case EquipSlot.Rig: rig = key; break;
                case EquipSlot.Backpack: backpack = key; break;
                default: scanner = key; break;
            }
        }

        public IEnumerable<string> Equipped()
        {
            foreach (EquipSlot slot in Enum.GetValues(typeof(EquipSlot)))
                if (!string.IsNullOrEmpty(Get(slot))) yield return Get(slot);
        }

        public IEnumerable<string> All()
        {
            foreach (string key in Equipped()) yield return key;
            foreach (string key in items) yield return key;
        }

        public bool Empty => items.Count == 0 && !Equipped().GetEnumerator().MoveNext();

        public Loadout Clone()
        {
            var copy = (Loadout)MemberwiseClone();
            copy.items = new List<string>(items);
            return copy;
        }

        public void Migrate()
        {
            foreach (EquipSlot slot in Enum.GetValues(typeof(EquipSlot))) Set(slot, ItemKey.Migrate(Get(slot)));
            items ??= new List<string>();
            for (int i = 0; i < items.Count; i++) items[i] = ItemKey.Migrate(items[i]);
        }
    }
}
