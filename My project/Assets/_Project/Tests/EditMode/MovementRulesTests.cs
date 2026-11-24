using LowSignal.Core;
using NUnit.Framework;
using UnityEngine;

namespace LowSignal.Tests
{
    public class MovementRulesTests
    {
        GameBalance balance;
        [SetUp] public void Setup() => balance = ScriptableObject.CreateInstance<GameBalance>();
        [TearDown] public void Cleanup() => Object.DestroyImmediate(balance);

        [TestCase(0, 1)] [TestCase(20, 1)] [TestCase(30, .85f)]
        [TestCase(40, .7f)] [TestCase(80, .7f)]
        public void WeightPenaltyIsLinearAndCapped(float kg, float multiplier)
        {
            Assert.That(StanceRules.WeightMultiplier(balance, kg), Is.EqualTo(multiplier).Within(.00001));
            Assert.That(StanceRules.Speed(balance, Stance.Stand, false, false, kg),
                Is.EqualTo(2 * multiplier).Within(.00001));
            var stamina = new StaminaModel(balance);
            stamina.Tick(10 * multiplier, true, kg);
            Assert.That(stamina.Value, Is.EqualTo(.5f).Within(.00001));
        }

        [TestCase(Stance.Stand, false, false, 2)]
        [TestCase(Stance.Stand, true, false, 1.3f)]
        [TestCase(Stance.Stand, false, true, 5)]
        [TestCase(Stance.Stand, true, true, 1.3f)]
        [TestCase(Stance.Crouch, true, true, 1.2f)]
        [TestCase(Stance.Prone, true, true, .5f)]
        public void SpeedUsesStanceAndAdsPriority(Stance stance, bool ads, bool sprint, float expected)
            => Assert.That(StanceRules.Speed(balance, stance, ads, sprint), Is.EqualTo(expected));

        [TestCase(Stance.Stand, Stance.Stand, 0)]
        [TestCase(Stance.Crouch, Stance.Crouch, 0)]
        [TestCase(Stance.Prone, Stance.Prone, 0)]
        [TestCase(Stance.Stand, Stance.Crouch, .25f)]
        [TestCase(Stance.Crouch, Stance.Stand, .25f)]
        [TestCase(Stance.Crouch, Stance.Prone, .8f)]
        [TestCase(Stance.Prone, Stance.Crouch, .8f)]
        [TestCase(Stance.Stand, Stance.Prone, 1)]
        [TestCase(Stance.Prone, Stance.Stand, 1)]
        public void EveryStanceTransitionHasSpecifiedDuration(Stance from, Stance to, float expected)
            => Assert.That(StanceRules.Transition(balance, from, to), Is.EqualTo(expected));

        [TestCase(Stance.Crouch, 0, 1, false, 1)]
        [TestCase(Stance.Prone, 0, 1, false, 1)]
        [TestCase(Stance.Stand, 0, 1, false, 0)]
        [TestCase(Stance.Stand, .001f, 1, false, 1)]
        [TestCase(Stance.Stand, 0, 0, false, 1)]
        public void InvalidSprintRequestsAreRejected(Stance stance, float x, float y, bool ads, float stamina)
            => Assert.False(StanceRules.CanSprint(stance, x, y, ads, stamina));

        [TestCase(0, .25f)]
        [TestCase(40, .175f)]
        public void SprintReturnsOnlyTheTimeRemainingInTheBar(float kg, float finalTime)
        {
            var stamina = new StaminaModel(balance);
            float duration = balance.sprintDuration * StanceRules.WeightMultiplier(balance, kg);
            stamina.ConsumeSprint(duration - finalTime, kg);
            Assert.That(stamina.ConsumeSprint(1, kg), Is.EqualTo(finalTime).Within(.00001));
            Assert.That(stamina.Value, Is.Zero);
            Assert.That(stamina.ConsumeSprint(1, kg), Is.Zero);
        }

        [Test] public void RegenCrossingDelayCountsOnlyTimeAfterDelay()
        {
            var stamina = new StaminaModel(balance);
            stamina.Tick(20, true);
            stamina.Tick(2, false);
            Assert.That(stamina.Value, Is.EqualTo(.5f / 30).Within(.00001));
            stamina.Tick(100, false);
            Assert.That(stamina.Value, Is.EqualTo(1));
        }

        [Test] public void SprintAndDiveRestartRegenerationDelay()
        {
            var stamina = new StaminaModel(balance);
            stamina.Tick(10, true);
            stamina.Tick(1, false);
            stamina.Tick(1, true);
            float before = stamina.Value;
            stamina.Tick(1.5f, false);
            Assert.That(stamina.Value, Is.EqualTo(before));
            Assert.True(stamina.Dive());
            before = stamina.Value;
            stamina.Tick(1.5f, false);
            Assert.That(stamina.Value, Is.EqualTo(before));
        }

        [Test] public void DiveAcceptsExactCostAndFailureDoesNotRestartRecovery()
        {
            balance.diveCost = .25f;
            var stamina = new StaminaModel(balance);
            for (int i = 0; i < 4; i++) Assert.True(stamina.Dive());
            Assert.That(stamina.Value, Is.Zero);
            stamina.Tick(1.5f, false);
            Assert.False(stamina.Dive());
            stamina.Tick(3, false);
            Assert.That(stamina.Value, Is.EqualTo(.1f).Within(.00001));
        }

        [Test] public void AimRampRecoveryAndSaturationAreBounded()
        {
            var aim = new AimEnduranceModel(balance);
            aim.Tick(120, true);
            Assert.That(aim.Sway, Is.Zero);
            aim.Tick(2.5f, true);
            Assert.That(aim.Sway, Is.EqualTo(.5f));
            aim.Tick(10000, true);
            Assert.That(aim.Sway, Is.EqualTo(1));
            aim.Tick(62.5f, false);
            Assert.That(aim.Seconds, Is.Zero);
            aim.Tick(10000, false);
            Assert.That(aim.Sway, Is.Zero);
        }

        [Test] public void NonPositiveTimeCannotRestoreOrDrainResources()
        {
            var stamina = new StaminaModel(balance);
            stamina.Dive();
            stamina.Tick(-1, true);
            stamina.Tick(0, false);
            Assert.That(stamina.Value, Is.EqualTo(.8f).Within(.00001));
            var aim = new AimEnduranceModel(balance);
            aim.Tick(-1, false);
            Assert.That(aim.Seconds, Is.Zero);
        }

        [Test] public void RulesReadChangedTuningRatherThanDuplicatedConstants()
        {
            balance.walk = 3;
            balance.sprintDuration = 10;
            balance.aimDuration = 5;
            balance.aimRamp = 2;
            Assert.That(StanceRules.Speed(balance, Stance.Stand, false, false), Is.EqualTo(3));
            var stamina = new StaminaModel(balance);
            stamina.Tick(5, true);
            Assert.That(stamina.Value, Is.EqualTo(.5f));
            var aim = new AimEnduranceModel(balance);
            aim.Tick(6, true);
            Assert.That(aim.Sway, Is.EqualTo(.5f));
        }
    }
}
