using System;
using System.Collections;
using System.Collections.Generic;
using EndlessHallway.Anomalies;
using EndlessHallway.Audio;
using EndlessHallway.Horror;
using EndlessHallway.Interaction;
using EndlessHallway.Lighting;
using EndlessHallway.Observer;
using EndlessHallway.Player;
using EndlessHallway.Settings;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace EndlessHallway.Cinematics
{
    /// <summary>
    /// The directed opening cinematic of The Endless Hallway. Plays on New Game.
    ///
    /// It flies the player's own camera (no second camera or listener) through the shots in
    /// <see cref="OpeningCinematicProfile"/>: Marrow Point in the rain, the lobby's pins, clocks and
    /// telephone, the corridor, a glimpse of the Observer, the title. The narrator's lines play on
    /// the Voice mixer group and duck everything else. The last shot ends exactly on the player's
    /// camera at the lobby start, so control hands back to the FirstPersonController with no cut,
    /// teleport or loading screen. Escape skips.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CinematicIntroDirector : MonoBehaviour
    {
        [Header("Sequence")]
        [SerializeField] private bool playOnStart = false;
        [SerializeField] private bool allowEscapeToSkip = true;

        [Header("Cinematic")]
        [Tooltip("Leave empty to load Resources/Story/OpeningCinematic.")]
        [SerializeField] private OpeningCinematicProfile profile;

        [Header("Scene & System References")]
        [SerializeField] private Behaviour[] gameplayBehavioursToDisable;
        [SerializeField] private FirstPersonController playerController;
        [SerializeField] private PlayerInteraction playerInteraction;
        [SerializeField] private CameraHorrorController cameraHorrorController;
        [SerializeField] private LoopManager loopManager;
        [Tooltip("Exterior building used as the Main Menu backdrop and the opening shots.")]
        [SerializeField] private GameObject exteriorStageRoot;
        [Tooltip("Daniel's photo, the notebook and case sheet on the reception desk.")]
        [SerializeField] private GameObject evidencePropsRoot;
        [SerializeField] private bool showEvidencePropsDuringGameplay = true;

        [Header("Events")]
        [SerializeField] private UnityEvent onFinished;

        private const string RainLayer = "Rain";

        private sealed class Layer
        {
            public AudioSource Source;
            public AudioLowPassFilter LowPass;
            public float Volume;
            public float Target;
            public float Rate;
        }

        private readonly Dictionary<string, Layer> _layers = new Dictionary<string, Layer>();
        private readonly List<LightFlickerController> _flickered = new List<LightFlickerController>();

        private Camera _camera;
        private Transform _cameraTransform;
        private Transform _savedParent;
        private Vector3 _savedLocalPosition;
        private Quaternion _savedLocalRotation;
        private float _savedFov;
        private float _savedFogDensity;
        private bool _cameraCaptured;

        private Canvas _canvas;
        private Image _fade;
        private RectTransform _barTop;
        private RectTransform _barBottom;
        private Text _titleText;
        private Text _hintText;

        private AudioSource _voiceSource;
        private AudioSource _sfxSource;
        private AudioMixerGroup _voiceGroup;
        private AudioMixerGroup _ambienceGroup;
        private AudioMixerGroup _horrorGroup;
        private float _duck = 1f;

        private ParticleSystem _rain;
        private Light _exteriorKeyLight;
        private float _exteriorKeyBaseIntensity;
        private ObserverAI _observer;
        private bool _observerScripted;
        private LightingController _lighting;
        private AudioManager _audioManager;

        private bool _playing;
        private bool _finished = true;
        private bool _hasPlayedInSession;
        private float _elapsed;
        private int _shotIndex = -1;
        private float _shotStart;
        private bool[] _cueFired;
        private float _titleStart = -1f;
        private float _titleHold;
        private bool[] _behaviourWasEnabled;
        private GameObject _crosshairObject;
        private Coroutine _lightningRoutine;
        private Coroutine _tailRoutine;
        private readonly List<AudioClip> _voiceLinesPlayed = new List<AudioClip>();
        private readonly List<Renderer> _hiddenBody = new List<Renderer>();
        private readonly List<UnityEngine.Rendering.ShadowCastingMode> _hiddenBodyModes = new List<UnityEngine.Rendering.ShadowCastingMode>();

        public static bool IsAnyIntroPlaying { get; private set; }
        public static float SuppressPauseUntilRealtime { get; private set; }

        public bool IsPlaying => _playing;
        public bool HasPlayedInSession => _hasPlayedInSession;
        public float ElapsedSeconds => _elapsed;
        public float TotalSeconds => profile != null ? profile.TotalSeconds : 0f;
        public int CurrentShotIndex => _shotIndex;
        public string CurrentShotName => profile != null && _shotIndex >= 0 && _shotIndex < profile.shots.Length ? profile.shots[_shotIndex].name : string.Empty;
        public OpeningCinematicProfile Profile => profile;
        public GameObject ExteriorStageRoot => exteriorStageRoot;
        public GameObject EvidencePropsRoot => evidencePropsRoot;
        public AudioSource VoiceSource => _voiceSource;
        public IReadOnlyList<AudioClip> VoiceLinesPlayed => _voiceLinesPlayed;
        public Canvas OverlayCanvas => _canvas;
        public bool IsTitleVisible => _titleText != null && _titleText.enabled && _titleText.color.a > 0.01f;

        /// <summary>Intro clock speed. 1 in the game; tests raise it to run the whole sequence quickly.</summary>
        public float PlaybackRate { get; set; } = 1f;

        /// <summary>The player's camera pose at the lobby start, where the last shot lands.</summary>
        public Pose HandoffPose
        {
            get
            {
                ResolveCamera();
                if (_cameraTransform == null) return new Pose(Vector3.zero, Quaternion.identity);
                Transform parent = _cameraCaptured ? _savedParent : _cameraTransform.parent;
                Vector3 lp = _cameraCaptured ? _savedLocalPosition : Vector3.zero;
                Quaternion lr = _cameraCaptured ? _savedLocalRotation : Quaternion.identity;
                return parent != null
                    ? new Pose(parent.TransformPoint(lp), parent.rotation * lr)
                    : new Pose(lp, lr);
            }
        }

        public event Action<bool> OnIntroCompleted;

        private void Awake()
        {
            BindSceneReferences();
            LoadProfileIfMissing();
            SetExteriorStageActive(false);
            SetEvidencePropsActive(showEvidencePropsDuringGameplay);
        }

        private void Start()
        {
            if (playOnStart && !_hasPlayedInSession)
            {
                Play();
            }
        }

        // ---------- Public control ----------

        public void Play()
        {
            BindSceneReferences();
            LoadProfileIfMissing();

            if (_playing)
            {
                return;
            }

            if (_tailRoutine != null)
            {
                StopCoroutine(_tailRoutine);
                _tailRoutine = null;
            }

            ResolveCamera();
            if (profile == null || profile.shots == null || profile.shots.Length == 0 || _cameraTransform == null)
            {
                Debug.LogWarning("[Intro] No opening cinematic (Resources/" + OpeningCinematicProfile.ResourcePath + ") or no camera. Starting Loop 1 directly.", this);
                _finished = false;
                _playing = true;
                IsAnyIntroPlaying = true;
                Finish(true);
                return;
            }

            _finished = false;
            _playing = true;
            _hasPlayedInSession = true;
            IsAnyIntroPlaying = true;
            _elapsed = 0f;
            _shotIndex = -1;
            _titleStart = -1f;
            _duck = 1f;
            _voiceLinesPlayed.Clear();
            Time.timeScale = 1f;

            LockGameplay();
            PlacePlayerAtLobbyStart();
            HidePlayerBody();
            CaptureCameraHome();
            _savedFogDensity = RenderSettings.fogDensity;

            EnsureOverlay();
            EnsureAudio();
            EnsureRain();

            SetEvidencePropsActive(showEvidencePropsDuringGameplay);
            SetCrosshairVisible(false);
            SetFade(1f);
            SetLetterbox(0f);
            _titleText.enabled = false;
            _hintText.enabled = allowEscapeToSkip;
            _hintText.color = new Color(0.62f, 0.60f, 0.56f, 0.55f);

            // The first frame is already the first shot, so nothing ever renders the lobby early.
            EnterShot(0);
            ApplyCamera(0, 0f);
            Debug.Log("[Intro] Opening cinematic started (" + profile.shots.Length + " shots, " + TotalSeconds.ToString("F1") + " s).");
        }

        public void Skip()
        {
            if (!_playing)
            {
                return;
            }

            SuppressPauseUntilRealtime = Time.unscaledTime + 0.25f;
            Finish(true);
        }

        // ---------- Timeline ----------

        private void Update()
        {
            if (!_playing)
            {
                return;
            }

            if (allowEscapeToSkip && WasEscapePressedThisFrame())
            {
                Skip();
                return;
            }

            float dt = Time.unscaledDeltaTime * Mathf.Max(0.01f, PlaybackRate);
            _elapsed += dt;

            float cursor = profile.openingBlackSeconds;
            int index = 0;
            float local = _elapsed - cursor;
            if (_elapsed >= cursor)
            {
                for (index = 0; index < profile.shots.Length; index++)
                {
                    float d = profile.shots[index].duration;
                    if (_elapsed < cursor + d) break;
                    cursor += d;
                }

                if (index >= profile.shots.Length)
                {
                    // The last shot has landed on the player's camera.
                    ApplyCamera(profile.shots.Length - 1, profile.shots[profile.shots.Length - 1].duration);
                    Finish(false);
                    return;
                }

                local = _elapsed - cursor;
            }

            if (index != _shotIndex)
            {
                EnterShot(index);
            }

            FireCues(Mathf.Max(0f, local));
            UpdatePresentation(Mathf.Max(0f, local));
            UpdateAudio(Time.unscaledDeltaTime);
            UpdateRain();
        }

        private void LateUpdate()
        {
            if (!_playing || _shotIndex < 0)
            {
                return;
            }

            float cursor = profile.openingBlackSeconds;
            for (int i = 0; i < _shotIndex; i++) cursor += profile.shots[i].duration;
            ApplyCamera(_shotIndex, Mathf.Max(0f, _elapsed - cursor));

            // LightingController drives fog from dread in Update; a shot's own fog wins after it.
            float fog = profile.shots[_shotIndex].fogDensity;
            if (fog >= 0f) RenderSettings.fogDensity = fog;
        }

        private void EnterShot(int index)
        {
            _shotIndex = index;
            OpeningCinematicProfile.Shot shot = profile.shots[index];
            _cueFired = new bool[shot.cues != null ? shot.cues.Length : 0];

            SetExteriorStageActive(shot.exterior);
            RenderSettings.fogDensity = shot.fogDensity >= 0f ? shot.fogDensity : _savedFogDensity;
            if (_rain != null)
            {
                ParticleSystem.EmissionModule emission = _rain.emission;
                emission.enabled = shot.rain;
                if (!shot.rain) _rain.Clear();
                else if (!_rain.isPlaying) _rain.Play();
            }

            if (shot.exterior && _exteriorKeyLight == null && exteriorStageRoot != null)
            {
                Transform key = exteriorStageRoot.transform.Find("Exterior_MoonKeyLight");
                if (key != null && key.TryGetComponent(out _exteriorKeyLight))
                {
                    _exteriorKeyBaseIntensity = _exteriorKeyLight.intensity;
                }
            }
        }

        private void FireCues(float local)
        {
            OpeningCinematicProfile.Shot shot = profile.shots[_shotIndex];
            if (shot.cues == null) return;
            for (int i = 0; i < shot.cues.Length; i++)
            {
                if (_cueFired[i] || shot.cues[i] == null || local < shot.cues[i].time) continue;
                _cueFired[i] = true;
                FireCue(shot.cues[i]);
            }
        }

        private void FireCue(OpeningCinematicProfile.Cue cue)
        {
            switch (cue.kind)
            {
                case OpeningCinematicProfile.CueKind.Voice:
                    PlayVoice(cue);
                    break;
                case OpeningCinematicProfile.CueKind.Sound2D:
                    if (cue.clip != null && _sfxSource != null)
                    {
                        _sfxSource.pitch = cue.pitch;
                        _sfxSource.PlayOneShot(cue.clip, cue.volume);
                    }
                    break;
                case OpeningCinematicProfile.CueKind.Sound3D:
                    if (cue.clip != null)
                    {
                        if (_audioManager != null) _audioManager.PlayPositionalClip(cue.clip, cue.position, cue.volume, cue.pitch);
                        else AudioSource.PlayClipAtPoint(cue.clip, cue.position, cue.volume);
                    }
                    break;
                case OpeningCinematicProfile.CueKind.LayerIn:
                    LayerIn(cue);
                    break;
                case OpeningCinematicProfile.CueKind.LayerOut:
                    LayerOut(cue.layer, cue.duration);
                    break;
                case OpeningCinematicProfile.CueKind.Flicker:
                    Flicker(cue.zone, cue.flicker, cue.duration);
                    break;
                case OpeningCinematicProfile.CueKind.Lightning:
                    if (_lightningRoutine != null) StopCoroutine(_lightningRoutine);
                    _lightningRoutine = StartCoroutine(LightningRoutine());
                    break;
                case OpeningCinematicProfile.CueKind.ObserverAppear:
                    if (_observer != null)
                    {
                        _observerScripted = true;
                        _observer.BeginAtticFinale(cue.position, cue.lookAt - cue.position);
                        _observer.SetAtticFinaleWalkAnimation(false);
                        _observer.SetAtticFinaleColliderEnabled(false);
                    }
                    break;
                case OpeningCinematicProfile.CueKind.ObserverVanish:
                    if (_observer != null && _observerScripted)
                    {
                        _observer.PrepareAtticFinale();
                    }
                    break;
                case OpeningCinematicProfile.CueKind.Title:
                    _titleStart = _elapsed;
                    _titleHold = Mathf.Max(1f, cue.duration);
                    _titleText.text = string.IsNullOrWhiteSpace(profile.title) ? "THE ENDLESS HALLWAY" : profile.title;
                    _titleText.enabled = true;
                    break;
                case OpeningCinematicProfile.CueKind.LocalDarkness:
                    if (_lighting != null) _lighting.TriggerLocalizedDarkness(cue.position, 9f, cue.duration, 0.05f);
                    break;
            }
        }

        // ---------- Camera ----------

        private void ResolveCamera()
        {
            if (_camera == null)
            {
                _camera = cameraHorrorController != null ? cameraHorrorController.GetComponent<Camera>() : null;
                if (_camera == null && playerController != null && playerController.CameraPivot != null)
                {
                    _camera = playerController.CameraPivot.GetComponentInChildren<Camera>(true);
                }

                if (_camera == null) _camera = Camera.main;
                _cameraTransform = _camera != null ? _camera.transform : null;
            }
        }

        private void CaptureCameraHome()
        {
            _savedParent = _cameraTransform.parent;
            _savedLocalPosition = _cameraTransform.localPosition;
            _savedLocalRotation = _cameraTransform.localRotation;
            _savedFov = _camera.fieldOfView;
            _cameraCaptured = true;
        }

        private void RestoreCameraHome()
        {
            if (!_cameraCaptured || _cameraTransform == null) return;
            if (_cameraTransform.parent != _savedParent) _cameraTransform.SetParent(_savedParent, false);
            _cameraTransform.localPosition = _savedLocalPosition;
            _cameraTransform.localRotation = _savedLocalRotation;
            _camera.fieldOfView = _savedFov;
            _cameraCaptured = false;
        }

        private void ApplyCamera(int index, float local)
        {
            if (_cameraTransform == null) return;
            OpeningCinematicProfile.Shot shot = profile.shots[index];
            float k = Mathf.Clamp01(local / Mathf.Max(0.01f, shot.duration));
            float e = k * k * k * (k * (k * 6f - 15f) + 10f);

            Quaternion startRot = LookRotation(shot.startLookAt - shot.startPosition);
            Vector3 endPos;
            Quaternion endRot;
            float endFov;
            if (shot.endOnPlayerCamera)
            {
                Pose home = HandoffPose;
                endPos = home.position;
                endRot = home.rotation;
                endFov = _savedFov;
            }
            else
            {
                endPos = shot.endPosition;
                endRot = LookRotation(shot.endLookAt - shot.endPosition);
                endFov = shot.endFov;
            }

            Vector3 pos = Vector3.Lerp(shot.startPosition, endPos, e);
            Quaternion rot = Quaternion.Slerp(startRot, endRot, e);

            // Slow hand-held drift; it settles to nothing as the final shot lands.
            float drift = shot.drift * (shot.endOnPlayerCamera ? 1f - e : 1f);
            if (drift > 0f)
            {
                float t = _elapsed * 0.22f;
                float yaw = (Mathf.PerlinNoise(t, 3.1f) - 0.5f) * 2f * drift;
                float pitch = (Mathf.PerlinNoise(7.7f, t) - 0.5f) * 2f * drift * 0.6f;
                rot = rot * Quaternion.Euler(pitch, yaw, 0f);
            }

            _cameraTransform.SetPositionAndRotation(pos, rot);
            _camera.fieldOfView = Mathf.Lerp(shot.startFov, endFov, e);

            // Daniel's first-person body has no head, so the camera only sees it once it is
            // practically inside his eyes, where it frames exactly like gameplay.
            if (shot.endOnPlayerCamera && e >= 0.97f) RestorePlayerBody();
        }

        private static Quaternion LookRotation(Vector3 direction)
        {
            return direction.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(direction.normalized, Vector3.up) : Quaternion.identity;
        }

        // ---------- Presentation ----------

        private void UpdatePresentation(float local)
        {
            float fade;
            if (_elapsed < profile.openingBlackSeconds)
            {
                fade = 1f;
            }
            else
            {
                OpeningCinematicProfile.Shot shot = profile.shots[_shotIndex];
                fade = 0f;
                if (shot.holdBlack) fade = 1f;
                if (shot.fadeInSeconds > 0f && local < shot.fadeInSeconds) fade = Mathf.Max(fade, 1f - local / shot.fadeInSeconds);
                if (shot.fadeOutSeconds > 0f && local > shot.duration - shot.fadeOutSeconds)
                {
                    fade = Mathf.Max(fade, (local - (shot.duration - shot.fadeOutSeconds)) / shot.fadeOutSeconds);
                }
            }

            float titleAlpha = 0f;
            if (_titleStart >= 0f)
            {
                float tt = _elapsed - _titleStart;
                if (tt > _titleHold)
                {
                    _titleStart = -1f;
                    _titleText.enabled = false;
                }
                else
                {
                    const float edge = 1.1f;
                    titleAlpha = Mathf.Clamp01(Mathf.Min(tt / edge, (_titleHold - tt) / edge));
                    fade = 1f;
                }
            }

            SetFade(Mathf.Clamp01(fade));
            if (_titleText.enabled) _titleText.color = new Color(0.86f, 0.82f, 0.74f, titleAlpha);

            // Letterbox eases in with the first shot and opens up as the hand-off lands.
            float bars = Mathf.Clamp01(_elapsed / 1.5f);
            OpeningCinematicProfile.Shot current = profile.shots[_shotIndex];
            if (current.endOnPlayerCamera)
            {
                float remaining = current.duration - local;
                bars = Mathf.Min(bars, Mathf.Clamp01(remaining / 2.5f));
            }

            SetLetterbox(bars * profile.letterbox);

            if (_hintText.enabled)
            {
                float hintAlpha = Mathf.Clamp01((5f - _elapsed) / 1.5f) * 0.55f;
                _hintText.color = new Color(0.62f, 0.60f, 0.56f, hintAlpha);
                if (hintAlpha <= 0f) _hintText.enabled = false;
            }
        }

        private void SetFade(float alpha)
        {
            if (_fade != null) _fade.color = new Color(0f, 0f, 0f, alpha);
        }

        private void SetLetterbox(float fraction)
        {
            if (_barTop == null) return;
            _barTop.anchorMin = new Vector2(0f, 1f - fraction);
            _barBottom.anchorMax = new Vector2(1f, fraction);
        }

        private IEnumerator LightningRoutine()
        {
            if (_exteriorKeyLight == null) yield break;
            float[] pattern = { 7f, 0.4f, 4.5f, 1.0f };
            float[] holds = { 0.07f, 0.09f, 0.12f, 0f };
            for (int i = 0; i < pattern.Length; i++)
            {
                _exteriorKeyLight.intensity = _exteriorKeyBaseIntensity * pattern[i];
                yield return new WaitForSecondsRealtime(holds[i]);
            }

            _exteriorKeyLight.intensity = _exteriorKeyBaseIntensity;
            _lightningRoutine = null;
        }

        private void Flicker(HotelLightingZone zone, FlickerProfile flickerProfile, float duration)
        {
            if (_lighting == null) return;
            List<LightFlickerController> lights = _lighting.GetZoneLights(zone);
            if (lights == null) return;
            for (int i = 0; i < lights.Count; i++)
            {
                if (lights[i] == null) continue;
                if (lights[i].TriggerFlicker(flickerProfile, duration, 0.15f, 1f, true) && !_flickered.Contains(lights[i]))
                {
                    _flickered.Add(lights[i]);
                }
            }
        }

        // ---------- Audio ----------

        private void EnsureAudio()
        {
            ResolveMixerGroups();
            if (_voiceSource == null) _voiceSource = CreateSource("IntroNarratorVoice", _voiceGroup);
            if (_sfxSource == null) _sfxSource = CreateSource("IntroCueSfx", _horrorGroup);
            _voiceSource.outputAudioMixerGroup = _voiceGroup;
            _sfxSource.outputAudioMixerGroup = _horrorGroup;
            _voiceSource.priority = 0;
        }

        private void ResolveMixerGroups()
        {
            if (_voiceGroup != null && _ambienceGroup != null && _horrorGroup != null) return;

            SettingsManager settings = SettingsManager.Instance;
            if (settings != null)
            {
                _voiceGroup = settings.VoiceGroup;
                _ambienceGroup = settings.AmbienceGroup;
                _horrorGroup = settings.EffectsGroup;
            }

            AudioMixer mixer = settings != null ? settings.Mixer : null;
            if (mixer == null) mixer = Resources.Load<AudioMixer>("Audio/EndlessHallwayMixer");
            if (mixer != null)
            {
                if (_voiceGroup == null) _voiceGroup = FindGroup(mixer, "Voice");
                if (_ambienceGroup == null) _ambienceGroup = FindGroup(mixer, "Ambience");
                AudioMixerGroup horror = FindGroup(mixer, "Horror");
                if (horror != null) _horrorGroup = horror;
                if (_horrorGroup == null) _horrorGroup = FindGroup(mixer, "Effects");
            }
        }

        private static AudioMixerGroup FindGroup(AudioMixer mixer, string groupName)
        {
            AudioMixerGroup[] groups = mixer.FindMatchingGroups(groupName);
            for (int i = 0; i < groups.Length; i++)
            {
                if (groups[i].name == groupName) return groups[i];
            }

            return null;
        }

        private AudioSource CreateSource(string sourceName, AudioMixerGroup group)
        {
            GameObject go = new GameObject(sourceName);
            go.transform.SetParent(transform, false);
            AudioSource source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.ignoreListenerPause = true;
            source.outputAudioMixerGroup = group;
            return source;
        }

        private void PlayVoice(OpeningCinematicProfile.Cue cue)
        {
            if (cue.clip == null || _voiceSource == null)
            {
                return;
            }

            _voiceSource.Stop();
            _voiceSource.clip = cue.clip;
            _voiceSource.volume = cue.volume * profile.voiceVolume;
            _voiceSource.pitch = 1f;
            _voiceSource.Play();
            _voiceLinesPlayed.Add(cue.clip);

            // Gameplay beds share the AmbienceBed duck the horror layer already uses.
            HorrorAudioController horror = HorrorAudioController.Ensure();
            if (horror != null) horror.DuckAmbienceBed(profile.voiceDuckDb * 0.75f, cue.clip.length, 1.2f);
        }

        private void LayerIn(OpeningCinematicProfile.Cue cue)
        {
            if (string.IsNullOrEmpty(cue.layer)) return;
            if (!_layers.TryGetValue(cue.layer, out Layer layer))
            {
                // Named for what it carries so the settings router treats it as ambience.
                AudioSource src = CreateSource("Intro" + cue.layer + "Ambience", _ambienceGroup);
                src.loop = true;
                layer = new Layer { Source = src, LowPass = src.gameObject.AddComponent<AudioLowPassFilter>() };
                _layers[cue.layer] = layer;
            }

            AudioSource s = layer.Source;
            if (cue.clip != null && s.clip != cue.clip)
            {
                s.clip = cue.clip;
                s.Stop();
                layer.Volume = 0f;
            }

            s.spatialBlend = cue.spatial ? 1f : 0f;
            s.minDistance = 1.5f;
            s.maxDistance = 22f;
            s.rolloffMode = AudioRolloffMode.Logarithmic;
            s.dopplerLevel = 0f;
            s.transform.position = cue.position;
            s.pitch = cue.pitch;
            layer.LowPass.enabled = cue.muffled;
            layer.LowPass.cutoffFrequency = 900f;
            layer.Target = cue.volume;
            layer.Rate = Mathf.Abs(cue.volume - layer.Volume) / Mathf.Max(0.05f, cue.duration);
            if (!s.isPlaying && s.clip != null)
            {
                // Beds start anywhere so repeats never line up; the score starts at its first bar.
                s.time = cue.layer == "Music" ? 0f : UnityEngine.Random.Range(0f, Mathf.Max(0f, s.clip.length - 1f));
                s.Play();
            }
        }

        private void LayerOut(string layerName, float seconds)
        {
            if (string.IsNullOrEmpty(layerName) || !_layers.TryGetValue(layerName, out Layer layer)) return;
            layer.Target = 0f;
            layer.Rate = layer.Volume / Mathf.Max(0.05f, seconds);
        }

        private void UpdateAudio(float dt)
        {
            bool speaking = _voiceSource != null && _voiceSource.isPlaying;
            float duckTarget = speaking ? Mathf.Pow(10f, -profile.voiceDuckDb / 20f) : 1f;
            _duck = Mathf.MoveTowards(_duck, duckTarget, dt * (speaking ? 2.5f : 0.8f));
            StepLayers(dt, _duck);
        }

        private void StepLayers(float dt, float duck)
        {
            foreach (KeyValuePair<string, Layer> pair in _layers)
            {
                Layer layer = pair.Value;
                layer.Volume = Mathf.MoveTowards(layer.Volume, layer.Target, layer.Rate * dt);
                layer.Source.volume = layer.Volume * duck;
                if (layer.Volume <= 0.0001f && layer.Target <= 0f && layer.Source.isPlaying)
                {
                    layer.Source.Stop();
                }
            }
        }

        /// <summary>After the hand-off the intro's own beds fade under the gameplay ambience.</summary>
        private IEnumerator FadeLayersAfterHandoff(float seconds)
        {
            foreach (Layer layer in _layers.Values)
            {
                layer.Target = 0f;
                layer.Rate = layer.Volume / Mathf.Max(0.05f, seconds);
            }

            float t = 0f;
            while (t < seconds + 0.1f)
            {
                t += Time.unscaledDeltaTime;
                _duck = Mathf.MoveTowards(_duck, 1f, Time.unscaledDeltaTime);
                StepLayers(Time.unscaledDeltaTime, _duck);
                yield return null;
            }

            foreach (Layer layer in _layers.Values)
            {
                layer.Source.Stop();
                layer.Volume = 0f;
            }

            _tailRoutine = null;
        }

        // ---------- Rain ----------

        private void EnsureRain()
        {
            if (_rain != null) return;

            GameObject go = new GameObject("IntroRainCurtain");
            go.transform.SetParent(transform, false);
            go.SetActive(false);
            _rain = go.AddComponent<ParticleSystem>();
            _rain.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = _rain.main;
            main.loop = true;
            main.duration = 5f;
            main.startLifetime = 1.1f;
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.022f);
            main.startColor = new Color(0.68f, 0.74f, 0.82f, 0.32f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 4000;
            main.useUnscaledTime = true;
            main.playOnAwake = false;

            ParticleSystem.EmissionModule emission = _rain.emission;
            emission.rateOverTime = 2600f;
            emission.enabled = false;

            ParticleSystem.ShapeModule shape = _rain.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(26f, 0.5f, 26f);

            ParticleSystem.VelocityOverLifetimeModule velocity = _rain.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(-1.4f, -0.8f);
            velocity.y = new ParticleSystem.MinMaxCurve(-19f, -15f);
            velocity.z = new ParticleSystem.MinMaxCurve(0.4f, 0.9f);

            ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.velocityScale = 0.045f;
            renderer.lengthScale = 1.6f;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            if (profile.rainMaterial != null) renderer.sharedMaterial = profile.rainMaterial;

            go.SetActive(true);
        }

        private void UpdateRain()
        {
            if (_rain == null || _cameraTransform == null) return;
            _rain.transform.position = _cameraTransform.position + Vector3.up * 9f + _cameraTransform.forward * 6f;
        }

        private void StopRain()
        {
            if (_rain == null) return;
            ParticleSystem.EmissionModule emission = _rain.emission;
            emission.enabled = false;
            _rain.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        // ---------- Gameplay hand-off ----------

        private void LockGameplay()
        {
            if (gameplayBehavioursToDisable != null)
            {
                _behaviourWasEnabled = new bool[gameplayBehavioursToDisable.Length];
                for (int i = 0; i < gameplayBehavioursToDisable.Length; i++)
                {
                    Behaviour behaviour = gameplayBehavioursToDisable[i];
                    if (behaviour == null) continue;
                    _behaviourWasEnabled[i] = behaviour.enabled;
                    behaviour.enabled = false;
                }
            }

            if (loopManager != null) loopManager.SetGameplayPaused(true);

            if (playerController != null)
            {
                playerController.SetMovementLocked(true);
                playerController.SetExternalPauseActive(true);
            }

            if (playerInteraction != null) playerInteraction.SetInteractionEnabled(false);

            if (cameraHorrorController != null)
            {
                cameraHorrorController.RestoreBaselineImmediate();
                cameraHorrorController.enabled = false;
            }

            if (Application.isPlaying && !Application.isBatchMode)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        private void HidePlayerBody()
        {
            RestorePlayerBody();
            FirstPersonBody body = FindFirstObjectByType<FirstPersonBody>();
            if (body == null) return;
            foreach (Renderer r in body.GetComponentsInChildren<Renderer>(true))
            {
                if (r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly) continue;
                _hiddenBody.Add(r);
                _hiddenBodyModes.Add(r.shadowCastingMode);
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
            }
        }

        private void RestorePlayerBody()
        {
            for (int i = 0; i < _hiddenBody.Count; i++)
            {
                if (_hiddenBody[i] != null) _hiddenBody[i].shadowCastingMode = _hiddenBodyModes[i];
            }

            _hiddenBody.Clear();
            _hiddenBodyModes.Clear();
        }

        /// <summary>Stands the player where Loop 1 begins, looking straight ahead, before any shot runs.</summary>
        private void PlacePlayerAtLobbyStart()
        {
            if (playerController == null) return;
            Vector3 position = loopManager != null ? loopManager.LoopStartPosition : playerController.transform.position;
            Quaternion rotation = loopManager != null ? loopManager.LoopStartRotation : playerController.transform.rotation;
            playerController.TeleportTo(position, rotation, true);
        }

        private void Finish(bool skipped)
        {
            if (_finished)
            {
                return;
            }

            _finished = true;
            _playing = false;
            IsAnyIntroPlaying = false;

            if (_lightningRoutine != null)
            {
                StopCoroutine(_lightningRoutine);
                _lightningRoutine = null;
            }

            if (_exteriorKeyLight != null) _exteriorKeyLight.intensity = _exteriorKeyBaseIntensity;
            if (skipped)
            {
                for (int i = 0; i < _flickered.Count; i++)
                {
                    if (_flickered[i] != null) _flickered[i].RestoreImmediate();
                }

                if (_voiceSource != null) _voiceSource.Stop();
            }

            _flickered.Clear();
            StopRain();
            if (_cameraCaptured) RenderSettings.fogDensity = _savedFogDensity;

            if (_observer != null && _observerScripted)
            {
                _observer.EndScriptedAppearance();
            }

            _observerScripted = false;

            SetExteriorStageActive(false);
            SetEvidencePropsActive(showEvidencePropsDuringGameplay);

            // Same pose the last frame showed, now owned by the player's rig again.
            RestoreCameraHome();
            RestorePlayerBody();
            RestoreGameplayBehaviours();
            SetCrosshairVisible(true);

            SetFade(0f);
            SetLetterbox(0f);
            if (_titleText != null) _titleText.enabled = false;
            if (_hintText != null) _hintText.enabled = false;
            _titleStart = -1f;

            Time.timeScale = 1f;

            if (loopManager != null)
            {
                loopManager.SetGameplayPaused(false);
                loopManager.StartNewGame(true);
            }

            if (playerController != null)
            {
                playerController.SetMovementLocked(false);
                playerController.SetExternalPauseActive(false);
            }

            if (playerInteraction != null) playerInteraction.SetInteractionEnabled(true);

            if (cameraHorrorController != null)
            {
                cameraHorrorController.enabled = true;
                cameraHorrorController.RestoreBaselineImmediate();
            }

            if (Application.isPlaying && !Application.isBatchMode)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }

            // The intro's rain and room tone fade under the hotel ambience instead of cutting.
            if (_layers.Count > 0 && isActiveAndEnabled)
            {
                float seconds = skipped ? 0.8f : (profile != null ? profile.handoffAudioFadeSeconds : 3f);
                _tailRoutine = StartCoroutine(FadeLayersAfterHandoff(seconds));
            }

            onFinished?.Invoke();
            OnIntroCompleted?.Invoke(skipped);
            Debug.Log(skipped ? "[Intro] Opening cinematic skipped; Loop 1 started." : "[Intro] Opening cinematic finished; control handed to the player at the lobby start.");
        }

        private void RestoreGameplayBehaviours()
        {
            if (gameplayBehavioursToDisable == null || _behaviourWasEnabled == null)
            {
                return;
            }

            for (int i = 0; i < gameplayBehavioursToDisable.Length && i < _behaviourWasEnabled.Length; i++)
            {
                if (gameplayBehavioursToDisable[i] != null)
                {
                    gameplayBehavioursToDisable[i].enabled = _behaviourWasEnabled[i];
                }
            }

            _behaviourWasEnabled = null;
        }

        // ---------- UI: fade, letterbox, title ----------

        private void EnsureOverlay()
        {
            if (_canvas != null)
            {
                return;
            }

            GameObject canvasObject = new GameObject("Intro Cinematic Overlay", typeof(Canvas), typeof(CanvasScaler));
            canvasObject.transform.SetParent(transform, false);
            _canvas = canvasObject.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 50;

            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            _barTop = CreateImage(canvasObject.transform, "LetterboxTop", new Vector2(0f, 1f), Vector2.one).rectTransform;
            _barBottom = CreateImage(canvasObject.transform, "LetterboxBottom", Vector2.zero, new Vector2(1f, 0f)).rectTransform;
            _fade = CreateImage(canvasObject.transform, "Fade", Vector2.zero, Vector2.one);

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _titleText = CreateText(canvasObject.transform, "Title", font, 64, new Vector2(0.08f, 0.42f), new Vector2(0.92f, 0.58f));
            _titleText.fontStyle = FontStyle.Normal;
            _titleText.enabled = false;
            _hintText = CreateText(canvasObject.transform, "SkipHint", font, 18, new Vector2(0.60f, 0.015f), new Vector2(0.97f, 0.06f));
            _hintText.alignment = TextAnchor.LowerRight;
            _hintText.text = "ESC  skip";
        }

        private static Image CreateImage(Transform parent, string objectName, Vector2 min, Vector2 max)
        {
            GameObject go = new GameObject(objectName, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            Stretch(go.GetComponent<RectTransform>(), min, max);
            Image image = go.GetComponent<Image>();
            image.color = Color.black;
            image.raycastTarget = false;
            return image;
        }

        private static Text CreateText(Transform parent, string objectName, Font font, int size, Vector2 min, Vector2 max)
        {
            GameObject go = new GameObject(objectName, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            Stretch(go.GetComponent<RectTransform>(), min, max);
            Text text = go.GetComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            text.color = new Color(1f, 1f, 1f, 0f);
            return text;
        }

        private static void Stretch(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        // ---------- Scene helpers ----------

        private void LoadProfileIfMissing()
        {
            if (profile == null)
            {
                profile = OpeningCinematicProfile.LoadDefault();
            }
        }

        private void SetExteriorStageActive(bool active)
        {
            if (exteriorStageRoot != null && exteriorStageRoot.activeSelf != active)
            {
                exteriorStageRoot.SetActive(active);
            }
        }

        private void SetEvidencePropsActive(bool active)
        {
            if (evidencePropsRoot != null)
            {
                evidencePropsRoot.SetActive(active);
            }
        }

        private void SetCrosshairVisible(bool visible)
        {
            if (_crosshairObject == null)
            {
                _crosshairObject = GameObject.Find("Crosshair");
            }

            if (_crosshairObject != null)
            {
                _crosshairObject.SetActive(visible);
            }
        }

        private void BindSceneReferences()
        {
            if (playerController == null) playerController = FindFirstObjectByType<FirstPersonController>();
            if (playerInteraction == null) playerInteraction = FindFirstObjectByType<PlayerInteraction>();
            if (cameraHorrorController == null) cameraHorrorController = FindFirstObjectByType<CameraHorrorController>();
            if (loopManager == null) loopManager = FindFirstObjectByType<LoopManager>();
            if (_observer == null) _observer = FindFirstObjectByType<ObserverAI>();
            if (_lighting == null) _lighting = FindFirstObjectByType<LightingController>();
            if (_audioManager == null) _audioManager = FindFirstObjectByType<AudioManager>();
        }

        private static bool WasEscapePressedThisFrame()
        {
            var devices = InputSystem.devices;
            for (int i = 0; i < devices.Count; i++)
            {
                if (devices[i] is Keyboard kb && kb.escapeKey.wasPressedThisFrame)
                {
                    return true;
                }

                if (devices[i] is Gamepad pad && pad.startButton.wasPressedThisFrame)
                {
                    return true;
                }
            }

            return false;
        }

        private void OnDisable()
        {
            if (_playing)
            {
                Finish(true);
            }

            IsAnyIntroPlaying = false;
        }

        private void OnDestroy()
        {
            IsAnyIntroPlaying = false;
        }
    }
}
