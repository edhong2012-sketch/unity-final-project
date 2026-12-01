using System;
using UnityEngine;

namespace LowSignal.Core
{
    // Fixed fragment directions spread evenly over a sphere (Fibonacci lattice), so shrapnel
    // exposure depends only on what each ray hits (GDD 7).
    public static class ShrapnelPattern
    {
        public static Vector3[] Directions(int count)
        {
            var result = new Vector3[Math.Max(0, count)];
            float golden = Mathf.PI * (3f - Mathf.Sqrt(5f));
            for (int i = 0; i < result.Length; i++)
            {
                float y = 1f - (i + .5f) / result.Length * 2f;
                float radius = Mathf.Sqrt(1f - y * y);
                float theta = golden * i;
                result[i] = new Vector3(Mathf.Cos(theta) * radius, y, Mathf.Sin(theta) * radius);
            }
            return result;
        }

        // Region by height on a standing humanoid (0 = feet, 1 = top of head), the same split guards use.
        public static BodyRegion RegionAtHeight(float height, bool left, bool behind)
        {
            if (height > .89f) return BodyRegion.Face;
            if (height > .81f) return BodyRegion.Neck;
            if (height > .58f) return BodyRegion.Torso;
            if (height > .42f) return behind ? BodyRegion.LowerBack : BodyRegion.Abdomen;
            if (height > .23f) return left ? BodyRegion.LeftThigh : BodyRegion.RightThigh;
            return left ? BodyRegion.LeftLeg : BodyRegion.RightLeg;
        }
    }
}
