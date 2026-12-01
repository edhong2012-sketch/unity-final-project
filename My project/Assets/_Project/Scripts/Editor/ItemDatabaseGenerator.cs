using System;
using System.Collections.Generic;
using System.Linq;
using LowSignal.Core;
using UnityEditor;
using UnityEngine;

namespace LowSignal.Editor
{
    // Writes every item definition from the tables below (GDD 6, 7, 5.5, 11, 14).
    // Edit values here and regenerate; assets keep their GUIDs when they already exist.
    public static class ItemDatabaseGenerator
    {
        const string Folder = "Assets/_Project/Data/Items";
        const string DatabasePath = "Assets/_Project/Resources/ItemDatabase.asset";
        static readonly WeaponClass[] Pistol = { WeaponClass.Pistol }, Smg = { WeaponClass.Smg }, Shotgun = { WeaponClass.Shotgun },
            Long = { WeaponClass.Smg, WeaponClass.Shotgun }, Any = { WeaponClass.Pistol, WeaponClass.Smg, WeaponClass.Shotgun };

        static List<ItemDef> made;

        [MenuItem("Tools/Items/Generate Item Database")]
        public static void Generate()
        {
            made = new List<ItemDef>();
            Firearms();
            Parts();
            Magazines();
            Gear();
            Medical();
            Grenades();
            Misc();

            var database = AssetDatabase.LoadAssetAtPath<ItemDatabase>(DatabasePath);
            if (!database)
            {
                EnsureFolder("Assets/_Project/Resources");
                database = ScriptableObject.CreateInstance<ItemDatabase>();
                AssetDatabase.CreateAsset(database, DatabasePath);
            }
            database.items = made.OrderBy(item => item.category).ThenBy(item => item.id).ToList();
            database.lootTables = LootTables();
            EditorUtility.SetDirty(database);
            AssetDatabase.SaveAssets();
            Validate();
        }

        [MenuItem("Tools/Validate/All")]
        public static void ValidateAll()
        {
            ProjectBootstrap.Validate();
            Validate();
            Debug.Log("Validate All passed: foundation and item database. Run Validate Hospital with Hospital.unity open.");
        }

        [MenuItem("Tools/Items/Validate Item Database")]
        public static void Validate()
        {
            var database = AssetDatabase.LoadAssetAtPath<ItemDatabase>(DatabasePath);
            if (!database) throw new InvalidOperationException("Missing " + DatabasePath + ". Run Tools > Items > Generate Item Database.");
            var errors = new List<string>();
            var ids = new HashSet<string>();
            foreach (var item in database.items)
            {
                if (!item) { errors.Add("null entry"); continue; }
                if (string.IsNullOrWhiteSpace(item.id)) errors.Add(item.name + " has no id");
                else if (!ids.Add(item.id)) errors.Add("duplicate id " + item.id);
                if (string.IsNullOrWhiteSpace(item.displayName)) errors.Add(item.id + " has no name");
                if (item.baseValue < 0 || item.weightKg < 0) errors.Add(item.id + " has a negative value or weight");
                if (item is FirearmDef gun && (gun.stats.capacity < 1 || gun.stats.rpm <= 0 || gun.stats.damage <= 0))
                    errors.Add(gun.id + " has invalid stats");
                if (item is PartDef part && (part.fits == null || part.fits.Length == 0)) errors.Add(part.id + " fits nothing");
            }
            var calibres = database.All<FirearmDef>().Select(gun => gun.calibre).ToHashSet();
            foreach (var gun in database.All<FirearmDef>())
                if (!database.All<MagazineDef>().Any(mag => mag.calibre == gun.calibre)) errors.Add(gun.id + " has no magazine");
            foreach (var mag in database.All<MagazineDef>())
                if (!calibres.Contains(mag.calibre)) errors.Add(mag.id + " fits no gun");
            foreach (var table in database.lootTables)
                foreach (var entry in table.entries)
                    if (!ids.Contains(entry.itemId)) errors.Add($"loot table {table.id} names unknown item {entry.itemId}");
            foreach (var old in new[] { "Bandage", "Medkit", "SurgicalKit", "Ammunition", "WeaponPart", "Carbine", "Grenade" })
                if (!ids.Contains(ItemDatabase.Migrate(old))) errors.Add("migration target missing for " + old);
            if (errors.Count > 0) throw new InvalidOperationException("Item database invalid: " + string.Join("; ", errors));
            Debug.Log($"Item database validated: {database.items.Count} items, {database.All<FirearmDef>().Count()} guns, {database.All<PartDef>().Count()} parts.");
        }

