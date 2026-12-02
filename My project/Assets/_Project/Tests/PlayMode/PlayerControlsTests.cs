using System.Collections;
using EndlessHallway.Anomalies;
using EndlessHallway.Interaction;
using EndlessHallway.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace EndlessHallway.Tests.PlayMode
{
    public class PlayerControlsTests
    {
        private const string ScenePath = "Assets/_Project/Scenes/Hotel_MarrowPoint.unity";

        private FirstPersonController _player;
        private PlayerInteraction _interaction;
        private PauseMenuController _pauseMenu;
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

            _player = Object.FindFirstObjectByType<FirstPersonController>();
            _interaction = Object.FindFirstObjectByType<PlayerInteraction>();
            _pauseMenu = Object.FindFirstObjectByType<PauseMenuController>();

            Assert.That(_player, Is.Not.Null);
            Assert.That(_interaction, Is.Not.Null);
            Assert.That(_pauseMenu, Is.Not.Null);

            _keyboard = InputSystem.AddDevice<Keyboard>();
            _addedKeyboard = true;
            _keyboard.MakeCurrent();

            _mouse = InputSystem.AddDevice<Mouse>();
            _addedMouse = true;
            _mouse.MakeCurrent();

            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return null;
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
            if (_keyboard != null)
            {
                InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
                if (_addedKeyboard)
                {
                    InputSystem.RemoveDevice(_keyboard);
                }
            }

            if (_addedMouse && _mouse != null)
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
        public IEnumerator C01_StartupEnablesInputActionsAndAllowsImmediatePlayerControls()
        {
            Assert.That(Time.timeScale, Is.EqualTo(1f));
            Assert.That(_player.MovementLocked, Is.False);
            Assert.That(_pauseMenu.IsPaused, Is.False);
            Assert.That(InputSystem.actions, Is.Not.Null);

            InputAction move = InputSystem.actions.FindAction("Player/Move");
            InputAction look = InputSystem.actions.FindAction("Player/Look");
            InputAction sprint = InputSystem.actions.FindAction("Player/Sprint");
            InputAction jump = InputSystem.actions.FindAction("Player/Jump");
            InputAction interact = InputSystem.actions.FindAction("Player/Interact");

            Assert.That(move != null && move.enabled, Is.True, "Player/Move action must be enabled at startup.");
            Assert.That(look != null && look.enabled, Is.True, "Player/Look action must be enabled at startup.");
            Assert.That(sprint != null && sprint.enabled, Is.True, "Player/Sprint action must be enabled at startup.");
            Assert.That(jump != null && jump.enabled, Is.True, "Player/Jump action must be enabled at startup.");
            Assert.That(interact != null && interact.enabled, Is.True, "Player/Interact action must be enabled at startup.");

            // Test W (forward)
            Vector3 startPos = _player.transform.position;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.W));
            for (int i = 0; i < 6; i++) yield return new WaitForSeconds(0.03f);
            float forwardDeltaZ = _player.transform.position.z - startPos.z;
            Assert.That(forwardDeltaZ, Is.GreaterThan(0.15f), "W key must move player forward at startup.");

            // Test S (backward)
            Vector3 beforeBack = _player.transform.position;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.S));
            for (int i = 0; i < 6; i++) yield return new WaitForSeconds(0.03f);
            Assert.That(_player.transform.position.z - beforeBack.z, Is.LessThan(-0.15f), "S key must move player backward.");

            // Test A (left) and D (right)
            Vector3 beforeLeft = _player.transform.position;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.A));
            for (int i = 0; i < 6; i++) yield return new WaitForSeconds(0.03f);
            Assert.That(_player.transform.position.x - beforeLeft.x, Is.LessThan(-0.15f), "A key must move player left.");

            Vector3 beforeRight = _player.transform.position;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.D));
            for (int i = 0; i < 6; i++) yield return new WaitForSeconds(0.03f);
            Assert.That(_player.transform.position.x - beforeRight.x, Is.GreaterThan(0.15f), "D key must move player right.");

            // Test Shift + W (Sprint)
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.W, Key.LeftShift));
            yield return new WaitForSeconds(0.06f);
            Assert.That(_player.IsSprinting, Is.True, "Left Shift + W must activate sprinting.");

            // Test Space (Jump)
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return null;
            float groundY = _player.transform.position.y;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.Space));
            yield return new WaitForSeconds(0.12f);
            Assert.That(_player.transform.position.y - groundY, Is.GreaterThan(0.15f), "Spacebar must jump from ground.");

            // Test Mouse Look
            float yawBefore = _player.transform.eulerAngles.y;
            using (StateEvent.From(_mouse, out InputEventPtr evtPtr))
            {
                _mouse.delta.WriteValueIntoEvent(new Vector2(35f, -20f), evtPtr);
                InputSystem.QueueEvent(evtPtr);
            }
            yield return null;
            float yawAfter = _player.transform.eulerAngles.y;
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(yawBefore, yawAfter)), Is.GreaterThan(1f), "Mouse delta must rotate player look yaw.");

            // Test Escape Pause Toggle + Resume
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return null;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.Escape));
            yield return null;
            Assert.That(_pauseMenu.IsPaused, Is.True, "Escape must open Pause Menu.");
            Assert.That(Time.timeScale, Is.EqualTo(0f));
            Assert.That(_player.MovementLocked, Is.True);

            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return null;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.Escape));
            yield return null;
            Assert.That(_pauseMenu.IsPaused, Is.False, "Pressing Escape again must resume gameplay.");
            Assert.That(Time.timeScale, Is.EqualTo(1f));
            Assert.That(_player.MovementLocked, Is.False);
        }
    }
}
