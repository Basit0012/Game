using System;
using System.Collections.Generic;
using System.IO;
using EndlessHallway.Audio;
using EndlessHallway.Player;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

namespace EndlessHallway.Settings
{
    /// <summary>
    /// Owns player preferences for the whole application: loads them once, applies them to the
    /// AudioMixer, the listener, the first-person controller and the display, and saves them to
    /// settings.json. Lives on a DontDestroyOnLoad object created before the first scene.
    ///
    /// Audio routing: Master is AudioListener.volume, so every sound obeys it even if it never
    /// reaches the mixer. Ambience, Effects and Voice are mixer groups with exposed volumes.
    /// Sources with no output group are routed to Effects; AudioManager routes its own beds.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    [DisallowMultipleComponent]
    public sealed class SettingsManager : MonoBehaviour
    {
        public const string MixerResourcePath = "Audio/EndlessHallwayMixer";
        public const string AmbienceGroupName = "Ambience";
        public const string EffectsGroupName = "Effects";
        public const string VoiceGroupName = "Voice";
        public const string AmbienceBedGroupName = "AmbienceBed";
        public const string AmbienceVolumeParam = "AmbienceVolume";
        public const string EffectsVolumeParam = "EffectsVolume";
        public const string VoiceVolumeParam = "VoiceVolume";
        public const string FileName = "settings.json";
        public const string TestFileName = "settings_tests.json";

        private const float RoutingInterval = 0.5f;

        private static SettingsManager _instance;
        private static bool _quitting;

        private GameSettings _settings = new GameSettings();
        private AudioMixer _mixer;
        private AudioMixerGroup _ambienceGroup;
        private AudioMixerGroup _effectsGroup;
        private AudioMixerGroup _voiceGroup;
        private AudioMixerGroup _ambienceBedGroup;
        private float _routingTimer;
        private string _filePath;

        /// <summary>Set before first use to redirect settings.json (tests, profiles).</summary>
        public static string SettingsPathOverride { get; set; }

        public static SettingsManager Instance
        {
            get
            {
                if (_instance == null && Application.isPlaying && !_quitting)
                {
                    var go = new GameObject("[Settings]");
                    _instance = go.AddComponent<SettingsManager>();
                }

                return _instance;
            }
        }

        public static bool HasInstance => _instance != null;

        /// <summary>A copy of the live settings. Change it and pass it to <see cref="Apply"/>.</summary>
        public GameSettings Current => _settings.Clone();
        public AudioMixer Mixer => _mixer;
        public AudioMixerGroup AmbienceGroup => _ambienceGroup;
        public AudioMixerGroup EffectsGroup => _effectsGroup;
        public AudioMixerGroup VoiceGroup => _voiceGroup;
        public string FilePath => _filePath;
        public bool SubtitlesEnabled => _settings.subtitles;

        public event Action<GameSettings> OnSettingsApplied;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            _quitting = false;
            Application.quitting -= MarkQuitting;
            Application.quitting += MarkQuitting;
            _ = Instance;
        }

        private static void MarkQuitting()
        {
            _quitting = true;
        }

        public static bool IsAutomatedTestRun()
        {
            string scene = SceneManager.GetActiveScene().name;
            return Application.isBatchMode || (!string.IsNullOrEmpty(scene) && scene.StartsWith("InitTestScene"));
        }

        public static string ResolvePath()
        {
            if (!string.IsNullOrWhiteSpace(SettingsPathOverride)) return SettingsPathOverride;
            return IsAutomatedTestRun()
                ? Path.Combine(Application.temporaryCachePath, TestFileName)
                : Path.Combine(Application.persistentDataPath, FileName);
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }

            _instance = this;
            DontDestroyOnLoad(gameObject);
            LoadMixer();
            Reload();
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void Start()
        {
            // AudioMixer.SetFloat is ignored during Awake on the first frame, so apply again here.
            ApplyToRuntime();
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            if (_instance == this) _instance = null;
        }

        private void Update()
        {
            _routingTimer -= Time.unscaledDeltaTime;
            if (_routingTimer <= 0f)
            {
                _routingTimer = RoutingInterval;
                RouteAudioSources();
            }
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            _routingTimer = 0f;
            ApplyToRuntime();
        }

        /// <summary>Re-reads settings.json from <see cref="ResolvePath"/> and applies it.</summary>
        public void Reload()
        {
            _filePath = ResolvePath();
            _settings = LoadFromDisk(_filePath) ?? new GameSettings();
            _settings.Sanitize();
            ApplyToRuntime();
        }

        /// <summary>Makes <paramref name="settings"/> live. Pass save=false for slider previews.</summary>
        public void Apply(GameSettings settings, bool save = true)
        {
            if (settings == null) return;
            _settings = settings.Clone();
            _settings.Sanitize();
            ApplyToRuntime();
            if (save) Save();
        }

        public void ResetToDefaults(bool save = true)
        {
            Apply(new GameSettings(), save);
        }

        public bool Save()
        {
            string tempPath = _filePath + ".tmp";
            try
            {
                string directory = Path.GetDirectoryName(_filePath);
                if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
                File.WriteAllText(tempPath, JsonUtility.ToJson(_settings, true));
                if (File.Exists(_filePath)) File.Delete(_filePath);
                File.Move(tempPath, _filePath);
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[Settings] Could not save settings. {exception.Message}");
                if (File.Exists(tempPath)) File.Delete(tempPath);
                return false;
            }
        }