        static void Firearms()
        {
            Gun("wpn.varn_p9", "Varn P9", "Light, accurate 9 mm pistol.", WeaponClass.Pistol, "9mm", 1800, true,
                S(28, 380, 15, 1.6f, 2.1f, .18f, 2.0f, .10f, .9f, .25f, 10, 1, 20, 60, .55f, 35, .8f));
            Gun("wpn.corvus_45", "Corvus .45", "Heavy .45 pistol with a strong kick.", WeaponClass.Pistol, ".45", 2400, false,
                S(38, 330, 8, 1.7f, 2.2f, .20f, 2.4f, .12f, 1.5f, .4f, 8, 1.05f, 20, 60, .55f, 40, 1.0f));
            Gun("wpn.halden_k7", "Halden K7", "Fast 9 mm SMG with low recoil.", WeaponClass.Smg, "9mm", 6000, false,
                S(24, 800, 30, 2.2f, 2.8f, .22f, 2.5f, .08f, 1.1f, .3f, 9, 1, 30, 100, .5f, 45, 2.6f, automatic: true));
            Gun("wpn.ossian_r45", "Ossian R45", "Hard-hitting .45 SMG.", WeaponClass.Smg, ".45", 7500, false,
                S(32, 600, 25, 2.4f, 3.0f, .25f, 2.8f, .10f, 1.6f, .45f, 8, 1.05f, 30, 100, .5f, 50, 3.0f, automatic: true));
            Gun("wpn.mercer_12p", "Mercer 12P", "Pump shotgun, loaded shell by shell.", WeaponClass.Shotgun, "12ga", 4500, false,
                S(12, 70, 6, .5f, .5f, .30f, 3.5f, .9f, 3.5f, .8f, 6, 1.1f, 15, 40, .4f, 60, 3.4f, pellets: 9, shells: true));
            Gun("wpn.brask_a12", "Brask A12", "Magazine-fed semi-automatic shotgun.", WeaponClass.Shotgun, "12ga", 6500, false,
                S(12, 240, 8, 2.6f, 3.2f, .30f, 3.5f, 1.0f, 3.2f, .9f, 6, 1.15f, 15, 40, .4f, 60, 3.8f, pellets: 9));
        }

        static WeaponStats S(float damage, float rpm, float capacity, float reload, float emptyReload, float ads, float hip, float adsSpread,
            float recoil, float side, float recovery, float sway, float range, float maxRange, float far, float loud, float weight,
            bool automatic = false, int pellets = 1, bool shells = false) => new WeaponStats
        {
            damage = damage, rpm = rpm, capacity = capacity, reload = reload, emptyReload = emptyReload, adsTime = ads,
            hipSpread = hip, adsSpread = adsSpread, recoil = recoil, recoilSide = side, recovery = recovery, sway = sway,
            range = range, maxRange = maxRange, farDamage = far, loudness = loud, weightKg = weight,
            automatic = automatic, pellets = pellets, shellByShell = shells
        };

        static void Gun(string id, string name, string text, WeaponClass type, string calibre, int value, bool free, WeaponStats stats)
        {
            var gun = Make<FirearmDef>(id, name, text, ItemCategory.Weapon, stats.weightKg, value);
            gun.weaponClass = type;
            gun.calibre = calibre;
            gun.stats = stats;
            gun.freeKit = free;
        }

