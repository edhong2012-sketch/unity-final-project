using LowSignal.Core;
using NUnit.Framework;
using UnityEngine;

namespace LowSignal.Tests
{
    public sealed class HospitalGuardTests
    {
        HospitalGuardDef definition;
        HospitalGuardRules guard;

        [SetUp]
        public void SetUp()
        {
            definition = ScriptableObject.CreateInstance<HospitalGuardDef>();
            guard = new HospitalGuardRules(definition, new FixedRandom(.6f));
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(definition);

        [Test]
        public void ShotWithinHearingRadiusStartsInvestigation()
        {
            Assert.That(guard.Hear(definition.shotHearingRadius, 0f, definition.shotHearingRadius), Is.True);
            Assert.That(guard.State, Is.EqualTo(HospitalGuardState.Investigate));
            Assert.That(See(definition.investigateSeconds, false), Is.False);
            Assert.That(guard.State, Is.EqualTo(HospitalGuardState.Patrol));
        }

        [Test]
        public void NoiseOutsideDistanceOrVerticalLimitsDoesNotChangeThePatrol()
        {
            Assert.That(guard.Hear(definition.shotHearingRadius + 1f, 0f, definition.shotHearingRadius), Is.False);
            Assert.That(guard.Hear(0f, -definition.hearingHeight - 1f, definition.shotHearingRadius), Is.False);
            Assert.That(guard.State, Is.EqualTo(HospitalGuardState.Patrol));
        }

        [Test]
        public void GuardTelegraphsFirstAttackThenMaintainsTheConfiguredCadence()
        {
            Assert.That(See(definition.noticeSeconds), Is.False);
            Assert.That(guard.State, Is.EqualTo(HospitalGuardState.Combat));
            Assert.That(See(definition.warningSeconds * .5f), Is.False);
            Assert.That(See(definition.warningSeconds * .5f), Is.True);
            Assert.That(See(definition.attackInterval * .5f), Is.False);
            Assert.That(See(definition.attackInterval * .5f), Is.True);
        }

        [Test]
        public void LosingSightStartsSearchAndPreventsBlindShots()
        {
            See(definition.noticeSeconds);
            Assert.That(See(definition.warningSeconds, false), Is.False);
            Assert.That(guard.State, Is.EqualTo(HospitalGuardState.Search));
            Assert.That(See(definition.searchSeconds, false), Is.False);
            Assert.That(guard.State, Is.EqualTo(HospitalGuardState.Patrol));
        }

        [Test]
        public void ReacquiringTargetDuringSearchStillRequiresAWarning()
        {
            See(definition.noticeSeconds);
            See(.1f, false);
            Assert.That(See(.1f), Is.False);
            Assert.That(guard.State, Is.EqualTo(HospitalGuardState.Combat));
            Assert.That(See(definition.warningSeconds), Is.True);
        }

        [Test]
        public void ProneTargetTakesLongerToNoticeAndUsingTheFlashlightAcceleratesDetection()
        {
            float elapsed = definition.noticeSeconds * .85f;
            Assert.That(See(elapsed, stance: Stance.Prone), Is.False);
            Assert.That(guard.State, Is.EqualTo(HospitalGuardState.Patrol));
            var other = new HospitalGuardRules(definition, new FixedRandom(.6f));
            other.Tick(elapsed, true, 0f, Stance.Stand, false, true);
            Assert.That(other.State, Is.EqualTo(HospitalGuardState.Combat));
        }

        [Test]
        public void AttackNeedsBothRangeAndTheConfiguredAccuracyRoll()
        {
            See(definition.noticeSeconds);
            Assert.That(See(definition.warningSeconds, distance: definition.attackRange + 1f), Is.False);
            Assert.That(See(definition.warningSeconds), Is.True);
            Assert.That(guard.AttackHits(0f, Stance.Stand, false), Is.True);
            Assert.That(guard.AttackHits(definition.attackRange, Stance.Stand, false), Is.False);
            Assert.That(guard.AttackHits(0f, Stance.Prone, false), Is.False);
            Assert.That(guard.AttackHits(0f, Stance.Stand, true), Is.False);
        }

        [Test]
        public void DownedGuardCannotResumeCombatOrHearNewNoise()
        {
            guard.TakeHit(definition.durability - 1f);
            Assert.That(guard.State, Is.EqualTo(HospitalGuardState.Patrol));
            guard.TakeHit(1f);
            Assert.That(guard.Hear(0f, 0f, definition.shotHearingRadius), Is.False);
            Assert.That(See(definition.noticeSeconds + definition.warningSeconds), Is.False);
            Assert.That(guard.State, Is.EqualTo(HospitalGuardState.Down));
        }

        bool See(float seconds, bool visible = true, float distance = 0f, Stance stance = Stance.Stand) =>
            guard.Tick(seconds, visible, distance, stance, false, false);

        sealed class FixedRandom : IRandom
        {
            readonly float value;
            public FixedRandom(float value) => this.value = value;
            public float Value() => value;
        }
    }
}
