using LowSignal.Core;
using NUnit.Framework;
using UnityEngine;

namespace LowSignal.Tests
{
    public sealed class ShrapnelTests
    {
        [Test]
        public void FragmentsCoverTheSphereEvenly()
        {
            var directions = ShrapnelPattern.Directions(80);
            Assert.That(directions.Length, Is.EqualTo(80));
            Vector3 sum = Vector3.zero;
            int upper = 0;
            foreach (var direction in directions)
            {
                Assert.That(direction.magnitude, Is.EqualTo(1).Within(1e-4));
                sum += direction;
                if (direction.y > 0) upper++;
            }
            Assert.That(sum.magnitude / 80, Is.LessThan(.02f));
            Assert.That(upper, Is.EqualTo(40));
        }

        [Test]
        public void HeightMapsToRegions()
        {
            Assert.That(ShrapnelPattern.RegionAtHeight(.95f, false, false), Is.EqualTo(BodyRegion.Face));
            Assert.That(ShrapnelPattern.RegionAtHeight(.5f, false, true), Is.EqualTo(BodyRegion.LowerBack));
            Assert.That(ShrapnelPattern.RegionAtHeight(.1f, true, false), Is.EqualTo(BodyRegion.LeftLeg));
        }
    }
}
