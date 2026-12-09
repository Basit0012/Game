using System;
using System.Collections.Generic;
using EndlessHallway.Settings;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace EndlessHallway.UI
{
    /// <summary>
    /// The settings screen, shared by the main menu and the pause menu. Built in code on first
    /// open, styled from the main menu's theme. Every change previews live; Back (or Escape)
    /// saves. Reset restores defaults without leaving the screen.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SettingsMenuView : MonoBehaviour
    {
        public const int SortingOrder = 220;

        private static readonly FullScreenMode[] WindowModes =
        {
            FullScreenMode.ExclusiveFullScreen,
            FullScreenMode.FullScreenWindow,
            FullScreenMode.Windowed
        };

        private static readonly string[] WindowModeLabels = { "Fullscreen", "Borderless", "Windowed" };

        private Canvas _canvas;
        private MenuTheme _theme;
        private GameSettings _working;
        private Action _onClosed;
        private bool _isOpen;
        private bool _refreshing;
        private List<Vector2Int> _resolutions = new List<Vector2Int>();

        private Slider _master;
        private Slider _ambience;
        private Slider _effects;
        private Slider _sensitivity;
        private Text _masterValue;
        private Text _ambienceValue;
        private Text _effectsValue;
        private Text _sensitivityValue;
        private Button _invertY;
        private Button _headBob;
        private Button _subtitles;
        private Text _windowModeValue;
        private Text _resolutionValue;
        private Button _backButton;
        private Button _resetButton;

        /// <summary>Frame on which the screen last closed, so Escape is not handled twice.</summary>
        public static int LastClosedFrame { get; private set; } = -1;
        public static bool IsAnyOpen { get; private set; }

        public bool IsOpen => _isOpen;
        public Canvas Canvas => _canvas;
        public Slider MasterSlider => _master;
        public Slider AmbienceSlider => _ambience;
        public Slider EffectsSlider => _effects;
        public Slider SensitivitySlider => _sensitivity;
        public Button InvertYButton => _invertY;
        public Button HeadBobButton => _headBob;
        public Button SubtitlesButton => _subtitles;
        public Button BackButton => _backButton;
        public Button ResetButton => _resetButton;

        public static SettingsMenuView GetOrCreate()
        {
            SettingsMenuView view = FindFirstObjectByType<SettingsMenuView>(FindObjectsInactive.Include);
            if (view == null)
            {
                view = new GameObject("SettingsMenu").AddComponent<SettingsMenuView>();
            }

            return view;
        }

        private void OnDisable()
        {
            if (_isOpen) IsAnyOpen = false;
        }

        public void Open(Action onClosed = null)
        {
            EnsureBuilt();
            _onClosed = onClosed;
            _working = SettingsManager.Instance.Current;
            _resolutions = SettingsManager.GetResolutionOptions();
            _isOpen = true;
            IsAnyOpen = true;
            _canvas.gameObject.SetActive(true);
            RefreshControls();

            MenuWidgets.EnsureEventSystem();
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(_master.gameObject);
            }

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        /// <summary>Saves the working settings and hides the screen.</summary>
        public void Close()
        {
            if (!_isOpen) return;
            SettingsManager.Instance.Apply(_working, true);
            _isOpen = false;
            IsAnyOpen = false;
            LastClosedFrame = Time.frameCount;
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            _canvas.gameObject.SetActive(false);
            Action callback = _onClosed;
            _onClosed = null;
            callback?.Invoke();
        }

        public void ResetToDefaults()
        {
            _working = new GameSettings();
            SettingsManager.Instance.Apply(_working, false);
            RefreshControls();
        }

        private void Update()
        {
            if (!_isOpen) return;
            bool back = (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                || (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame);
            if (back) Close();
        }

        // ---- value setters (also used by tests) ---------------------------------------------

        public void SetMasterVolume(float value) => Change(s => s.masterVolume = value);
        public void SetAmbienceVolume(float value) => Change(s => s.ambienceVolume = value);
        public void SetEffectsVolume(float value) => Change(s => s.effectsVolume = value);
        public void SetSensitivity(float value) => Change(s => s.mouseSensitivity = value);
        public void ToggleInvertY() => Change(s => s.invertY = !s.invertY);
        public void ToggleHeadBob() => Change(s => s.headBob = !s.headBob);
        public void ToggleSubtitles() => Change(s => s.subtitles = !s.subtitles);
        public void StepWindowMode(int direction) => Change(s => s.fullScreenMode = (int)WindowModes[Wrap(CurrentWindowModeIndex(s) + direction, WindowModes.Length)]);

        public void StepResolution(int direction)
        {
            if (_resolutions.Count == 0) return;
            Change(s =>
            {
                int index = Wrap(CurrentResolutionIndex(s) + direction, _resolutions.Count);
                s.resolutionWidth = _resolutions[index].x;
                s.resolutionHeight = _resolutions[index].y;
            });
        }

        private void Change(Action<GameSettings> edit)
        {
            if (_refreshing || _working == null) return;
            edit(_working);
            _working.Sanitize();
            SettingsManager.Instance.Apply(_working, false);
            RefreshControls();
        }

        private void RefreshControls()
        {
            if (_working == null || _master == null) return;
            _refreshing = true;
            _master.SetValueWithoutNotify(_working.masterVolume);
            _ambience.SetValueWithoutNotify(_working.ambienceVolume);
            _effects.SetValueWithoutNotify(_working.effectsVolume);
            _sensitivity.SetValueWithoutNotify(_working.mouseSensitivity);
            _masterValue.text = Percent(_working.masterVolume);
            _ambienceValue.text = Percent(_working.ambienceVolume);
            _effectsValue.text = Percent(_working.effectsVolume);
            _sensitivityValue.text = _working.mouseSensitivity.ToString("0.00") + "x";
            SetLabel(_invertY, _working.invertY);
            SetLabel(_headBob, _working.headBob);
            SetLabel(_subtitles, _working.subtitles);
            _windowModeValue.text = WindowModeLabels[CurrentWindowModeIndex(_working)];
            int res = CurrentResolutionIndex(_working);
            _resolutionValue.text = _resolutions.Count > 0 ? $"{_resolutions[res].x} x {_resolutions[res].y}" : $"{Screen.width} x {Screen.height}";
            _refreshing = false;
        }

        private int CurrentWindowModeIndex(GameSettings s)
        {
            FullScreenMode mode = s.fullScreenMode >= 0 ? (FullScreenMode)s.fullScreenMode : Screen.fullScreenMode;
            if (mode == FullScreenMode.MaximizedWindow) mode = FullScreenMode.Windowed;
            int index = Array.IndexOf(WindowModes, mode);
            return index < 0 ? 0 : index;
        }

        private int CurrentResolutionIndex(GameSettings s)
        {
            var size = s.resolutionWidth > 0 ? new Vector2Int(s.resolutionWidth, s.resolutionHeight) : new Vector2Int(Screen.width, Screen.height);
            int index = _resolutions.IndexOf(size);
            return index < 0 ? 0 : index;
        }

        private static int Wrap(int value, int count) => ((value % count) + count) % count;
        private static string Percent(float value) => Mathf.RoundToInt(value * 100f) + "%";

        private static void SetLabel(Button button, bool on)
        {
            Text text = button.GetComponentInChildren<Text>(true);
            if (text != null) text.text = on ? "ON" : "OFF";
        }

        // ---- construction ---------------------------------------------------------------------

        private void EnsureBuilt()
        {
            if (_canvas != null) return;

            _theme = MenuTheme.FromScene();
            _canvas = MenuWidgets.CreateOverlayCanvas("SettingsCanvas", SortingOrder, transform);
            MenuWidgets.CreateBackdrop(_canvas.transform, 0.72f);
            RectTransform panel = MenuWidgets.CreatePanel("SettingsPanel", _canvas.transform, new Vector2(900f, 860f), _theme);

            MenuWidgets.CreateText("Eyebrow", panel, "MARROW POINT ARCHIVE", _theme.UiFont, 13, MenuTheme.EyebrowColor, new Vector2(0f, 386f), new Vector2(600f, 24f));
            MenuWidgets.CreateText("Title", panel, "SETTINGS", _theme.DisplayFont, 38, MenuTheme.TitleColor, new Vector2(0f, 346f), new Vector2(600f, 52f));
            MenuWidgets.CreateDivider(panel, new Vector2(0f, 312f), 310f);

            float y = 270f;
            Header(panel, "AUDIO", ref y);
            _master = SliderRow(panel, "Master volume", 0f, 1f, SetMasterVolume, out _masterValue, ref y);
            _ambience = SliderRow(panel, "Ambience & music", 0f, 1f, SetAmbienceVolume, out _ambienceValue, ref y);
            _effects = SliderRow(panel, "Effects", 0f, 1f, SetEffectsVolume, out _effectsValue, ref y);

            Header(panel, "CONTROLS", ref y);
            _sensitivity = SliderRow(panel, "Mouse sensitivity", GameSettings.MinSensitivity, GameSettings.MaxSensitivity, SetSensitivity, out _sensitivityValue, ref y);
            _invertY = ToggleRow(panel, "Invert look up/down", ToggleInvertY, ref y);
            _headBob = ToggleRow(panel, "Head bob", ToggleHeadBob, ref y);

            Header(panel, "DISPLAY", ref y);
            _windowModeValue = SelectorRow(panel, "Window mode", StepWindowMode, ref y);
            _resolutionValue = SelectorRow(panel, "Resolution", StepResolution, ref y);

            Header(panel, "ACCESSIBILITY", ref y);
            _subtitles = ToggleRow(panel, "Subtitles", ToggleSubtitles, ref y);

            if (Application.isEditor)
            {
                MenuWidgets.CreateText("EditorNote", panel, "Window mode and resolution apply in the built game, not in the editor.", _theme.UiFont, 13, MenuTheme.MutedColor, new Vector2(0f, -330f), new Vector2(760f, 22f));
            }

            _resetButton = MenuWidgets.CreateButton("Btn_Reset", panel, "RESET DEFAULTS", new Vector2(-170f, -380f), new Vector2(300f, 50f), _theme, ResetToDefaults, 16);
            _backButton = MenuWidgets.CreateButton("Btn_Back", panel, "BACK", new Vector2(170f, -380f), new Vector2(300f, 50f), _theme, Close, 16);

            _canvas.gameObject.SetActive(false);
        }

        private void Header(Transform panel, string title, ref float y)
        {
            y -= 6f;
            MenuWidgets.CreateText("Header_" + title, panel, title, _theme.UiFont, 14, MenuTheme.EyebrowColor, new Vector2(-40f, y), new Vector2(720f, 26f), TextAnchor.MiddleLeft);
            y -= 36f;
        }

        private Text RowLabel(Transform panel, string label, float y)
        {
            return MenuWidgets.CreateText("Label_" + label, panel, label, _theme.BodyFont, 20, MenuTheme.BodyColor, new Vector2(-190f, y), new Vector2(380f, 40f), TextAnchor.MiddleLeft);
        }

        private Slider SliderRow(Transform panel, string label, float min, float max, Action<float> onChange, out Text valueText, ref float y)
        {
            RowLabel(panel, label, y);
            Slider slider = MenuWidgets.CreateSlider("Slider_" + label, panel, new Vector2(150f, y), new Vector2(260f, 30f), min, max);
            slider.onValueChanged.AddListener(v => onChange(v));
            valueText = MenuWidgets.CreateText("Value_" + label, panel, string.Empty, _theme.UiFont, 16, MenuTheme.BodyColor, new Vector2(330f, y), new Vector2(80f, 30f), TextAnchor.MiddleRight);
            y -= 46f;
            return slider;
        }

        private Button ToggleRow(Transform panel, string label, Action onToggle, ref float y)
        {
            RowLabel(panel, label, y);
            Button button = MenuWidgets.CreateButton("Toggle_" + label, panel, "ON", new Vector2(195f, y), new Vector2(350f, 38f), _theme, onToggle, 16);
            y -= 46f;
            return button;
        }

        private Text SelectorRow(Transform panel, string label, Action<int> onStep, ref float y)
        {
            RowLabel(panel, label, y);
            MenuWidgets.CreateButton("Prev_" + label, panel, "<", new Vector2(45f, y), new Vector2(50f, 38f), _theme, () => onStep(-1), 18);
            Text value = MenuWidgets.CreateText("Value_" + label, panel, string.Empty, _theme.UiFont, 17, MenuTheme.TitleColor, new Vector2(195f, y), new Vector2(240f, 38f));
            MenuWidgets.CreateButton("Next_" + label, panel, ">", new Vector2(345f, y), new Vector2(50f, 38f), _theme, () => onStep(1), 18);
            y -= 46f;
            return value;
        }
    }
}
