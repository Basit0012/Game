using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace EndlessHallway.Cinematics
{
    /// <summary>
    /// Standalone, inspector-driven opening sequence for The Endless Hallway.
    /// Add it to the Hotel_MarrowPoint scene and assign camera anchors, audio, and gameplay behaviours.
    /// The script deliberately has no dependency on the project's manager assemblies.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CinematicIntroDirector : MonoBehaviour
    {
        [Serializable]
        private sealed class Shot
        {
            [Tooltip("A camera transform positioned for this shot. The camera glides from the previous shot to it.")]
            public Transform anchor;
            [Min(0.1f)] public float seconds = 15f;
            [Range(20f, 90f)] public float fieldOfView = 52f;
            [Tooltip("Flicker these existing corridor lights during this shot. Their original intensities are restored afterward.")]
            public Light[] flickerLights;
        }

        [Serializable]
        private sealed class TimedCue
        {
            [Min(0f)] public float atSeconds;
            public AudioClip clip;
            [Range(0f, 1f)] public float volume = 0.35f;
            [Range(0.5f, 1.5f)] public float pitch = 1f;
        }

        [Header("Sequence")]
        [SerializeField] private bool playOnStart = true;
        [SerializeField] private bool allowEscapeToSkip = true;
        [SerializeField, Min(0f)] private float openingBlackSeconds = 2.5f;
        [SerializeField, Min(0f)] private float titleAtSeconds = 70f;
        [SerializeField, Min(0.1f)] private float titleHoldSeconds = 8f;
        [SerializeField, Min(0f)] private float closingFadeSeconds = 1.5f;
        [SerializeField, Min(0.05f)] private float shotCutFadeSeconds = 0.55f;
        [SerializeField] private string title = "THE ENDLESS HALLWAY";
        [SerializeField] private Shot[] shots = new Shot[4];

        [Header("Scene References")]
        [SerializeField] private Camera cinematicCamera;
        [SerializeField] private Behaviour[] gameplayBehavioursToDisable;
        [SerializeField] private AudioSource cinematicAudioSource;
        [SerializeField] private TimedCue[] audioCues;
        [SerializeField] private AudioClip narration;
        [SerializeField, Min(0f)] private float narrationAtSeconds = 30f;
        [SerializeField, Range(0f, 1f)] private float narrationVolume = 0.85f;
        [SerializeField] private UnityEvent onFinished;

        private Image _blackOverlay;
        private Text _titleText;
        private Canvas _canvas;
        private bool _playing;
        private bool _finished;
        private float _elapsed;
        private Vector3 _cameraStartPosition;
        private Quaternion _cameraStartRotation;
        private float _cameraStartFov;
        private bool[] _behaviourWasEnabled;
        private float[][] _lightBaseIntensity;
        private bool _narrationStarted;
        private int _nextCue;
        private Coroutine _routine;

        public bool IsPlaying => _playing;
        public float ElapsedSeconds => _elapsed;

        private void Start()
        {
            if (playOnStart) Play();
        }

        private void Update()
        {
            if (!_playing) return;
            if (allowEscapeToSkip && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                Skip();
                return;
            }

            _elapsed += Time.unscaledDeltaTime;
            PlayDueAudio();
            if (!_narrationStarted && narration != null && _elapsed >= narrationAtSeconds)
            {
                _narrationStarted = true;
                PlayClip(narration, narrationVolume, 1f);
            }

            ApplyShotPose();
            ApplyTitle();
            if (_elapsed >= SequenceDuration()) Finish(false);
        }

        public void Play()
        {
            if (_playing || _finished) return;
            if (cinematicCamera == null) cinematicCamera = Camera.main;
            if (cinematicCamera == null)
            {
                Debug.LogError("CinematicIntroDirector needs a cinematic camera or a MainCamera-tagged camera.", this);
                return;
            }

            EnsureOverlay();
            _cameraStartPosition = cinematicCamera.transform.position;
            _cameraStartRotation = cinematicCamera.transform.rotation;
            _cameraStartFov = cinematicCamera.fieldOfView;
            CaptureAndDisableGameplay();
            CaptureLightBaselines();
            _elapsed = 0f;
            _nextCue = 0;
            _narrationStarted = false;
            _playing = true;
            _blackOverlay.color = Color.black;
            _titleText.enabled = false;
            _routine = StartCoroutine(OpeningFade());
        }

        public void Skip()
        {
            if (!_playing) return;
            Finish(true);
        }

        private IEnumerator OpeningFade()
        {
            if (openingBlackSeconds > 0f) yield return new WaitForSecondsRealtime(openingBlackSeconds);
            if (!_playing) yield break;
            yield return FadeOverlay(1f, 0f, shotCutFadeSeconds);
        }

        private float SequenceDuration()
        {
            return Mathf.Max(titleAtSeconds + titleHoldSeconds + closingFadeSeconds, openingBlackSeconds + 0.1f);
        }

        private void ApplyShotPose()
        {
            if (shots == null || shots.Length == 0) return;
            float cursor = openingBlackSeconds;
            Transform previous = null;
            Vector3 fromPosition = _cameraStartPosition;
            Quaternion fromRotation = _cameraStartRotation;
            float fromFov = _cameraStartFov;

            for (int i = 0; i < shots.Length; i++)
            {
                Shot shot = shots[i];
                if (shot == null || shot.anchor == null) continue;
                float duration = Mathf.Max(0.1f, shot.seconds);
                if (_elapsed < cursor + duration)
                {
                    float t = Mathf.Clamp01((_elapsed - cursor) / duration);
                    t = t * t * (3f - 2f * t);
                    cinematicCamera.transform.position = Vector3.Lerp(fromPosition, shot.anchor.position, t);
                    cinematicCamera.transform.rotation = Quaternion.Slerp(fromRotation, shot.anchor.rotation, t);
                    cinematicCamera.fieldOfView = Mathf.Lerp(fromFov, shot.fieldOfView, t);
                    Flicker(shot, t);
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

        private static void Flicker(Shot shot, float progress)
        {
            if (shot.flickerLights == null || shot.flickerLights.Length == 0 || progress < 0.38f) return;
            float pulse = Mathf.PerlinNoise(progress * 36f, shot.anchor.GetInstanceID() * 0.01f);
            if (pulse > 0.72f)
            {
                for (int i = 0; i < shot.flickerLights.Length; i++)
                {
                    Light light = shot.flickerLights[i];
                    if (light != null) light.intensity *= 0.12f;
                }
            }
        }

        private void PlayDueAudio()
        {
            if (audioCues == null) return;
            while (_nextCue < audioCues.Length)
            {
                TimedCue cue = audioCues[_nextCue];
                if (cue == null) { _nextCue++; continue; }
                if (_elapsed < cue.atSeconds) break;
                _nextCue++;
                if (cue.clip != null) PlayClip(cue.clip, cue.volume, cue.pitch);
            }
        }

        private void PlayClip(AudioClip clip, float volume, float pitch)
        {
            if (cinematicAudioSource == null || clip == null) return;
            cinematicAudioSource.pitch = pitch;
            cinematicAudioSource.PlayOneShot(clip, volume);
        }

        private void ApplyTitle()
        {
            if (_elapsed >= titleAtSeconds && _elapsed < titleAtSeconds + titleHoldSeconds)
            {
                _titleText.enabled = true;
                float t = Mathf.Clamp01((_elapsed - titleAtSeconds) / 0.8f);
                Color color = _titleText.color;
                color.a = t;
                _titleText.color = color;
                _blackOverlay.color = Color.black;
            }
            else if (_elapsed >= titleAtSeconds + titleHoldSeconds)
            {
                _titleText.enabled = false;
                float fadeStart = titleAtSeconds + titleHoldSeconds;
                float alpha = closingFadeSeconds <= 0f ? 0f : 1f - Mathf.Clamp01((_elapsed - fadeStart) / closingFadeSeconds);
                _blackOverlay.color = new Color(0f, 0f, 0f, alpha);
            }
        }

        private void CaptureAndDisableGameplay()
        {
            if (gameplayBehavioursToDisable == null) return;
            _behaviourWasEnabled = new bool[gameplayBehavioursToDisable.Length];
            for (int i = 0; i < gameplayBehavioursToDisable.Length; i++)
            {
                Behaviour behaviour = gameplayBehavioursToDisable[i];
                if (behaviour == null) continue;
                _behaviourWasEnabled[i] = behaviour.enabled;
                behaviour.enabled = false;
            }
        }

        private void CaptureLightBaselines()
        {
            _lightBaseIntensity = new float[shots != null ? shots.Length : 0][];
            for (int i = 0; i < _lightBaseIntensity.Length; i++)
            {
                Light[] lights = shots[i] != null ? shots[i].flickerLights : null;
                _lightBaseIntensity[i] = new float[lights != null ? lights.Length : 0];
                if (lights == null) continue;
                for (int j = 0; j < lights.Length; j++)
                    _lightBaseIntensity[i][j] = lights[j] != null ? lights[j].intensity : 0f;
            }
        }

        private void EnsureOverlay()
        {
            if (_canvas != null) return;
            GameObject canvasObject = new GameObject("Cinematic Intro Overlay", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            _canvas = canvasObject.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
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
            _titleText.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            _titleText.fontSize = 46;
            _titleText.color = new Color(0.82f, 0.81f, 0.77f, 0f);
            _titleText.enabled = false;
        }

        private IEnumerator FadeOverlay(float from, float to, float seconds)
        {
            if (seconds <= 0f) { SetOverlayAlpha(to); yield break; }
            float elapsed = 0f;
            while (elapsed < seconds && _playing)
            {
                elapsed += Time.unscaledDeltaTime;
                SetOverlayAlpha(Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / seconds)));
                yield return null;
            }
            SetOverlayAlpha(to);
        }

        private void SetOverlayAlpha(float alpha)
        {
            if (_blackOverlay != null) _blackOverlay.color = new Color(0f, 0f, 0f, alpha);
        }

        private void Finish(bool skipped)
        {
            if (_finished) return;
            _finished = true;
            _playing = false;
            if (_routine != null) StopCoroutine(_routine);
            if (cinematicAudioSource != null) cinematicAudioSource.Stop();
            RestoreCameraAndLights();
            RestoreGameplayBehaviours();
            if (_blackOverlay != null) SetOverlayAlpha(0f);
            if (_titleText != null) _titleText.enabled = false;
            onFinished?.Invoke();
            if (skipped) Debug.Log("Cinematic intro skipped.", this);
        }

        private void RestoreCameraAndLights()
        {
            if (cinematicCamera != null)
            {
                cinematicCamera.transform.SetPositionAndRotation(_cameraStartPosition, _cameraStartRotation);
                cinematicCamera.fieldOfView = _cameraStartFov;
            }
            if (shots == null || _lightBaseIntensity == null) return;
            for (int i = 0; i < shots.Length && i < _lightBaseIntensity.Length; i++)
            {
                Light[] lights = shots[i] != null ? shots[i].flickerLights : null;
                if (lights == null) continue;
                for (int j = 0; j < lights.Length && j < _lightBaseIntensity[i].Length; j++)
                    if (lights[j] != null) lights[j].intensity = _lightBaseIntensity[i][j];
            }
        }

        private void RestoreGameplayBehaviours()
        {
            if (gameplayBehavioursToDisable == null || _behaviourWasEnabled == null) return;
            for (int i = 0; i < gameplayBehavioursToDisable.Length && i < _behaviourWasEnabled.Length; i++)
                if (gameplayBehavioursToDisable[i] != null) gameplayBehavioursToDisable[i].enabled = _behaviourWasEnabled[i];
        }

        private void OnDisable()
        {
            if (_playing) Finish(true);
        }
    }
}
