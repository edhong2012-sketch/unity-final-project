using LowSignal.Core;
using NUnit.Framework;

namespace LowSignal.Tests
{
    public sealed class SurvivalTests
    {
        [Test]
        public void CreaturesJoinFromWavesThreeAndFour()
        {
            Assert.That(SurvivalRules.Composition(1).Stalkers + SurvivalRules.Composition(2).Stalkers, Is.EqualTo(0));
            Assert.That(SurvivalRules.Composition(3).Stalkers, Is.EqualTo(1));
            Assert.That(SurvivalRules.Composition(3).Crawlers, Is.EqualTo(0));
            Assert.That(SurvivalRules.Composition(4).Crawlers, Is.EqualTo(1));
        }

        [Test]
        public void WavesGrowAndGetBetterGear()
        {
            for (int wave = 1; wave < 15; wave++)
            {
                Assert.That(SurvivalRules.Composition(wave + 1).Total, Is.GreaterThan(SurvivalRules.Composition(wave).Total));
                Assert.That(SurvivalRules.Composition(wave + 1).Officers, Is.GreaterThanOrEqualTo(SurvivalRules.Composition(wave).Officers));
            }
        }
    }
}
