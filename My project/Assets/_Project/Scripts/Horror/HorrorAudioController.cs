using System.Collections.Generic;
using EndlessHallway.Settings;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

namespace EndlessHallway.Horror
{
    /// <summary>
    /// Plays AudioEventDefinitions from a fixed pool of AudioSources (no per-event allocation),
    /// routes them to the mixer, handles fades, follows moving emitters, ducks the ambience bed,
    /// and stops everything on scene change. Sits beside AudioManager, which keeps its own beds.
    /// Timing rule: callers start the sound in the same call that changes the visual.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HorrorAudioController : MonoBehaviour
    {
        public const string HorrorGroupName = "Horror";
        public const string AmbienceBedGroupName = "AmbienceBed";
        public const string AmbienceBedDuckParam = "AmbienceBedDuck";
        public const int DefaultPoolSize = 12;

        public static HorrorAudioController Instance { get; private set; }

        [SerializeField, Range(4, 32)] private int poolSize = DefaultPoolSize;

        private sealed class Voice
        {
            public AudioSource Source;
            public AudioEventDefinition Definition;
            public Transform Follow;
            public float TargetVolume;
            public float FadeRate;       // volume units per second; negative fades out
            public bool StopWhenSilent;
            public int Handle;
            public float StartedAt;
        }

        private readonly List<Voice> _voices = new List<Voice>();
        private readonly Dictionary<AudioEventDefinition, float> _lastPlayedAt = new Dictionary<AudioEventDefinition, float>();
        private readonly Dictionary<AudioEventDefinition, AudioClip> _lastClip = new Dictionary<AudioEventDefinition, AudioClip>();
        private int _nextHandle = 1;
        private System.Func<float> _random = () => Random.value;

        private AudioMixer _mixer;
        private readonly Dictionary<HorrorMixerRoute, AudioMixerGroup> _groups = new Dictionary<HorrorMixerRoute, AudioMixerGroup>();
        private bool _hasDuckParam;
        private float _duckDb;
        private float _duckTargetDb;
        private float _duckHoldUntil;
        private float _duckReleaseDbPerSecond = 12f;

        // Diagnostics (tests and the debug overlay)
        public AudioEventDefinition LastDefinition { get; private set; }
        public AudioClip LastClip { get; private set; }
        public AudioSource LastSource { get; private set; }
        public int LastPlayFrame { get; private set; } = -1;
        public int PlayCount { get; private set; }
        public int PoolSize => _voices.Count;
        public float CurrentDuckDb => _duckDb;

        public int ActiveVoiceCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < _voices.Count; i++) if (_voices[i].Source != null && _voices[i].Source.isPlaying) n++;
                return n;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void InstallForFirstScene()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            SceneManager.sceneLoaded += HandleSceneLoaded;
            Ensure();
        }

        private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (Instance != null) Instance.StopAll(0f);
            Ensure();
        }

        /// <summary>Returns the controller, creating it when a scene has gameplay audio and none exists.</summary>
        public static HorrorAudioController Ensure()
        {
            if (Instance != null) return Instance;
            HorrorAudioController found = FindFirstObjectByType<HorrorAudioController>();
            if (found != null) return found;
            if (FindFirstObjectByType<EndlessHallway.Audio.AudioManager>() == null
                && FindFirstObjectByType<EndlessHallway.Director.TensionDirector>() == null)
            {
                return null;
            }
            var go = new GameObject("HorrorAudioController");
            return go.AddComponent<HorrorAudioController>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            BuildPool();
            ResolveMixer();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (_hasDuckParam && _mixer != null) _mixer.SetFloat(AmbienceBedDuckParam, 0f);
        }

        public void SetRandomProvider(System.Func<float> random) => _random = random ?? (() => Random.value);

        private void BuildPool()
        {
            for (int i = 0; i < poolSize; i++)
            {
                var child = new GameObject("HorrorSfx_" + i);
                child.transform.SetParent(transform, false);
                AudioSource src = child.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.loop = false;
                _voices.Add(new Voice { Source = src });
            }
        }

        private void ResolveMixer()
        {
            _groups.Clear();
            _mixer = SettingsManager.HasInstance ? SettingsManager.Instance.Mixer : null;
            if (_mixer == null) _mixer = Resources.Load<AudioMixer>(SettingsManager.MixerResourcePath);
            if (_mixer == null) return;

            _groups[HorrorMixerRoute.Effects] = FindGroup(SettingsManager.EffectsGroupName);
            _groups[HorrorMixerRoute.Ambience] = FindGroup(SettingsManager.AmbienceGroupName);
            _groups[HorrorMixerRoute.Voice] = FindGroup(SettingsManager.VoiceGroupName);
            _groups[HorrorMixerRoute.Horror] = FindGroup(HorrorGroupName) ?? _groups[HorrorMixerRoute.Effects];
            _groups[HorrorMixerRoute.AmbienceBed] = FindGroup(AmbienceBedGroupName) ?? _groups[HorrorMixerRoute.Ambience];
            _hasDuckParam = _mixer.GetFloat(AmbienceBedDuckParam, out _);
        }

        private AudioMixerGroup FindGroup(string groupName)
        {
            AudioMixerGroup[] found = _mixer.FindMatchingGroups(groupName);
            for (int i = 0; i < found.Length; i++) if (found[i].name == groupName) return found[i];
            return null;
        }

        /// <summary>The mixer group a route resolves to (null when the mixer is missing).</summary>
        public AudioMixerGroup GetGroup(HorrorMixerRoute route)
        {
            if (_groups.Count == 0) ResolveMixer();
            return _groups.TryGetValue(route, out AudioMixerGroup g) ? g : null;
        }

        // ------------------------------------------------------------------ playback

        /// <summary>Remaining cooldown for a definition, in seconds.</summary>
        public float GetCooldownRemaining(AudioEventDefinition def)
        {
            if (def == null || def.CooldownSeconds <= 0f) return 0f;
            return _lastPlayedAt.TryGetValue(def, out float t) ? Mathf.Max(0f, t + def.CooldownSeconds - Time.time) : 0f;
        }

        /// <summary>Plays at a world position (3D) or head-locked (2D). Returns a handle, or 0 if nothing played.</summary>
        public int PlayAt(AudioEventDefinition def, Vector3 position, float volumeScale = 1f, bool ignoreCooldown = false)
        {
            return PlayInternal(def, position, null, volumeScale, ignoreCooldown);
        }

        /// <summary>Plays attached to a moving transform.</summary>
        public int PlayAttached(AudioEventDefinition def, Transform follow, float volumeScale = 1f, bool ignoreCooldown = false)
        {
            return PlayInternal(def, follow != null ? follow.position : Vector3.zero, follow, volumeScale, ignoreCooldown);
        }

        /// <summary>Plays a 2D (or listener-positioned) sound.</summary>
        public int Play2D(AudioEventDefinition def, float volumeScale = 1f, bool ignoreCooldown = false)
        {
            Vector3 pos = Camera.main != null ? Camera.main.transform.position : transform.position;
            return PlayInternal(def, pos, null, volumeScale, ignoreCooldown);
        }

        private int PlayInternal(AudioEventDefinition def, Vector3 position, Transform follow, float volumeScale, bool ignoreCooldown)
        {
            if (def == null || !def.HasClips) return 0;
            if (!ignoreCooldown && GetCooldownRemaining(def) > 0f) return 0;

            _lastClip.TryGetValue(def, out AudioClip previous);
            AudioClip clip = def.PickClip(_random(), previous);
            if (clip == null) return 0;

            Voice v = AcquireVoice(def.Priority);
            if (v == null) return 0;

            AudioSource s = v.Source;
            s.Stop();
            s.clip = clip;
            s.loop = def.Loop;
            s.spatialBlend = def.SpatialBlend;
            s.minDistance = def.MinDistance;
            s.maxDistance = def.MaxDistance;
            s.rolloffMode = def.Rolloff;
            s.dopplerLevel = def.DopplerLevel;
            s.spread = def.Spread;
            s.priority = def.Priority;
            s.pitch = Mathf.Lerp(def.PitchRange.x, def.PitchRange.y, _random());
            s.outputAudioMixerGroup = GetGroup(def.Route);
            s.transform.position = position;

            float target = Mathf.Clamp01(Mathf.Lerp(def.VolumeRange.x, def.VolumeRange.y, _random()) * Mathf.Max(0f, volumeScale));
            v.Definition = def;
            v.Follow = follow;
            v.TargetVolume = target;
            v.StopWhenSilent = false;
            v.Handle = _nextHandle++;
            v.StartedAt = Time.time;
            if (def.FadeInSeconds > 0f)
            {
                s.volume = 0f;
                v.FadeRate = target / def.FadeInSeconds;
            }
            else
            {
                s.volume = target;
                v.FadeRate = 0f;
            }
            s.Play();

            _lastPlayedAt[def] = Time.time;
            _lastClip[def] = clip;
            LastDefinition = def;
            LastClip = clip;
            LastSource = s;
            LastPlayFrame = Time.frameCount;
            PlayCount++;
            return v.Handle;
        }

        private Voice AcquireVoice(int priority)
        {
            for (int i = 0; i < _voices.Count; i++)
            {
                if (_voices[i].Source != null && !_voices[i].Source.isPlaying) return _voices[i];
            }
            // Pool full: steal the oldest non-looping voice of equal or lower importance.
            Voice steal = null;
            for (int i = 0; i < _voices.Count; i++)
            {
                Voice v = _voices[i];
                if (v.Source == null || v.Source.loop || v.Source.priority < priority) continue;
                if (steal == null || v.StartedAt < steal.StartedAt) steal = v;
            }
            return steal;
        }

        public bool IsPlaying(int handle)
        {
            Voice v = Find(handle);
            return v != null && v.Source != null && v.Source.isPlaying;
        }

        public AudioSource GetSource(int handle) => Find(handle)?.Source;

        /// <summary>Stops one sound, optionally fading out.</summary>
        public void Stop(int handle, float fadeSeconds = 0f)
        {
            Voice v = Find(handle);
            if (v == null) return;
            BeginStop(v, fadeSeconds);
        }

        /// <summary>Fades a playing sound to a new volume (0-1).</summary>
        public void FadeTo(int handle, float volume, float seconds)
        {
            Voice v = Find(handle);
            if (v == null || v.Source == null) return;
            v.TargetVolume = Mathf.Clamp01(volume);
            v.StopWhenSilent = false;
            float delta = v.TargetVolume - v.Source.volume;
            v.FadeRate = seconds > 0f ? delta / seconds : 0f;
            if (seconds <= 0f) v.Source.volume = v.TargetVolume;
        }

        /// <summary>Starts <paramref name="next"/> while fading <paramref name="currentHandle"/> out.</summary>
        public int Crossfade(int currentHandle, AudioEventDefinition next, Vector3 position, float seconds)
        {
            Stop(currentHandle, seconds);
            int h = PlayAt(next, position, 1f, true);
            Voice v = Find(h);
            if (v != null && seconds > 0f)
            {
                v.Source.volume = 0f;
                v.FadeRate = v.TargetVolume / seconds;
            }
            return h;
        }

        public void StopAll(float fadeSeconds = 0f)
        {
            for (int i = 0; i < _voices.Count; i++) BeginStop(_voices[i], fadeSeconds);
        }

        private void BeginStop(Voice v, float fadeSeconds)
        {
            if (v.Source == null) return;
            if (fadeSeconds <= 0f || !v.Source.isPlaying)
            {
                v.Source.Stop();
                v.Source.clip = null;
                v.Follow = null;
                v.Definition = null;
                v.FadeRate = 0f;
                return;
            }
            v.TargetVolume = 0f;
            v.StopWhenSilent = true;
            v.FadeRate = -Mathf.Max(0.0001f, v.Source.volume) / fadeSeconds;
        }

        private Voice Find(int handle)
        {
            if (handle == 0) return null;
            for (int i = 0; i < _voices.Count; i++) if (_voices[i].Handle == handle) return _voices[i];
            return null;
        }

        // ------------------------------------------------------------------ ducking

        /// <summary>
        /// Pulls the ambience bed down by <paramref name="decibels"/> for <paramref name="holdSeconds"/>,
        /// then releases. Uses its own mixer parameter so it never fights the settings slider.
        /// </summary>
        public void DuckAmbienceBed(float decibels, float holdSeconds, float releaseSeconds = 1.5f)
        {
            _duckTargetDb = -Mathf.Abs(decibels);
            _duckDb = Mathf.Min(_duckDb, _duckTargetDb);
            _duckHoldUntil = Time.time + Mathf.Max(0f, holdSeconds);
            _duckReleaseDbPerSecond = Mathf.Abs(decibels) / Mathf.Max(0.05f, releaseSeconds);
            ApplyDuck();
        }

        private void ApplyDuck()
        {
            if (_hasDuckParam && _mixer != null) _mixer.SetFloat(AmbienceBedDuckParam, _duckDb);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            for (int i = 0; i < _voices.Count; i++)
            {
                Voice v = _voices[i];
                if (v.Source == null) continue;
                if (v.Follow != null) v.Source.transform.position = v.Follow.position;
                if (v.FadeRate != 0f && v.Source.isPlaying)
                {
                    float vol = Mathf.MoveTowards(v.Source.volume, v.TargetVolume, Mathf.Abs(v.FadeRate) * dt);
                    v.Source.volume = vol;
                    if (Mathf.Approximately(vol, v.TargetVolume))
                    {
                        v.FadeRate = 0f;
                        if (v.StopWhenSilent) BeginStop(v, 0f);
                    }
                }
            }

            if (_duckDb < 0f && Time.time >= _duckHoldUntil)
            {
                _duckDb = Mathf.MoveTowards(_duckDb, 0f, _duckReleaseDbPerSecond * dt);
                ApplyDuck();
            }
        }
    }
}
