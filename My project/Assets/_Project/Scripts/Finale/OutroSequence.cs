using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace EndlessHallway.Finale
{
    /// <summary>
    /// The game's outro, played over black after the epilogue's last door: closing lines for the ending the
    /// player chose, the title, rolling credits and a thank-you, then the screen opens on the Loop 1 lobby.
    /// Escape (or Start) skips it. Builds its own overlay so it sits above every other UI.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class OutroSequence : MonoBehaviour
    {
        /// <summary>True while any outro is on screen; the pause menu and HUDs stand down.</summary>
        public static bool IsAnyOutroPlaying { get; private set; }

        /// <summary>The pause menu ignores Escape until this real time, so skipping does not also pause.</summary>
        public static float SuppressPauseUntilRealtime { get; private set; }

        [Header("Text")]
        [SerializeField] private string title = "THE ENDLESS HALLWAY";
        [SerializeField] private string creatorCredit = "A game by Basit";
        [TextArea(3, 8)]
        [SerializeField] private string[] acceptanceLines =
        {
            "The ledger burned down to its spine.",
            "Somewhere above the eleventh floor, a man in a grey suit sat by the fire and did not get up.",
            "Daniel Reyes is allowed to rest."
        };
        [TextArea(3, 8)]
        [SerializeField] private string[] erosionLines =
        {
            "Daniel walked away again. He has always been good at that.",
            "The ledger stays open on the attic table. The twelfth pin finds its way back to the board.",
            "The hallway keeps its guest."
        };
        [TextArea(6, 40)]
        [SerializeField] private string credits =
            "STORY, DESIGN AND DEVELOPMENT\n{creator}\n\n\n" +
            "NARRATION\nAI voice, Google Gemini text-to-speech (voice: Algenib)\n\n\n" +
            "3D MODELS\nOld Wall Telephone (20th-century) by Webster3D, CC BY 4.0\nModular Corridor by CMiskowicz, CC BY 4.0\n" +
            "Victorian Curtain by GameDevMoot, CC BY 4.0\nCorridor Hotel by helyxsilveira, CC BY 4.0\n" +
            "CC0 models, textures and HDRIs courtesy of Poly Haven and ambientCG\n\n\n" +
            "ANIMATION\nCharacter animation from Adobe Mixamo\n\n\n" +
            "SOUND\nSound effects from Mixkit (mixkit.co)\nCC0 sounds by OpenGameArt contributors\n\n\n" +
            "BUILT WITH\nUnity\n\n\n\n" +
            "No one was harmed in the making of this hotel.\nSome of them simply never checked out.";

        [Header("Timing (seconds)")]
        [SerializeField] private float fadeInSeconds = 1.2f;
        [SerializeField] private float lineHoldSeconds = 4.2f;
        [SerializeField] private float lineFadeSeconds = 1.1f;
        [SerializeField] private float titleHoldSeconds = 4.5f;
        [SerializeField] private float creditsScrollSpeed = 62f;
        [SerializeField] private float thanksHoldSeconds = 4.5f;
        [SerializeField] private float skipAvailableAfterSeconds = 1.5f;

        [Header("Music")]
        [SerializeField] private AudioClip music;
        [SerializeField, Range(0f, 1f)] private float musicVolume = 0.42f;

        private Canvas _canvas;
        private Image _black;
        private Text _center;
        private Text _small;
        private Text _credits;
        private Text _hint;
        private AudioSource _musicSource;
        private Coroutine _routine;
        private Action _onFinished;
        private float _startedAt;
        private bool _playing;

        public bool IsPlaying => _playing;
        public string CurrentCenterText => _center != null && _center.color.a > 0.01f ? _center.text : string.Empty;
        public float BlackAlpha => _black != null ? _black.color.a : 0f;
        public AudioClip Music => music;

        public void Configure(AudioClip musicClip)
        {
            music = musicClip;
        }

        /// <summary>Plays the outro for <paramref name="ending"/>; calls <paramref name="onFinished"/> once it has faded out (also when skipped).</summary>
        public void Play(FinaleEnding ending, Action onFinished)
        {
            if (_playing)
            {
                Finish();
            }

            EnsureOverlay();
            _onFinished = onFinished;
            _playing = true;
            IsAnyOutroPlaying = true;
            _startedAt = Time.unscaledTime;
            _canvas.gameObject.SetActive(true);
            SetAlpha(_black, 1f);
            SetAlpha(_center, 0f);
            SetAlpha(_small, 0f);
            SetAlpha(_credits, 0f);
            SetAlpha(_hint, 0f);
            _routine = StartCoroutine(Run(ending));
            Debug.Log("[Outro] Playing the outro (" + ending + ").");
        }

        public void Skip()
        {
            if (!_playing)
            {
                return;
            }

            SuppressPauseUntilRealtime = Time.unscaledTime + 0.3f;
            if (_routine != null)
            {
                StopCoroutine(_routine);
            }

            _routine = StartCoroutine(FadeOutAndFinish(0.8f));
        }

        private void Update()
        {
            if (!_playing)
            {
                return;
            }

            bool canSkip = Time.unscaledTime - _startedAt >= skipAvailableAfterSeconds;
            if (_hint != null)
            {
                float a = Mathf.MoveTowards(_hint.color.a, canSkip ? 0.5f : 0f, Time.unscaledDeltaTime);
                SetAlpha(_hint, a);
            }

            if (canSkip && WasSkipPressed())
            {
                Skip();
            }
        }

        private void OnDisable()
        {
            if (_playing)
            {
                _playing = false;
                IsAnyOutroPlaying = false;
            }
        }

        private IEnumerator Run(FinaleEnding ending)
        {
            StartMusic();

            // Closing lines for the ending, one at a time over black.
            string[] lines = ending == FinaleEnding.Acceptance ? acceptanceLines : erosionLines;
            yield return Wait(fadeInSeconds);
            foreach (string line in lines)
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                _center.fontSize = 38;
                _center.fontStyle = FontStyle.Italic;
                _center.text = line;
                yield return FadeText(_center, 0f, 1f, lineFadeSeconds);
                yield return Wait(lineHoldSeconds);
                yield return FadeText(_center, 1f, 0f, lineFadeSeconds);
                yield return Wait(0.5f);
            }

            // Title card.
            _center.fontSize = 72;
            _center.fontStyle = FontStyle.Normal;
            _center.text = title;
            _small.text = ending == FinaleEnding.Acceptance ? "ENDING  ·  ACCEPTANCE" : "ENDING  ·  EROSION";
            StartCoroutine(FadeText(_small, 0f, 0.7f, lineFadeSeconds * 1.6f));
            yield return FadeText(_center, 0f, 1f, lineFadeSeconds * 1.6f);
            yield return Wait(titleHoldSeconds);
            StartCoroutine(FadeText(_small, 0.7f, 0f, lineFadeSeconds));
            yield return FadeText(_center, 1f, 0f, lineFadeSeconds);
            yield return Wait(0.6f);

            // Rolling credits.
            _credits.text = credits.Replace("{creator}", creatorCredit);
            RectTransform rt = _credits.rectTransform;
            float height = Mathf.Max(400f, _credits.preferredHeight + 40f);
            rt.sizeDelta = new Vector2(rt.sizeDelta.x, height);
            float screenH = ((RectTransform)_canvas.transform).rect.height;
            float startY = -screenH * 0.5f - height * 0.5f;
            float endY = screenH * 0.5f + height * 0.5f;
            rt.anchoredPosition = new Vector2(0f, startY);
            SetAlpha(_credits, 0.92f);
            float y = startY;
            while (y < endY)
            {
                y += creditsScrollSpeed * Time.unscaledDeltaTime;
                rt.anchoredPosition = new Vector2(0f, y);
                yield return null;
            }
            SetAlpha(_credits, 0f);

            // Thanks.
            _center.fontSize = 44;
            _center.fontStyle = FontStyle.Normal;
            _center.text = "Thank you for playing.";
            yield return FadeText(_center, 0f, 1f, lineFadeSeconds);
            yield return Wait(thanksHoldSeconds);
            yield return FadeText(_center, 1f, 0f, lineFadeSeconds);

            yield return FadeOutAndFinish(1.6f);
        }

        private IEnumerator FadeOutAndFinish(float seconds)
        {
            float startMusic = _musicSource != null ? _musicSource.volume : 0f;
            float c = _center.color.a, s = _small.color.a, cr = _credits.color.a;
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                float k = 1f - t / seconds;
                SetAlpha(_center, c * k);
                SetAlpha(_small, s * k);
                SetAlpha(_credits, cr * k);
                if (_musicSource != null) _musicSource.volume = startMusic * k;
                yield return null;
            }

            Finish();
        }

        private void Finish()
        {
            _routine = null;
            if (_musicSource != null) _musicSource.Stop();
            if (_canvas != null) _canvas.gameObject.SetActive(false);
            _playing = false;
            IsAnyOutroPlaying = false;
            Action done = _onFinished;
            _onFinished = null;
            done?.Invoke();
        }

        private void StartMusic()
        {
            if (music == null) return;
            if (_musicSource == null)
            {
                _musicSource = gameObject.AddComponent<AudioSource>();
                _musicSource.playOnAwake = false;
                _musicSource.loop = true;
                _musicSource.spatialBlend = 0f;
                _musicSource.ignoreListenerPause = true;
                _musicSource.priority = 0;
            }

            _musicSource.clip = music;
            _musicSource.volume = musicVolume;
            _musicSource.Play();
        }

        private static IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime) yield return null;
        }

        private static IEnumerator FadeText(Text text, float from, float to, float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                SetAlpha(text, Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / seconds)));
                yield return null;
            }

            SetAlpha(text, to);
        }

        private static void SetAlpha(Graphic g, float a)
        {
            if (g == null) return;
            Color c = g.color;
            c.a = a;
            g.color = c;
        }

        private void EnsureOverlay()
        {
            if (_canvas != null) return;

            var canvasObject = new GameObject("Outro Overlay", typeof(Canvas), typeof(CanvasScaler));
            canvasObject.transform.SetParent(transform, false);
            _canvas = canvasObject.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 60;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var blackObject = new GameObject("Black", typeof(RectTransform), typeof(Image));
            blackObject.transform.SetParent(canvasObject.transform, false);
            _black = blackObject.GetComponent<Image>();
            _black.color = Color.black;
            _black.raycastTarget = false;
            Stretch(_black.rectTransform, Vector2.zero, Vector2.one);

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Color warm = new Color(0.86f, 0.82f, 0.74f, 0f);
            _center = CreateText(canvasObject.transform, "Center", font, 38, warm, new Vector2(0.12f, 0.35f), new Vector2(0.88f, 0.65f));
            _small = CreateText(canvasObject.transform, "Subtitle", font, 22, new Color(0.62f, 0.58f, 0.52f, 0f), new Vector2(0.2f, 0.28f), new Vector2(0.8f, 0.36f));
            _hint = CreateText(canvasObject.transform, "SkipHint", font, 18, new Color(0.62f, 0.60f, 0.56f, 0f), new Vector2(0.60f, 0.015f), new Vector2(0.97f, 0.06f));
            _hint.alignment = TextAnchor.LowerRight;
            _hint.text = "ESC  skip";

            var creditsObject = new GameObject("Credits", typeof(RectTransform), typeof(Text));
            creditsObject.transform.SetParent(canvasObject.transform, false);
            _credits = creditsObject.GetComponent<Text>();
            _credits.font = font;
            _credits.fontSize = 28;
            _credits.lineSpacing = 1.25f;
            _credits.alignment = TextAnchor.UpperCenter;
            _credits.horizontalOverflow = HorizontalWrapMode.Wrap;
            _credits.verticalOverflow = VerticalWrapMode.Overflow;
            _credits.color = warm;
            _credits.raycastTarget = false;
            RectTransform crt = _credits.rectTransform;
            crt.anchorMin = crt.anchorMax = new Vector2(0.5f, 0.5f);
            crt.pivot = new Vector2(0.5f, 0.5f);
            crt.sizeDelta = new Vector2(1400f, 400f);
        }

        private static Text CreateText(Transform parent, string name, Font font, int size, Color color, Vector2 min, Vector2 max)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            Text text = go.GetComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.color = color;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            Stretch(text.rectTransform, min, max);
            return text;
        }

        private static void Stretch(RectTransform rt, Vector2 min, Vector2 max)
        {
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static bool WasSkipPressed()
        {
            var devices = InputSystem.devices;
            for (int i = 0; i < devices.Count; i++)
            {
                if (devices[i] is Keyboard kb && kb.escapeKey.wasPressedThisFrame) return true;
                if (devices[i] is Gamepad pad && pad.startButton.wasPressedThisFrame) return true;
            }

            return false;
        }
    }
}
