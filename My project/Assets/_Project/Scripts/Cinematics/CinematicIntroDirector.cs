using System;
using System.Collections;
using EndlessHallway.Anomalies;
using EndlessHallway.Interaction;
using EndlessHallway.Lighting;
using EndlessHallway.Player;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace EndlessHallway.Cinematics
{
    /// <summary>
    /// Story prologue for The Endless Hallway. Plays when a New Game starts:
    /// narration pages from <see cref="OpeningStory"/> fade in on a dark screen with the lori,
    /// sound cues and the title card, then hand off to playable Loop 1.
    /// Space / Enter / left click advances a page, Escape skips the whole prologue.
    /// (Replaces the old camera fly-through cinematic.)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CinematicIntroDirector : MonoBehaviour
    {
        [Header("Sequence")]
        [SerializeField] private bool playOnStart = false;
        [SerializeField] private bool allowEscapeToSkip = true;
        [SerializeField] private bool allowAdvanceInput = true;
        [SerializeField, Min(0f)] private float openingBlackSeconds = 1.2f;
        [SerializeField, Min(0.05f)] private float pageFadeInSeconds = 1.1f;
        [SerializeField, Min(0.05f)] private float pageFadeOutSeconds = 0.8f;
        [SerializeField, Min(0f)] private float pageGapSeconds = 0.35f;
        [SerializeField, Min(0.1f)] private float titleHoldSeconds = 3.6f;
        [SerializeField, Min(0f)] private float finalCueDelaySeconds = 1.6f;
        [SerializeField, Min(0f)] private float closingFadeSeconds = 1.4f;

        [Header("Story")]
        [Tooltip("Leave empty to load Resources/Story/OpeningStory.")]
        [SerializeField] private OpeningStory story;

        [Header("Scene & System References")]
        [SerializeField] private Behaviour[] gameplayBehavioursToDisable;
        [SerializeField] private FirstPersonController playerController;
        [SerializeField] private PlayerInteraction playerInteraction;
        [SerializeField] private CameraHorrorController cameraHorrorController;
        [SerializeField] private LoopManager loopManager;
        [Tooltip("Exterior building used as the Main Menu backdrop. Hidden while the story and gameplay run.")]
        [SerializeField] private GameObject exteriorStageRoot;
        [Tooltip("Daniel's photo, Imogen's notebook and case sheet on the reception desk.")]
        [SerializeField] private GameObject evidencePropsRoot;
        [SerializeField] private bool showEvidencePropsDuringGameplay = true;

        [Header("Audio")]
        [SerializeField] private AudioSource cinematicAudioSource;
        [SerializeField] private UnityEvent onFinished;

        private static readonly Color NarratorColor = new Color(0.88f, 0.85f, 0.78f, 1f);
        private static readonly Color WifeColor = new Color(0.70f, 0.78f, 0.86f, 1f);
        private static readonly Color CaptionColor = new Color(0.66f, 0.62f, 0.55f, 1f);
        private static readonly Color ChapterColor = new Color(0.72f, 0.56f, 0.34f, 1f);

        private Canvas _canvas;
        private Image _blackOverlay;
        private Text _chapterText;
        private Text _bodyText;
        private Text _titleText;
        private Text _hintText;

        private AudioSource _lullabySource;
        private AudioSource _sfxSource;

        private bool _playing;
        private bool _finished;
        private bool _hasPlayedInSession;
        private bool _advanceRequested;
        private float _elapsed;
        private int _currentPage = -1;
        private bool[] _behaviourWasEnabled;
        private GameObject _crosshairObject;

        public static bool IsAnyIntroPlaying { get; private set; }
        public static float SuppressPauseUntilRealtime { get; private set; }

        public bool IsPlaying => _playing;
        public bool HasPlayedInSession => _hasPlayedInSession;
        public float ElapsedSeconds => _elapsed;
        public int CurrentPageIndex => _currentPage;
        public OpeningStory Story => story;
        public GameObject ExteriorStageRoot => exteriorStageRoot;
        public GameObject EvidencePropsRoot => evidencePropsRoot;

        public event Action<bool> OnIntroCompleted;

        private void Awake()
        {
            BindSceneReferences();
            LoadStoryIfMissing();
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

            if (allowAdvanceInput && WasAdvancePressedThisFrame())
            {
                _advanceRequested = true;
            }

            _elapsed += Time.unscaledDeltaTime;
        }

        public void Play()
        {
            BindSceneReferences();
            LoadStoryIfMissing();

            if (_playing)
            {
                return;
            }

            _finished = false;
            _hasPlayedInSession = true;
            _playing = true;
            IsAnyIntroPlaying = true;
            _elapsed = 0f;
            _currentPage = -1;
            _advanceRequested = false;

            StopAllCoroutines();
            Time.timeScale = 1f;
            EnsureOverlay();
            EnsureAudioSources();
            LockGameplay();

            SetExteriorStageActive(false);
            SetEvidencePropsActive(showEvidencePropsDuringGameplay);
            SetCrosshairVisible(false);

            SetOverlayAlpha(1f);
            SetPageAlpha(0f);
            _titleText.enabled = false;
            _hintText.enabled = allowAdvanceInput || allowEscapeToSkip;

            if (story == null || story.pages == null || story.pages.Length == 0)
            {
                Debug.LogWarning("[StoryIntro] No OpeningStory found at Resources/" + OpeningStory.ResourcePath + ". Starting Loop 1 directly.", this);
                Finish(true);
                return;
            }

            if (story.ambienceBed != null)
            {
                cinematicAudioSource.clip = story.ambienceBed;
                cinematicAudioSource.loop = true;
                cinematicAudioSource.volume = story.ambienceVolume;
                cinematicAudioSource.pitch = 1f;
                cinematicAudioSource.Play();
            }

            StartCoroutine(StoryRoutine());
            Debug.Log("[StoryIntro] Story prologue started.");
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

        private IEnumerator StoryRoutine()
        {
            yield return WaitRealtime(openingBlackSeconds, false);

            OpeningStory.Page[] pages = story.pages;
            for (int i = 0; i < pages.Length; i++)
            {
                OpeningStory.Page page = pages[i];
                if (page == null)
                {
                    continue;
                }

                _currentPage = i;
                _advanceRequested = false;
                ShowPage(page);

                yield return FadePage(0f, 1f, pageFadeInSeconds);
                yield return WaitRealtime(page.holdSeconds, true);
                yield return FadePage(1f, 0f, pageFadeOutSeconds);
                yield return WaitRealtime(pageGapSeconds, false);
            }

            // Title card: bell -> silence -> single knock.
            StopLullaby(false);
            _hintText.enabled = false;
            _titleText.text = string.IsNullOrWhiteSpace(story.title) ? "THE ENDLESS HALLWAY" : story.title;
            _titleText.enabled = true;
            PlayCue(story.titleCue, story.titleCueVolume, story.titleCuePitch);
            yield return FadeText(_titleText, 0f, 1f, 1.2f);
            yield return WaitRealtime(titleHoldSeconds, false);
            yield return FadeText(_titleText, 1f, 0f, 0.9f);

            if (cinematicAudioSource != null)
            {
                cinematicAudioSource.Stop();
            }

            yield return WaitRealtime(finalCueDelaySeconds, false);
            PlayCue(story.finalCue, story.finalCueVolume, 1f);
            yield return WaitRealtime(0.9f, false);

            Finish(false);
        }

        private void ShowPage(OpeningStory.Page page)
        {
            if (page.startLullaby)
            {
                StartLullaby();
            }

            if (page.stopLullaby)
            {
                StopLullaby(true);
            }

            PlayCue(page.cue, page.cueVolume, page.cuePitch);

            bool hasChapter = !string.IsNullOrWhiteSpace(page.chapter);
            _chapterText.text = hasChapter ? page.chapter : string.Empty;
            _chapterText.enabled = hasChapter;
            _bodyText.text = page.text ?? string.Empty;

            switch (page.voice)
            {
                case OpeningStory.Voice.Wife:
                    _bodyText.fontStyle = FontStyle.Italic;
                    _bodyText.fontSize = 38;
                    _bodyText.color = WithAlpha(WifeColor, 0f);
                    break;
                case OpeningStory.Voice.Caption:
                    _bodyText.fontStyle = FontStyle.Normal;
                    _bodyText.fontSize = 32;
                    _bodyText.color = WithAlpha(CaptionColor, 0f);
                    break;
                default:
                    _bodyText.fontStyle = FontStyle.Normal;
                    _bodyText.fontSize = 40;
                    _bodyText.color = WithAlpha(NarratorColor, 0f);
                    break;
            }
        }

        private IEnumerator WaitRealtime(float seconds, bool canAdvance)
        {
            float t = 0f;
            while (t < seconds && _playing)
            {
                if (canAdvance && _advanceRequested)
                {
                    _advanceRequested = false;
                    yield break;
                }

                t += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        private IEnumerator FadePage(float from, float to, float seconds)
        {
            float t = 0f;
            while (t < seconds && _playing)
            {
                t += Time.unscaledDeltaTime;
                SetPageAlpha(Mathf.Lerp(from, to, Mathf.Clamp01(t / seconds)));
                yield return null;
            }

            SetPageAlpha(to);
        }

        private IEnumerator FadeText(Text text, float from, float to, float seconds)
        {
            float t = 0f;
            while (t < seconds && _playing)
            {
                t += Time.unscaledDeltaTime;
                text.color = WithAlpha(text.color, Mathf.Lerp(from, to, Mathf.Clamp01(t / seconds)));
                yield return null;
            }

            text.color = WithAlpha(text.color, to);
        }

        private IEnumerator FadeOverlayOut(float seconds)
        {
            float t = 0f;
            while (t < seconds && !_playing)
            {
                t += Time.unscaledDeltaTime;
                SetOverlayAlpha(1f - Mathf.Clamp01(t / seconds));
                yield return null;
            }

            if (!_playing)
            {
                SetOverlayAlpha(0f);
            }
        }

        private void SetPageAlpha(float alpha)
        {
            if (_bodyText != null)
            {
                _bodyText.color = WithAlpha(_bodyText.color, alpha);
            }

            if (_chapterText != null)
            {
                _chapterText.color = WithAlpha(ChapterColor, alpha * 0.9f);
            }
        }

        private void SetOverlayAlpha(float alpha)
        {
            if (_blackOverlay != null)
            {
                _blackOverlay.color = new Color(0f, 0f, 0f, alpha);
            }
        }

        private static Color WithAlpha(Color c, float a)
        {
            c.a = a;
            return c;
        }

        // ---------- Audio ----------

        private void EnsureAudioSources()
        {
            if (cinematicAudioSource == null)
            {
                cinematicAudioSource = CreateChildSource("StoryAmbience");
            }

            if (_lullabySource == null)
            {
                _lullabySource = CreateChildSource("StoryLullaby");
            }

            if (_sfxSource == null)
            {
                _sfxSource = CreateChildSource("StorySfx");
            }

            cinematicAudioSource.spatialBlend = 0f;
            cinematicAudioSource.ignoreListenerPause = true;
        }

        private AudioSource CreateChildSource(string sourceName)
        {
            GameObject go = new GameObject(sourceName);
            go.transform.SetParent(transform, false);
            AudioSource source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.ignoreListenerPause = true;
            return source;
        }

        private void PlayCue(AudioClip clip, float volume, float pitch)
        {
            if (clip == null || _sfxSource == null)
            {
                return;
            }

            _sfxSource.pitch = pitch;
            _sfxSource.PlayOneShot(clip, volume);
        }

        private void StartLullaby()
        {
            if (_lullabySource == null || story == null || story.lullaby == null)
            {
                return;
            }

            _lullabySource.clip = story.lullaby;
            _lullabySource.loop = true;
            _lullabySource.pitch = 1f;
            _lullabySource.volume = story.lullabyVolume;
            _lullabySource.Play();
        }

        private void StopLullaby(bool tapeStop)
        {
            if (_lullabySource == null || !_lullabySource.isPlaying)
            {
                return;
            }

            if (tapeStop && isActiveAndEnabled)
            {
                StartCoroutine(TapeStopRoutine());
            }
            else
            {
                _lullabySource.Stop();
            }
        }

        private IEnumerator TapeStopRoutine()
        {
            // The lori slows down and dies, like a tape losing power.
            float t = 0f;
            const float duration = 0.6f;
            float startVolume = _lullabySource.volume;
            while (t < duration && _lullabySource.isPlaying)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / duration);
                _lullabySource.pitch = Mathf.Lerp(1f, 0.25f, k);
                _lullabySource.volume = Mathf.Lerp(startVolume, 0f, k * k);
                yield return null;
            }

            _lullabySource.Stop();
            _lullabySource.pitch = 1f;
        }

        private void StopAllStoryAudio()
        {
            if (cinematicAudioSource != null)
            {
                cinematicAudioSource.Stop();
                cinematicAudioSource.clip = null;
                cinematicAudioSource.loop = false;
            }

            if (_lullabySource != null)
            {
                _lullabySource.Stop();
                _lullabySource.pitch = 1f;
            }

            if (_sfxSource != null)
            {
                _sfxSource.Stop();
            }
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
                    if (behaviour == null)
                    {
                        continue;
                    }

                    _behaviourWasEnabled[i] = behaviour.enabled;
                    behaviour.enabled = false;
                }
            }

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

            if (Application.isPlaying && !Application.isBatchMode)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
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
            _advanceRequested = false;

            StopAllCoroutines();
            StopAllStoryAudio();

            SetExteriorStageActive(false);
            SetEvidencePropsActive(showEvidencePropsDuringGameplay);
            RestoreGameplayBehaviours();
            SetCrosshairVisible(true);

            SetPageAlpha(0f);
            if (_titleText != null) _titleText.enabled = false;
            if (_hintText != null) _hintText.enabled = false;

            // A finished story fades from black into the lobby; a skip cuts straight in.
            if (!skipped && closingFadeSeconds > 0f && isActiveAndEnabled)
            {
                StartCoroutine(FadeOverlayOut(closingFadeSeconds));
            }
            else
            {
                SetOverlayAlpha(0f);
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
            Debug.Log(skipped ? "[StoryIntro] Story skipped; Loop 1 started." : "[StoryIntro] Story completed; Loop 1 started.");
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

        // ---------- UI ----------

        private void EnsureOverlay()
        {
            if (_canvas != null)
            {
                return;
            }

            GameObject canvasObject = new GameObject(
                "Story Intro Overlay",
                typeof(Canvas),
                typeof(CanvasScaler));
            canvasObject.transform.SetParent(transform, false);
            _canvas = canvasObject.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 50;

            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            GameObject black = new GameObject("Fade", typeof(RectTransform), typeof(Image));
            black.transform.SetParent(canvasObject.transform, false);
            Stretch(black.GetComponent<RectTransform>(), Vector2.zero, Vector2.one);
            _blackOverlay = black.GetComponent<Image>();
            _blackOverlay.color = Color.black;
            _blackOverlay.raycastTarget = false;

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            _chapterText = CreateText(canvasObject.transform, "Chapter", font, 22,
                new Vector2(0.10f, 0.66f), new Vector2(0.90f, 0.72f));
            _bodyText = CreateText(canvasObject.transform, "Narration", font, 40,
                new Vector2(0.10f, 0.30f), new Vector2(0.90f, 0.66f));
            _bodyText.lineSpacing = 1.25f;
            _titleText = CreateText(canvasObject.transform, "Title", font, 58,
                new Vector2(0.08f, 0.43f), new Vector2(0.92f, 0.57f));
            _titleText.color = WithAlpha(NarratorColor, 0f);
            _titleText.enabled = false;
            _hintText = CreateText(canvasObject.transform, "Hint", font, 18,
                new Vector2(0.60f, 0.03f), new Vector2(0.97f, 0.08f));
            _hintText.alignment = TextAnchor.LowerRight;
            _hintText.text = "SPACE  aage        ESC  skip";
            _hintText.color = new Color(0.55f, 0.53f, 0.50f, 0.55f);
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
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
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

        private void LoadStoryIfMissing()
        {
            if (story == null)
            {
                story = OpeningStory.LoadDefault();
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
            }

            return false;
        }

        private static bool WasAdvancePressedThisFrame()
        {
            var devices = InputSystem.devices;
            for (int i = 0; i < devices.Count; i++)
            {
                switch (devices[i])
                {
                    case Keyboard kb when kb.spaceKey.wasPressedThisFrame
                                          || kb.enterKey.wasPressedThisFrame
                                          || kb.numpadEnterKey.wasPressedThisFrame:
                        return true;
                    case Mouse mouse when mouse.leftButton.wasPressedThisFrame:
                        return true;
                    case Gamepad pad when pad.buttonSouth.wasPressedThisFrame:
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
