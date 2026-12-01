using System;
using System.Collections.Generic;
using System.Linq;

namespace LowSignal.Core
{
    // Inventories hold plain strings. A weapon with parts is "wpn.id|part.a|part.b";
    // everything else is just its item id.
    public static class ItemKey
    {
        public static string BaseId(string key) => string.IsNullOrEmpty(key) ? key : key.Split('|')[0];

        public static string[] Parts(string key) =>
            string.IsNullOrEmpty(key) ? Array.Empty<string>() : key.Split('|').Skip(1).ToArray();

        public static string Build(string baseId, IEnumerable<string> parts)
        {
            var list = parts?.Where(part => !string.IsNullOrEmpty(part)).OrderBy(part => part).ToArray() ?? Array.Empty<string>();
            return list.Length == 0 ? baseId : baseId + "|" + string.Join("|", list);
        }

        public static ItemDef Def(ItemDatabase database, string key) => database ? database.Get(BaseId(key)) : null;

        public static string Label(ItemDatabase database, string key)
        {
            var def = Def(database, key);
            string name = def ? def.displayName : BaseId(key);
            int parts = Parts(key).Length;
            return parts > 0 ? $"{name} (+{parts})" : name;
        }

        public static float Weight(ItemDatabase database, string key)
        {
            float weight = Def(database, key)?.weightKg ?? 0;
            foreach (string part in Parts(key)) weight += database.Get(part)?.weightKg ?? 0;
            return weight;
        }

        public static int Value(ItemDatabase database, string key)
        {
            var def = Def(database, key);
            int value = def ? def.baseValue : 0;
            foreach (string part in Parts(key)) value += database.Get(part)?.baseValue ?? 0;
            return value;
        }

        public static string Migrate(string key) =>
            string.IsNullOrEmpty(key) ? key : ItemDatabase.Migrate(BaseId(key)) + key.Substring(BaseId(key).Length);
    }
}
