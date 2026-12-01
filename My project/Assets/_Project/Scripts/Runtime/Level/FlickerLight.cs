using LowSignal.Core;
using UnityEngine;

namespace LowSignal
{
    // A failing fluorescent tube: steady most of the time, with short bursts of dips (GDD 10.2).
    [RequireComponent(typeof(Light))]
    public sealed class FlickerLight : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] float burstChance = .12f;
        [SerializeField, Min(.05f)] float burstSeconds = .6f;
        Light lamp;
        IRandom random;
        float baseIntensity, burst, nextCheck;

        void Awake()
        {
            lamp = GetComponent<Light>();
            baseIntensity = lamp.intensity;
            random = new SeededRandom(Mathf.RoundToInt(transform.position.x * 13 + transform.position.z * 7));
        }

        void Update()
        {
            nextCheck -= Time.deltaTime;
            if (nextCheck <= 0)
            {
                nextCheck = .5f;
                if (random.Value() < burstChance) burst = burstSeconds;
            }
            if (burst <= 0) { lamp.intensity = baseIntensity; return; }
            burst -= Time.deltaTime;
            lamp.intensity = random.Value() < .45f ? baseIntensity * .08f : baseIntensity;
        }
    }
}
