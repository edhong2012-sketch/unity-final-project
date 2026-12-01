using LowSignal.Core;
using NUnit.Framework;
using UnityEngine;

namespace LowSignal.Tests
{
    public sealed class BodyConditionTests
    {
        GameBalance tuning;
        BodyCondition body;

        [SetUp]
        public void Setup()
        {
            tuning = ScriptableObject.CreateInstance<GameBalance>();
            body = new BodyCondition(tuning);
        }

        [TearDown]
        public void Cleanup() => Object.DestroyImmediate(tuning);

        [Test]
        public void DamageSpreadsOneHopAndBleedingStaysOnHitRegion()
        {
            body.Hit(BodyRegion.LeftForearm, 20);
            Assert.That(body.Hp(BodyRegion.LeftForearm), Is.EqualTo(15));
            Assert.That(body.Hp(BodyRegion.LeftArm), Is.EqualTo(40));
            Assert.That(body.Hp(BodyRegion.Torso), Is.EqualTo(80));
            body.Tick(2, false);
            Assert.That(body.Hp(BodyRegion.LeftForearm), Is.EqualTo(14));
            Assert.That(body.Treat(RaidItem.Bandage, BodyRegion.LeftForearm), Is.True);
            body.Tick(2, false);
            Assert.That(body.Hp(BodyRegion.LeftForearm), Is.EqualTo(14));
        }

        [Test]
        public void FractureKeepsPainActiveUntilTreated()
        {
            body.Hit(BodyRegion.RightLeg, 31);
            body.Treat(RaidItem.Bandage, BodyRegion.RightLeg);
            body.Tick(20, false);
            Assert.That(body.Pain, Is.True);
            Assert.That(body.Treat(RaidItem.SurgicalKit, BodyRegion.RightLeg), Is.True);
            Assert.That(body.Pain, Is.False);
            Assert.That(body.Treat(RaidItem.Medkit, BodyRegion.RightLeg), Is.True);
            Assert.That(body.Hp(BodyRegion.RightLeg), Is.EqualTo(34));
        }

        [Test]
        public void GasTicksOncePerSecondAndLingersForTenSeconds()
        {
            body.Tick(.5f, true);
            Assert.That(body.Hp(BodyRegion.Torso), Is.EqualTo(80));
            body.Tick(.5f, true);
            Assert.That(body.Hp(BodyRegion.Torso), Is.EqualTo(79));
            body.Tick(9, false);
            Assert.That(body.LungDamage, Is.True);
            body.Tick(2, false);
            Assert.That(body.LungDamage, Is.False);
            Assert.That(body.Hp(BodyRegion.Torso), Is.EqualTo(69));
            body.Tick(100, true);
            Assert.That(body.Hp(BodyRegion.Torso), Is.EqualTo(5));
            Assert.That(body.Dead, Is.False);
        }

        [Test]
        public void ShockExpiresAtThirtySeconds()
        {
            body.ReceiveShock();
            body.Tick(29, false);
            Assert.That(body.Shock, Is.True);
            body.Tick(1, false);
            Assert.That(body.Shock, Is.False);
        }

        [Test]
        public void InventoryTransferPreservesItemsWhenDestinationIsFull()
        {
            var stash = RaidInventory.Kit();
            var target = new System.Collections.Generic.List<string>();
            Assert.That(RaidInventory.Transfer(stash, target, RaidItem.Bandage, 1), Is.True);
            Assert.That(RaidInventory.Transfer(stash, target, RaidItem.Bandage, 1), Is.False);
            Assert.That(RaidInventory.Count(stash, RaidItem.Bandage), Is.EqualTo(1));
            Assert.That(RaidInventory.Count(target, RaidItem.Bandage), Is.EqualTo(1));
        }
    }
}
