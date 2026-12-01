using System;

namespace LowSignal.Core
{
    // How fast an AI notices a visible target (GDD 8.1): distance, stance, movement and the light
    // level at the target. light is 0 (dark) to 1 (lit); a lit flashlight counts as fully lit.
    public static class DetectionModel
    {
        public static float Rate(HospitalGuardDef definition, float distance, Stance stance, bool sprinting, bool flashlight, float light)
        {
            float exposure = HospitalGuardRules.StanceMultiplier(stance, definition.crouchExposure, definition.proneExposure);
            if (sprinting) exposure *= definition.sprintExposure;
            if (flashlight) exposure *= definition.flashlightExposure;
            float lit = flashlight ? 1f : Math.Clamp(light, 0f, 1f);
            exposure *= definition.darkExposure + (1f - definition.darkExposure) * lit;
            exposure *= Math.Max(definition.distanceExposureFloor, 1f - distance / definition.sightRange);
            return exposure / definition.noticeSeconds;
        }

        // Room ambient values in the plans run from about 0.05 (dark) to 0.35 (lit).
        public static float LightFromAmbient(float ambient, float litAmbient) => Math.Clamp(ambient / litAmbient, 0f, 1f);
    }
}
