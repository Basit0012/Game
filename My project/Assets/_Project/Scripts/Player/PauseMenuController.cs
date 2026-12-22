using EndlessHallway.Anomalies;
using EndlessHallway.Cinematics;
using EndlessHallway.Interaction;
using EndlessHallway.Progression;
using EndlessHallway.UI;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EndlessHallway.Player
{
    /// <summary>
    /// Minimal Escape-key Pause Menu integrated with FirstPersonController, PlayerInteraction,
    /// and LoopManager. Starts hidden at game start so gameplay controls are immediately active.
    /// </summary>
    [DisallowMultipleComponent]
    public class PauseMenuController : MonoBehaviour
    {
        [SerializeField] private FirstPersonController playerController;
        [SerializeField] private PlayerInteraction playerInteraction;
        [SerializeField] private LoopManager loopManager;

        private bool _isPaused;
        private bool _previousMovementLocked;
        private bool _previousInteractionEnabled = true;
        private float _previousTimeScale = 1f;

        public const int CanvasSortingOrder = 200;

        private Canvas _canvas;
        private RectTransform _panel;
        private Button _resumeButton;
        private Button _restartCheckpointButton;
        private Button _settingsButton;
        private Button _notesButton;
        private Button _mainMenuButton;
        private Button _quitButton;

        public bool IsPaused => _isPaused;
        public Canvas MenuCanvas => _canvas;
        public bool IsPanelVisible => _canvas != null && _canvas.gameObject.activeSelf && _panel != null && _panel.gameObject.activeSelf;
        public Button ResumeButton => _resumeButton;
        public Button RestartCheckpointButton => _restartCheckpointButton;
        public Button SettingsButton => _settingsButton;
        public Button NotesButton => _notesButton;
        public Button MainMenuButton => _mainMenuButton;
        public Button QuitButton => _quitButton;

        private void Awake()
        {
            BindSceneReferences();
            _isPaused = false;
            Time.timeScale = 1f;
            playerController?.RegisterPauseMenu(true);
        }

        private void OnEnable()
        {
            BindSceneReferences();
            playerController?.RegisterPauseMenu(true);
        }

        private void OnDisable()
        {
            playerController?.RegisterPauseMenu(false);
            if (_isPaused)
            {
                Resume();
            }
        }

        private void OnDestroy()
        {
            if (_isPaused)
            {
                Time.timeScale = _previousTimeScale > 0f ? _previousTimeScale : 1f;
                loopManager?.SetGameplayPaused(false);
                _isPaused = false;
            }
        }

        private void Update()
        {
            if (CinematicIntroDirector.IsAnyIntroPlaying
                || EndlessHallway.Finale.OutroSequence.IsAnyOutroPlaying
                || Time.unscaledTime < EndlessHallway.Finale.OutroSequence.SuppressPauseUntilRealtime
                || MainMenuController.IsAnyMenuOpen
                || Time.unscaledTime < CinematicIntroDirector.SuppressPauseUntilRealtime
                || SettingsMenuView.IsAnyOpen
                || SettingsMenuView.LastClosedFrame == Time.frameCount
                || NotebookView.IsAnyOpen
                || NotebookView.LastClosedFrame == Time.frameCount)
            {
                return;
            }

            if (WasEscapePressedThisFrame())
            {
                TogglePause();
            }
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

        public void TogglePause()
        {
            if (_isPaused)
            {
                Resume();
            }
            else
            {
                Pause();
            }
        }

        public void Pause()
        {
            if (_isPaused)
            {
                return;
            }

            BindSceneReferences();
            _isPaused = true;
            _previousTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
            Time.timeScale = 0f;

            if (playerController != null)
            {
                _previousMovementLocked = playerController.MovementLocked;
                playerController.SetMovementLocked(true);
                playerController.SetExternalPauseActive(true);
            }

            if (playerInteraction != null)
            {
                _previousInteractionEnabled = playerInteraction.IsInteractionEnabled;
                playerInteraction.SetInteractionEnabled(false);
            }

            loopManager?.SetGameplayPaused(true);

            if (Application.isPlaying && !Application.isBatchMode)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }

            SetUiVisible(true);
        }

        public void Resume()
        {
            if (!_isPaused)
            {
                return;
            }

            _isPaused = false;
            SettingsMenuView settings = FindFirstObjectByType<SettingsMenuView>();
            if (settings != null && settings.IsOpen)
            {
                settings.Close();
            }

            NotebookView notes = FindFirstObjectByType<NotebookView>();
            if (notes != null && notes.IsOpen)
            {
                notes.Close();
            }

            SetUiVisible(false);
            Time.timeScale = _previousTimeScale > 0f ? _previousTimeScale : 1f;
            loopManager?.SetGameplayPaused(false);

            if (playerController != null)
            {
                playerController.SetMovementLocked(_previousMovementLocked);
                playerController.SetExternalPauseActive(false);
            }

            if (playerInteraction != null)
            {
                playerInteraction.SetInteractionEnabled(_previousInteractionEnabled);
            }

            if (Application.isPlaying && !Application.isBatchMode && !_previousMovementLocked)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        /// <summary>
        /// Returns to the start of the current checkpoint (the loop the player is on, with the
        /// scars it began with). Falls back to Loop 1 when no checkpoint exists yet.
        /// </summary>
        public void RestartCheckpoint()
        {
            Resume();
            GameSession session = GameSession.Instance;
            if (session != null && session.RestartCheckpoint())
            {
                return;
            }

            loopManager?.StartNewGame(true);
        }

        public void RestartLoopOne()
        {
            Resume();
            loopManager?.StartNewGame(true);
        }

        public void RestartNewGameWithIntro()
        {
            Resume();
            CinematicIntroDirector intro = FindFirstObjectByType<CinematicIntroDirector>();
            if (intro != null)
            {
                intro.Play();
                return;
            }

            loopManager?.StartNewGame(true);
        }

        private void BindSceneReferences()
        {
            if (playerController == null) playerController = FindFirstObjectByType<FirstPersonController>();
            if (playerInteraction == null) playerInteraction = FindFirstObjectByType<PlayerInteraction>();
            if (loopManager == null) loopManager = FindFirstObjectByType<LoopManager>();
        }

        public void OpenSettings()
        {
            if (!_isPaused)
            {
                return;
            }

            SetPanelVisible(false);
            SettingsMenuView.GetOrCreate().Open(() =>
            {
                if (_isPaused)
                {
                    SetPanelVisible(true);
                    SelectFirstButton();
                }
            });
        }

        /// <summary>Opens Imogen's notebook on the pages found so far in this run.</summary>
        public void OpenNotes()
        {
            if (!_isPaused)
            {
                return;
            }

            SetPanelVisible(false);
            var pages = EndlessHallway.Story.CaseNotebook.GetReadPages();
            NotebookView.GetOrCreate().Open(pages, pages.Count - 1, false, () =>
            {
                if (_isPaused)
                {
                    SetPanelVisible(true);
                    SelectFirstButton();
                }
            });
        }

        /// <summary>
        /// Leaves the run for the title screen. The checkpoint at the start of this loop is kept,
        /// so CONTINUE picks up from there.
        /// </summary>
        public void QuitToMainMenu()
        {
            MainMenuController menu = FindFirstObjectByType<MainMenuController>();
            if (menu == null)
            {
                return;
            }

            Resume();
            menu.OpenMenu();
        }

        public void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void SetUiVisible(bool visible)
        {
            if (visible)
            {
                EnsureUi();
            }

            if (_canvas != null)
            {
                _canvas.gameObject.SetActive(visible);
            }

            if (visible)
            {
                SetPanelVisible(true);
                SelectFirstButton();
            }
        }

        private void SetPanelVisible(bool visible)
        {
            if (_panel != null)
            {
                _panel.gameObject.SetActive(visible);
            }
        }

        private void SelectFirstButton()
        {
            MenuWidgets.EnsureEventSystem();
            if (EventSystem.current != null && _resumeButton != null)
            {
                EventSystem.current.SetSelectedGameObject(_resumeButton.gameObject);
            }
        }

        private void EnsureUi()
        {
            if (_canvas != null)
            {
                return;
            }

            MenuTheme theme = MenuTheme.FromScene();
            _canvas = MenuWidgets.CreateOverlayCanvas("PauseMenuCanvas", CanvasSortingOrder, transform);
            MenuWidgets.CreateBackdrop(_canvas.transform, 0.66f);
            _panel = MenuWidgets.CreatePanel("PausePanel", _canvas.transform, new Vector2(620f, 700f), theme);

            MenuWidgets.CreateText("Eyebrow", _panel, "MARROW POINT ARCHIVE", theme.UiFont, 13, MenuTheme.EyebrowColor, new Vector2(0f, 312f), new Vector2(540f, 24f));
            MenuWidgets.CreateText("Title", _panel, "PAUSED", theme.DisplayFont, 40, MenuTheme.TitleColor, new Vector2(0f, 270f), new Vector2(540f, 54f));
            MenuWidgets.CreateDivider(_panel, new Vector2(0f, 234f), 310f);

            Vector2 size = new Vector2(440f, 52f);
            _resumeButton = MenuWidgets.CreateButton("Btn_Resume", _panel, "RESUME", new Vector2(0f, 180f), size, theme, Resume);
            _restartCheckpointButton = MenuWidgets.CreateButton("Btn_RestartCheckpoint", _panel, "RESTART CHECKPOINT", new Vector2(0f, 116f), size, theme, RestartCheckpoint);
            _notesButton = MenuWidgets.CreateButton("Btn_Notes", _panel, "NOTES", new Vector2(0f, 52f), size, theme, OpenNotes);
            _settingsButton = MenuWidgets.CreateButton("Btn_Settings", _panel, "SETTINGS", new Vector2(0f, -12f), size, theme, OpenSettings);
            _mainMenuButton = MenuWidgets.CreateButton("Btn_MainMenu", _panel, "QUIT TO MAIN MENU", new Vector2(0f, -76f), size, theme, QuitToMainMenu);
            _quitButton = MenuWidgets.CreateButton("Btn_Quit", _panel, "QUIT GAME", new Vector2(0f, -140f), size, theme, QuitGame);

            MenuWidgets.CreateText(
                "Controls",
                _panel,
                "WASD  Move     Mouse  Look     Shift  Sprint     Space  Jump\nC  Crouch     E  Interact     F  Flashlight     Esc  Resume",
                theme.UiFont,
                14,
                MenuTheme.MutedColor,
                new Vector2(0f, -212f),
                new Vector2(540f, 44f));
            MenuWidgets.CreateText(
                "CheckpointNote",
                _panel,
                "Your progress is kept from the start of the current loop.",
                theme.BodyFont,
                16,
                MenuTheme.MutedColor,
                new Vector2(0f, -270f),
                new Vector2(540f, 26f));

            _canvas.gameObject.SetActive(false);
        }
    }
}
