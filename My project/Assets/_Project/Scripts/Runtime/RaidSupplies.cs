using System.Collections.Generic;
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
            public readonly HospitalGuard Guard;
            public readonly List<string> Items = new();

            public Source(string name, Transform point, HospitalGuard guard, params RaidItem[] items)
            {
                Name = name;
                Point = point;
                Guard = guard;
                Restock(items);
            }

            public void Restock(params RaidItem[] items)
            {
                Items.Clear();
                foreach (var item in items) Items.Add(item.ToString());
            }
        }

        readonly List<Source> sources = new();
        readonly Material material;
        Source target;
        float heldFor;

        // Runtime primitives get the pipeline default material, which Web builds strip.
        // Callers pass a scene material so the cases render.
        public RaidSupplies(Transform encounter, HospitalGuard[] guards, Material sceneMaterial)
        {
            material = sceneMaterial;
            var roomRoot = encounter.parent.Find("Route markers/Room navigation anchors");
            Add(roomRoot, "Reception", "Desk drawer", RaidItem.Bandage);
            Add(roomRoot, "Emergency", "Medical case", RaidItem.Medkit, RaidItem.Bandage);
            Add(roomRoot, "Staff Supplies", "Supply case", RaidItem.SurgicalKit);
            Add(roomRoot, "Security", "Ammo case", RaidItem.Ammunition, RaidItem.Ammunition);
            Add(roomRoot, "Records", "Weapon parts case", RaidItem.WeaponPart);
            Add(roomRoot, "Loading Dock", "Weapon case", RaidItem.Carbine, RaidItem.Grenade);
            foreach (var guard in guards)
                sources.Add(new Source("Search body", guard.transform, guard, RaidItem.Ammunition, RaidItem.Bandage));
        }

        void Add(Transform rooms, string room, string label, params RaidItem[] items)
        {
            var anchor = rooms ? rooms.Find(room) : null;
            if (!anchor) return;
            var container = GameObject.CreatePrimitive(PrimitiveType.Cube);
            container.name = label;
            container.transform.SetParent(anchor, false);
            container.transform.localPosition = new Vector3(.6f, .33f, -.55f);
            container.transform.localScale = new Vector3(.72f, .52f, .50f);
            var renderer = container.GetComponent<Renderer>();
            if (material) renderer.sharedMaterial = material;
            var tint = new MaterialPropertyBlock();
            tint.SetColor("_BaseColor", label == "Medical case" ? new Color(.45f, .16f, .15f) : new Color(.22f, .27f, .22f));
            renderer.SetPropertyBlock(tint);
            sources.Add(new Source(label, container.transform, null, items));
        }

        public void RestockGuards()
        {
            foreach (var source in sources)
                if (source.Guard) source.Restock(RaidItem.Ammunition, RaidItem.Bandage);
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
