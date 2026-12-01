using System.Collections.Generic;
using System.Linq;
using LowSignal.Core;
using NUnit.Framework;
using UnityEngine;

namespace LowSignal.Tests
{
    public sealed class InventoryTests
    {
        sealed class FixedRandom : IRandom { public float Value() => 0; }

        GameBalance tuning;
        ItemDatabase database;
        readonly List<Object> created = new();

        T Def<T>(string id, float weight = 1, int value = 1000) where T : ItemDef
        {
            var def = ScriptableObject.CreateInstance<T>();
            def.id = id;
            def.displayName = id;
            def.weightKg = weight;
            def.baseValue = value;
            database.items.Add(def);
            created.Add(def);
            return def;
        }

        [SetUp]
        public void Setup()
        {
            tuning = ScriptableObject.CreateInstance<GameBalance>();
            database = ScriptableObject.CreateInstance<ItemDatabase>();
            created.Add(tuning);
            created.Add(database);
            Def<FirearmDef>("wpn.varn_p9", .8f, 1800).weaponClass = WeaponClass.Pistol;
            Def<FirearmDef>("wpn.halden_k7", 2.6f, 6000).weaponClass = WeaponClass.Smg;
            Def<PartDef>("part.smg.suppressor", .3f, 2000);
            var rig = Def<ContainerDef>("rig.chest_4", .6f);
            rig.kind = ContainerKind.Rig;
            rig.slots = 4;
            var vest = Def<ArmorDef>("armor.vest.soft", 3);
            vest.slot = ArmorSlot.Vest;
            Def<MagazineDef>("mag.9mm.fmj", .35f, 150).freeKit = true;
            Def<ItemDef>("loot.gpu", .6f, 4500).category = ItemCategory.Valuable;
            Def<ItemDef>(RaidSettlement.SampleCase, 3, 0);
            Def<ItemDef>("furn.lamp", 0, 800).category = ItemCategory.Furniture;
        }

        [TearDown]
        public void Cleanup()
        {
            foreach (var item in created) Object.DestroyImmediate(item);
            created.Clear();
        }

        [Test]
        public void WeaponKeysCarryPartsAndWeight()
        {
            string key = ItemKey.Build("wpn.halden_k7", new[] { "part.smg.suppressor" });
            Assert.That(ItemKey.BaseId(key), Is.EqualTo("wpn.halden_k7"));
            Assert.That(ItemKey.Parts(key), Is.EqualTo(new[] { "part.smg.suppressor" }));
            Assert.That(ItemKey.Weight(database, key), Is.EqualTo(2.9f).Within(1e-4));
            Assert.That(ItemKey.Value(database, key), Is.EqualTo(8000));
        }

        [Test]
        public void BasicKitFitsThePockets()
        {
            var kit = InventoryRules.BasicKit();
            Assert.That(kit.items.Count, Is.LessThanOrEqualTo(InventoryRules.Capacity(kit, database, tuning)));
        }

        [Test]
        public void CapacityComesFromPocketsRigAndBackpack()
        {
            var loadout = new Loadout();
            Assert.That(InventoryRules.Capacity(loadout, database, tuning), Is.EqualTo(4));
            loadout.rig = "rig.chest_4";
            Assert.That(InventoryRules.Capacity(loadout, database, tuning), Is.EqualTo(8));
        }

        [Test]
        public void EquipSwapsPreviousItemBackToStash()
        {
            var loadout = new Loadout { primary = "wpn.varn_p9" };
            var stash = new List<string> { "wpn.halden_k7", "armor.vest.soft" };
            Assert.That(InventoryRules.Equip(loadout, stash, "wpn.halden_k7", EquipSlot.Primary, database), Is.True);
            Assert.That(stash, Does.Contain("wpn.varn_p9"));
            Assert.That(InventoryRules.Equip(loadout, stash, "armor.vest.soft", EquipSlot.Helmet, database), Is.False);
            Assert.That(InventoryRules.Equip(loadout, stash, "wpn.varn_p9", EquipSlot.Sidearm, database), Is.True);
        }

        [Test]
        public void PackingStopsAtCapacityAndKeepsItems()
        {
            var loadout = new Loadout();
            var stash = Enumerable.Repeat("mag.9mm.fmj", 6).ToList();
            for (int i = 0; i < 6; i++) InventoryRules.Pack(loadout, stash, "mag.9mm.fmj", database, tuning);
            Assert.That(loadout.items.Count, Is.EqualTo(4));
            Assert.That(stash.Count, Is.EqualTo(2));
        }

        [Test]
        public void ExtractionKeepsGearAndPaysMissionOnce()
        {
            var profile = new ProfileData { credits = 0 };
            var carried = new Loadout { primary = "wpn.varn_p9", items = { "loot.gpu", RaidSettlement.SampleCase } };
            int earned = RaidSettlement.Apply(profile, carried, HospitalResult.Extracted, RaidMode.Mission, 0, tuning, database, new FixedRandom());
            Assert.That(earned, Is.EqualTo(10000));
            Assert.That(profile.loadout.primary, Is.EqualTo("wpn.varn_p9"));
            Assert.That(profile.stash, Is.EqualTo(new[] { "loot.gpu" }));
            Assert.That(RaidSettlement.Apply(profile, carried, HospitalResult.Extracted, RaidMode.Mission, 0, tuning, database, new FixedRandom()), Is.EqualTo(4000));
        }

        [Test]
        public void KiaLosesEverything()
        {
            var profile = new ProfileData { credits = 500, loadout = new Loadout { primary = "wpn.varn_p9" } };
            var carried = new Loadout { primary = "wpn.varn_p9", items = { "loot.gpu" } };
            RaidSettlement.Apply(profile, carried, HospitalResult.Killed, RaidMode.Mission, 0, tuning, database, new FixedRandom());
            Assert.That(profile.loadout.Empty, Is.True);
            Assert.That(profile.stash, Is.Empty);
            Assert.That(profile.credits, Is.EqualTo(500));
        }

        [Test]
        public void SurvivalPaysPerWaveAndMilestones()
        {
            Assert.That(RaidSettlement.SurvivalReward(tuning, 3), Is.EqualTo(6000));
            var drops = RaidSettlement.Milestones(tuning, 10, new FixedRandom(), database).ToList();
            Assert.That(drops.Count, Is.EqualTo(4));
            Assert.That(drops, Does.Contain("furn.lamp"));
        }

        [Test]
        public void SellPriceIsHalfExceptValuablesAndFreeKit()
        {
            Assert.That(RaidSettlement.SellPrice(database, "wpn.halden_k7", tuning), Is.EqualTo(3000));
            Assert.That(RaidSettlement.SellPrice(database, "loot.gpu", tuning), Is.EqualTo(4500));
            Assert.That(RaidSettlement.SellPrice(database, "mag.9mm.fmj", tuning), Is.EqualTo(0));
        }

        [Test]
        public void OldProfilesMigrateToIdsAndBasicKit()
        {
            var profile = new ProfileData { schema = 1, stash = new List<string> { "Carbine", "Ammunition" }, loadout = null };
            profile.Migrate(tuning);
            Assert.That(profile.stash, Is.EqualTo(new[] { "wpn.halden_k7", "mag.9mm.fmj" }));
            Assert.That(profile.loadout.primary, Is.EqualTo("wpn.varn_p9"));
            Assert.That(profile.schema, Is.EqualTo(ProfileData.CurrentSchema));
        }
    }
}
