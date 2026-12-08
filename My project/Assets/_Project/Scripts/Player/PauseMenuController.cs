using EndlessHallway.Anomalies;
using EndlessHallway.Cinematics;
using EndlessHallway.Interaction;
using EndlessHallway.Progression;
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

        private GUIStyle _backdropStyle;
        private GUIStyle _panelStyle;
        private GUIStyle _titleStyle;
        private GUIStyle _controlsStyle;
        private GUIStyle _buttonStyle;

        public bool IsPaused => _isPaused;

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
                || MainMenuController.IsAnyMenuOpen
                || Time.unscaledTime < CinematicIntroDirector.SuppressPauseUntilRealtime)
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
        }

        public void Resume()
        {
            if (!_isPaused)
            {
                return;
            }

            _isPaused = false;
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

        private void OnGUI()
        {
            if (!_isPaused)
            {
                return;
            }

            EnsureStyles();

            GUI.Box(new Rect(0f, 0f, Screen.width, Screen.height), GUIContent.none, _backdropStyle);

            float width = Mathf.Min(420f, Screen.width - 32f);
            float height = 396f;
            Rect panel = new Rect((Screen.width - width) * 0.5f, (Screen.height - height) * 0.5f, width, height);

            GUI.Box(panel, GUIContent.none, _panelStyle);
            GUILayout.BeginArea(new Rect(panel.x + 24f, panel.y + 22f, width - 48f, height - 44f));

            GUILayout.Label("PAUSED", _titleStyle);
            GUILayout.Space(8f);
            GUILayout.Label(
                "WASD / Arrows: Move    Mouse: Look\n" +
                "Left Shift: Sprint    Space: Jump    C: Crouch\n" +
                "E: Interact    Esc: Resume",
                _controlsStyle);
            GUILayout.Space(18f);

            if (GUILayout.Button("Resume", _buttonStyle, GUILayout.Height(36f)))
            {
                Resume();
            }

            GUILayout.Space(8f);

            if (GUILayout.Button("Restart Checkpoint", _buttonStyle, GUILayout.Height(34f)))
            {
                RestartCheckpoint();
            }

            GUILayout.Space(8f);

            if (GUILayout.Button("Restart Loop 1", _buttonStyle, GUILayout.Height(34f)))
            {
                RestartLoopOne();
            }

            GUILayout.Space(8f);

            if (GUILayout.Button("New Game (Replay Intro)", _buttonStyle, GUILayout.Height(34f)))
            {
                RestartNewGameWithIntro();
            }

            GUILayout.Space(8f);

            if (GUILayout.Button("Quit", _buttonStyle, GUILayout.Height(36f)))
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
            }

            GUILayout.EndArea();
        }

        private void EnsureStyles()
        {
            if (_backdropStyle != null)
            {
                return;
            }

            Texture2D backdropTex = new Texture2D(1, 1);
            backdropTex.SetPixel(0, 0, new Color(0.02f, 0.02f, 0.03f, 0.72f));
            backdropTex.Apply();

            Texture2D panelTex = new Texture2D(1, 1);
            panelTex.SetPixel(0, 0, new Color(0.08f, 0.07f, 0.06f, 0.94f));
            panelTex.Apply();

            Texture2D buttonTex = new Texture2D(1, 1);
            buttonTex.SetPixel(0, 0, new Color(0.18f, 0.16f, 0.14f, 0.95f));
            buttonTex.Apply();

            _backdropStyle = new GUIStyle { normal = { background = backdropTex } };
            _panelStyle = new GUIStyle { normal = { background = panelTex } };
            _titleStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 24,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.92f, 0.88f, 0.78f, 1f) }
            };
            _controlsStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 12,
                wordWrap = true,
                normal = { textColor = new Color(0.75f, 0.73f, 0.68f, 1f) }
            };
            _buttonStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 15,
                fontStyle = FontStyle.Bold,
                normal = { background = buttonTex, textColor = new Color(0.94f, 0.91f, 0.84f, 1f) }
            };
        }
    }
}
