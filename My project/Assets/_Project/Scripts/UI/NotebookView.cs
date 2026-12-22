using System;
using System.Collections.Generic;
using EndlessHallway.Anomalies;
using EndlessHallway.Interaction;
using EndlessHallway.Player;
using EndlessHallway.Story;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace EndlessHallway.UI
{
    /// <summary>
    /// Reading screen for Imogen Hale's case notes. Opened from the desk notebook (the world
    /// freezes while you read) and from NOTES in the pause menu (the pause already froze it).
    /// Pages are shown one at a time with previous/next; Escape, E or Close shuts it.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class NotebookView : MonoBehaviour
    {
        public const int SortingOrder = 210;
        public const string EmptyText = "No pages found yet.\nImogen's notebook is on the reception desk in the lobby.";

        private Canvas _canvas;
        private MenuTheme _theme;
        private Text _date;
        private Text _body;
        private Text _counter;
        private Button _prev;
        private Button _next;
        private Button _close;

        private readonly List<ChapterInfo> _pages = new List<ChapterInfo>();
        private int _index;
        private bool _isOpen;
        private bool _ownsFreeze;
        private float _previousTimeScale = 1f;
        private bool _previousMovementLocked;
        private bool _previousInteractionEnabled = true;
        private int _openedFrame;
        private Action _onClosed;

        public static bool IsAnyOpen { get; private set; }
        public static int LastClosedFrame { get; private set; } = -10;

        public bool IsOpen => _isOpen;
        public int PageIndex => _index;
        public int PageCount => _pages.Count;
        public string CurrentDate => _date != null ? _date.text : null;
        public string CurrentBody => _body != null ? _body.text : null;
        public Button PreviousButton => _prev;
        public Button NextButton => _next;
        public Button CloseButton => _close;

        public static NotebookView GetOrCreate()
        {
            NotebookView view = FindFirstObjectByType<NotebookView>(FindObjectsInactive.Include);
            return view != null ? view : new GameObject("NotebookView").AddComponent<NotebookView>();
        }

        /// <summary>
        /// Shows <paramref name="pages"/> starting at <paramref name="startIndex"/>. With
        /// freezeWorld the game is paused and the player locked until the notebook closes.
        /// </summary>
        public void Open(IList<ChapterInfo> pages, int startIndex, bool freezeWorld, Action onClosed = null)
        {
            EnsureBuilt();
            _pages.Clear();
            if (pages != null) _pages.AddRange(pages);
            _index = Mathf.Clamp(startIndex, 0, Mathf.Max(0, _pages.Count - 1));
            _onClosed = onClosed;
            _isOpen = true;
            IsAnyOpen = true;
            _openedFrame = Time.frameCount;

            if (freezeWorld) Freeze();

            _canvas.gameObject.SetActive(true);
            Refresh();

            MenuWidgets.EnsureEventSystem();
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(_close.gameObject);
            if (Application.isPlaying && !Application.isBatchMode)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }

        public void Close()
        {
            if (!_isOpen) return;
            _isOpen = false;
            IsAnyOpen = false;
            LastClosedFrame = Time.frameCount;
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            _canvas.gameObject.SetActive(false);
            if (_ownsFreeze) Unfreeze();

            Action callback = _onClosed;
            _onClosed = null;
            callback?.Invoke();
        }

        public void ShowPage(int index)
        {
            if (_pages.Count == 0) return;
            _index = Mathf.Clamp(index, 0, _pages.Count - 1);
            Refresh();
        }

        private void Update()
        {
            if (!_isOpen || Time.frameCount == _openedFrame) return;
            Keyboard k = Keyboard.current;
            Gamepad g = Gamepad.current;
            if ((k != null && (k.escapeKey.wasPressedThisFrame || k.eKey.wasPressedThisFrame)) || (g != null && g.buttonEast.wasPressedThisFrame))
            {
                Close();
                return;
            }

            if ((k != null && (k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame)) || (g != null && g.leftShoulder.wasPressedThisFrame)) ShowPage(_index - 1);
            if ((k != null && (k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame)) || (g != null && g.rightShoulder.wasPressedThisFrame)) ShowPage(_index + 1);
        }

        private void OnDisable()
        {
            if (_isOpen) Close();
        }

        private void Refresh()
        {
            if (_pages.Count == 0)
            {
                _date.text = "CASE NOTES";
                _body.text = EmptyText;
                _counter.text = string.Empty;
            }
            else
            {
                ChapterInfo page = _pages[_index];
                _date.text = page.notebookDate;
                _body.text = page.notebookEntry;
                _counter.text = $"Page {_index + 1} of {_pages.Count}";
            }

            _prev.interactable = _index > 0;
            _next.interactable = _index < _pages.Count - 1;
            _prev.gameObject.SetActive(_pages.Count > 1);
            _next.gameObject.SetActive(_pages.Count > 1);
        }

        private void Freeze()
        {
            _ownsFreeze = true;
            _previousTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
            Time.timeScale = 0f;

            FirstPersonController player = FindFirstObjectByType<FirstPersonController>();
            if (player != null)
            {
                _previousMovementLocked = player.MovementLocked;
                player.SetMovementLocked(true);
                player.SetExternalPauseActive(true);
            }

            PlayerInteraction interaction = FindFirstObjectByType<PlayerInteraction>();
            if (interaction != null)
            {
                _previousInteractionEnabled = interaction.IsInteractionEnabled;
                interaction.SetInteractionEnabled(false);
            }

            FindFirstObjectByType<LoopManager>()?.SetGameplayPaused(true);
        }

        private void Unfreeze()
        {
            _ownsFreeze = false;
            Time.timeScale = _previousTimeScale;

            FirstPersonController player = FindFirstObjectByType<FirstPersonController>();
            if (player != null)
            {
                player.SetMovementLocked(_previousMovementLocked);
                player.SetExternalPauseActive(false);
            }

            FindFirstObjectByType<PlayerInteraction>()?.SetInteractionEnabled(_previousInteractionEnabled);
            FindFirstObjectByType<LoopManager>()?.SetGameplayPaused(false);

            if (Application.isPlaying && !Application.isBatchMode && !_previousMovementLocked)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        private void EnsureBuilt()
        {
            if (_canvas != null) return;

            _theme = MenuTheme.FromScene();
            _canvas = MenuWidgets.CreateOverlayCanvas("NotebookCanvas", SortingOrder, transform);
            MenuWidgets.CreateBackdrop(_canvas.transform, 0.74f);
            RectTransform panel = MenuWidgets.CreatePanel("NotebookPanel", _canvas.transform, new Vector2(900f, 620f), _theme);

            MenuWidgets.CreateText("Eyebrow", panel, "IMOGEN HALE  ·  CASE NOTES  ·  CLAIM 4471-M", _theme.UiFont, 14, MenuTheme.EyebrowColor, new Vector2(0f, 262f), new Vector2(760f, 24f));
            _date = MenuWidgets.CreateText("Date", panel, string.Empty, _theme.DisplayFont, 34, MenuTheme.TitleColor, new Vector2(0f, 220f), new Vector2(760f, 48f));
            MenuWidgets.CreateDivider(panel, new Vector2(0f, 186f), 300f);
            _body = MenuWidgets.CreateText("Body", panel, string.Empty, _theme.BodyFont, 27, MenuTheme.BodyColor, new Vector2(0f, 20f), new Vector2(720f, 300f), TextAnchor.MiddleCenter);
            _body.lineSpacing = 1.15f;
            _counter = MenuWidgets.CreateText("Counter", panel, string.Empty, _theme.UiFont, 14, MenuTheme.MutedColor, new Vector2(0f, -172f), new Vector2(400f, 22f));

            _prev = MenuWidgets.CreateButton("Btn_Prev", panel, "<", new Vector2(-250f, -240f), new Vector2(80f, 50f), _theme, () => ShowPage(_index - 1), 20);
            _close = MenuWidgets.CreateButton("Btn_Close", panel, "CLOSE", new Vector2(0f, -240f), new Vector2(300f, 50f), _theme, Close, 16);
            _next = MenuWidgets.CreateButton("Btn_Next", panel, ">", new Vector2(250f, -240f), new Vector2(80f, 50f), _theme, () => ShowPage(_index + 1), 20);

            _canvas.gameObject.SetActive(false);
        }
    }
}
