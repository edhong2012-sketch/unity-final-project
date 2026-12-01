using System.Collections.Generic;
using UnityEngine;

namespace LowSignal.Core
{
    // Every item definition by id. The asset lives in Resources so runtime code can load it.
    [CreateAssetMenu(menuName = "LOW SIGNAL/Items/Database")]
    public sealed class ItemDatabase : ScriptableObject
    {
        public const string ResourcePath = "ItemDatabase";
        public List<ItemDef> items = new();
        public List<LootTable> lootTables = new();
        Dictionary<string, ItemDef> byId;

        static ItemDatabase loaded;
        public static ItemDatabase Instance => loaded ? loaded : loaded = Resources.Load<ItemDatabase>(ResourcePath);

        public ItemDef Get(string id)
        {
            if (byId == null || byId.Count != items.Count)
            {
                byId = new Dictionary<string, ItemDef>();
                foreach (var item in items)
                    if (item && !string.IsNullOrEmpty(item.id)) byId[item.id] = item;
            }
            return id != null && byId.TryGetValue(id, out var def) ? def : null;
        }

        public T Get<T>(string id) where T : ItemDef => Get(id) as T;

        public LootTable Table(string id) => lootTables.Find(table => table && table.id == id);

        public IEnumerable<T> All<T>() where T : ItemDef
        {
            foreach (var item in items)
                if (item is T typed) yield return typed;
        }

        // Ids from the P03 prototype inventory, kept so old saves still load.
        public static string Migrate(string id) => id switch
        {
            "Bandage" => "med.bandage",
            "Medkit" => "med.medkit",
            "SurgicalKit" => "med.surgical",
            "Ammunition" => "mag.9mm.fmj",
            "WeaponPart" => "part.smg.grip_vertical",
            "Carbine" => "wpn.halden_k7",
            "Grenade" => "gren.blast",
            _ => id
        };
    }
}
