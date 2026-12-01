using System.Collections.Generic;
using UnityEngine;

namespace LowSignal
{
    // Teammate radio subtitles ("Bravo: Pharmacy clear."). Lines queue and show one at a time.
    public static class RadioService
    {
        static readonly Queue<string> lines = new();
        static string current;
        static float shownUntil;

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            lines.Clear();
            current = null;
            shownUntil = 0;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            lines.Clear();
            current = null;
            shownUntil = 0;
        }

        public static void Say(string speaker, string line)
        {
            string text = speaker + ": " + line;
            if (text == current || lines.Contains(text)) return;
            lines.Enqueue(text);
        }

        // Returns the line to show now, advancing the queue every few seconds.
        public static string Current(float time, float seconds)
        {
            if (time >= shownUntil)
            {
                current = lines.Count > 0 ? lines.Dequeue() : null;
                if (current != null) GameAudio.Flat("radio_blip", .6f, true);
                shownUntil = time + (current == null ? 0 : seconds);
            }
            return current;
        }
    }
}
