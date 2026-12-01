using LowSignal.Core;
using NUnit.Framework;
using UnityEngine;

namespace LowSignal.Tests
{
    public sealed class SoundTests
    {
        GameBalance balance;

        [SetUp] public void Create() => balance = ScriptableObject.CreateInstance<GameBalance>();
        [TearDown] public void Destroy() => Object.DestroyImmediate(balance);

        [Test]
        public void FarShotsUseTheDistantClip()
        {
            Assert.That(SoundRules.Shot(WeaponClass.Shotgun, 60, 10, balance), Is.EqualTo(ShotSound.Shotgun));
            Assert.That(SoundRules.Shot(WeaponClass.Shotgun, 60, balance.distantShotMeters + 1, balance), Is.EqualTo(ShotSound.Distant));
            Assert.That(SoundRules.Shot(WeaponClass.Smg, balance.suppressedLoudness - 1, 5, balance), Is.EqualTo(ShotSound.Suppressed));
        }

        [Test]
        public void CrouchingIsQuieterThanSprinting()
        {
            Assert.That(SoundRules.StepVolume(Stance.Crouch, false), Is.LessThan(SoundRules.StepVolume(Stance.Stand, false)));
            Assert.That(SoundRules.StepVolume(Stance.Stand, true), Is.GreaterThan(SoundRules.StepVolume(Stance.Stand, false)));
        }

        [Test]
        public void SurfacesFollowFloorAndRooms()
        {
            Assert.That(SoundRules.SurfaceAt(false, 0, -2), Is.EqualTo(Surface.Outside));
            Assert.That(SoundRules.SurfaceAt(true, -4.8f, -2), Is.EqualTo(Surface.Concrete));
            Assert.That(SoundRules.SurfaceAt(true, 3.4f, -2), Is.EqualTo(Surface.Tile));
        }

        [Test]
        public void DestroyedEarsDuckEverything()
        {
            Assert.That(SoundRules.Volume(1, 1, true, balance), Is.EqualTo(balance.earDamageVolume));
            Assert.That(SoundRules.Volume(.5f, .5f, false, balance), Is.EqualTo(.25f).Within(1e-5));
        }
    }
}