        static void Parts()
        {
            Part("part.pistol.barrel_short", "Pistol short barrel", PartSlot.Barrel, Pistol, 300, M(WeaponStat.AdsTime, .9f), M(WeaponStat.Range, .85f), M(WeaponStat.HipSpread, .9f));
            Part("part.pistol.barrel_long", "Pistol long barrel", PartSlot.Barrel, Pistol, 500, M(WeaponStat.Range, 1.25f), M(WeaponStat.AdsSpread, .85f), M(WeaponStat.AdsTime, 1.08f));
            Part("part.smg.barrel_short", "SMG short barrel", PartSlot.Barrel, Smg, 600, M(WeaponStat.AdsTime, .88f), M(WeaponStat.Range, .85f), M(WeaponStat.Loudness, 1.05f));
            Part("part.smg.barrel_long", "SMG long barrel", PartSlot.Barrel, Smg, 900, M(WeaponStat.Range, 1.3f), M(WeaponStat.AdsSpread, .8f), M(WeaponStat.AdsTime, 1.1f));
            Part("part.shotgun.barrel_short", "Shotgun short barrel", PartSlot.Barrel, Shotgun, 700, M(WeaponStat.AdsTime, .85f), M(WeaponStat.HipSpread, 1.15f), M(WeaponStat.Range, .8f));
            Part("part.shotgun.barrel_long", "Shotgun long barrel", PartSlot.Barrel, Shotgun, 900, M(WeaponStat.AdsSpread, .75f), M(WeaponStat.Range, 1.3f), M(WeaponStat.AdsTime, 1.12f));
            Part("part.smg.stock_folding", "Folding stock", PartSlot.Stock, Smg, 700, M(WeaponStat.Recoil, .85f), M(WeaponStat.Sway, .9f), A(WeaponStat.Weight, .2f));
            Part("part.smg.stock_full", "Full stock", PartSlot.Stock, Smg, 1200, M(WeaponStat.Recoil, .7f), M(WeaponStat.Sway, .75f), M(WeaponStat.AdsTime, 1.1f), A(WeaponStat.Weight, .5f));
            Part("part.shotgun.stock_full", "Shotgun full stock", PartSlot.Stock, Shotgun, 1100, M(WeaponStat.Recoil, .75f), M(WeaponStat.Sway, .8f), A(WeaponStat.Weight, .5f));
            Part("part.pistol.mag_extended", "Pistol extended magazine", PartSlot.Magazine, Pistol, 500, M(WeaponStat.Capacity, 1.5f), M(WeaponStat.Reload, 1.1f), M(WeaponStat.AdsTime, 1.05f));
            Part("part.smg.mag_extended", "SMG extended magazine", PartSlot.Magazine, Smg, 900, M(WeaponStat.Capacity, 1.35f), M(WeaponStat.Reload, 1.1f), M(WeaponStat.AdsTime, 1.05f));
            Part("part.smg.mag_drum", "SMG drum magazine", PartSlot.Magazine, Smg, 2500, M(WeaponStat.Capacity, 2.0f), M(WeaponStat.Reload, 1.4f), M(WeaponStat.AdsTime, 1.15f), A(WeaponStat.Weight, .9f));
            Part("part.shotgun.tube_extension", "Tube extension", PartSlot.Magazine, Shotgun, 1000, A(WeaponStat.Capacity, 2), A(WeaponStat.Weight, .3f));
            Part("part.optic.reddot", "Red dot sight", PartSlot.Optic, Any, 1200, M(WeaponStat.AdsSpread, .8f), M(WeaponStat.AdsTime, 1.04f));
            Part("part.optic.holo", "Holographic sight", PartSlot.Optic, Long, 1600, M(WeaponStat.AdsSpread, .75f), M(WeaponStat.AdsTime, 1.06f));
            Part("part.pistol.suppressor", "Pistol suppressor", PartSlot.Muzzle, Pistol, 1400, M(WeaponStat.Loudness, .3f), M(WeaponStat.Range, .95f), A(WeaponStat.Weight, .2f));
            Part("part.smg.suppressor", "SMG suppressor", PartSlot.Muzzle, Smg, 2000, M(WeaponStat.Loudness, .3f), M(WeaponStat.Recoil, .95f), A(WeaponStat.Weight, .3f));
            Part("part.muzzle.compensator", "Compensator", PartSlot.Muzzle, Any, 800, M(WeaponStat.Recoil, .8f), M(WeaponStat.RecoilSide, .75f), M(WeaponStat.Loudness, 1.1f));
            Part("part.smg.grip_vertical", "Vertical grip", PartSlot.Underbarrel, Long, 600, M(WeaponStat.Recoil, .85f), A(WeaponStat.Weight, .1f));
            Part("part.smg.grip_angled", "Angled grip", PartSlot.Underbarrel, Long, 700, M(WeaponStat.AdsTime, .9f), M(WeaponStat.RecoilSide, .85f));
            var light = Part("part.tactical.flashlight", "Weapon flashlight", PartSlot.Underbarrel, Any, 500, A(WeaponStat.Weight, .1f));
            light.light = true;
            var laser = Part("part.tactical.laser", "Laser module", PartSlot.Underbarrel, Any, 900, M(WeaponStat.HipSpread, .7f));
            laser.laser = true;
        }

