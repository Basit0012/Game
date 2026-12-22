using EndlessHallway.Anomalies;
using EndlessHallway.Interaction;
using EndlessHallway.Lighting;
using EndlessHallway.Player;
using EndlessHallway.Progression;
using EndlessHallway.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EndlessHallway.Cinematics
{
    /// <summary>
    /// Interactive uGUI Main Menu controller aligned with the Marrow Point Residences exterior preview.
    /// Flows cleanly through Main Menu -> New Game -> Cinematic Introduction -> Loop 1 Gameplay.
    /// Runs at execution order -20 so gameplay cursor locks do not override the initial menu pointer.
    /// </summary>
    [DefaultExecutionOrder(-20)]
    [DisallowMultipleComponent]
    public sealed class MainMenuController : MonoBehaviour
    {
        [Header("Flow")]
        [SerializeField] private bool showMenuOnGameStart = true;
        [SerializeField] private Transform menuCameraAnchor;
        [SerializeField] private Camera targetCamera;
        [SerializeField] private CinematicIntroDirector introDirector;
        [SerializeField] private FirstPersonController playerController;
        [SerializeField] private PlayerInteraction playerInteraction;
        [SerializeField] private CameraHorrorController cameraHorrorController;
        [SerializeField] private LoopManager loopManager;

        [Header("UI Canvas References")]
        [SerializeField] private Canvas menuCanvas;
        [SerializeField] private CanvasGroup menuCanvasGroup;
        [SerializeField] private RectTransform menuPanel;
        [SerializeField] private Button newGameButton;
        [SerializeField] private Button enterLobbyButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private EventSystem eventSystem;

        [Header("UI Audio")]
        [SerializeField] private AudioSource uiAudioSource;
        [SerializeField] private AudioClip hoverAudioClip;
        [SerializeField, Range(0f, 1f)] private float hoverAudioVolume = 0.20f;
        [SerializeField] private AudioClip clickAudioClip;
        [SerializeField, Range(0f, 1f)] private float clickAudioVolume = 0.36f;

        private bool _isOpen;
        private Transform _savedCameraParent;
        private Vector3 _savedCameraLocalPos;
        private Quaternion _savedCameraLocalRot;
        private float _savedCameraFov;
        private bool _cameraPoseSaved;

        private float _savedFogDensity = 0.026f;
        private bool _fogSaved;
        private GameObject _crosshairObject;
        private bool _eventsBound;

        public static bool SuppressAutoMenuForTestRunner { get; set; }
        public static bool IsAnyMenuOpen { get; private set; }

        public bool IsOpen => _isOpen;
        public Canvas MenuCanvas => menuCanvas;
        public CanvasGroup MenuCanvasGroup => menuCanvasGroup;
        public RectTransform MenuPanel => menuPanel;
        public Button NewGameButton => newGameButton;
        public Button EnterLobbyButton => enterLobbyButton;
        public Button QuitButton => quitButton;
        public Button SettingsButton => settingsButton;
        public EventSystem ActiveEventSystem => eventSystem;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void DetectAutomatedTestRunner()
        {
            string activeScene = SceneManager.GetActiveScene().name;
            SuppressAutoMenuForTestRunner = Application.isBatchMode
                || (!string.IsNullOrEmpty(activeScene) && activeScene.StartsWith("InitTestScene"));
        }

        private void Awake()
        {
            BindSceneReferences();
            BindUiReferencesAndEvents();
            SetMenuCanvasVisible(false);
        }

        private void Start()
        {
            BindSceneReferences();
            BindUiReferencesAndEvents();
            if (showMenuOnGameStart && !SuppressAutoMenuForTestRunner)
            {
                OpenMenu();
            }
            else
            {
                SetMenuCanvasVisible(false);
            }
        }

        private void Update()
        {
            if (!_isOpen)
            {
                return;
            }

            if (Application.isPlaying && !Application.isBatchMode)
            {
                if (Cursor.lockState != CursorLockMode.None || !Cursor.visible)
                {
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                }
            }
        }

        private void OnDisable()
        {
            IsAnyMenuOpen = false;
        }

        public void OpenMenu()
        {
            BindSceneReferences();
            BindUiReferencesAndEvents();

            if (_isOpen)
            {
                SetMenuCanvasVisible(true);
                EnsureCursorVisibleAndUnlocked();
                return;
            }

            _isOpen = true;
            IsAnyMenuOpen = true;
            Time.timeScale = 1f;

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

            if (targetCamera != null)
            {
                _savedCameraParent = targetCamera.transform.parent;
                _savedCameraLocalPos = targetCamera.transform.localPosition;
                _savedCameraLocalRot = targetCamera.transform.localRotation;
                _savedCameraFov = targetCamera.fieldOfView;
                _cameraPoseSaved = true;

                if (menuCameraAnchor != null)
                {
                    if (introDirector != null && introDirector.ExteriorStageRoot != null)
                    {
                        introDirector.ExteriorStageRoot.SetActive(true);
                    }

                    if (!_fogSaved)
                    {
                        _savedFogDensity = RenderSettings.fogDensity;
                        _fogSaved = true;
                    }
                    RenderSettings.fogDensity = 0.010f;

                    targetCamera.transform.SetPositionAndRotation(
                        menuCameraAnchor.position,
                        menuCameraAnchor.rotation);
                    targetCamera.fieldOfView = 46f;
                }
            }

            if (_crosshairObject == null)
            {
                _crosshairObject = GameObject.Find("Crosshair");
            }
            if (_crosshairObject != null)
            {
                _crosshairObject.SetActive(false);
            }

            EnsureEventSystem();
            RefreshContinueLabel();
            SetMenuCanvasVisible(true);
            ResetButtonVisuals();
            EnsureCursorVisibleAndUnlocked();
        }

        public void StartNewGame()
        {
            BindSceneReferences();
            PlayClickSound();
            CloseMenuInternal(false);

            if (introDirector != null)
            {
                RestoreCameraBeforeIntro();
                introDirector.Play();
                return;
            }

            EnterLobbyDirectly();
        }

        /// <summary>
        /// Resumes the saved checkpoint when there is one; otherwise starts Loop 1 without the
        /// opening story. The button reads CONTINUE or ENTER LOBBY to match.
        /// </summary>
        public void ContinueOrEnterLobby()
        {
            BindSceneReferences();
            PlayClickSound();
            bool canContinue = HasContinueSave();
            CloseMenuInternal(true);
            EnterLobbyDirectly(canContinue);
        }

        public static bool HasContinueSave()
        {
            return GameSession.Instance != null && GameSession.Instance.HasContinue;
        }

        public void RefreshContinueLabel()
        {
            if (enterLobbyButton == null)
            {
                return;
            }

            Text label = enterLobbyButton.GetComponentInChildren<Text>(true);
            if (label != null)
            {
                label.text = HasContinueSave() ? ContinueLabel : EnterLobbyLabel;
            }
        }

        public const string ContinueLabel = "CONTINUE";
        public const string EnterLobbyLabel = "ENTER LOBBY";

        /// <summary>Opens the shared settings screen over the title card.</summary>
        public void OpenSettings()
        {
            if (!_isOpen)
            {
                return;
            }

            PlayClickSound();
            if (menuPanel != null) menuPanel.gameObject.SetActive(false);
            SettingsMenuView.GetOrCreate().Open(() =>
            {
                if (menuPanel != null) menuPanel.gameObject.SetActive(true);
                ResetButtonVisuals();
                if (eventSystem != null && settingsButton != null)
                {
                    eventSystem.SetSelectedGameObject(settingsButton.gameObject);
                }
            });
        }

        public void QuitGame()
        {
            PlayClickSound();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public void ConfigureRuntime(
            Transform cameraAnchor,
            Camera cam,
            CinematicIntroDirector director)
        {
            menuCameraAnchor = cameraAnchor;
            targetCamera = cam;
            introDirector = director;
        }

        public void ConfigureUiRuntime(
            Canvas canvas,
            CanvasGroup canvasGroup,
            RectTransform panel,
            Button btnNewGame,
            Button btnEnterLobby,
            Button btnQuit,
            EventSystem evSystem,
            AudioSource audioSrc,
            AudioClip hoverClip,
            AudioClip clickClip)
        {
            menuCanvas = canvas;
            menuCanvasGroup = canvasGroup;
            menuPanel = panel;
            newGameButton = btnNewGame;
            enterLobbyButton = btnEnterLobby;
            quitButton = btnQuit;
            eventSystem = evSystem;
            uiAudioSource = audioSrc;
            hoverAudioClip = hoverClip;
            clickAudioClip = clickClip;
            _eventsBound = false;
            BindUiReferencesAndEvents();
        }

        public void PlayHoverSound()
        {
            if (uiAudioSource != null && hoverAudioClip != null)
            {
                uiAudioSource.pitch = 0.88f;
                uiAudioSource.PlayOneShot(hoverAudioClip, hoverAudioVolume);
            }
        }

        public void PlayClickSound()
        {
            if (uiAudioSource != null && clickAudioClip != null)
            {
                uiAudioSource.pitch = 0.90f;
                uiAudioSource.PlayOneShot(clickAudioClip, clickAudioVolume);
            }
        }

        private void CloseMenuInternal(bool hideExterior)
        {
            _isOpen = false;
            IsAnyMenuOpen = false;
            SetMenuCanvasVisible(false);

            if (eventSystem != null)
            {
                eventSystem.SetSelectedGameObject(null);
            }

            if (hideExterior && introDirector != null && introDirector.ExteriorStageRoot != null)
            {
                introDirector.ExteriorStageRoot.SetActive(false);
            }

            if (_fogSaved)
            {
                RenderSettings.fogDensity = _savedFogDensity;
                _fogSaved = false;
            }
        }

        private void RestoreCameraBeforeIntro()
        {
            if (!_cameraPoseSaved || targetCamera == null)
            {
                return;
            }

            if (_savedCameraParent != null && targetCamera.transform.parent != _savedCameraParent)
            {
                targetCamera.transform.SetParent(_savedCameraParent, false);
            }

            targetCamera.transform.localPosition = _savedCameraLocalPos;
            targetCamera.transform.localRotation = _savedCameraLocalRot;
            targetCamera.fieldOfView = _savedCameraFov;
            _cameraPoseSaved = false;
        }

        private void EnterLobbyDirectly(bool continueSave = false)
        {
            RestoreCameraBeforeIntro();
            Time.timeScale = 1f;

            if (cameraHorrorController != null)
            {
                cameraHorrorController.enabled = true;
                cameraHorrorController.RestoreBaselineImmediate();
            }

            if (loopManager != null)
            {
                loopManager.SetGameplayPaused(false);
                bool restored = continueSave && GameSession.Instance != null && GameSession.Instance.Continue();
                if (!restored)
                {
                    loopManager.StartNewGame(true);
                }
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

            if (_crosshairObject != null)
            {
                _crosshairObject.SetActive(true);
            }

            if (Application.isPlaying && !Application.isBatchMode)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        private void BindSceneReferences()
        {
            if (introDirector == null) introDirector = FindFirstObjectByType<CinematicIntroDirector>();
            if (playerController == null) playerController = FindFirstObjectByType<FirstPersonController>();
            if (playerInteraction == null) playerInteraction = FindFirstObjectByType<PlayerInteraction>();
            if (cameraHorrorController == null) cameraHorrorController = FindFirstObjectByType<CameraHorrorController>();
            if (loopManager == null) loopManager = FindFirstObjectByType<LoopManager>();
            if (targetCamera == null) targetCamera = Camera.main;
        }

        private void BindUiReferencesAndEvents()
        {
            if (menuCanvas == null)
            {
                Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                for (int i = 0; i < canvases.Length; i++)
                {
                    if (canvases[i] != null && canvases[i].name == "MainMenuCanvas")
                    {
                        menuCanvas = canvases[i];
                        break;
                    }
                }
            }

            if (menuCanvas != null)
            {
                if (menuCanvasGroup == null) menuCanvasGroup = menuCanvas.GetComponent<CanvasGroup>();
                if (menuPanel == null)
                {
                    Transform panelTr = menuCanvas.transform.Find("MenuPanel");
                    if (panelTr != null) menuPanel = panelTr as RectTransform;
                }
            }

            if (menuPanel != null)
            {
                if (newGameButton == null) newGameButton = FindButton(menuPanel, "Btn_NewGame");
                if (enterLobbyButton == null) enterLobbyButton = FindButton(menuPanel, "Btn_EnterLobby");
                if (quitButton == null) quitButton = FindButton(menuPanel, "Btn_Quit");
                if (settingsButton == null) settingsButton = FindButton(menuPanel, "Btn_Settings");
            }

            EnsureEventSystem();

            if (uiAudioSource == null)
            {
                Transform audioTr = transform.Find("MainMenu_UIAudio");
                if (audioTr != null)
                {
                    uiAudioSource = audioTr.GetComponent<AudioSource>();
                }
            }

            if (uiAudioSource != null)
            {
                uiAudioSource.ignoreListenerPause = true;
                uiAudioSource.spatialBlend = 0f;
            }

            if (!_eventsBound)
            {
                _eventsBound = true;
                WireButton(newGameButton, StartNewGame);
                WireButton(enterLobbyButton, ContinueOrEnterLobby);
                WireButton(quitButton, QuitGame);
                WireButton(settingsButton, OpenSettings);
            }
        }

        private void WireButton(Button btn, UnityEngine.Events.UnityAction action)
        {
            if (btn == null)
            {
                return;
            }

            // Runtime listeners avoid duplicate invocation if persistent editor listeners exist or are cleared.
            btn.onClick.RemoveAllListeners();
            int persistentCount = btn.onClick.GetPersistentEventCount();
            if (persistentCount == 0)
            {
                btn.onClick.AddListener(action);
            }

            if (btn.TryGetComponent(out MenuButtonVisual visual))
            {
                visual.SetHoverCallback(PlayHoverSound);
            }
        }

        private void EnsureEventSystem()
        {
            if (eventSystem == null)
            {
                eventSystem = FindFirstObjectByType<EventSystem>(FindObjectsInactive.Include);
            }

            if (eventSystem == null)
            {
                GameObject esGo = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                eventSystem = esGo.GetComponent<EventSystem>();
            }
            else if (!eventSystem.gameObject.activeSelf)
            {
                eventSystem.gameObject.SetActive(true);
            }

            if (eventSystem.GetComponent<BaseInputModule>() == null)
            {
                eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
            }

            if (eventSystem.TryGetComponent(out InputSystemUIInputModule uiModule))
            {
                if (!uiModule.enabled)
                {
                    uiModule.enabled = true;
                }
                if (uiModule.actionsAsset == null && InputSystem.actions != null)
                {
                    uiModule.actionsAsset = InputSystem.actions;
                }
            }
        }

        private void SetMenuCanvasVisible(bool visible)
        {
            if (menuCanvas == null)
            {
                return;
            }

            if (menuCanvasGroup != null)
            {
                menuCanvasGroup.alpha = visible ? 1f : 0f;
                menuCanvasGroup.interactable = visible;
                menuCanvasGroup.blocksRaycasts = visible;
            }

            menuCanvas.sortingOrder = 40;
            if (menuCanvas.gameObject.activeSelf != visible)
            {
                menuCanvas.gameObject.SetActive(visible);
            }
        }

        private void ResetButtonVisuals()
        {
            ResetSingleButtonVisual(newGameButton);
            ResetSingleButtonVisual(enterLobbyButton);
            ResetSingleButtonVisual(quitButton);
            ResetSingleButtonVisual(settingsButton);
        }

        private static void ResetSingleButtonVisual(Button btn)
        {
            if (btn == null)
            {
                return;
            }

            btn.interactable = true;
            if (btn.TryGetComponent(out MenuButtonVisual visual))
            {
                visual.ResetVisualState();
            }
        }

        private static void EnsureCursorVisibleAndUnlocked()
        {
            if (Application.isPlaying && !Application.isBatchMode)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }

        private static Button FindButton(RectTransform parent, string childName)
        {
            Transform child = parent.Find(childName);
            return child != null ? child.GetComponent<Button>() : null;
        }
    }
}
