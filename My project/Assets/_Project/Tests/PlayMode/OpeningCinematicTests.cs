using System.Collections;
using EndlessHallway.Anomalies;
using EndlessHallway.Audio;
using EndlessHallway.Cinematics;
using EndlessHallway.Interaction;
using EndlessHallway.Lighting;
using EndlessHallway.Observer;
using EndlessHallway.Player;
using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace EndlessHallway.Tests.PlayMode
{
    public class OpeningCinematicTests
    {
        private const string ScenePath = "Assets/_Project/Scenes/Hotel_MarrowPoint.unity";

        private MainMenuController _menu;
        private CinematicIntroDirector _intro;
        private FirstPersonController _player;
        private PlayerInteraction _interaction;
        private PauseMenuController _pauseMenu;
        private LoopManager _loopManager;
        private AudioManager _audioManager;
        private CameraHorrorController _cameraHorror;
        private ObserverAI _observer;

        private Keyboard _keyboard;
        private Mouse _mouse;
        private bool _addedKeyboard;
        private bool _addedMouse;
#if UNITY_EDITOR
        private InputSettings.EditorInputBehaviorInPlayMode _savedEditorInputBehavior;
        private InputSettings.BackgroundBehavior _savedBackgroundBehavior;
        private bool _hasSavedEditorInputBehavior;
#endif

        [UnitySetUp]
        public IEnumerator SetUp()
        {
#if UNITY_EDITOR
            _savedEditorInputBehavior = InputSystem.settings.editorInputBehaviorInPlayMode;
            _savedBackgroundBehavior = InputSystem.settings.backgroundBehavior;
            _hasSavedEditorInputBehavior = true;
            InputSystem.settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#endif
            Time.timeScale = 1f;
            AsyncOperation load = SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);
            while (!load.isDone)
            {
                yield return null;
            }

            yield return null;

            // Menu tests expect a first launch: no checkpoint, so the second button reads ENTER LOBBY.
            EndlessHallway.Progression.GameSession.Instance?.DeleteSave();
            _menu = Object.FindFirstObjectByType<MainMenuController>();
            _menu?.RefreshContinueLabel();
            _intro = Object.FindFirstObjectByType<CinematicIntroDirector>();
            _player = Object.FindFirstObjectByType<FirstPersonController>();
            _interaction = Object.FindFirstObjectByType<PlayerInteraction>();
            _pauseMenu = Object.FindFirstObjectByType<PauseMenuController>();
            _loopManager = Object.FindFirstObjectByType<LoopManager>();
            _audioManager = Object.FindFirstObjectByType<AudioManager>();
            _cameraHorror = Object.FindFirstObjectByType<CameraHorrorController>();
            _observer = Object.FindFirstObjectByType<ObserverAI>();

            Assert.That(_menu, Is.Not.Null, "MainMenuController must exist in scene.");
            Assert.That(_intro, Is.Not.Null, "CinematicIntroDirector must exist in scene.");
            Assert.That(_player, Is.Not.Null, "FirstPersonController must exist in scene.");
            Assert.That(_interaction, Is.Not.Null, "PlayerInteraction must exist in scene.");
            Assert.That(_pauseMenu, Is.Not.Null, "PauseMenuController must exist in scene.");
            Assert.That(_loopManager, Is.Not.Null, "LoopManager must exist in scene.");
            Assert.That(_audioManager, Is.Not.Null, "AudioManager must exist in scene.");

            _keyboard = InputSystem.AddDevice<Keyboard>();
            _addedKeyboard = true;
            _keyboard.MakeCurrent();
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());

            _mouse = InputSystem.AddDevice<Mouse>();
            _addedMouse = true;
            _mouse.MakeCurrent();
            yield return null;
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
            if (_intro != null && _intro.IsPlaying)
            {
                _intro.Skip();
            }

            if (_keyboard != null)
            {
                InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
                if (_addedKeyboard)
                {
                    InputSystem.RemoveDevice(_keyboard);
                }
            }

            if (_mouse != null && _addedMouse)
            {
                InputSystem.RemoveDevice(_mouse);
            }

#if UNITY_EDITOR
            if (_hasSavedEditorInputBehavior)
            {
                InputSystem.settings.editorInputBehaviorInPlayMode = _savedEditorInputBehavior;
                InputSystem.settings.backgroundBehavior = _savedBackgroundBehavior;
                _hasSavedEditorInputBehavior = false;
            }
#endif
        }

        [UnityTest]
        public IEnumerator O01_MainMenuNewGameStartsStoryPrologueWithLockedControls()
        {
            Assert.That(_intro.ExteriorStageRoot, Is.Not.Null, "Menu exterior backdrop must be wired.");
            Assert.That(_intro.Profile, Is.Not.Null, "OpeningCinematic must load from Resources/Story/OpeningCinematic.");
            Assert.That(_intro.Profile.shots.Length, Is.GreaterThanOrEqualTo(8), "The cinematic's shots must be configured.");

            _menu.OpenMenu();
            yield return null;
            Assert.That(_menu.IsOpen, Is.True);
            Assert.That(_player.MovementLocked, Is.True);

            _menu.StartNewGame();
            yield return null;

            Assert.That(_menu.IsOpen, Is.False, "Menu must close after pressing New Game.");
            Assert.That(_intro.IsPlaying, Is.True, "New Game must start the story prologue.");
            Assert.That(_intro.ExteriorStageRoot.activeInHierarchy, Is.True, "The cinematic opens on the Marrow Point exterior.");
            Assert.That(_player.MovementLocked, Is.True, "Player movement must stay locked during cinematic.");
            Assert.That(_interaction.IsInteractionEnabled, Is.False, "Player interaction must be disabled during cinematic.");
            Assert.That(_cameraHorror.enabled, Is.False, "CameraHorrorController must pause during the story prologue.");
        }

        [UnityTest]
        public IEnumerator O02_EscapeSkipsCinematicAndRestoresControlsAndLoopOne()
        {
            _menu.OpenMenu();
            _menu.StartNewGame();
            yield return new WaitForSecondsRealtime(0.25f);
            Assert.That(_intro.IsPlaying, Is.True);

            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return null;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.Escape));
            yield return null;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return null;

            Assert.That(_intro.IsPlaying, Is.False, "Escape must skip the cinematic immediately.");
            Assert.That(_pauseMenu.IsPaused, Is.False, "Skipping with Escape must not open PauseMenu on the same press.");
            Assert.That(Time.timeScale, Is.EqualTo(1f));
            Assert.That(_player.MovementLocked, Is.False, "Player movement must unlock immediately after skip.");
            Assert.That(_interaction.IsInteractionEnabled, Is.True);
            Assert.That(_cameraHorror.enabled, Is.True);
            Assert.That(_intro.ExteriorStageRoot.activeInHierarchy, Is.False, "Exterior lights/stage must deactivate after intro.");
            Assert.That(_loopManager.CurrentLoop, Is.EqualTo(1));

            // Confirm WASD movement works immediately after cinematic ends
            Vector3 before = _player.transform.position;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.W));
            for (int i = 0; i < 6; i++)
            {
                yield return new WaitForSeconds(0.03f);
            }

            Assert.That(_player.transform.position.z - before.z, Is.GreaterThan(0.15f),
                "Player must walk forward with W immediately after skipping the cinematic.");
        }

        [UnityTest]
        public IEnumerator O03_ObserverAndSingleManagersStayCleanAfterIntroCleanup()
        {
            Assert.That(Object.FindObjectsByType<AudioManager>(FindObjectsSortMode.None).Length, Is.EqualTo(1),
                "Existing single AudioManager must be reused.");
            Assert.That(Object.FindObjectsByType<FirstPersonController>(FindObjectsSortMode.None).Length, Is.EqualTo(1),
                "Existing single FirstPersonController must be reused.");
            Assert.That(Object.FindObjectsByType<ObserverAI>(FindObjectsSortMode.None).Length, Is.EqualTo(1),
                "Existing single ObserverAI must be reused.");

            _intro.Play();
            yield return new WaitForSecondsRealtime(0.2f);
            _intro.Skip();
            yield return null;

            Assert.That(_observer.CurrentState, Is.EqualTo(ObserverState.Dormant),
                "Observer must return to Dormant once intro finishes.");
            Transform lashes = _observer.transform.GetComponentInChildren<Animator>(true).transform.Find("AvatarEyelashes");
            if (lashes != null)
            {
                Assert.That(lashes.gameObject.activeSelf, Is.False,
                    "Observer face reveal details must stay hidden during/after intro.");
            }
        }

        [UnityTest]
        public IEnumerator O04_LoopResetDoesNotReplayIntroWhileRestartNewGameDoes()
        {
            _intro.Play();
            yield return null;
            _intro.Skip();
            yield return null;
            Assert.That(_intro.IsPlaying, Is.False);

            _loopManager.BeginLoop(2, true, null, false);
            yield return null;
            Assert.That(_loopManager.CurrentLoop, Is.EqualTo(2));
            Assert.That(_intro.IsPlaying, Is.False, "Loop transitions/resets must not replay the opening cinematic.");

            _pauseMenu.RestartNewGameWithIntro();
            yield return null;
            Assert.That(_intro.IsPlaying, Is.True, "Restarting New Game must replay the opening cinematic.");

            _intro.Skip();
            yield return null;
        }

        [UnityTest]
        public IEnumerator O05_MainMenuCanvasUsesSingleEventSystemCenteredCardAndHoverPressedStates()
        {
            Assert.That(Object.FindObjectsByType<EventSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length,
                Is.EqualTo(1), "Exactly one EventSystem must exist in Hotel_MarrowPoint.");

            _menu.OpenMenu();
            yield return null;

            Canvas canvas = _menu.MenuCanvas;
            Assert.That(canvas, Is.Not.Null);
            Assert.That(canvas.gameObject.activeInHierarchy, Is.True);
            Assert.That(canvas.renderMode, Is.EqualTo(RenderMode.ScreenSpaceOverlay));
            Assert.That(canvas.GetComponent<GraphicRaycaster>() != null && canvas.GetComponent<GraphicRaycaster>().enabled, Is.True);

            CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
            Assert.That(scaler.uiScaleMode, Is.EqualTo(CanvasScaler.ScaleMode.ScaleWithScreenSize));
            Assert.That(scaler.referenceResolution.x, Is.EqualTo(1920f));
            Assert.That(scaler.referenceResolution.y, Is.EqualTo(1080f));

            RectTransform panel = _menu.MenuPanel;
            Assert.That(panel.anchorMin, Is.EqualTo(new Vector2(0.5f, 0.5f)));
            Assert.That(panel.anchorMax, Is.EqualTo(new Vector2(0.5f, 0.5f)));
            Assert.That(panel.anchoredPosition, Is.EqualTo(Vector2.zero));
            Assert.That(panel.sizeDelta.x, Is.InRange(620f, 700f));

            EventSystem es = EventSystem.current;
            Assert.That(es, Is.Not.Null);
            Assert.That(es.GetComponent<InputSystemUIInputModule>(), Is.Not.Null);
            Assert.That(es.GetComponent<InputSystemUIInputModule>().enabled, Is.True);

            Button btnNew = _menu.NewGameButton;
            Button btnLobby = _menu.EnterLobbyButton;
            Button btnQuit = _menu.QuitButton;
            Assert.That(btnNew != null && btnNew.interactable, Is.True);
            Assert.That(btnLobby != null && btnLobby.interactable, Is.True);
            Assert.That(btnQuit != null && btnQuit.interactable, Is.True);
            Assert.That(btnNew.GetComponentInChildren<Text>().text, Is.EqualTo("NEW GAME"));
            Assert.That(btnLobby.GetComponentInChildren<Text>().text, Is.EqualTo("ENTER LOBBY"));
            Assert.That(btnQuit.GetComponentInChildren<Text>().text, Is.EqualTo("QUIT"));

            // Confirm GraphicRaycaster hits the centered Enter Lobby button unobstructed
            Vector2 lobbyScreenPos = RectTransformUtility.WorldToScreenPoint(null, btnLobby.transform.position);
            var ped = new PointerEventData(es) { position = lobbyScreenPos };
            var hits = new List<RaycastResult>();
            es.RaycastAll(ped, hits);
            Assert.That(hits.Count, Is.GreaterThan(0), "Menu raycast must hit a UI element.");
            Assert.That(hits[0].gameObject, Is.EqualTo(btnLobby.gameObject),
                "Topmost raycast hit on ENTER LOBBY must be the button itself without any blocker.");

            // Verify hover and pressed visual state changes
            MenuButtonVisual lobbyVisual = btnLobby.GetComponent<MenuButtonVisual>();
            Color restFill = lobbyVisual.CurrentFillColor;
            yield return MoveAndClickMouse(lobbyScreenPos, false, true);
            lobbyVisual.OnPointerEnter(ped);
            yield return new WaitForSecondsRealtime(0.18f);
            Assert.That(lobbyVisual.IsHovered, Is.True);
            Assert.That(lobbyVisual.CurrentFillColor.r, Is.GreaterThan(restFill.r), "Hover must brighten button surface subtly.");

            lobbyVisual.OnPointerDown(ped);
            Assert.That(lobbyVisual.IsPressed, Is.True);

            // Execute actual UI left click on ENTER LOBBY via InputSystem Mouse events
            yield return MoveAndClickMouse(lobbyScreenPos, true, true);
            yield return null;

            Assert.That(_menu.IsOpen, Is.False, "Clicking ENTER LOBBY must close the Main Menu.");
            Assert.That(_intro.IsPlaying, Is.False, "Clicking ENTER LOBBY must bypass the opening cinematic.");
            Assert.That(_menu.MenuCanvas.gameObject.activeInHierarchy, Is.False);
            Assert.That(_player.MovementLocked, Is.False);
            Assert.That(_interaction.IsInteractionEnabled, Is.True);
            Assert.That(_loopManager.CurrentLoop, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator O06_MouseClickOnNewGameButtonStartsCinematicCleanly()
        {
            _menu.OpenMenu();
            yield return null;

            Vector2 newGameScreenPos = RectTransformUtility.WorldToScreenPoint(null, _menu.NewGameButton.transform.position);
            yield return MoveAndClickMouse(newGameScreenPos, true, true);
            yield return null;

            Assert.That(_menu.IsOpen, Is.False, "Clicking NEW GAME must close the Main Menu.");
            Assert.That(_intro.IsPlaying, Is.True, "Clicking NEW GAME must launch the opening cinematic.");
            Assert.That(_menu.MenuCanvasGroup.blocksRaycasts, Is.False);
            Assert.That(_menu.MenuCanvas.gameObject.activeInHierarchy, Is.False);
        }

        // ---------- Directed cinematic (Gemini voiceover, camera hand-off) ----------

        private static readonly Vector3 LobbyStartEye = new Vector3(0f, 1.67f, -11.5f);

        [UnityTest]
        public IEnumerator O07_IntroPlaysWithoutTheOldSubtitlePages()
        {
            Assert.That(System.Type.GetType("EndlessHallway.Cinematics.OpeningStory, EndlessHallway.Runtime"), Is.Null,
                "The old subtitle prologue (OpeningStory) must be gone.");

            _menu.OpenMenu();
            _menu.StartNewGame();
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.That(_intro.IsPlaying, Is.True);

            Assert.That(GameObject.Find("Story Intro Overlay"), Is.Null, "The old page overlay must never be built.");
            Assert.That(_intro.OverlayCanvas, Is.Not.Null);
            foreach (Text text in _intro.OverlayCanvas.GetComponentsInChildren<Text>(true))
            {
                Assert.That(text.name == "Title" || text.name == "SkipHint", Is.True,
                    "The cinematic overlay holds only the title card and the skip hint, never narration pages.");
            }

            Assert.That(_intro.ExteriorStageRoot.activeInHierarchy, Is.True, "The cinematic opens on Marrow Point at night.");
            Assert.That(Camera.main.transform.position.z, Is.LessThan(-140f), "The first shot is outside the building.");
        }

        [UnityTest]
        public IEnumerator O08_VoiceLinesExistAndPlayOnTheVoiceGroup()
        {
            List<AudioClip> clips = _intro.Profile.VoiceClips();
            Assert.That(clips.Count, Is.EqualTo(9), "Nine narrator lines are scripted.");
            for (int i = 0; i < clips.Count; i++)
            {
                Assert.That(clips[i], Is.Not.Null, $"Voice line {i + 1} must be generated and wired.");
                Assert.That(clips[i].length, Is.GreaterThan(1f), $"Voice line {i + 1} must contain speech.");
                Assert.That(clips[i].channels, Is.EqualTo(1), "Narration is mono.");
                Assert.That(clips[i].name, Does.StartWith("VO_0"));
            }

            _menu.OpenMenu();
            _menu.StartNewGame();
            float waited = 0f;
            while (_intro.VoiceLinesPlayed.Count == 0 && waited < 6f)
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }

            Assert.That(_intro.VoiceLinesPlayed.Count, Is.GreaterThan(0), "The first narrator line must start within the opening shot.");
            AudioSource voice = _intro.VoiceSource;
            Assert.That(voice.isPlaying, Is.True);
            Assert.That(voice.clip, Is.EqualTo(clips[0]));
            Assert.That(voice.outputAudioMixerGroup, Is.Not.Null, "The narrator must be routed to the mixer.");
            Assert.That(voice.outputAudioMixerGroup.name, Is.EqualTo("Voice"), "The narrator must play on the Voice group.");
            Assert.That(voice.spatialBlend, Is.EqualTo(0f), "The narrator is head-locked.");
        }

        [UnityTest]
        public IEnumerator O09_HandoffLandsOnThePlayerCameraWithOneListenerAndOneCamera()
        {
            _menu.OpenMenu();
            _menu.StartNewGame();
            _intro.PlaybackRate = 24f;
            bool? skipped = null;
            _intro.OnIntroCompleted += s => skipped = s;

            Camera cam = Camera.main;
            Vector3 lastIntroPos = cam.transform.position;
            Quaternion lastIntroRot = cam.transform.rotation;
            float lastIntroFov = cam.fieldOfView;
            float waited = 0f;
            while (_intro.IsPlaying && waited < 30f)
            {
                yield return new WaitForEndOfFrame();
                if (!_intro.IsPlaying) break;
                Assert.That(Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Length, Is.EqualTo(1), "Never a second listener.");
                Assert.That(Camera.allCamerasCount, Is.EqualTo(1), "Never a second camera.");
                lastIntroPos = cam.transform.position;
                lastIntroRot = cam.transform.rotation;
                lastIntroFov = cam.fieldOfView;
                waited += Time.unscaledDeltaTime;
            }

            Assert.That(skipped, Is.EqualTo(false), "The cinematic must finish on its own, not by a skip.");
            Assert.That(_intro.VoiceLinesPlayed.Count, Is.EqualTo(9), "Every narrator line must have played.");

            // The pose of the last cinematic frame is the gameplay pose: no cut, no jump.
            Assert.That(Vector3.Distance(cam.transform.position, LobbyStartEye), Is.LessThan(0.02f), "Camera ends at the lobby start eye point.");
            Assert.That(Quaternion.Angle(cam.transform.rotation, Quaternion.identity), Is.LessThan(0.5f), "Camera ends looking down the lobby.");
            Assert.That(Vector3.Distance(lastIntroPos, cam.transform.position), Is.LessThan(0.02f), "No positional jump at the hand-off.");
            Assert.That(Quaternion.Angle(lastIntroRot, cam.transform.rotation), Is.LessThan(1f), "No rotational jump at the hand-off.");
            Assert.That(Mathf.Abs(lastIntroFov - cam.fieldOfView), Is.LessThan(0.5f), "No FOV jump at the hand-off.");
            Assert.That(cam.transform.localPosition.magnitude, Is.LessThan(0.01f), "The camera is back on the player's rig.");
            Assert.That(cam.transform.parent, Is.EqualTo(_player.CameraPivot));

            Assert.That(Vector3.Distance(_player.transform.position, new Vector3(0f, 0.05f, -11.5f)), Is.LessThan(0.01f), "No teleport: the player stood at the start all along.");
            Assert.That(_player.enabled, Is.True);
            Assert.That(_player.MovementLocked, Is.False);
            Assert.That(_interaction.IsInteractionEnabled, Is.True);
            Assert.That(_cameraHorror.enabled, Is.True);
            Assert.That(CinematicIntroDirector.IsAnyIntroPlaying, Is.False);
            Assert.That(_loopManager.CurrentLoop, Is.EqualTo(1));
            Assert.That(_intro.ExteriorStageRoot.activeInHierarchy, Is.False);
            Assert.That(Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Length, Is.EqualTo(1));
            Assert.That(Camera.allCamerasCount, Is.EqualTo(1));
            Assert.That(_observer.CurrentState, Is.EqualTo(ObserverState.Dormant), "The Observer's glimpse ends Dormant.");

            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.W));
            Vector3 before = _player.transform.position;
            for (int i = 0; i < 6; i++) yield return new WaitForSeconds(0.03f);
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            Assert.That(_player.transform.position.z - before.z, Is.GreaterThan(0.15f), "The player walks the moment the cinematic lands.");
        }

        [UnityTest]
        public IEnumerator O10_ContinueSkipsTheIntro()
        {
            EndlessHallway.Progression.GameSession.Instance.Saves.Save(new EndlessHallway.Progression.GameSaveData { loop = 3 });
            _menu.RefreshContinueLabel();
            _menu.OpenMenu();
            Assert.That(_menu.EnterLobbyButton.GetComponentInChildren<Text>().text, Is.EqualTo(MainMenuController.ContinueLabel));

            _menu.ContinueOrEnterLobby();
            yield return null;
            yield return new WaitForSecondsRealtime(0.3f);

            Assert.That(_intro.IsPlaying, Is.False, "Continue must not start the opening cinematic.");
            Assert.That(CinematicIntroDirector.IsAnyIntroPlaying, Is.False);
            Assert.That(_intro.VoiceLinesPlayed.Count, Is.EqualTo(0), "No narration on Continue.");
            Assert.That(_loopManager.CurrentLoop, Is.EqualTo(3), "Continue resumes the saved loop.");
            Assert.That(_player.MovementLocked, Is.False);
            EndlessHallway.Progression.GameSession.Instance.DeleteSave();
        }

        [UnityTest]
        public IEnumerator O11_IntroIsReplayableAfterSkipAndAfterFinishing()
        {
            _menu.OpenMenu();
            _menu.StartNewGame();
            yield return new WaitForSecondsRealtime(0.3f);
            _intro.Skip();
            yield return null;
            Assert.That(_intro.IsPlaying, Is.False);

            _pauseMenu.RestartNewGameWithIntro();
            yield return null;
            Assert.That(_intro.IsPlaying, Is.True, "New Game replays the cinematic after a skip.");
            Assert.That(_intro.CurrentShotIndex, Is.EqualTo(0), "A replay starts from the first shot.");
            Assert.That(_intro.ElapsedSeconds, Is.LessThan(1f));

            _intro.PlaybackRate = 30f;
            float waited = 0f;
            while (_intro.IsPlaying && waited < 20f)
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }

            Assert.That(_intro.IsPlaying, Is.False, "The replay runs to the hand-off.");
            _intro.PlaybackRate = 1f;
            _intro.Play();
            yield return null;
            Assert.That(_intro.IsPlaying, Is.True, "And it can be replayed once more after finishing.");
            Assert.That(_player.MovementLocked, Is.True);
            _intro.Skip();
            yield return null;
            Assert.That(_player.MovementLocked, Is.False);
        }

        [UnityTest]
        public IEnumerator O12_SkippingDuringTheObserverGlimpseLeavesHimDormantAndLightsRestored()
        {
            _menu.OpenMenu();
            _menu.StartNewGame();
            _intro.PlaybackRate = 30f;
            float waited = 0f;
            while (_intro.IsPlaying && !_intro.CurrentShotName.StartsWith("Corridor: something") && waited < 20f)
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }

            Assert.That(_intro.CurrentShotName, Does.StartWith("Corridor: something"));
            _intro.PlaybackRate = 1f;
            yield return new WaitForSecondsRealtime(1.6f);
            Assert.That(_observer.CurrentState, Is.Not.EqualTo(ObserverState.Dormant), "The Observer is glimpsed in the corridor.");
            Assert.That(Vector3.Distance(_observer.transform.position, _player.transform.position), Is.GreaterThan(15f), "Only a far, partial glimpse.");

            _intro.Skip();
            yield return null;
            Assert.That(_observer.CurrentState, Is.EqualTo(ObserverState.Dormant));
            Assert.That(Vector3.Distance(Camera.main.transform.position, LobbyStartEye), Is.LessThan(0.05f), "A skip lands on the player's camera too.");
            Assert.That(_player.MovementLocked, Is.False);
        }

        private IEnumerator MoveAndClickMouse(Vector2 screenPos, bool pressAndRelease, bool releaseAtEnd)
        {
            using (StateEvent.From(_mouse, out InputEventPtr moveEvt))
            {
                _mouse.position.WriteValueIntoEvent(screenPos, moveEvt);
                _mouse.leftButton.WriteValueIntoEvent(0f, moveEvt);
                InputSystem.QueueEvent(moveEvt);
            }
            yield return null;

            if (!pressAndRelease)
            {
                yield break;
            }

            using (StateEvent.From(_mouse, out InputEventPtr downEvt))
            {
                _mouse.position.WriteValueIntoEvent(screenPos, downEvt);
                _mouse.leftButton.WriteValueIntoEvent(1f, downEvt);
                InputSystem.QueueEvent(downEvt);
            }
            yield return null;

            if (releaseAtEnd)
            {
                using (StateEvent.From(_mouse, out InputEventPtr upEvt))
                {
                    _mouse.position.WriteValueIntoEvent(screenPos, upEvt);
                    _mouse.leftButton.WriteValueIntoEvent(0f, upEvt);
                    InputSystem.QueueEvent(upEvt);
                }
                yield return null;
            }
        }
    }
}
