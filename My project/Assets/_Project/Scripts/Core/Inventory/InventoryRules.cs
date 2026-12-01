using System.Collections.Generic;
using System.Linq;

namespace LowSignal.Core
{
    public static class InventoryRules
    {
        public static int Capacity(Loadout loadout, ItemDatabase database, GameBalance tuning)
        {
            int slots = tuning.pocketSlots;
            if (database.Get(ItemKey.BaseId(loadout.rig)) is ContainerDef rig) slots += rig.slots;
            if (database.Get(ItemKey.BaseId(loadout.backpack)) is ContainerDef bag) slots += bag.slots;
            return slots;
        }

        public static float Weight(Loadout loadout, ItemDatabase database) =>
            loadout.All().Sum(key => ItemKey.Weight(database, key));

        public static bool Fits(EquipSlot slot, ItemDef def) => def switch
        {
            FirearmDef gun => slot == EquipSlot.Primary || (slot == EquipSlot.Sidearm && gun.weaponClass == WeaponClass.Pistol),
            ArmorDef armor => (slot == EquipSlot.Helmet && armor.slot == ArmorSlot.Helmet) || (slot == EquipSlot.Vest && armor.slot == ArmorSlot.Vest),
            ContainerDef container => (slot == EquipSlot.Rig && container.kind == ContainerKind.Rig) || (slot == EquipSlot.Backpack && container.kind == ContainerKind.Backpack),
            _ => slot == EquipSlot.Scanner && def && def.category == ItemCategory.Scanner
        };

        public static EquipSlot? SlotFor(ItemDef def, Loadout loadout)
        {
            if (def is FirearmDef gun)
                return gun.weaponClass == WeaponClass.Pistol && !string.IsNullOrEmpty(loadout.primary) && string.IsNullOrEmpty(loadout.sidearm)
                    ? EquipSlot.Sidearm : EquipSlot.Primary;
            foreach (EquipSlot slot in System.Enum.GetValues(typeof(EquipSlot)))
                if (slot != EquipSlot.Primary && slot != EquipSlot.Sidearm && Fits(slot, def)) return slot;
            return null;
        }

        // Moves a stash item into an equipment slot. Whatever was there goes back to the stash.
        public static bool Equip(Loadout loadout, List<string> stash, string key, EquipSlot slot, ItemDatabase database)
        {
            if (!Fits(slot, ItemKey.Def(database, key)) || !stash.Remove(key)) return false;
            string previous = loadout.Get(slot);
            if (!string.IsNullOrEmpty(previous)) stash.Add(previous);
            loadout.Set(slot, key);
            return true;
        }

        public static bool Unequip(Loadout loadout, List<string> stash, EquipSlot slot)
        {
            string key = loadout.Get(slot);
            if (string.IsNullOrEmpty(key)) return false;
            stash.Add(key);
            loadout.Set(slot, null);
            return true;
        }

        public static bool Pack(Loadout loadout, List<string> stash, string key, ItemDatabase database, GameBalance tuning)
        {
            if (loadout.items.Count >= Capacity(loadout, database, tuning) || !stash.Remove(key)) return false;
            loadout.items.Add(key);
            return true;
        }

        public static bool Move(List<string> from, List<string> to, string key, int capacity)
        {
            if (to.Count >= capacity || !from.Remove(key)) return false;
            to.Add(key);
            return true;
        }

        // Free basic kit (GDD 11.3): Varn P9, 3 x 9 mm FMJ magazines, 2 bandages, scanner.
        // GDD 11.3: three magazines in total. The P9 starts with one loaded, so two are spares,
        // which with the bandages fills the four pockets exactly.
        public static Loadout BasicKit() => new Loadout
        {
            primary = "wpn.varn_p9",
            scanner = "tool.scanner",
            items = new List<string> { "mag.9mm.fmj", "mag.9mm.fmj", "med.bandage", "med.bandage" }
        };

        public static IEnumerable<(string Key, int Count)> Group(IEnumerable<string> keys) =>
            keys.GroupBy(key => key).Select(group => (group.Key, group.Count()));
    }
}
