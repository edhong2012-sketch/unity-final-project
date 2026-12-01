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
            Assert.That(body.Treat(MedicalKind.Bandage, BodyRegion.LeftForearm), Is.True);
            body.Tick(2, false);
            Assert.That(body.Hp(BodyRegion.LeftForearm), Is.EqualTo(14));
        }

        [Test]
        public void FractureKeepsPainActiveUntilTreated()
        {
            body.Hit(BodyRegion.RightLeg, 31);
            body.Treat(MedicalKind.Bandage, BodyRegion.RightLeg);
            body.Tick(20, false);
            Assert.That(body.Pain, Is.True);
            Assert.That(body.Treat(MedicalKind.Surgical, BodyRegion.RightLeg), Is.True);
            Assert.That(body.Pain, Is.False);
            Assert.That(body.Treat(MedicalKind.Medkit, BodyRegion.RightLeg), Is.True);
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
        public void PainkillersHidePainAndLimp()
        {
            body.Hit(BodyRegion.LeftLeg, 100);
            Assert.That(body.Pain && !body.CanSprint, Is.True);
            Assert.That(body.Treat(MedicalKind.Painkillers, BodyRegion.Torso, 90), Is.True);
            Assert.That(body.Pain || !body.CanSprint || body.MovementMultiplier < 1, Is.False);
            body.Tick(91, false);
            Assert.That(body.Pain, Is.True);
        }

        [Test]
        public void QuickHealPicksBleedingRegionFirst()
        {
            body.Hit(BodyRegion.RightThigh, 12);
            Assert.That(body.MostUrgent(MedicalKind.Bandage), Is.EqualTo(BodyRegion.RightThigh));
            Assert.That(body.MostUrgent(MedicalKind.Splint), Is.Null);
        }
    }
}