        static StatModifier M(WeaponStat stat, float value) => new() { stat = stat, multiply = true, value = value };
        static StatModifier A(WeaponStat stat, float value) => new() { stat = stat, multiply = false, value = value };

        static PartDef Part(string id, string name, PartSlot slot, WeaponClass[] fits, int value, params StatModifier[] modifiers)
        {
            var part = Make<PartDef>(id, name, slot + " part.", ItemCategory.Part, .2f, value);
            part.slot = slot;
            part.fits = fits;
            part.modifiers = modifiers;
            part.light = part.laser = false;
            return part;
        }

        static void Magazines()
        {
            Mag("mag.9mm.fmj", "9 mm magazine (FMJ)", "9mm", 15, 1, 1, 150, free: true);
            Mag("mag.9mm.ap", "9 mm magazine (AP)", "9mm", 35, .85f, .7f, 450);
            Mag("mag.9mm.hp", "9 mm magazine (HP)", "9mm", 5, 1.25f, 1.6f, 350);
            Mag("mag.45.fmj", ".45 magazine (FMJ)", ".45", 15, 1, 1, 200);
            Mag("mag.45.ap", ".45 magazine (AP)", ".45", 35, .85f, .7f, 550);
            Mag("mag.45.hp", ".45 magazine (HP)", ".45", 5, 1.25f, 1.6f, 400);
            var buck = Mag("shells.12.buck", "12 ga buckshot", "12ga", 5, 1, 1.2f, 250);
            buck.pellets = 9;
            buck.pelletDamage = 12;
            var slug = Mag("shells.12.slug", "12 ga slugs", "12ga", 25, 1, 1, 400);
            slug.pellets = 1;
            slug.pelletDamage = 70;
        }

        static MagazineDef Mag(string id, string name, string calibre, float pen, float damage, float bleed, int value, bool free = false)
        {
            var mag = Make<MagazineDef>(id, name, "A loaded magazine for " + calibre + " guns.", ItemCategory.Magazine, .35f, value);
            mag.calibre = calibre;
            mag.penetration = pen;
            mag.damageMultiplier = damage;
            mag.bleedMultiplier = bleed;
            mag.pellets = 1;
            mag.pelletDamage = 0;
            mag.freeKit = free;
            return mag;
        }

        static void Gear()
        {
            Armor("armor.helmet.bump", "Bump helmet", ArmorSlot.Helmet, 1, 30, false, 2000, 1.0f);
            Armor("armor.helmet.patrol", "Patrol helmet", ArmorSlot.Helmet, 2, 45, false, 3800, 1.3f);
            Armor("armor.helmet.ballistic", "Ballistic helmet", ArmorSlot.Helmet, 3, 60, false, 6000, 1.6f);
            Armor("armor.vest.soft", "Soft vest", ArmorSlot.Vest, 2, 50, false, 3000, 3.0f);
            Armor("armor.vest.plate", "Plate carrier", ArmorSlot.Vest, 3, 70, false, 6500, 6.0f);
            Armor("armor.vest.full", "Full vest", ArmorSlot.Vest, 3, 80, true, 9000, 8.0f);
            Armor("armor.vest.heavy", "Heavy full vest", ArmorSlot.Vest, 4, 100, true, 12000, 11.0f);
            Container("rig.chest_4", "Chest rig", ContainerKind.Rig, 4, 1000, .6f);
            Container("rig.tactical_6", "Tactical rig", ContainerKind.Rig, 6, 2200, .9f);
            Container("rig.assault_8", "Assault rig", ContainerKind.Rig, 8, 3800, 1.3f);
            Container("bag.daypack_8", "Daypack", ContainerKind.Backpack, 8, 1200, .8f);
            Container("bag.patrol_14", "Patrol pack", ContainerKind.Backpack, 14, 2500, 1.4f);
            Container("bag.raid_20", "Raid pack", ContainerKind.Backpack, 20, 4000, 2.0f);
        }

        static void Armor(string id, string name, ArmorSlot slot, int armorClass, float durability, bool full, int value, float weight)
        {
            var armor = Make<ArmorDef>(id, name, $"Class {armorClass} {slot.ToString().ToLowerInvariant()}.", ItemCategory.Armor, weight, value);
            armor.slot = slot;
            armor.armorClass = armorClass;
            armor.maxDurability = durability;
            armor.fullVest = full;
        }

