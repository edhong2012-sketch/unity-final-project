using LowSignal.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LowSignal
{
    // Pooled one-shots, the ambience loop and the tinnitus loop. Volumes come from the profile
    // settings (master × sfx or voice); Web has no mixer effects, so groups are plain multipliers.
    public static class GameAudio
    {
        const int PoolSize = 24;
        static AudioBank bank;
        static AudioSource[] pool;
        static AudioSource ambience, tinnitus, flat;
        static AudioListener fallbackListener;
        static IRandom random;
        static GameBalance tuning;
        static int next;
        static float master = 1, sfx = 1, voice = 1;
        static bool ears;

        public static void Configure(SettingsData settings, GameBalance balance)
        {
            tuning = balance;
            master = settings.master;
            sfx = settings.sfx;
            voice = settings.voice;
            Refresh();
        }

        // Play mode in the editor can keep static fields between sessions; start clean each time.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            pool = null;
            bank = null;
            flat = ambience = tinnitus = null;
            fallbackListener = null;
            ears = false;
            next = 0;
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => CheckListener();

        static bool Ready()
        {
            if (flat) return bank;
            bank = Resources.Load<AudioBank>(AudioBank.ResourcePath);
            random = new SeededRandom(System.Environment.TickCount);
            var root = new GameObject("Game Audio");
            Object.DontDestroyOnLoad(root);
            pool = new AudioSource[PoolSize];
            for (int i = 0; i < PoolSize; i++)
            {
                pool[i] = new GameObject("Voice " + i).AddComponent<AudioSource>();
                pool[i].transform.SetParent(root.transform);
                pool[i].playOnAwake = false;
                pool[i].spatialBlend = 1;
                pool[i].rolloffMode = AudioRolloffMode.Linear;
                pool[i].dopplerLevel = 0;
            }
            flat = Loop(root, "UI");
            flat.loop = false;
            ambience = Loop(root, "Ambience");
            tinnitus = Loop(root, "Tinnitus");
            // The menu has no camera listener; this one stands in whenever a scene lacks its own.
            fallbackListener = root.AddComponent<AudioListener>();
            SceneManager.sceneLoaded += OnSceneLoaded;
            CheckListener();
            return bank;
        }

        static AudioSource Loop(GameObject root, string name)
        {
            var source = new GameObject(name).AddComponent<AudioSource>();
            source.transform.SetParent(root.transform);
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0;
            return source;
        }

        static void CheckListener()
        {
            if (!fallbackListener) return;
            fallbackListener.enabled = false;
            fallbackListener.enabled = Object.FindObjectsByType<AudioListener>().Length == 1;
        }

        static float Group(bool isVoice) => tuning ? SoundRules.Volume(master, isVoice ? voice : sfx, ears, tuning) : master;

        static void Refresh()
        {
            if (ambience) ambience.volume = Group(false) * .35f;
            if (tinnitus) tinnitus.volume = ears ? master * .25f : 0;
        }

        // Plays a positioned sound heard up to `range` metres away.
        public static void At(string name, Vector3 position, float volume = 1, float range = 30, float pitchSpread = .06f)
        {
            if (!Ready()) return;
            // Sounds out of earshot would only take a pool slot.
            var camera = Camera.main;
            if (camera && (camera.transform.position - position).sqrMagnitude > range * range) return;
            var clip = bank.Pick(name, random);
            if (!clip) return;
            var source = pool[next];
            next = (next + 1) % pool.Length;
            source.transform.position = position;
            source.maxDistance = range;
            source.minDistance = 1;
            source.pitch = 1 + (random.Value() - .5f) * 2 * pitchSpread;
            source.clip = clip;
            source.volume = Mathf.Clamp01(volume * Group(false));
            source.Play();
        }

        // Non-positional sounds: UI, the player's own hits, radio blips.
        public static void Flat(string name, float volume = 1, bool isVoice = false)
        {
            if (!Ready()) return;
            var clip = bank.Pick(name, random);
            if (clip) flat.PlayOneShot(clip, Mathf.Clamp01(volume * Group(isVoice)));
        }

        public static void Shot(WeaponClass weapon, float loudness, Vector3 position, Vector3 listener)
        {
            if (!tuning) return;
            float distance = (position - listener).magnitude;
            var sound = SoundRules.Shot(weapon, loudness, distance, tuning);
            At("shot_" + sound.ToString().ToLowerInvariant(), position, sound == ShotSound.Distant ? 1 : .9f,
                Mathf.Max(loudness * 2.5f, tuning.distantShotMeters * 3), .04f);
        }

        public static void Ambience(string name)
        {
            if (!Ready()) return;
            var clip = name == null ? null : bank.Pick(name, random);
            if (ambience.clip == clip) return;
            ambience.clip = clip;
            if (clip) ambience.Play(); else ambience.Stop();
            Refresh();
        }

        public static void Ears(bool destroyed)
        {
            if (destroyed == ears || !Ready()) return;
            ears = destroyed;
            tinnitus.clip = bank.Pick("tinnitus", random);
            if (ears) tinnitus.Play(); else tinnitus.Stop();
            Refresh();
        }

        public static void StopLoops()
        {
            if (pool == null) return;
            Ambience(null);
            Ears(false);
        }
    }
}
