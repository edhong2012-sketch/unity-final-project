using System.Collections.Generic;
using System.Linq;
using LowSignal.Core;
using UnityEngine;

namespace LowSignal
{
    internal sealed class RaidSupplies
    {
        internal sealed class Source
        {
            public readonly string Name;
            public readonly Transform Point;
            public readonly RaidEnemy Guard;
            public readonly List<string> Items = new();

            public Source(string name, Transform point, RaidEnemy guard, IEnumerable<string> items)
            {
                Name = name;
                Point = point;
                Guard = guard;
                Restock(items);
            }

            public void Restock(IEnumerable<string> items)
            {
                Items.Clear();
                Items.AddRange(items);
            }
        }

        readonly List<Source> sources = new();
        readonly Material material;
        Source target;
        float heldFor;

        // Runtime primitives get the pipeline default material, which Web builds strip.
        // Callers pass a scene material so the cases render.
        readonly IRandom random;
        readonly ItemDatabase database;

        // Runtime primitives get the pipeline default material, which Web builds strip.
        // Callers pass a scene material so the cases render.
        public RaidSupplies(Transform encounter, RaidEnemy[] guards, Material sceneMaterial, IRandom rng)
        {
            material = sceneMaterial;
            random = rng;
            database = ItemDatabase.Instance;
            var zones = encounter.parent.Find("Room zones");
            var anchors = encounter.parent.Find("Route markers/Room navigation anchors");
            if (anchors)
                foreach (Transform anchor in anchors)
                    Add(anchor, RoomTable(anchor.name));
            foreach (var guard in guards)
                sources.Add(new Source("Search body", guard.transform, guard, BodyLoot(guard)));
        }

        // Room type from the room name (GDD T20: pharmacy -> meds, security -> ammo/armor, lab -> rare).
        static string RoomTable(string room) => room switch
        {
            "Emergency" or "Pharmacy" or "Nurses Station" or "Patient Ward" or "Isolation Ward" or "Rehabilitation" or "Staff Supplies" => "room.medical",
            "Security" => "room.security",
            "Director" or "Records" or "Reception" or "Staff Room" => "room.office",
            "Specimen Lab" or "Cold Storage" or "Lab Control" or "Operating Theatre" or "Observation" or "Decontamination" => "room.lab",
            "Loading Dock" or "Service Entrance" => "room.dock",
            _ => "room.ward"
        };

        // What a guard carries is what you can loot (GDD 8.2): its gun plus a table roll.
        List<string> BodyLoot(RaidEnemy guard)
        {
            var loot = Roll(guard.LootTable);
            if (!string.IsNullOrEmpty(guard.WeaponId)) loot.Insert(0, guard.WeaponId);
            return loot;
        }

        List<string> Roll(string table) => database?.Table(table)?.Roll(random) ?? new List<string>();

        void Add(Transform anchor, string table)
        {
            string label = table switch
            {
                "room.medical" => "Medical case",
                "room.security" => "Ammo locker",
                "room.office" => "Desk drawer",
                "room.lab" => "Specimen cabinet",
                "room.dock" => "Parts crate",
                _ => "Bedside cabinet"
            };
            var container = GameObject.CreatePrimitive(PrimitiveType.Cube);
            container.name = label;
            container.transform.SetParent(anchor, false);
            container.transform.localPosition = new Vector3(.6f, .33f, -.55f);
            container.transform.localScale = new Vector3(.72f, .52f, .50f);
            var renderer = container.GetComponent<Renderer>();
            renderer.allowOcclusionWhenDynamic = false;
            if (material) renderer.sharedMaterial = material;
            var tint = new MaterialPropertyBlock();
            tint.SetColor("_BaseColor", label == "Medical case" ? new Color(.45f, .16f, .15f) : new Color(.22f, .27f, .22f));
            renderer.SetPropertyBlock(tint);
            sources.Add(new Source(label, container.transform, null, Roll(table)));
        }

        public void AddBody(RaidEnemy enemy) => sources.Add(new Source("Search body", enemy.transform, enemy, BodyLoot(enemy)));

        public void RestockGuards()
        {
            foreach (var source in sources)
                if (source.Guard) source.Restock(BodyLoot(source.Guard));
        }

        public Source Search(FpsPrototype player, bool held, float dt, out string prompt)
        {
            Source nearest = null;
            float range = player.balance.hospitalInteractRange;
            float distance = range * range;
            Vector3 eye = player.eye.position;
            foreach (var source in sources)
            {
                if (source.Guard && !source.Guard.IsDown) continue;
                Vector3 point = source.Point.position + (source.Guard ? Vector3.up * .25f : Vector3.zero);
                Vector3 delta = point - eye;
                if (delta.sqrMagnitude > distance || Vector3.Dot(delta.normalized, player.eye.forward) < .65f) continue;
                if (Physics.Raycast(eye, delta.normalized, out var obstruction, delta.magnitude,
                    ~(1 << player.gameObject.layer), QueryTriggerInteraction.Ignore) &&
                    !obstruction.transform.IsChildOf(source.Point)) continue;
                distance = delta.sqrMagnitude;
                nearest = source;
            }

            if (target != nearest || !held) heldFor = 0;
            target = nearest;
            prompt = target == null ? null : $"Hold F   {(target.Guard ? target.Name : "Search " + target.Name)}";
            if (target == null || !held) return null;
            heldFor += dt;
            if (heldFor < player.balance.lootSearchSeconds) return null;
            heldFor = 0;
            return target;
        }
    }
}