        static void Container(string id, string name, ContainerKind kind, int slots, int value, float weight)
        {
            var container = Make<ContainerDef>(id, name, $"{slots} slots.", ItemCategory.Container, weight, value);
            container.kind = kind;
            container.slots = slots;
        }

        static void Medical()
        {
            Med("med.bandage", "Bandage", MedicalKind.Bandage, 3, 0, 100, "Stops one bleed.", true);
            Med("med.hemostatic", "Hemostatic pack", MedicalKind.Hemostatic, 5, 0, 450, "Stops every bleed on one region.");
            Med("med.splint", "Splint", MedicalKind.Splint, 5, 0, 400, "Fixes one fracture.");
            Med("med.medkit", "Field medkit", MedicalKind.Medkit, 2, 20, 900, "Restores region HP and stops its bleed.");
            Med("med.surgical", "Surgical kit", MedicalKind.Surgical, 8, 0, 1500, "Repairs a fracture or a destroyed region.");
            Med("med.painkillers", "Painkillers", MedicalKind.Painkillers, 2, 90, 300, "Hides pain and limb penalties for 90 s.");
            Med("med.hemostim", "Hemo-Stim", MedicalKind.HemoStim, 2, 30, 1200, "Stops all bleeding and regenerates HP for 30 s.");
        }

        static void Med(string id, string name, MedicalKind kind, float seconds, float amount, int value, string text, bool free = false)
        {
            var med = Make<MedicalDef>(id, name, text, ItemCategory.Medical, .15f, value);
            med.kind = kind;
            med.useSeconds = seconds;
            med.amount = amount;
            med.freeKit = free;
        }

        static void Grenades()
        {
            Grenade("gren.blast", "Blast grenade", GrenadeKind.Blast, 6, 16, 0, 500);
            Grenade("gren.shrapnel", "Shrapnel grenade", GrenadeKind.Shrapnel, 8, 18, 80, 700);
            Grenade("gren.flash", "Flashbang", GrenadeKind.Flash, 10, 0, 0, 400);
        }

        static void Grenade(string id, string name, GrenadeKind kind, float radius, float damage, int fragments, int value)
        {
            var grenade = Make<GrenadeDef>(id, name, kind + " grenade.", ItemCategory.Grenade, .5f, value);
            grenade.kind = kind;
            grenade.radius = radius;
            grenade.damage = damage;
            grenade.fragments = fragments;
            grenade.fuse = 3.5f;
        }

        static void Misc()
        {
            Make<ItemDef>("tool.scanner", "Diagnostic Scanner", "Shows each body region's condition.", ItemCategory.Scanner, .4f, 250).freeKit = true;
            Make<ItemDef>("key.lab_keycard", "Lab keycard", "Opens the maintenance access to the basement lab.", ItemCategory.Key, .05f, 0);
            Make<ItemDef>("mission.sample_case", "Sample case", "The Clean Room objective.", ItemCategory.Mission, 3f, 0);
            foreach (var (id, name, value, weight) in new[]
            {
                ("loot.gpu", "Graphics card", 4500, .6f), ("loot.tablet", "Field tablet", 2200, .5f), ("loot.drive", "Encrypted drive", 3000, .05f),
                ("loot.documents", "Halvorsen documents", 2500, .3f), ("loot.vials", "Experimental vials", 3500, .3f), ("loot.morphine", "Morphine ampoules", 1800, .1f),
                ("loot.watch", "Gold watch", 2800, .1f), ("loot.radio", "Handheld radio", 1200, .6f), ("loot.tissue", "Mutagenic tissue", 6000, .8f),
                ("loot.keyring", "Staff key ring", 600, .1f)
            })
                Make<ItemDef>(id, name, "Sell it in Storage.", ItemCategory.Valuable, weight, value);
            foreach (var (id, name, value) in new[]
            {
                ("furn.lamp", "Desk lamp", 800), ("furn.armchair", "Armchair", 2500), ("furn.rug", "Worn rug", 1200), ("furn.plant", "Potted fern", 600),
                ("furn.clock", "Wall clock", 900), ("furn.poster", "Clinic poster", 400), ("furn.shelf", "Steel shelf", 1500), ("furn.tv", "CRT television", 3000)
            })
                Make<ItemDef>(id, name, "Furniture for the apartment. Stored for now.", ItemCategory.Furniture, 0, value);
        }

