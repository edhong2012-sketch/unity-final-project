using LowSignal.Core;
using UnityEngine;

namespace LowSignal
{
    // Plays a step every stride the body moves, picking the clip set by the floor it is on.
    public sealed class Footsteps : MonoBehaviour
    {
        public bool creature;
        public float stride = 1.7f, volume = 1, range = 22;
        Vector3 last;
        float travelled;

        void OnEnable() => last = transform.position;

        void Update()
        {
            Vector3 delta = transform.position - last;
            last = transform.position;
            delta.y = 0;
            // Teleports and respawns do not count as walking.
            if (delta.magnitude > 2f) return;
            travelled += delta.magnitude;
            if (travelled < stride) return;
            travelled = 0;
            if (volume <= 0) return;
            string set = creature ? "step_creature" : SoundRules.SurfaceAt(RoomZone.At(transform.position + Vector3.up), transform.position.y, -2f) switch
            {
                Surface.Concrete => "step_concrete",
                Surface.Outside => "step_concrete",
                _ => "step_tile"
            };
            GameAudio.At(set, transform.position + Vector3.up * .1f, volume, range, .1f);
        }
    }
}
