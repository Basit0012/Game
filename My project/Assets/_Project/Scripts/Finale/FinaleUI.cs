using UnityEngine;
using UnityEngine.UI;

namespace EndlessHallway.Finale
{
    /// <summary>
    /// Minimal diegetic presentation layer for Phase 6. Uses the existing legacy HUD canvas,
    /// keeps prompts readable, and avoids any new UI package or input mode.
    /// </summary>
    public class FinaleUI : MonoBehaviour
    {
        [Header("Scene UI")]
        [SerializeField] private Image fadeOverlay;
        [SerializeField] private Text narrationLabel;
        [SerializeField] private Text centerLabel;

        [Header("Pacing")]
        [SerializeField, Min(0.05f)] private float narrationFadeSeconds = 0.35f;
        [SerializeField, Min(0.05f)] private float centerFadeSeconds = 0.3f;

        private float _narrationTimer;
        private float _centerTimer;
        private float _narrationAlpha;
        private float _centerAlpha;
        private float _fadeAlpha;
        private float _fadeTarget;
        private float _fadeSpeed;

        public string CurrentNarration => narrationLabel != null ? narrationLabel.text : string.Empty;
        public string CurrentCenterText => centerLabel != null ? centerLabel.text : string.Empty;
        public bool IsNarrationVisible => _narrationTimer > 0f && _narrationAlpha > 0.01f;
        public bool IsCenterVisible => _centerTimer > 0f && _centerAlpha > 0.01f;
        public float FadeAlpha => _fadeAlpha;
        public bool IsFadeOpaque => _fadeAlpha >= 0.99f;
        public bool IsFadeClear => _fadeAlpha <= 0.01f;

        private void Awake()
        {
            ResetPresentation();
        }

        private void Update()
        {
            TickLabel(narrationLabel, ref _narrationTimer, ref _narrationAlpha, narrationFadeSeconds);
            TickLabel(centerLabel, ref _centerTimer, ref _centerAlpha, centerFadeSeconds);
            TickFade(Time.deltaTime);
        }

        public void ShowNarration(string message, float durationSeconds = 4f)
        {
            if (narrationLabel == null)
            {
                return;
            }

            narrationLabel.text = message ?? string.Empty;
            _narrationTimer = Mathf.Max(0.05f, durationSeconds);
            _narrationAlpha = string.IsNullOrWhiteSpace(narrationLabel.text) ? 0f : 1f;
            ApplyAlpha(narrationLabel, _narrationAlpha);
        }

        public void ShowCenterLine(string message, float durationSeconds = 3f)
        {
            if (centerLabel == null)
            {
                return;
            }

            centerLabel.text = message ?? string.Empty;
            _centerTimer = Mathf.Max(0.05f, durationSeconds);
            _centerAlpha = string.IsNullOrWhiteSpace(centerLabel.text) ? 0f : 1f;
            ApplyAlpha(centerLabel, _centerAlpha);
        }

        public void ShowEndingTitle(string title, string subtitle)
        {
            ShowCenterLine(title, 5.5f);
            ShowNarration(subtitle, 5.5f);
        }

        public void ClearNarration()
        {
            _narrationTimer = 0f;
            _narrationAlpha = 0f;
            if (narrationLabel != null)
            {
                narrationLabel.text = string.Empty;
                ApplyAlpha(narrationLabel, 0f);
            }
        }

        public void ClearCenter()
        {
            _centerTimer = 0f;
            _centerAlpha = 0f;
            if (centerLabel != null)
            {
                centerLabel.text = string.Empty;
                ApplyAlpha(centerLabel, 0f);
            }
        }

        public void FadeToBlack(float durationSeconds)
        {
            _fadeTarget = 1f;
            _fadeSpeed = 1f / Mathf.Max(0.01f, durationSeconds);
        }

        public void FadeFromBlack(float durationSeconds)
        {
            _fadeTarget = 0f;
            _fadeSpeed = 1f / Mathf.Max(0.01f, durationSeconds);
        }

        public void SetFadeImmediate(float alpha)
        {
            _fadeAlpha = Mathf.Clamp01(alpha);
            _fadeTarget = _fadeAlpha;
            ApplyFadeAlpha();
        }

        public void ClearAll()
        {
            ClearNarration();
            ClearCenter();
            SetFadeImmediate(0f);
        }

        public void ResetPresentation()
        {
            ClearAll();
            _fadeSpeed = 0f;
        }

        private void TickLabel(Text label, ref float timer, ref float alpha, float fadeSeconds)
        {
            if (label == null)
            {
                return;
            }

            if (timer > 0f)
            {
                timer = Mathf.Max(0f, timer - Time.deltaTime);
                alpha = Mathf.MoveTowards(alpha, timer > 0f ? 1f : 0f, Time.deltaTime / Mathf.Max(0.01f, fadeSeconds));
            }
            else
            {
                alpha = Mathf.MoveTowards(alpha, 0f, Time.deltaTime / Mathf.Max(0.01f, fadeSeconds));
            }

            ApplyAlpha(label, alpha);
        }

        private void TickFade(float deltaTime)
        {
            if (Mathf.Approximately(_fadeAlpha, _fadeTarget))
            {
                return;
            }

            _fadeAlpha = Mathf.MoveTowards(_fadeAlpha, _fadeTarget, deltaTime * _fadeSpeed);
            ApplyFadeAlpha();
        }

        private void ApplyFadeAlpha()
        {
            if (fadeOverlay == null)
            {
                return;
            }

            Color color = fadeOverlay.color;
            color.a = _fadeAlpha;
            fadeOverlay.color = color;
            fadeOverlay.raycastTarget = false;
        }

        private static void ApplyAlpha(Text label, float alpha)
        {
            Color color = label.color;
            color.a = Mathf.Clamp01(alpha);
            label.color = color;
        }
    }
}