        // Loot by room type and enemy archetype (GDD 8.2, T20). Weights are relative.
        static List<LootTable> LootTables() => new List<LootTable>
        {
            Table("room.medical", 1, 3, ("med.bandage", 4, 1, 2), ("med.medkit", 2, 1, 1), ("med.splint", 2, 1, 1), ("med.hemostatic", 2, 1, 1), ("med.painkillers", 2, 1, 1), ("med.surgical", .6f, 1, 1), ("loot.morphine", 1, 1, 1)),
            Table("room.security", 1, 3, ("mag.9mm.fmj", 4, 1, 2), ("mag.45.fmj", 2, 1, 1), ("mag.9mm.ap", 1, 1, 1), ("shells.12.buck", 2, 1, 1), ("armor.vest.soft", .8f, 1, 1), ("armor.helmet.patrol", .6f, 1, 1), ("gren.flash", 1, 1, 1), ("gren.blast", .8f, 1, 1), ("loot.radio", 1, 1, 1)),
            Table("room.office", 1, 2, ("loot.documents", 3, 1, 1), ("loot.drive", 1.5f, 1, 1), ("loot.tablet", 1.5f, 1, 1), ("loot.watch", 1, 1, 1), ("loot.keyring", 2, 1, 1), ("med.painkillers", 1, 1, 1)),
            Table("room.ward", 1, 2, ("med.bandage", 3, 1, 2), ("loot.morphine", 1, 1, 1), ("mag.9mm.fmj", 1, 1, 1), ("loot.radio", 1, 1, 1), ("furn.clock", .3f, 1, 1)),
            Table("room.lab", 1, 3, ("loot.vials", 3, 1, 2), ("loot.tissue", 1, 1, 1), ("med.hemostim", 1.5f, 1, 1), ("med.surgical", 1, 1, 1), ("mag.9mm.ap", 1, 1, 1), ("mag.45.ap", 1, 1, 1), ("gren.shrapnel", 1, 1, 1)),
            Table("room.dock", 1, 2, ("part.smg.grip_vertical", 1, 1, 1), ("part.optic.reddot", 1, 1, 1), ("part.tactical.flashlight", 1.5f, 1, 1), ("part.muzzle.compensator", 1, 1, 1), ("loot.gpu", 1, 1, 1), ("shells.12.slug", 1, 1, 1)),
            Table("enemy.guard", 1, 2, ("mag.9mm.fmj", 4, 1, 2), ("med.bandage", 3, 1, 1), ("loot.radio", 1, 1, 1), ("gren.blast", .4f, 1, 1)),
            Table("enemy.officer", 2, 3, ("mag.45.fmj", 3, 1, 2), ("shells.12.buck", 2, 1, 1), ("med.medkit", 1.5f, 1, 1), ("gren.flash", 1, 1, 1), ("armor.helmet.patrol", .5f, 1, 1)),
            Table("enemy.technician", 1, 2, ("loot.vials", 2, 1, 1), ("loot.documents", 2, 1, 1), ("med.hemostim", 1, 1, 1), ("loot.drive", 1, 1, 1)),
            Table("enemy.creature", 1, 1, ("loot.tissue", 5, 1, 1), ("med.hemostim", 1, 1, 1))
        };

        static LootTable Table(string id, int min, int max, params (string Item, float Weight, int Min, int Max)[] entries)
        {
            EnsureFolder("Assets/_Project/Data/Loot");
            string path = "Assets/_Project/Data/Loot/" + id + ".asset";
            var table = AssetDatabase.LoadAssetAtPath<LootTable>(path);
            if (!table)
            {
                table = ScriptableObject.CreateInstance<LootTable>();
                AssetDatabase.CreateAsset(table, path);
            }
            table.id = id;
            table.rollsMin = min;
            table.rollsMax = max;
            table.entries = entries.Select(entry => new LootEntry { itemId = entry.Item, weight = entry.Weight, min = entry.Min, max = entry.Max }).ToArray();
            EditorUtility.SetDirty(table);
            return table;
        }

        static T Make<T>(string id, string name, string text, ItemCategory category, float weight, int value) where T : ItemDef
        {
            string folder = Folder + "/" + category;
            EnsureFolder(folder);
            string path = folder + "/" + id + ".asset";
            var item = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!item)
            {
                item = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(item, path);
            }
            item.id = id;
            item.displayName = name;
            item.description = text;
            item.category = category;
            item.weightKg = weight;
            item.baseValue = value;
            item.freeKit = false;
            EditorUtility.SetDirty(item);
            made.Add(item);
            return item;
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
        }
    }
}
