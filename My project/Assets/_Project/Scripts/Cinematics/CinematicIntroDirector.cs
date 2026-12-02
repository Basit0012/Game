using System;
using System.Collections;
using EndlessHallway.Anomalies;
using EndlessHallway.Audio;
using EndlessHallway.Interaction;
using EndlessHallway.Lighting;
using EndlessHallway.Observer;
using EndlessHallway.Player;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace EndlessHallway.Cinematics
{
    /// <summary>
    /// Extended standalone opening cinematic director for The Endless Hallway.
    /// Drives the hybrid Blender exterior -> Hotel_MarrowPoint lobby, Soviet elevator,
    /// investigation evidence, backlit corridor Observer silhouette, and title reveal,
    /// while cleanly handing off to playable Loop 1 on completion or Escape skip.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CinematicIntroDirector : MonoBehaviour
    {
        [Serializable]
        public sealed class Shot
        {
            [Tooltip("Optional starting pose when cutting from another space so cameras never pass through walls.")]
            public Transform startAnchor;
            [Tooltip("Target camera transform for the end of this shot.")]
            public Transform anchor;
            [Min(0.1f)] public float seconds = 8f;
            [Range(20f, 90f)] public float startFieldOfView = 52f;
            [Range(20f, 90f)] public float fieldOfView = 46f;
            [Tooltip("Dip smoothly through black on entry when jumping to a new room/exterior.")]
            public bool cutFadeOnEntry;
            [Tooltip("Flicker these existing corridor lights during this shot. Original intensities are restored afterward.")]
            public Light[] flickerLights;
            [Tooltip("Keep exterior staging active during this shot.")]
            public bool usesExteriorStage;
            [Tooltip("Optional fog density override for this shot (-1 leaves baseline untouched).")]
            public float fogDensityOverride = -1f;
        }

        [Serializable]
        public sealed class TimedCue
        {
            [Min(0f)] public float atSeconds;
            public AudioClip clip;
            [Range(0f, 1f)] public float volume = 0.45f;
            [Range(0.5f, 1.5f)] public float pitch = 1f;
            [Tooltip("Optional world anchor to play the cue positionally via AudioManager.")]
            public Transform worldAnchor;
        }

        [Serializable]
        public sealed class WhisperLine
        {
            [Min(0f)] public float atSeconds;
            [Min(0.5f)] public float durationSeconds = 4f;
            public string text;
        }

        [Header("Sequence")]
        [SerializeField] private bool playOnStart = false;
        [SerializeField] private bool allowEscapeToSkip = true;
        [SerializeField, Min(0f)] private float openingBlackSeconds = 1.6f;
        [SerializeField, Min(0f)] private float titleAtSeconds = 44.0f;
        [SerializeField, Min(0.1f)] private float titleHoldSeconds = 4.4f;
        [SerializeField, Min(0f)] private float closingFadeSeconds = 1.2f;
        [SerializeField, Min(0.05f)] private float shotCutFadeSeconds = 0.45f;
        [SerializeField] private string title = "THE ENDLESS HALLWAY";
        [SerializeField] private Shot[] shots = Array.Empty<Shot>();

        [Header("Scene & System References")]
        [SerializeField] private Camera cinematicCamera;
        [SerializeField] private Behaviour[] gameplayBehavioursToDisable;
        [SerializeField] private FirstPersonController playerController;
        [SerializeField] private PlayerInteraction playerInteraction;
        [SerializeField] private CameraHorrorController cameraHorrorController;
        [SerializeField] private LoopManager loopManager;
        [SerializeField] private AudioManager audioManager;
        [SerializeField] private ObserverAI observerAI;
        [SerializeField] private GameObject exteriorStageRoot;
        [SerializeField] private GameObject evidencePropsRoot;
        [SerializeField] private Vector3 observerCorridorPosition = new Vector3(0f, 0.05f, 36.5f);
        [SerializeField, Min(0f)] private float observerVisibleAtSeconds = 35.5f;

        [Header("Audio & Narration")]
        [SerializeField] private AudioSource cinematicAudioSource;
        [SerializeField] private AudioClip ambientBedClip;
        [SerializeField, Range(0f, 1f)] private float ambientBedVolume = 0.40f;
        [SerializeField] private TimedCue[] audioCues = Array.Empty<TimedCue>();
        [SerializeField] private AudioClip narration;
        [SerializeField, Min(0f)] private float narrationAtSeconds = 26.0f;
        [SerializeField, Range(0f, 1f)] private float narrationVolume = 0.72f;
        [SerializeField] private WhisperLine[] whisperLines = Array.Empty<WhisperLine>();
        [SerializeField] private UnityEvent onFinished;

        private Image _blackOverlay;
        private Text _titleText;
        private Text _whisperText;
        private Canvas _canvas;

        private bool _playing;
        private bool _finished;
        private bool _hasPlayedInSession;
        private float _elapsed;

        private Transform _cameraParent;
        private Vector3 _cameraStartLocalPosition;
        private Quaternion _cameraStartLocalRotation;
        private float _cameraStartFov;
        private float _baselineFogDensity;
        private bool _baselineFogCaptured;

        private bool[] _behaviourWasEnabled;
        private float[][] _lightBaseIntensity;
        private bool _narrationStarted;
        private bool _observerStaged;
        private int _nextCue;
        private int _nextWhisper;
        private float _whisperTimer;
        private int _lastShotIndex = -1;
        private Coroutine _fadeRoutine;

        private GameObject _crosshairObject;
        private bool _crosshairWasActive = true;

        public static bool IsAnyIntroPlaying { get; private set; }
        public static float SuppressPauseUntilRealtime { get; private set; }

        public bool IsPlaying => _playing;
        public bool HasPlayedInSession => _hasPlayedInSession;
        public float ElapsedSeconds => _elapsed;
        public Shot[] Shots => shots;
        public TimedCue[] AudioCues => audioCues;
        public GameObject ExteriorStageRoot => exteriorStageRoot;
        public GameObject EvidencePropsRoot => evidencePropsRoot;

        public event Action<bool> OnIntroCompleted;

        private void Awake()
        {
            BindSceneReferences();
            SetExteriorStageActive(false);
            SetEvidencePropsActive(false);
        }

        private void Start()
        {
            if (playOnStart && !_hasPlayedInSession)
            {
                Play();
            }
        }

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

            _elapsed += Time.unscaledDeltaTime;
            PlayDueAudio();
            UpdateWhispers();

            if (!_narrationStarted && narration != null && _elapsed >= narrationAtSeconds)
            {
                _narrationStarted = true;
                PlayClip(narration, narrationVolume, 1f);
            }

            UpdateObserverSilhouette();
            ApplyShotPose();
            ApplyTitle();

            if (_elapsed >= SequenceDuration())
            {
                Finish(false);
            }
        }

        public void Play()
        {
            BindSceneReferences();

            if (_playing)
            {
                return;
            }

            if (cinematicCamera == null)
            {
                cinematicCamera = Camera.main;
            }

            if (cinematicCamera == null)
            {
                Debug.LogError("[CinematicIntro] Needs a cinematic camera or MainCamera.", this);
                return;
            }

            _finished = false;
            _hasPlayedInSession = true;
            _playing = true;
            IsAnyIntroPlaying = true;
            _elapsed = 0f;
            _nextCue = 0;
            _nextWhisper = 0;
            _whisperTimer = 0f;
            _lastShotIndex = -1;
            _narrationStarted = false;
            _observerStaged = false;

            Time.timeScale = 1f;
            EnsureOverlay();
            CaptureBaselineState();

            SetEvidencePropsActive(true);
            SetExteriorStageActive(shots != null && shots.Length > 0 && shots[0] != null && shots[0].usesExteriorStage);
            SetCrosshairVisible(false);

            if (loopManager != null)
            {
                loopManager.SetGameplayPaused(true);
            }

            if (playerController != null)
            {
                playerController.SetMovementLocked(true);
                playerController.SetExternalPauseActive(true);
            }

            if (playerInteraction != null)
            {
                playerInteraction.SetInteractionEnabled(false);
            }

            if (cameraHorrorController != null)
            {
                cameraHorrorController.RestoreBaselineImmediate();
                cameraHorrorController.enabled = false;
            }

            // Detach camera temporarily only in transform space while preserving original parent reference.
            if (cinematicAudioSource != null && ambientBedClip != null)
            {
                cinematicAudioSource.clip = ambientBedClip;
                cinematicAudioSource.loop = true;
                cinematicAudioSource.volume = ambientBedVolume;
                cinematicAudioSource.pitch = 1f;
                cinematicAudioSource.Play();
            }

            _blackOverlay.color = Color.black;
            _titleText.enabled = false;
            if (_whisperText != null)
            {
                _whisperText.enabled = false;
                _whisperText.text = string.Empty;
            }

            if (_fadeRoutine != null)
            {
                StopCoroutine(_fadeRoutine);
            }
            _fadeRoutine = StartCoroutine(OpeningFadeRoutine());
            Debug.Log("[CinematicIntro] Opening cinematic sequence started.");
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

        public void ConfigureRuntime(
            Camera cam,
            Shot[] configuredShots,
            TimedCue[] configuredCues,
            WhisperLine[] configuredWhispers,
            AudioSource audioSource,
            AudioClip windBed,
            AudioClip narrationClip,
            GameObject exteriorRoot,
            GameObject evidenceRoot,
            Behaviour[] behavioursToDisable)
        {
            cinematicCamera = cam;
            shots = configuredShots ?? Array.Empty<Shot>();
            audioCues = configuredCues ?? Array.Empty<TimedCue>();
            whisperLines = configuredWhispers ?? Array.Empty<WhisperLine>();
            cinematicAudioSource = audioSource;
            ambientBedClip = windBed;
            narration = narrationClip;
            exteriorStageRoot = exteriorRoot;
            evidencePropsRoot = evidenceRoot;
            gameplayBehavioursToDisable = behavioursToDisable;
        }

        private IEnumerator OpeningFadeRoutine()
        {
            if (openingBlackSeconds > 0f)
            {
                yield return new WaitForSecondsRealtime(openingBlackSeconds);
            }

            if (!_playing)
            {
                yield break;
            }

            yield return FadeOverlay(1f, 0f, shotCutFadeSeconds);
        }

        private float SequenceDuration()
        {
            return Mathf.Max(titleAtSeconds + titleHoldSeconds + closingFadeSeconds, openingBlackSeconds + 0.5f);
        }

        private void ApplyShotPose()
        {
            if (shots == null || shots.Length == 0)
            {
                return;
            }

            float cursor = openingBlackSeconds;
            Transform previous = null;
            Vector3 fromPosition = cinematicCamera.transform.position;
            Quaternion fromRotation = cinematicCamera.transform.rotation;
            float fromFov = _cameraStartFov;

            for (int i = 0; i < shots.Length; i++)
            {
                Shot shot = shots[i];
                if (shot == null || shot.anchor == null)
                {
                    continue;
                }

                float duration = Mathf.Max(0.1f, shot.seconds);
                if (_elapsed < cursor + duration)
                {
                    if (_lastShotIndex != i)
                    {
                        _lastShotIndex = i;
                        OnEnteredShot(shot);
                    }

                    Vector3 shotStartPos = shot.startAnchor != null ? shot.startAnchor.position : fromPosition;
                    Quaternion shotStartRot = shot.startAnchor != null ? shot.startAnchor.rotation : fromRotation;
                    float shotStartFov = shot.startAnchor != null ? shot.startFieldOfView : fromFov;

                    float localElapsed = Mathf.Max(0f, _elapsed - cursor);
                    float t = Mathf.Clamp01(localElapsed / duration);
                    float smooth = t * t * (3f - 2f * t);

                    cinematicCamera.transform.position = Vector3.Lerp(shotStartPos, shot.anchor.position, smooth);
                    cinematicCamera.transform.rotation = Quaternion.Slerp(shotStartRot, shot.anchor.rotation, smooth);
                    cinematicCamera.fieldOfView = Mathf.Lerp(shotStartFov, shot.fieldOfView, smooth);

                    if (shot.cutFadeOnEntry && _elapsed < titleAtSeconds)
                    {
                        if (localElapsed < 0.25f)
                        {
                            SetOverlayAlpha(1f - localElapsed / 0.25f);
                        }
                        else if (_elapsed >= openingBlackSeconds + shotCutFadeSeconds)
                        {
                            SetOverlayAlpha(0f);
                        }
                    }

                    ApplyShotLightsFlicker(shot, smooth);
                    return;
                }

                cursor += duration;
                previous = shot.anchor;
                fromPosition = previous.position;
                fromRotation = previous.rotation;
                fromFov = shot.fieldOfView;
            }

            if (previous != null)
            {
                cinematicCamera.transform.SetPositionAndRotation(previous.position, previous.rotation);
                cinematicCamera.fieldOfView = fromFov;
            }
        }

        private void OnEnteredShot(Shot shot)
        {
            SetExteriorStageActive(shot.usesExteriorStage);

            if (shot.fogDensityOverride >= 0f)
            {
                RenderSettings.fogDensity = shot.fogDensityOverride;
            }
            else if (_baselineFogCaptured)
            {
                RenderSettings.fogDensity = _baselineFogDensity;
            }
        }

        private static void ApplyShotLightsFlicker(Shot shot, float progress)
        {
            if (shot.flickerLights == null || shot.flickerLights.Length == 0 || progress < 0.30f)
            {
                return;
            }

            float pulse = Mathf.PerlinNoise(progress * 32f, shot.anchor.GetInstanceID() * 0.01f);
            float scale = pulse > 0.68f ? 0.14f : 1f;
            for (int i = 0; i < shot.flickerLights.Length; i++)
            {
                Light targetLight = shot.flickerLights[i];
                if (targetLight != null && scale < 0.5f)
                {
                    targetLight.intensity *= scale;
                }
            }
        }

        private void UpdateObserverSilhouette()
        {
            if (observerAI == null || _observerStaged)
            {
                return;
            }

            if (_elapsed >= observerVisibleAtSeconds && _elapsed < titleAtSeconds)
            {
                _observerStaged = true;
                observerAI.BeginAtticFinale(observerCorridorPosition, Vector3.forward);
                observerAI.SetAtticFinaleFaceReveal(false);
                observerAI.SetAtticFinaleColliderEnabled(false);
                observerAI.SetAtticFinaleWalkAnimation(false);
            }
        }

        private void PlayDueAudio()
        {
            if (audioCues == null)
            {
                return;
            }

            while (_nextCue < audioCues.Length)
            {
                TimedCue cue = audioCues[_nextCue];
                if (cue == null)
                {
                    _nextCue++;
                    continue;
                }

                if (_elapsed < cue.atSeconds)
                {
                    break;
                }

                _nextCue++;
                if (cue.clip != null)
                {
                    if (audioManager != null && cue.worldAnchor != null)
                    {
                        audioManager.PlayPositionalClip(cue.clip, cue.worldAnchor.position, cue.volume, cue.pitch);
                    }
                    else
                    {
                        PlayClip(cue.clip, cue.volume, cue.pitch);
                    }
                }
            }
        }

        private void UpdateWhispers()
        {
            if (_whisperText == null)
            {
                return;
            }

            if (whisperLines != null)
            {
                while (_nextWhisper < whisperLines.Length)
                {
                    WhisperLine line = whisperLines[_nextWhisper];
                    if (line == null)
                    {
                        _nextWhisper++;
                        continue;
                    }

                    if (_elapsed < line.atSeconds)
                    {
                        break;
                    }

                    _nextWhisper++;
                    _whisperText.text = line.text ?? string.Empty;
                    _whisperText.enabled = !string.IsNullOrWhiteSpace(_whisperText.text);
                    _whisperTimer = line.durationSeconds;
                }
            }

            if (_whisperTimer > 0f)
            {
                _whisperTimer -= Time.unscaledDeltaTime;
                if (_whisperTimer <= 0f)
                {
                    _whisperText.enabled = false;
                    _whisperText.text = string.Empty;
                }
            }
        }

        private void PlayClip(AudioClip clip, float volume, float pitch)
        {
            if (cinematicAudioSource == null || clip == null)
            {
                return;
            }

            cinematicAudioSource.pitch = pitch;
            cinematicAudioSource.PlayOneShot(clip, volume);
        }

        private void ApplyTitle()
        {
            if (_elapsed >= titleAtSeconds && _elapsed < titleAtSeconds + titleHoldSeconds)
            {
                if (_whisperText != null)
                {
                    _whisperText.enabled = false;
                }

                _titleText.enabled = true;
                float t = Mathf.Clamp01((_elapsed - titleAtSeconds) / 0.85f);
                Color color = _titleText.color;
                color.a = t;
                _titleText.color = color;
                _blackOverlay.color = Color.black;
            }
            else if (_elapsed >= titleAtSeconds + titleHoldSeconds)
            {
                _titleText.enabled = false;
                float fadeStart = titleAtSeconds + titleHoldSeconds;
                float alpha = closingFadeSeconds <= 0f
                    ? 0f
                    : 1f - Mathf.Clamp01((_elapsed - fadeStart) / closingFadeSeconds);
                _blackOverlay.color = new Color(0f, 0f, 0f, alpha);
            }
        }

        private void CaptureBaselineState()
        {
            _cameraParent = cinematicCamera.transform.parent;
            _cameraStartLocalPosition = cinematicCamera.transform.localPosition;
            _cameraStartLocalRotation = cinematicCamera.transform.localRotation;
            _cameraStartFov = cinematicCamera.fieldOfView;

            if (!_baselineFogCaptured)
            {
                _baselineFogDensity = RenderSettings.fogDensity;
                _baselineFogCaptured = true;
            }

            if (gameplayBehavioursToDisable != null)
            {
                _behaviourWasEnabled = new bool[gameplayBehavioursToDisable.Length];
                for (int i = 0; i < gameplayBehavioursToDisable.Length; i++)
                {
                    Behaviour behaviour = gameplayBehavioursToDisable[i];
                    if (behaviour == null)
                    {
                        continue;
                    }

                    _behaviourWasEnabled[i] = behaviour.enabled;
                    behaviour.enabled = false;
                }
            }

            if (shots != null)
            {
                _lightBaseIntensity = new float[shots.Length][];
                for (int i = 0; i < shots.Length; i++)
                {
                    Light[] lights = shots[i] != null ? shots[i].flickerLights : null;
                    _lightBaseIntensity[i] = new float[lights != null ? lights.Length : 0];
                    if (lights == null)
                    {
                        continue;
                    }

                    for (int j = 0; j < lights.Length; j++)
                    {
                        _lightBaseIntensity[i][j] = lights[j] != null ? lights[j].intensity : 0f;
                    }
                }
            }
        }

        private void EnsureOverlay()
        {
            if (_canvas != null)
            {
                return;
            }

            GameObject canvasObject = new GameObject(
                "Cinematic Intro Overlay",
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            _canvas = canvasObject.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 50;

            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);

            GameObject black = new GameObject("Fade", typeof(RectTransform), typeof(Image));
            black.transform.SetParent(canvasObject.transform, false);
            RectTransform blackRect = black.GetComponent<RectTransform>();
            blackRect.anchorMin = Vector2.zero;
            blackRect.anchorMax = Vector2.one;
            blackRect.offsetMin = Vector2.zero;
            blackRect.offsetMax = Vector2.zero;
            _blackOverlay = black.GetComponent<Image>();
            _blackOverlay.color = Color.black;
            _blackOverlay.raycastTarget = false;

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null)
            {
                font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            }

            GameObject titleObject = new GameObject("Title", typeof(RectTransform), typeof(Text));
            titleObject.transform.SetParent(canvasObject.transform, false);
            RectTransform titleRect = titleObject.GetComponent<RectTransform>();
            titleRect.anchorMin = new Vector2(0.08f, 0.43f);
            titleRect.anchorMax = new Vector2(0.92f, 0.57f);
            titleRect.offsetMin = Vector2.zero;
            titleRect.offsetMax = Vector2.zero;
            _titleText = titleObject.GetComponent<Text>();
            _titleText.text = title;
            _titleText.alignment = TextAnchor.MiddleCenter;
            _titleText.font = font;
            _titleText.fontSize = 54;
            _titleText.color = new Color(0.86f, 0.84f, 0.78f, 0f);
            _titleText.raycastTarget = false;
            _titleText.enabled = false;

            GameObject whisperObject = new GameObject("WhisperCaption", typeof(RectTransform), typeof(Text));
            whisperObject.transform.SetParent(canvasObject.transform, false);
            RectTransform whisperRect = whisperObject.GetComponent<RectTransform>();
            whisperRect.anchorMin = new Vector2(0.12f, 0.06f);
            whisperRect.anchorMax = new Vector2(0.88f, 0.14f);
            whisperRect.offsetMin = Vector2.zero;
            whisperRect.offsetMax = Vector2.zero;
            _whisperText = whisperObject.GetComponent<Text>();
            _whisperText.alignment = TextAnchor.MiddleCenter;
            _whisperText.font = font;
            _whisperText.fontSize = 24;
            _whisperText.color = new Color(0.82f, 0.80f, 0.75f, 0.90f);
            _whisperText.raycastTarget = false;
            _whisperText.enabled = false;
        }

        private IEnumerator FadeOverlay(float from, float to, float seconds)
        {
            if (seconds <= 0f)
            {
                SetOverlayAlpha(to);
                yield break;
            }

            float elapsed = 0f;
            while (elapsed < seconds && _playing)
            {
                elapsed += Time.unscaledDeltaTime;
                SetOverlayAlpha(Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / seconds)));
                yield return null;
            }

            if (_playing)
            {
                SetOverlayAlpha(to);
            }
        }

        private void SetOverlayAlpha(float alpha)
        {
            if (_blackOverlay != null)
            {
                _blackOverlay.color = new Color(0f, 0f, 0f, alpha);
            }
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

            if (_fadeRoutine != null)
            {
                StopCoroutine(_fadeRoutine);
                _fadeRoutine = null;
            }

            if (cinematicAudioSource != null)
            {
                cinematicAudioSource.Stop();
                cinematicAudioSource.clip = null;
                cinematicAudioSource.loop = false;
            }

            SetExteriorStageActive(false);
            SetEvidencePropsActive(false);

            if (_observerStaged && observerAI != null)
            {
                observerAI.ReleaseAtticFinaleControl();
                _observerStaged = false;
            }

            if (_baselineFogCaptured)
            {
                RenderSettings.fogDensity = _baselineFogDensity;
            }

            RestoreCameraAndLights();
            RestoreGameplayBehaviours();
            SetCrosshairVisible(true);

            if (_blackOverlay != null)
            {
                SetOverlayAlpha(0f);
            }

            if (_titleText != null)
            {
                _titleText.enabled = false;
            }

            if (_whisperText != null)
            {
                _whisperText.enabled = false;
                _whisperText.text = string.Empty;
            }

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

            if (playerInteraction != null)
            {
                playerInteraction.SetInteractionEnabled(true);
            }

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

            onFinished?.Invoke();
            OnIntroCompleted?.Invoke(skipped);
            Debug.Log(skipped ? "[CinematicIntro] Intro skipped cleanly; Loop 1 started." : "[CinematicIntro] Intro completed cleanly; Loop 1 started.");
        }

        private void RestoreCameraAndLights()
        {
            if (cinematicCamera != null)
            {
                if (_cameraParent != null && cinematicCamera.transform.parent != _cameraParent)
                {
                    cinematicCamera.transform.SetParent(_cameraParent, false);
                }

                cinematicCamera.transform.localPosition = _cameraStartLocalPosition;
                cinematicCamera.transform.localRotation = _cameraStartLocalRotation;
                cinematicCamera.fieldOfView = _cameraStartFov;
            }

            if (shots == null || _lightBaseIntensity == null)
            {
                return;
            }

            for (int i = 0; i < shots.Length && i < _lightBaseIntensity.Length; i++)
            {
                Light[] lights = shots[i] != null ? shots[i].flickerLights : null;
                if (lights == null)
                {
                    continue;
                }

                for (int j = 0; j < lights.Length && j < _lightBaseIntensity[i].Length; j++)
                {
                    if (lights[j] != null)
                    {
                        lights[j].intensity = _lightBaseIntensity[i][j];
                    }
                }
            }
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
        }

        private void SetExteriorStageActive(bool active)
        {
            if (exteriorStageRoot != null)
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
                if (_crosshairObject != null)
                {
                    _crosshairWasActive = _crosshairObject.activeSelf;
                }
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
            if (audioManager == null) audioManager = FindFirstObjectByType<AudioManager>();
            if (observerAI == null) observerAI = FindFirstObjectByType<ObserverAI>();
            if (cinematicCamera == null) cinematicCamera = Camera.main;
        }

        private static bool WasEscapePressedThisFrame()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                return true;
            }

            var keyboards = InputSystem.devices;
            for (int i = 0; i < keyboards.Count; i++)
            {
                if (keyboards[i] is Keyboard kb && kb.escapeKey.wasPressedThisFrame)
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
