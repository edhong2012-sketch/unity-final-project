using System;
using System.Collections.Generic;

namespace LowSignal.Core
{
    public static class RaidInventory
    {
        public static readonly RaidItem[] Items = (RaidItem[])Enum.GetValues(typeof(RaidItem));

        public static string Label(RaidItem item) => item switch
        {
            RaidItem.Medkit => "Field medkit",
            RaidItem.SurgicalKit => "Surgical kit",
            RaidItem.Ammunition => "K7 spare magazine",
            RaidItem.WeaponPart => "K7 parts",
            RaidItem.Carbine => "Halden K7",
            RaidItem.Grenade => "Blast grenade",
            _ => "Bandage"
        };

        public static int Count(List<string> items, RaidItem item)
        {
            int count = 0;
            foreach (string id in items)
                if (id == item.ToString()) count++;
            return count;
        }

        public static bool Transfer(List<string> from, List<string> to, RaidItem item, int capacity)
        {
            string id = item.ToString();
            if (to.Count >= capacity || !from.Remove(id)) return false;
            to.Add(id);
            return true;
        }

        public static List<string> Kit() => new List<string>
        {
            nameof(RaidItem.Carbine), nameof(RaidItem.Ammunition), nameof(RaidItem.Ammunition),
            nameof(RaidItem.Bandage), nameof(RaidItem.Bandage), nameof(RaidItem.Medkit),
            nameof(RaidItem.SurgicalKit), nameof(RaidItem.Grenade)
        };
    }
}
