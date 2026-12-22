using EndlessHallway.Anomalies;
using EndlessHallway.Cinematics;
using EndlessHallway.Finale;
using EndlessHallway.Settings;
using EndlessHallway.Story;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EndlessHallway.UI
{
    public enum SubtitleKind
    {
        /// <summary>Unspoken text (Daniel's thoughts). Always shown: it is the story, not a caption.</summary>
        Narration,
        /// <summary>A caption for audible speech. Hidden when the player turns subtitles off.</summary>
        Speech
    }

    /// <summary>
    /// The story layer of the HUD: a chapter title card when each loop begins, a quiet objective
    /// line in the top-left corner, and a subtitle line at the bottom. Listens to LoopManager and
    /// FinaleManager; nothing calls it directly except voice lines through <see cref="ShowLine"/>.
    /// Hidden while the title screen or the opening story is up. Times run on game time, so the
    /// card and lines freeze while the game is paused.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class StoryHud : MonoBehaviour
    {
        public const int SortingOrder = 40;

        [SerializeField] private LoopManager loopManager;
        [SerializeField] private FinaleManager finaleManager;

        [Header("Title card timing (seconds)")]
        [SerializeField] private float cardFadeIn = 0.7f;
        [SerializeField] private float cardHold = 3.2f;
        [SerializeField] private float cardFadeOut = 1.0f;
        [SerializeField] private float arrivalLineDelay = 1.4f;
        [SerializeField] private float arrivalLineSeconds = 4.8f;

        [Header("Objective")]
        [SerializeField] private float objectiveHighlightSeconds = 8f;
        [SerializeField, Range(0f, 1f)] private float objectiveRestAlpha = 0.55f;

        private ChapterCatalog _catalog;
        private Canvas _canvas;
        private CanvasGroup _root;
        private CanvasGroup _card;
        private Text _cardEyebrow;
        private Text _cardTitle;
        private CanvasGroup _objective;
        private Text _objectiveText;
        private CanvasGroup _subtitle;
        private Text _subtitleText;

        private float _cardTime = -1f;
        private float _objectiveTime;
        private float _subtitleRemaining;
        private float _pendingLineDelay = -1f;
        private string _pendingSpeaker;
        private string _pendingLine;

        public static StoryHud Instance { get; private set; }

        public string CurrentChapterTitle { get; private set; }
        public string CurrentChapterEyebrow { get; private set; }
        public string CurrentObjective { get; private set; }
        public string CurrentSubtitle { get; private set; }
        public bool IsCardShowing => _cardTime >= 0f;
        public bool IsSubtitleShowing => _subtitleRemaining > 0f;
        public float CardAlpha => _card != null ? _card.alpha : 0f;
        public Canvas Canvas => _canvas;
        public Text ObjectiveLabel => _objectiveText;
        public Text SubtitleLabel => _subtitleText;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void InstallForFirstScene()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            SceneManager.sceneLoaded += HandleSceneLoaded;
            EnsureForScene();
        }

        private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode) => EnsureForScene();

        private static void EnsureForScene()
        {
            if (FindFirstObjectByType<StoryHud>() != null) return;
            LoopManager loop = FindFirstObjectByType<LoopManager>();
            if (loop != null) loop.gameObject.AddComponent<StoryHud>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
            _catalog = ChapterCatalog.Load();
            BindReferences();
            Build();
        }

        private void OnEnable()
        {
            BindReferences();
            if (loopManager != null)
            {
                loopManager.OnLoopStarted += HandleLoopStarted;
                loopManager.OnFinalLoopReadyForAttic += HandleAtticReady;
            }

            if (finaleManager != null)
            {
                finaleManager.OnStageChanged += HandleFinaleStage;
            }
        }

        private void OnDisable()
        {
            if (loopManager != null)
            {
                loopManager.OnLoopStarted -= HandleLoopStarted;
                loopManager.OnFinalLoopReadyForAttic -= HandleAtticReady;
            }

            if (finaleManager != null)
            {
                finaleManager.OnStageChanged -= HandleFinaleStage;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void BindReferences()
        {
            if (loopManager == null) loopManager = GetComponent<LoopManager>();
            if (loopManager == null) loopManager = FindFirstObjectByType<LoopManager>();
            if (finaleManager == null) finaleManager = FindFirstObjectByType<FinaleManager>();
        }

        private static bool IsInGameplay()
        {
            return !MainMenuController.IsAnyMenuOpen && !CinematicIntroDirector.IsAnyIntroPlaying
                && !EndlessHallway.Finale.OutroSequence.IsAnyOutroPlaying;
        }

        // ---- event handlers --------------------------------------------------------------------

        private void HandleLoopStarted(int loop, AnomalyId anomaly)
        {
            ChapterInfo chapter = _catalog.GetChapter(loop);
            bool repeat = loop == 1 && loopManager != null && loopManager.TotalFailures > 0;
            SetObjective(chapter.objective);

            // The automatic Loop 1 behind the title screen is not a chapter the player has reached.
            if (!IsInGameplay() || (loopManager != null && loopManager.IsAutoStartingFirstLoop)) return;
            ShowChapter(chapter, repeat);
        }

        private void HandleAtticReady()
        {
            SetObjective(_catalog.attic.objective);
            if (IsInGameplay()) ShowChapter(_catalog.attic, false);
        }

        private void HandleFinaleStage(FinaleStage stage)
        {
            switch (stage)
            {
                case FinaleStage.Locked:
                    return;
                case FinaleStage.Acceptance:
                case FinaleStage.Erosion:
                case FinaleStage.Epilogue:
                case FinaleStage.Complete:
                    SetObjective(null);
                    return;
            }

            string objective = _catalog.GetFinaleObjective(stage);
            if (!string.IsNullOrEmpty(objective)) SetObjective(objective);
        }

        // ---- public API ------------------------------------------------------------------------

        public void ShowChapter(ChapterInfo chapter, bool repeat)
        {
            if (chapter == null) return;
            CurrentChapterEyebrow = "CHAPTER " + chapter.numeral + (repeat && !string.IsNullOrEmpty(_catalog.repeatSuffix) ? "  ·  " + _catalog.repeatSuffix : string.Empty);
            CurrentChapterTitle = chapter.title;
            _cardEyebrow.text = CurrentChapterEyebrow;
            _cardTitle.text = CurrentChapterTitle;
            _cardTime = 0f;
            _card.alpha = 0f;

            if (!string.IsNullOrEmpty(chapter.arrivalLine))
            {
                _pendingSpeaker = ChapterCatalog.DanielSpeaker;
                _pendingLine = chapter.arrivalLine;
                _pendingLineDelay = arrivalLineDelay;
            }
        }

        public void SetObjective(string objective)
        {
            if (objective == CurrentObjective) return;
            CurrentObjective = objective;
            _objectiveText.text = objective ?? string.Empty;
            _objectiveTime = 0f;
        }

        /// <summary>
        /// Shows one line at the bottom of the screen. Speech lines respect the Subtitles setting;
        /// narration always shows. Returns false when the line was suppressed.
        /// </summary>
        public bool ShowLine(string speaker, string text, float seconds, SubtitleKind kind = SubtitleKind.Speech)
        {
            if (string.IsNullOrEmpty(text)) return false;
            if (kind == SubtitleKind.Speech && SettingsManager.HasInstance && !SettingsManager.Instance.SubtitlesEnabled)
            {
                return false;
            }

            CurrentSubtitle = text;
            _subtitleText.text = string.IsNullOrEmpty(speaker)
                ? text
                : $"<color=#C9A46A>{speaker}</color>   {text}";
            _subtitleRemaining = Mathf.Max(0.5f, seconds);
            return true;
        }

        public void ClearLine()
        {
            _subtitleRemaining = 0f;
            _pendingLineDelay = -1f;
            CurrentSubtitle = null;
        }

        // ---- per frame -------------------------------------------------------------------------

        private void Update()
        {
            float dt = Time.deltaTime;
            _root.alpha = IsInGameplay() ? 1f : 0f;

            if (_cardTime >= 0f)
            {
                _cardTime += dt;
                float total = cardFadeIn + cardHold + cardFadeOut;
                if (_cardTime < cardFadeIn) _card.alpha = Smooth(_cardTime / cardFadeIn);
                else if (_cardTime < cardFadeIn + cardHold) _card.alpha = 1f;
                else if (_cardTime < total) _card.alpha = 1f - Smooth((_cardTime - cardFadeIn - cardHold) / cardFadeOut);
                else
                {
                    _card.alpha = 0f;
                    _cardTime = -1f;
                }
            }

            if (_pendingLineDelay >= 0f)
            {
                _pendingLineDelay -= dt;
                if (_pendingLineDelay < 0f)
                {
                    ShowLine(_pendingSpeaker, _pendingLine, arrivalLineSeconds, SubtitleKind.Narration);
                }
            }

            if (_subtitleRemaining > 0f)
            {
                _subtitleRemaining -= dt;
                _subtitle.alpha = Mathf.Clamp01(_subtitleRemaining / 0.4f) * Mathf.Clamp01(_subtitle.alpha + dt * 4f);
                if (_subtitleRemaining <= 0f) CurrentSubtitle = null;
            }
            else
            {
                _subtitle.alpha = 0f;
            }

            _objectiveTime += dt;
            float highlight = _objectiveTime < objectiveHighlightSeconds ? 1f : objectiveRestAlpha;
            float target = string.IsNullOrEmpty(CurrentObjective) ? 0f : highlight;
            _objective.alpha = Mathf.MoveTowards(_objective.alpha, target, dt * 1.5f);
        }

        private static float Smooth(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        // ---- construction ----------------------------------------------------------------------

        private void Build()
        {
            MenuTheme theme = MenuTheme.FromScene();
            _canvas = MenuWidgets.CreateOverlayCanvas("StoryHudCanvas", SortingOrder, transform);
            _root = _canvas.GetComponent<CanvasGroup>();
            _root.interactable = false;
            _root.blocksRaycasts = false;
            _canvas.GetComponent<GraphicRaycaster>().enabled = false;

            // Chapter card, upper middle of the screen so it never covers the corridor's end.
            RectTransform card = MenuWidgets.CreateRect("ChapterCard", _canvas.transform, new Vector2(0f, 250f), new Vector2(1000f, 160f));
            _card = card.gameObject.AddComponent<CanvasGroup>();
            _card.alpha = 0f;

            // A soft dark pool behind the words keeps them readable over chandeliers and lamps.
            RectTransform backing = MenuWidgets.CreateRect("Backing", card, new Vector2(0f, 4f), new Vector2(1240f, 300f));
            Image backingImage = backing.gameObject.AddComponent<Image>();
            backingImage.sprite = CreateSoftEllipseSprite();
            backingImage.color = new Color(0f, 0f, 0f, 0.62f);
            backingImage.raycastTarget = false;

            _cardEyebrow = MenuWidgets.CreateText("Eyebrow", card, string.Empty, theme.UiFont, 21, MenuTheme.EyebrowColor, new Vector2(0f, 50f), new Vector2(900f, 30f));
            _cardTitle = MenuWidgets.CreateText("Title", card, string.Empty, theme.DisplayFont, 56, MenuTheme.TitleColor, new Vector2(0f, -4f), new Vector2(1000f, 72f));
            AddShadow(_cardTitle, 2.5f);
            AddShadow(_cardEyebrow, 1.5f);
            MenuWidgets.CreateDivider(card, new Vector2(0f, -50f), 260f);

            // Objective, top-left, small and quiet.
            RectTransform objective = MenuWidgets.CreateRect("Objective", _canvas.transform, Vector2.zero, new Vector2(640f, 80f));
            objective.anchorMin = objective.anchorMax = new Vector2(0f, 1f);
            objective.pivot = new Vector2(0f, 1f);
            objective.anchoredPosition = new Vector2(56f, -48f);
            _objective = objective.gameObject.AddComponent<CanvasGroup>();
            _objective.alpha = 0f;

            // Soft shade behind the objective so it stays readable over lit noticeboards and lamps.
            RectTransform shade = MenuWidgets.CreateRect("Backing", objective, Vector2.zero, new Vector2(820f, 150f));
            shade.anchorMin = shade.anchorMax = new Vector2(0f, 1f);
            shade.pivot = new Vector2(0.5f, 0.5f);
            shade.anchoredPosition = new Vector2(250f, -30f);
            Image shadeImage = shade.gameObject.AddComponent<Image>();
            shadeImage.sprite = CreateSoftEllipseSprite();
            shadeImage.color = new Color(0f, 0f, 0f, 0.55f);
            shadeImage.raycastTarget = false;
            Text eyebrow = MenuWidgets.CreateText("Label", objective, "OBJECTIVE", theme.UiFont, 13, MenuTheme.EyebrowColor, new Vector2(0f, 0f), new Vector2(640f, 20f), TextAnchor.UpperLeft);
            Anchor(eyebrow.rectTransform, 0f);
            _objectiveText = MenuWidgets.CreateText("Text", objective, string.Empty, theme.BodyFont, 21, MenuTheme.BodyColor, Vector2.zero, new Vector2(640f, 56f), TextAnchor.UpperLeft);
            Anchor(_objectiveText.rectTransform, -22f);
            AddShadow(eyebrow, 1.2f);
            AddShadow(_objectiveText, 1.5f);

            // Subtitles, bottom middle, below the interaction toast.
            RectTransform subtitle = MenuWidgets.CreateRect("Subtitle", _canvas.transform, Vector2.zero, new Vector2(1300f, 90f));
            subtitle.anchorMin = subtitle.anchorMax = new Vector2(0.5f, 0f);
            subtitle.pivot = new Vector2(0.5f, 0f);
            subtitle.anchoredPosition = new Vector2(0f, 44f);
            _subtitle = subtitle.gameObject.AddComponent<CanvasGroup>();
            _subtitle.alpha = 0f;
            _subtitleText = MenuWidgets.CreateText("Text", subtitle, string.Empty, theme.BodyFont, 27, new Color(0.95f, 0.92f, 0.85f, 1f), Vector2.zero, new Vector2(1300f, 90f), TextAnchor.LowerCenter);
            _subtitleText.supportRichText = true;
            Outline outline = _subtitleText.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.85f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            AddShadow(_subtitleText, 2f);
        }

        private static Sprite _softEllipse;

        private static Sprite CreateSoftEllipseSprite()
        {
            if (_softEllipse != null) return _softEllipse;
            const int w = 128;
            const int h = 64;
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "StoryCardBacking" };
            var pixels = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = (x + 0.5f) / w * 2f - 1f;
                    float dy = (y + 0.5f) / h * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - d);
                    a = a * a * (3f - 2f * a);
                    pixels[y * w + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            _softEllipse = Sprite.Create(texture, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
            return _softEllipse;
        }

        private static void Anchor(RectTransform rt, float y)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(0f, y);
        }

        private static void AddShadow(Text text, float distance)
        {
            Shadow shadow = text.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.8f);
            shadow.effectDistance = new Vector2(distance, -distance);
        }
    }
}
