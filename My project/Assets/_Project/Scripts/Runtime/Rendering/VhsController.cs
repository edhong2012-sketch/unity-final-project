using UnityEngine;

namespace LowSignal
{
    // Owns the VHS intensity setting (30-100%, default 80%) and short glitch pulses
    // for damage and flashbangs. Lives for the whole session.
    public sealed class VhsController : MonoBehaviour
    {
        const string IntensityKey = "low-signal-vhs-intensity";
        static readonly int IntensityId = Shader.PropertyToID("_VhsIntensity");
        static readonly int GlitchId = Shader.PropertyToID("_VhsGlitch");
        public const float MinIntensity = .3f, MaxIntensity = 1f, DefaultIntensity = .8f;

        static float glitch, glitchDuration;

        public static float Intensity
        {
            get => PlayerPrefs.GetFloat(IntensityKey, DefaultIntensity);
            set
            {
                PlayerPrefs.SetFloat(IntensityKey, Mathf.Clamp(value, MinIntensity, MaxIntensity));
                PlayerPrefs.Save();
            }
        }

        // Steps through 30, 50, 80 and 100% for the pause-menu button.
        public static float NextIntensity()
        {
            float current = Intensity;
            float next = current < .5f - .01f ? .5f : current < .8f - .01f ? .8f : current < 1f - .01f ? 1f : .3f;
            Intensity = next;
            return next;
        }

        public static void Pulse(float seconds)
        {
            glitchDuration = Mathf.Max(seconds, .01f);
            glitch = 1;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Create()
        {
            glitch = 0;
            var host = new GameObject("VHS controller") { hideFlags = HideFlags.HideInHierarchy };
            DontDestroyOnLoad(host);
            host.AddComponent<VhsController>();
        }

        void Update()
        {
            glitch = Mathf.MoveTowards(glitch, 0, Time.unscaledDeltaTime / glitchDuration);
            Shader.SetGlobalFloat(IntensityId, Intensity);
            Shader.SetGlobalFloat(GlitchId, glitch);
        }
    }
}
