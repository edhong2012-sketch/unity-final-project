using LowSignal.Core;
using NUnit.Framework;
using UnityEngine;

namespace LowSignal.Tests
{
    public sealed class DetectionTests
    {
        HospitalGuardDef guard;

        [SetUp]
        public void Setup() => guard = ScriptableObject.CreateInstance<HospitalGuardDef>();

        [TearDown]
        public void Cleanup() => Object.DestroyImmediate(guard);

        [Test]
        public void FlashlightAndSprintSpeedUpDetection()
        {
            float walk = DetectionModel.Rate(guard, 10, Stance.Stand, false, false, .5f);
            Assert.That(DetectionModel.Rate(guard, 10, Stance.Stand, false, true, .5f), Is.GreaterThan(walk));
            Assert.That(DetectionModel.Rate(guard, 10, Stance.Stand, true, false, .5f), Is.GreaterThan(walk));
        }

        [Test]
        public void ProneInTheDarkIsSlowest()
        {
            float lit = DetectionModel.Rate(guard, 10, Stance.Stand, false, false, 1);
            float dark = DetectionModel.Rate(guard, 10, Stance.Prone, false, false, 0);
            Assert.That(dark, Is.LessThan(lit * .2f));
        }

        [Test]
        public void TechniciansNeverShoot()
        {
            guard.flees = true;
            var rules = new HospitalGuardRules(guard, new SeededRandom(1));
            bool shot = false;
            for (int i = 0; i < 200; i++) shot |= rules.Tick(.1f, true, 2, Stance.Stand, false, true);
            Assert.That(rules.State, Is.EqualTo(HospitalGuardState.Combat));
            Assert.That(shot, Is.False);
        }
    }
}
