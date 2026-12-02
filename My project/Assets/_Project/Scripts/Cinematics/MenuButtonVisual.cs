using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EndlessHallway.Cinematics
{
    /// <summary>
    /// Restrained psychological-horror hover, selection, and press visual transitions for
    /// Main Menu buttons, paired with optional subtle hover/click audio callbacks.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MenuButtonVisual : MonoBehaviour,
        IPointerEnterHandler,
        IPointerExitHandler,
        IPointerDownHandler,
        IPointerUpHandler,
        ISelectHandler,
        IDeselectHandler
    {
        [SerializeField] private Button targetButton;
        [SerializeField] private Image fillImage;
        [SerializeField] private Image borderImage;
        [SerializeField] private Text labelText;
        [SerializeField] private Image leftAccentTick;
        [SerializeField] private Image rightAccentTick;

        [Header("Palette")]
        [SerializeField] private Color normalFill = new Color(0.082f, 0.076f, 0.072f, 0.94f);
        [SerializeField] private Color hoverFill = new Color(0.145f, 0.130f, 0.112f, 0.98f);
        [SerializeField] private Color pressedFill = new Color(0.048f, 0.044f, 0.040f, 0.98f);

        [SerializeField] private Color normalBorder = new Color(0.56f, 0.45f, 0.27f, 0.56f);
        [SerializeField] private Color hoverBorder = new Color(0.80f, 0.65f, 0.38f, 0.92f);
        [SerializeField] private Color pressedBorder = new Color(0.90f, 0.76f, 0.48f, 1.0f);

        [SerializeField] private Color normalText = new Color(0.90f, 0.86f, 0.76f, 1.0f);
        [SerializeField] private Color hoverText = new Color(0.98f, 0.95f, 0.87f, 1.0f);
        [SerializeField] private Color pressedText = new Color(0.84f, 0.77f, 0.61f, 1.0f);

        [SerializeField] private float transitionSpeed = 14f;

        private bool _hovered;
        private bool _selected;
        private bool _pressed;
        private float _labelRestY;
        private bool _labelRestCaptured;

        private Action _onHoverAudio;

        public bool IsHovered => _hovered;
        public bool IsPressed => _pressed;
        public bool IsHighlightedVisual => _hovered || _selected;

        public Color CurrentFillColor => fillImage != null ? fillImage.color : Color.clear;
        public Color CurrentBorderColor => borderImage != null ? borderImage.color : Color.clear;
        public Color CurrentTextColor => labelText != null ? labelText.color : Color.clear;

        public void ConfigureReferences(
            Button button,
            Image fill,
            Image border,
            Text label,
            Image leftTick,
            Image rightTick)
        {
            targetButton = button;
            fillImage = fill;
            borderImage = border;
            labelText = label;
            leftAccentTick = leftTick;
            rightAccentTick = rightTick;
            CaptureRestPosition();
            ApplyImmediateVisuals();
        }

        public void SetHoverCallback(Action onHoverAudio)
        {
            _onHoverAudio = onHoverAudio;
        }

        public void ResetVisualState()
        {
            _hovered = false;
            _selected = false;
            _pressed = false;
            ApplyImmediateVisuals();
        }

        private void Awake()
        {
            if (targetButton == null) targetButton = GetComponent<Button>();
            CaptureRestPosition();
            ApplyImmediateVisuals();
        }

        private void OnEnable()
        {
            ResetVisualState();
        }

        private void OnDisable()
        {
            _hovered = false;
            _selected = false;
            _pressed = false;
        }

        private void Update()
        {
            float lerpStep = Mathf.Clamp01(Time.unscaledDeltaTime * transitionSpeed);
            ResolveTargetColors(out Color targetFill, out Color targetBorder, out Color targetText, out float tickAlpha, out float yOffset);

            if (fillImage != null)
            {
                fillImage.color = Color.Lerp(fillImage.color, targetFill, lerpStep);
            }

            if (borderImage != null)
            {
                borderImage.color = Color.Lerp(borderImage.color, targetBorder, lerpStep);
            }

            if (labelText != null)
            {
                labelText.color = Color.Lerp(labelText.color, targetText, lerpStep);
                if (_labelRestCaptured)
                {
                    RectTransform rt = labelText.rectTransform;
                    Vector2 pos = rt.anchoredPosition;
                    pos.y = Mathf.Lerp(pos.y, _labelRestY + yOffset, lerpStep);
                    rt.anchoredPosition = pos;
                }
            }

            ApplyTickAlpha(leftAccentTick, tickAlpha, lerpStep);
            ApplyTickAlpha(rightAccentTick, tickAlpha, lerpStep);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (targetButton != null && !targetButton.interactable)
            {
                return;
            }

            if (!_hovered)
            {
                _hovered = true;
                _onHoverAudio?.Invoke();
            }
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _hovered = false;
            _pressed = false;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (targetButton != null && !targetButton.interactable)
            {
                return;
            }

            if (eventData == null || eventData.button == PointerEventData.InputButton.Left)
            {
                _pressed = true;
                ApplyImmediateVisuals();
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _pressed = false;
        }

        public void OnSelect(BaseEventData eventData)
        {
            if (targetButton != null && !targetButton.interactable)
            {
                return;
            }

            if (!_selected)
            {
                _selected = true;
                if (!_hovered)
                {
                    _onHoverAudio?.Invoke();
                }
            }
        }

        public void OnDeselect(BaseEventData eventData)
        {
            _selected = false;
            _pressed = false;
        }

        private void CaptureRestPosition()
        {
            if (!_labelRestCaptured && labelText != null)
            {
                _labelRestY = labelText.rectTransform.anchoredPosition.y;
                _labelRestCaptured = true;
            }
        }

        private void ResolveTargetColors(
            out Color targetFill,
            out Color targetBorder,
            out Color targetText,
            out float tickAlpha,
            out float yOffset)
        {
            if (_pressed)
            {
                targetFill = pressedFill;
                targetBorder = pressedBorder;
                targetText = pressedText;
                tickAlpha = 0.95f;
                yOffset = -1.5f;
                return;
            }

            if (_hovered || _selected)
            {
                targetFill = hoverFill;
                targetBorder = hoverBorder;
                targetText = hoverText;
                tickAlpha = 0.88f;
                yOffset = 0f;
                return;
            }

            targetFill = normalFill;
            targetBorder = normalBorder;
            targetText = normalText;
            tickAlpha = 0f;
            yOffset = 0f;
        }

        private void ApplyImmediateVisuals()
        {
            ResolveTargetColors(out Color targetFill, out Color targetBorder, out Color targetText, out float tickAlpha, out float yOffset);

            if (fillImage != null) fillImage.color = targetFill;
            if (borderImage != null) borderImage.color = targetBorder;
            if (labelText != null)
            {
                labelText.color = targetText;
                if (_labelRestCaptured)
                {
                    Vector2 pos = labelText.rectTransform.anchoredPosition;
                    pos.y = _labelRestY + yOffset;
                    labelText.rectTransform.anchoredPosition = pos;
                }
            }

            ApplyTickAlpha(leftAccentTick, tickAlpha, 1f);
            ApplyTickAlpha(rightAccentTick, tickAlpha, 1f);
        }

        private static void ApplyTickAlpha(Image tick, float targetAlpha, float step)
        {
            if (tick == null)
            {
                return;
            }

            Color c = tick.color;
            c.a = Mathf.Lerp(c.a, targetAlpha, step);
            tick.color = c;
            tick.enabled = c.a > 0.01f;
        }
    }
}
