using System;
using LowSignal.Core;
using UnityEngine;

namespace LowSignal
{
    // Named clip lists, built by Tools ▸ Audio ▸ Build Audio Bank from Assets/_Project/Audio.
    [CreateAssetMenu(menuName = "LOW SIGNAL/Audio Bank")]
    public sealed class AudioBank : ScriptableObject
    {
        [Serializable]
        public sealed class Entry
        {
            public string name;
            public AudioClip[] clips;
        }

        public const string ResourcePath = "AudioBank";
        public Entry[] entries = Array.Empty<Entry>();

        public AudioClip Pick(string name, IRandom random)
        {
            foreach (var entry in entries)
                if (entry.name == name && entry.clips.Length > 0)
                    return entry.clips[(int)(random.Value() * entry.clips.Length) % entry.clips.Length];
            return null;
        }
    }
}
