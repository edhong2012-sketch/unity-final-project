using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace LowSignal
{
    internal sealed class RaidVision
    {
        readonly VolumeProfile profile;
        readonly ColorAdjustments color;
        readonly DepthOfField blur;

        public RaidVision(Camera camera)
        {
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            var volume = camera.gameObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10;
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            volume.sharedProfile = profile;
            color = profile.Add<ColorAdjustments>();
            color.saturation.Override(0);
            blur = profile.Add<DepthOfField>();
            blur.mode.Override(DepthOfFieldMode.Off);
            blur.gaussianStart.Override(.01f);
            blur.gaussianEnd.Override(.15f);
        }

        public void Update(bool desaturate, bool shock, float saturation, float blurRadius)
        {
            color.saturation.value = desaturate ? saturation : 0;
            blur.gaussianMaxRadius.Override(blurRadius);
            blur.mode.value = shock ? DepthOfFieldMode.Gaussian : DepthOfFieldMode.Off;
        }

        public void Dispose()
        {
            foreach (var component in profile.components) Object.Destroy(component);
            Object.Destroy(profile);
        }
    }
}
