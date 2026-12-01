using LowSignal.Core;
using NUnit.Framework;
using UnityEngine;

namespace LowSignal.Tests
{
    public sealed class WeaponStatsTests
    {
        FirearmDef gun;

        [SetUp]
        public void Setup()
        {
            gun = ScriptableObject.CreateInstance<FirearmDef>();
            gun.weaponClass = WeaponClass.Smg;
            gun.baseValue = 6000;
            gun.stats = new WeaponStats { damage = 24, capacity = 30, recoil = 1, loudness = 40, weightKg = 2.6f, reload = 2, emptyReload = 3 };
        }

        [TearDown]
        public void Cleanup() => Object.DestroyImmediate(gun);

        static PartDef Part(WeaponClass fits, float value, params StatModifier[] modifiers)
        {
            var part = ScriptableObject.CreateInstance<PartDef>();
            part.fits = new[] { fits };
            part.modifiers = modifiers;
            part.weightKg = .2f;
            part.baseValue = (int)value;
            return part;
        }

        [Test]
        public void AdditionsApplyBeforeMultipliers()
        {
            var tube = Part(WeaponClass.Smg, 100, new StatModifier { stat = WeaponStat.Capacity, value = 2 });
            var drum = Part(WeaponClass.Smg, 100, new StatModifier { stat = WeaponStat.Capacity, multiply = true, value = 2 });
            var stats = WeaponStatsCalculator.Compose(gun, new[] { drum, tube });
            Assert.That(stats.capacity, Is.EqualTo(64));
        }

        [Test]
        public void SuppressorCutsLoudnessAndAddsWeight()
        {
            var suppressor = Part(WeaponClass.Smg, 2000, new StatModifier { stat = WeaponStat.Loudness, multiply = true, value = .3f });
            var stats = WeaponStatsCalculator.Compose(gun, new[] { suppressor });
            Assert.That(stats.loudness, Is.EqualTo(12).Within(1e-4));
            Assert.That(stats.weightKg, Is.EqualTo(2.8f).Within(1e-4));
            Assert.That(WeaponStatsCalculator.Value(gun, new[] { suppressor }), Is.EqualTo(8000));
        }

        [Test]
        public void IncompatiblePartsAreIgnored()
        {
            var pistolBarrel = Part(WeaponClass.Pistol, 300, new StatModifier { stat = WeaponStat.Damage, multiply = true, value = 2 });
            Assert.That(WeaponStatsCalculator.Compose(gun, new[] { pistolBarrel }).damage, Is.EqualTo(24));
        }

        [Test]
        public void ReloadModifierScalesBothReloads()
        {
            var mag = Part(WeaponClass.Smg, 900, new StatModifier { stat = WeaponStat.Reload, multiply = true, value = 1.5f });
            var stats = WeaponStatsCalculator.Compose(gun, new[] { mag });
            Assert.That(stats.reload, Is.EqualTo(3));
            Assert.That(stats.emptyReload, Is.EqualTo(4.5f));
        }

        [Test]
        public void OldPrototypeIdsMigrate()
        {
            Assert.That(ItemDatabase.Migrate("Carbine"), Is.EqualTo("wpn.halden_k7"));
            Assert.That(ItemDatabase.Migrate("med.bandage"), Is.EqualTo("med.bandage"));
        }
    }
}