        public void DeleteSavedSettings()
        {
            if (!string.IsNullOrEmpty(_filePath) && File.Exists(_filePath)) File.Delete(_filePath);
        }

        private static GameSettings LoadFromDisk(string path)
        {
            if (!File.Exists(path)) return null;
            try
            {
                GameSettings loaded = JsonUtility.FromJson<GameSettings>(File.ReadAllText(path));
                return loaded != null && loaded.version > 0 ? loaded : null;
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[Settings] settings.json is unreadable; using defaults. {exception.Message}");
                return null;
            }
        }

        private void LoadMixer()
        {
            _mixer = Resources.Load<AudioMixer>(MixerResourcePath);
            if (_mixer == null)
            {
                Debug.LogWarning("[Settings] AudioMixer not found at Resources/" + MixerResourcePath + ". Only the master volume will work. Run Endless Hallway > Setup Audio Mixer.");
                return;
            }

            _ambienceGroup = FindGroup(AmbienceGroupName);
            _effectsGroup = FindGroup(EffectsGroupName);
            _voiceGroup = FindGroup(VoiceGroupName);
            // Child of Ambience with its own duck parameter (horror layer); falls back to Ambience.
            _ambienceBedGroup = FindGroup(AmbienceBedGroupName);
        }

        private AudioMixerGroup FindGroup(string groupName)
        {
            AudioMixerGroup[] groups = _mixer.FindMatchingGroups(groupName);
            for (int i = 0; i < groups.Length; i++)
            {
                if (groups[i].name == groupName) return groups[i];
            }

            return null;
        }

        private void ApplyToRuntime()
        {
            ApplyAudio();
            ApplyPlayer();
            ApplyDisplay();
            OnSettingsApplied?.Invoke(_settings.Clone());
        }

        private void ApplyAudio()
        {
            AudioListener.volume = _settings.masterVolume;
            if (_mixer == null) return;
            _mixer.SetFloat(AmbienceVolumeParam, LinearToDecibels(_settings.ambienceVolume));
            _mixer.SetFloat(EffectsVolumeParam, LinearToDecibels(_settings.effectsVolume));
            _mixer.SetFloat(VoiceVolumeParam, LinearToDecibels(_settings.voiceVolume));
        }

        private void ApplyPlayer()
        {
            FirstPersonController player = FindFirstObjectByType<FirstPersonController>();
            if (player != null)
            {
                player.ApplyLookPreferences(_settings.mouseSensitivity, _settings.invertY, _settings.headBob);
            }
        }

        private void ApplyDisplay()
        {
            if (Application.isEditor) return;

            FullScreenMode mode = _settings.fullScreenMode >= 0 ? (FullScreenMode)_settings.fullScreenMode : Screen.fullScreenMode;
            bool hasResolution = _settings.resolutionWidth > 0 && _settings.resolutionHeight > 0;
            if (!hasResolution && _settings.fullScreenMode < 0) return;

            int width = hasResolution ? _settings.resolutionWidth : Screen.width;
            int height = hasResolution ? _settings.resolutionHeight : Screen.height;
            if (width != Screen.width || height != Screen.height || mode != Screen.fullScreenMode)
            {
                Screen.SetResolution(width, height, mode);
            }
        }

        /// <summary>Sends unrouted sources to Effects; AudioManager sends its beds to Ambience.</summary>
        public void RouteAudioSources()
        {
            if (_mixer == null || _effectsGroup == null) return;

            AudioManager audioManager = FindFirstObjectByType<AudioManager>();
            if (audioManager != null && _ambienceGroup != null)
            {
                audioManager.AssignMixerGroups(_ambienceBedGroup != null ? _ambienceBedGroup : _ambienceGroup, _effectsGroup);
            }

            AudioSource[] sources = FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < sources.Length; i++)
            {
                if (sources[i] != null && sources[i].outputAudioMixerGroup == null)
                {
                    sources[i].outputAudioMixerGroup = IsAmbienceSourceName(sources[i].name) && _ambienceGroup != null
                        ? _ambienceGroup
                        : _effectsGroup;
                }
            }
        }

        /// <summary>Looping beds and music are named for what they carry (StoryAmbience, Lullaby...).</summary>
        public static bool IsAmbienceSourceName(string objectName)
        {
            if (string.IsNullOrEmpty(objectName)) return false;
            string n = objectName.ToLowerInvariant();
            return n.Contains("ambience") || n.Contains("ambient") || n.Contains("lullaby") || n.Contains("music") || n.Contains("roomtone");
        }

        public static float LinearToDecibels(float linear)
        {
            return linear <= 0.0001f ? -80f : Mathf.Log10(linear) * 20f;
        }

        /// <summary>Distinct window sizes the display supports, largest first.</summary>
        public static List<Vector2Int> GetResolutionOptions()
        {
            var options = new List<Vector2Int>();
            Resolution[] all = Screen.resolutions;
            for (int i = all.Length - 1; i >= 0; i--)
            {
                var size = new Vector2Int(all[i].width, all[i].height);
                if (!options.Contains(size)) options.Add(size);
            }

            var current = new Vector2Int(Screen.width, Screen.height);
            if (!options.Contains(current)) options.Insert(0, current);
            return options;
        }
    }
}
