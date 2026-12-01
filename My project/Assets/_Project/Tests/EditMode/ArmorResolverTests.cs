using LowSignal.Core;
using NUnit.Framework;
using UnityEngine;

namespace LowSignal.Tests
{
    public sealed class ArmorResolverTests
    {
        sealed class FixedRandom : IRandom
        {
            readonly float value;
            public FixedRandom(float value) => this.value = value;
            public float Value() => value;
        }

        GameBalance tuning;

        [SetUp]
        public void Setup() => tuning = ScriptableObject.CreateInstance<GameBalance>();

        [TearDown]
        public void Cleanup() => Object.DestroyImmediate(tuning);

        [Test]
        public void PenetrationChanceFollowsFormula()
        {
            var vest = new ArmorPiece("vest", ArmorSlot.Vest, 3, 100);
            // (35 - 30 + 10) / 20 = 0.75 at full durability.
            Assert.That(ArmorResolver.PenetrationChance(35, vest, tuning), Is.EqualTo(.75f).Within(1e-4));
            vest.durability = 25;
            Assert.That(ArmorResolver.PenetrationChance(35, vest, tuning), Is.EqualTo(.375f).Within(1e-4));
            Assert.That(ArmorResolver.PenetrationChance(5, vest, tuning), Is.EqualTo(0));
        }

        [Test]
        public void PenetratedHitReducesDamageAndWearsHalf()
        {
            var vest = new ArmorPiece("vest", ArmorSlot.Vest, 2, 100);
            var result = ArmorResolver.Resolve(40, 35, vest, new FixedRandom(0), tuning);
            Assert.That(result.Penetrated, Is.True);
            Assert.That(result.Damage, Is.EqualTo(40 * (1 - .16f)).Within(1e-4));
            Assert.That(vest.durability, Is.EqualTo(80));
        }

        [Test]
        public void BlockedHitIsBluntAndWearsFull()
        {
            var helmet = new ArmorPiece("helmet", ArmorSlot.Helmet, 4, 50);
            var result = ArmorResolver.Resolve(30, 15, helmet, new FixedRandom(.99f), tuning);
            Assert.That(result.Blunt, Is.True);
            Assert.That(result.Damage, Is.EqualTo(7.5f).Within(1e-4));
            Assert.That(helmet.durability, Is.EqualTo(20));
        }

        [Test]
        public void BrokenArmorGivesNoProtection()
        {
            var vest = new ArmorPiece("vest", ArmorSlot.Vest, 4, 100) { durability = 0 };
            var result = ArmorResolver.Resolve(30, 0, vest, new FixedRandom(.99f), tuning);
            Assert.That(result.Penetrated, Is.True);
            Assert.That(result.Damage, Is.EqualTo(30));
        }

        [Test]
        public void CoverageMatchesSlots()
        {
            var helmet = new ArmorPiece("h", ArmorSlot.Helmet, 2, 50);
            Assert.That(helmet.Covers(BodyRegion.Face, true), Is.True);
            Assert.That(helmet.Covers(BodyRegion.Face, false), Is.False);
            Assert.That(helmet.Covers(BodyRegion.LeftEar, false), Is.True);
            var vest = new ArmorPiece("v", ArmorSlot.Vest, 2, 50);
            Assert.That(vest.Covers(BodyRegion.Torso, false), Is.True);
            Assert.That(vest.Covers(BodyRegion.Abdomen, false), Is.False);
            Assert.That(new ArmorPiece("f", ArmorSlot.Vest, 2, 50, true).Covers(BodyRegion.LowerBack, false), Is.True);
        }

        [Test]
        public void DestroyedLegBlocksSprintAndDestroyedArmSlowsReload()
        {
            var body = new BodyCondition(tuning);
            Assert.That(body.CanSprint, Is.True);
            body.Hit(BodyRegion.LeftLeg, 100);
            Assert.That(body.CanSprint, Is.False);
            body.Hit(BodyRegion.RightForearm, 100);
            Assert.That(body.ReloadMultiplier, Is.EqualTo(1.4f));
        }

        [Test]
        public void BluntHitDoesNotBleed()
        {
            var body = new BodyCondition(tuning);
            body.Hit(BodyRegion.Torso, 10, false);
            Assert.That(body.Bleeding, Is.False);
            Assert.That(body.Hp(BodyRegion.Torso), Is.EqualTo(70));
        }
    }
}
