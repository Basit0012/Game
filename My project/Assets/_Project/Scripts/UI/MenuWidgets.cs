using System;
using EndlessHallway.Cinematics;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace EndlessHallway.UI
{
    /// <summary>
    /// Fonts, plate sprites and colours shared by every in-game screen. Taken from the main menu
    /// that MainMenuSetupHelper authored, so pause and settings match it without a second copy
    /// of the art. Falls back to Unity's built-in font when the main menu is absent (tests).
    /// </summary>
    public sealed class MenuTheme
    {
        public static readonly Color PanelColor = new Color(0.052f, 0.048f, 0.046f, 0.94f);
        public static readonly Color BrassColor = new Color(0.60f, 0.49f, 0.30f, 0.58f);
        public static readonly Color EyebrowColor = new Color(0.75f, 0.62f, 0.40f, 0.92f);
        public static readonly Color TitleColor = new Color(0.94f, 0.90f, 0.81f, 1f);
        public static readonly Color BodyColor = new Color(0.82f, 0.77f, 0.67f, 0.95f);
        public static readonly Color MutedColor = new Color(0.63f, 0.59f, 0.52f, 0.92f);
        public static readonly Color TrackColor = new Color(0.16f, 0.145f, 0.13f, 1f);
        public static readonly Color FillColor = new Color(0.70f, 0.57f, 0.34f, 0.95f);
        public static readonly Color HandleColor = new Color(0.94f, 0.88f, 0.74f, 1f);

        public Font DisplayFont;
        public Font UiFont;
        public Font BodyFont;
        public Sprite PlateSprite;
        public Sprite BorderSprite;
        public MainMenuController Menu;

        public static MenuTheme FromScene()
        {
            var theme = new MenuTheme();
            Font builtin = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            theme.Menu = UnityEngine.Object.FindFirstObjectByType<MainMenuController>(FindObjectsInactive.Include);

            Button sample = theme.Menu != null ? theme.Menu.NewGameButton : null;
            if (sample != null)
            {
                Image fill = sample.GetComponent<Image>();
                theme.PlateSprite = fill != null ? fill.sprite : null;
                Transform border = sample.transform.Find("Border");
                theme.BorderSprite = border != null ? border.GetComponent<Image>().sprite : null;
                Text label = sample.GetComponentInChildren<Text>(true);
                theme.UiFont = label != null ? label.font : null;
            }

            RectTransform panel = theme.Menu != null ? theme.Menu.MenuPanel : null;
            if (panel != null)
            {
                theme.DisplayFont = FindFont(panel, "TitleText");
                theme.BodyFont = FindFont(panel, "SubtitleText");
            }

            theme.UiFont ??= builtin;
            theme.DisplayFont ??= theme.UiFont;
            theme.BodyFont ??= theme.UiFont;
            return theme;
        }

        public void PlayHover()
        {
            if (Menu != null) Menu.PlayHoverSound();
        }

        public void PlayClick()
        {
            if (Menu != null) Menu.PlayClickSound();
        }

        private static Font FindFont(Transform panel, string childName)
        {
            Transform child = panel.Find(childName);
            Text text = child != null ? child.GetComponent<Text>() : null;
            return text != null ? text.font : null;
        }
    }

    /// <summary>Small uGUI builders for the pause and settings screens.</summary>
    public static class MenuWidgets
    {
        public static Canvas CreateOverlayCanvas(string name, int sortingOrder, Transform parent = null)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
            if (parent != null) go.transform.SetParent(parent, false);
            Canvas canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            CanvasScaler scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        public static void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
            EventSystem existing = UnityEngine.Object.FindFirstObjectByType<EventSystem>(FindObjectsInactive.Include);
            if (existing != null)
            {
                existing.gameObject.SetActive(true);
                existing.enabled = true;
                return;
            }

            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        }

        public static RectTransform CreateRect(string name, Transform parent, Vector2 anchoredPosition, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPosition;
            rt.sizeDelta = size;
            return rt;
        }

        public static void Stretch(RectTransform rt, float inset = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
        }

        public static Image CreateBackdrop(Transform parent, float alpha)
        {
            RectTransform rt = CreateRect("Backdrop", parent, Vector2.zero, Vector2.zero);
            Stretch(rt);
            Image image = rt.gameObject.AddComponent<Image>();
            image.color = new Color(0.008f, 0.008f, 0.012f, alpha);
            image.raycastTarget = true;
            return image;
        }

        public static RectTransform CreatePanel(string name, Transform parent, Vector2 size, MenuTheme theme)
        {
            RectTransform rt = CreateRect(name, parent, Vector2.zero, size);
            Image fill = rt.gameObject.AddComponent<Image>();
            fill.sprite = theme.PlateSprite;
            fill.type = theme.PlateSprite != null ? Image.Type.Sliced : Image.Type.Simple;
            fill.color = MenuTheme.PanelColor;
            Shadow shadow = rt.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.65f);
            shadow.effectDistance = new Vector2(0f, -8f);

            RectTransform border = CreateRect("Border", rt, Vector2.zero, Vector2.zero);
            Stretch(border, 10f);
            Image borderImage = border.gameObject.AddComponent<Image>();
            borderImage.sprite = theme.BorderSprite;
            borderImage.type = theme.BorderSprite != null ? Image.Type.Sliced : Image.Type.Simple;
            borderImage.color = theme.BorderSprite != null ? MenuTheme.BrassColor : Color.clear;
            borderImage.raycastTarget = false;
            return rt;
        }

        public static Text CreateText(
            string name,
            Transform parent,
            string content,
            Font font,
            int size,
            Color color,
            Vector2 position,
            Vector2 box,
            TextAnchor alignment = TextAnchor.MiddleCenter)
        {
            RectTransform rt = CreateRect(name, parent, position, box);
            Text text = rt.gameObject.AddComponent<Text>();
            text.text = content;
            text.font = font;
            text.fontSize = size;
            text.color = color;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        public static Image CreateDivider(Transform parent, Vector2 position, float width)
        {
            RectTransform rt = CreateRect("Divider", parent, position, new Vector2(width, 1.5f));
            Image image = rt.gameObject.AddComponent<Image>();
            image.color = MenuTheme.BrassColor;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>A brass-plate button with the main menu's hover and press behaviour.</summary>
        public static Button CreateButton(
            string name,
            Transform parent,
            string label,
            Vector2 position,
            Vector2 size,
            MenuTheme theme,
            Action onClick,
            int fontSize = 18)
        {
            RectTransform rt = CreateRect(name, parent, position, size);
            Image fill = rt.gameObject.AddComponent<Image>();
            fill.sprite = theme.PlateSprite;
            fill.type = theme.PlateSprite != null ? Image.Type.Sliced : Image.Type.Simple;
            fill.color = new Color(0.082f, 0.076f, 0.072f, 0.94f);

            Button button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = fill;
            button.transition = Selectable.Transition.None;

            RectTransform borderRt = CreateRect("Border", rt, Vector2.zero, Vector2.zero);
            Stretch(borderRt);
            Image border = borderRt.gameObject.AddComponent<Image>();
            border.sprite = theme.BorderSprite;
            border.type = theme.BorderSprite != null ? Image.Type.Sliced : Image.Type.Simple;
            border.color = theme.BorderSprite != null ? new Color(0.56f, 0.45f, 0.27f, 0.56f) : Color.clear;
            border.raycastTarget = false;

            Image leftTick = CreateTick("LeftTick", rt, -size.x * 0.5f + 16f);
            Image rightTick = CreateTick("RightTick", rt, size.x * 0.5f - 16f);

            RectTransform labelRt = CreateRect("Label", rt, Vector2.zero, Vector2.zero);
            Stretch(labelRt);
            Text text = labelRt.gameObject.AddComponent<Text>();
            text.text = label;
            text.font = theme.UiFont;
            text.fontSize = fontSize;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = new Color(0.90f, 0.86f, 0.76f, 1f);
            text.raycastTarget = false;

            MenuButtonVisual visual = rt.gameObject.AddComponent<MenuButtonVisual>();
            visual.ConfigureReferences(button, fill, border, text, leftTick, rightTick);
            visual.SetHoverCallback(theme.PlayHover);

            if (onClick != null)
            {
                button.onClick.AddListener(() =>
                {
                    theme.PlayClick();
                    onClick();
                });
            }

            return button;
        }

        private static Image CreateTick(string name, Transform parent, float x)
        {
            RectTransform rt = CreateRect(name, parent, new Vector2(x, 0f), new Vector2(10f, 2f));
            Image image = rt.gameObject.AddComponent<Image>();
            image.color = new Color(0.84f, 0.69f, 0.41f, 0f);
            image.raycastTarget = false;
            image.enabled = false;
            return image;
        }

        /// <summary>A flat horizontal slider: track, brass fill and a pale handle.</summary>
        public static Slider CreateSlider(string name, Transform parent, Vector2 position, Vector2 size, float min, float max)
        {
            RectTransform rt = CreateRect(name, parent, position, size);
            Slider slider = rt.gameObject.AddComponent<Slider>();

            RectTransform track = CreateRect("Track", rt, Vector2.zero, new Vector2(0f, 6f));
            track.anchorMin = new Vector2(0f, 0.5f);
            track.anchorMax = new Vector2(1f, 0.5f);
            track.sizeDelta = new Vector2(0f, 6f);
            Image trackImage = track.gameObject.AddComponent<Image>();
            trackImage.color = MenuTheme.TrackColor;

            RectTransform fillArea = CreateRect("FillArea", rt, Vector2.zero, Vector2.zero);
            fillArea.anchorMin = new Vector2(0f, 0.5f);
            fillArea.anchorMax = new Vector2(1f, 0.5f);
            fillArea.sizeDelta = new Vector2(0f, 6f);
            RectTransform fill = CreateRect("Fill", fillArea, Vector2.zero, Vector2.zero);
            Stretch(fill);
            Image fillImage = fill.gameObject.AddComponent<Image>();
            fillImage.color = MenuTheme.FillColor;
            fillImage.raycastTarget = false;

            RectTransform handleArea = CreateRect("HandleArea", rt, Vector2.zero, Vector2.zero);
            Stretch(handleArea);
            handleArea.offsetMin = new Vector2(8f, 0f);
            handleArea.offsetMax = new Vector2(-8f, 0f);
            RectTransform handle = CreateRect("Handle", handleArea, Vector2.zero, new Vector2(16f, 0f));
            handle.anchorMin = new Vector2(0f, 0f);
            handle.anchorMax = new Vector2(0f, 1f);
            handle.sizeDelta = new Vector2(16f, -6f);
            Image handleImage = handle.gameObject.AddComponent<Image>();
            handleImage.color = MenuTheme.HandleColor;

            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.targetGraphic = handleImage;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = min;
            slider.maxValue = max;
            ColorBlock colors = slider.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 0.93f, 0.78f, 1f);
            colors.selectedColor = new Color(1f, 0.86f, 0.58f, 1f);
            colors.pressedColor = new Color(0.85f, 0.75f, 0.55f, 1f);
            slider.colors = colors;
            return slider;
        }
    }
}
