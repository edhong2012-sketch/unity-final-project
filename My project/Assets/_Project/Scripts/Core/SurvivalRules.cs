using System;

namespace LowSignal.Core
{
    public readonly struct WaveMix
    {
        public readonly int Guards, Officers, Stalkers, Crawlers;
        public WaveMix(int guards, int officers, int stalkers, int crawlers)
        {
            Guards = guards;
            Officers = officers;
            Stalkers = stalkers;
            Crawlers = crawlers;
        }
        public int Total => Guards + Officers + Stalkers + Crawlers;
    }

    // Survival waves (GDD 12): human squads that grow and get better gear, Stalkers from wave 3,
    // Crawlers from wave 4.
    public static class SurvivalRules
    {
        public static WaveMix Composition(int wave)
        {
            wave = Math.Max(1, wave);
            int humans = 2 + wave;
            int officers = Math.Min(humans, wave / 2);
            int stalkers = wave >= 3 ? 1 + (wave - 3) / 2 : 0;
            int crawlers = wave >= 4 ? 1 + (wave - 4) / 3 : 0;
            return new WaveMix(humans - officers, officers, stalkers, crawlers);
        }
    }
}
