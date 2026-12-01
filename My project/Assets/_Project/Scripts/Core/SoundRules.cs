using System;

namespace LowSignal.Core
{
    public enum ShotSound { Pistol, Smg, Shotgun, Suppressed, Distant }
    public enum Surface { Tile, Concrete, Outside }

    // Which clip a sound event uses and how loud it is (GDD 10.3). Web has no filters, so distance
    // and ear damage are handled with separate clips, volume and the tinnitus loop.
    public static class SoundRules
    {
        public static ShotSound Shot(WeaponClass weapon, float loudness, float distance, GameBalance tuning)
        {
            if (distance >= tuning.distantShotMeters) return ShotSound.Distant;
            if (loudness < tuning.suppressedLoudness) return ShotSound.Suppressed;
            return weapon switch
            {
                WeaponClass.Pistol => ShotSound.Pistol,
                WeaponClass.Shotgun => ShotSound.Shotgun,
                _ => ShotSound.Smg
            };
        }

        // Basement floors are concrete lab space, outside the room zones is the car park.
        public static Surface SurfaceAt(bool insideRoom, float height, float basementBelow) =>
            !insideRoom ? Surface.Outside : height < basementBelow ? Surface.Concrete : Surface.Tile;

        public static float StepVolume(Stance stance, bool sprinting) =>
            sprinting ? 1.25f : stance switch { Stance.Crouch => .45f, Stance.Prone => .25f, _ => .8f };

        public static float Volume(float master, float group, bool earsDestroyed, GameBalance tuning) =>
            Math.Clamp(master, 0, 1) * Math.Clamp(group, 0, 1) * (earsDestroyed ? tuning.earDamageVolume : 1);
    }
}
