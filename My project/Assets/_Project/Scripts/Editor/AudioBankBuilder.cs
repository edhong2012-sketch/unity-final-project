using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace LowSignal.Editor
{
    // Groups every clip under Assets/_Project/Audio by name (step_tile_0..2 → "step_tile") into
    // Resources/AudioBank. Regenerate the clips with tools/generate_audio.py first.
    public static class AudioBankBuilder
    {
        const string AudioRoot = "Assets/_Project/Audio";
        const string BankPath = "Assets/_Project/Resources/AudioBank.asset";

        [MenuItem("Tools/Audio/Build Audio Bank")]
        public static AudioBank Build()
        {
            var groups = new SortedDictionary<string, List<AudioClip>>();
            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { AudioRoot }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                Configure(path);
                string name = Regex.Replace(Path.GetFileNameWithoutExtension(path), @"_\d+$", "");
                if (!groups.TryGetValue(name, out var list)) groups[name] = list = new List<AudioClip>();
                list.Add(AssetDatabase.LoadAssetAtPath<AudioClip>(path));
            }
            var bank = AssetDatabase.LoadAssetAtPath<AudioBank>(BankPath);
            if (!bank)
            {
                bank = ScriptableObject.CreateInstance<AudioBank>();
                AssetDatabase.CreateAsset(bank, BankPath);
            }
            bank.entries = groups.Select(pair => new AudioBank.Entry
            {
                name = pair.Key,
                clips = pair.Value.OrderBy(clip => clip.name).ToArray()
            }).ToArray();
            EditorUtility.SetDirty(bank);
            AssetDatabase.SaveAssets();
            Debug.Log($"Audio bank: {bank.entries.Length} sounds, {groups.Values.Sum(list => list.Count)} clips.");
            return bank;
        }

        // Short effects decompress on load; long loops stream compressed (TECH 8 memory budget).
        static void Configure(string path)
        {
            var importer = (AudioImporter)AssetImporter.GetAtPath(path);
            var settings = importer.defaultSampleSettings;
            bool loop = path.Contains("/Ambience/") || path.EndsWith("tinnitus.wav");
            importer.forceToMono = true;
            importer.loadInBackground = loop;
            settings.loadType = loop ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = .6f;
            if (importer.defaultSampleSettings.loadType == settings.loadType && importer.forceToMono) return;
            importer.defaultSampleSettings = settings;
            importer.SaveAndReimport();
        }
    }
}
