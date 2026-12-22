using System.Collections;
using EndlessHallway.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace EndlessHallway.Tests.PlayMode
{
    /// <summary>
    /// Full-body first-person rig and hand-held flashlight on the real hotel player.
    /// </summary>
    public class FirstPersonBodyTests
    {
        private const string ScenePath = "Assets/_Project/Scenes/Hotel_MarrowPoint.unity";

        private FirstPersonController _player;
        private FirstPersonBody _body;
        private PlayerFlashlight _flashlight;
        private Keyboard _keyboard;

#if UNITY_EDITOR
        private InputSettings.EditorInputBehaviorInPlayMode _savedEditorInput;
        private InputSettings.BackgroundBehavior _savedBackground;
#endif

        [UnitySetUp]
        public IEnumerator SetUp()
        {
#if UNITY_EDITOR
            _savedEditorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            _savedBackground = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#endif
            Time.timeScale = 1f;
            AsyncOperation load = SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);
            while (!load.isDone) yield return null;
            yield return null;

            _player = Object.FindFirstObjectByType<FirstPersonController>();
            Assert.That(_player, Is.Not.Null);
            _body = _player.GetComponentInChildren<FirstPersonBody>(true);
            _flashlight = _player.GetComponentInChildren<PlayerFlashlight>(true);
            Assert.That(_body, Is.Not.Null, "Player must carry a FirstPersonBody.");
            Assert.That(_flashlight, Is.Not.Null, "Player must carry a PlayerFlashlight.");

            _keyboard = InputSystem.AddDevice<Keyboard>();
            _keyboard.MakeCurrent();
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            _player.SetMovementLocked(false);
            _player.SetExternalPauseActive(false);

            // Let the arm rise and the animator settle.
            yield return new WaitForSeconds(0.6f);
        }

        [TearDown]
        public void TearDown()
        {
            if (_keyboard != null)
            {
                InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
                InputSystem.RemoveDevice(_keyboard);
                _keyboard = null;
            }
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode = _savedEditorInput;
            InputSystem.settings.backgroundBehavior = _savedBackground;
#endif
        }

        [UnityTest]
        public IEnumerator B01_BodyIsHumanoidHeadHiddenFromCameraButCastsShadow()
        {
            Assert.That(_body.Animator.avatar != null && _body.Animator.avatar.isHuman, Is.True);
            Assert.That(_body.RigReady, Is.True);
            int bodyCasting = 0;
            foreach (SkinnedMeshRenderer smr in _body.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                string n = smr.name.ToLowerInvariant();
                if (n.Contains("head") || n.Contains("eye") || n.Contains("teeth") || n.Contains("glasses"))
                {
                    Assert.That(smr.shadowCastingMode, Is.EqualTo(ShadowCastingMode.ShadowsOnly), smr.name + " must only cast a shadow.");
                }
                else if (n == "outfit" || n == "avatarbody")
                {
                    Assert.That(smr.shadowCastingMode, Is.EqualTo(ShadowCastingMode.On), smr.name + " must cast a shadow.");
                    bodyCasting++;
                }
            }
            Assert.That(bodyCasting, Is.EqualTo(2), "Suit and hands must both render and cast shadows.");
            Assert.That(Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).Length, Is.EqualTo(1), "No extra cameras may be added.");
            yield return null;
        }

        [UnityTest]
        public IEnumerator B02_FlashlightIsHeldByRightHandAndBeamLeavesTheLens()
        {
            Assert.That(_flashlight.transform.parent, Is.EqualTo(_body.RightHand), "Torch must be parented to the right-hand bone.");
            Assert.That(_body.HoldWeight, Is.GreaterThan(0.95f));
            // IK runs in LateUpdate; sample the finished pose.
            yield return new WaitForEndOfFrame();
            float gripError = Vector3.Distance(_flashlight.transform.position, _body.HoldTarget.position);
            Assert.That(gripError, Is.LessThan(0.03f), "Hand must reach the hold point.");
            Assert.That(Vector3.Angle(_flashlight.transform.forward, _body.HoldTarget.forward), Is.LessThan(5f));

            Light beam = _flashlight.Beam;
            Assert.That(beam.type, Is.EqualTo(LightType.Spot));
            Assert.That(beam.transform.IsChildOf(_flashlight.transform), Is.True);
            Assert.That(Vector3.Angle(beam.transform.forward, _flashlight.transform.forward), Is.LessThan(0.5f), "Beam must point along the torch.");
            Assert.That(beam.shadows, Is.Not.EqualTo(LightShadows.None));
            Assert.That(_flashlight.IsOn && beam.enabled && beam.intensity > 1f, Is.True, "Torch starts switched on.");
            yield return null;
        }

        [UnityTest]
        public IEnumerator B03_FKeyTogglesFlashlightWithFade()
        {
            Assert.That(_flashlight.IsOn, Is.True);
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.F));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            Assert.That(_flashlight.IsOn, Is.False, "F must switch the torch off.");
            yield return new WaitForSeconds(0.35f);
            Assert.That(_flashlight.CurrentIntensity, Is.LessThan(0.01f), "Beam must fade fully out.");

            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.F));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            Assert.That(_flashlight.IsOn, Is.True, "F again must switch it back on.");
            yield return new WaitForSeconds(0.35f);
            Assert.That(_flashlight.CurrentIntensity, Is.GreaterThan(1f));
        }

        [UnityTest]
        public IEnumerator B04_WalkAndRunDriveAnimatorWhileTorchStaysInHand()
        {
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.W));
            yield return new WaitForSeconds(0.6f);
            yield return new WaitForEndOfFrame();
            Assert.That(_body.Animator.GetCurrentAnimatorStateInfo(0).IsName("Walk"), Is.True, "Walking must play the walk state.");
            Assert.That(Vector3.Distance(_flashlight.transform.position, _body.HoldTarget.position), Is.LessThan(0.06f), "Torch must stay in hand while walking.");

            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.W, Key.LeftShift));
            yield return new WaitForSeconds(0.6f);
            yield return new WaitForEndOfFrame();
            Assert.That(_player.IsSprinting, Is.True);
            Assert.That(_body.Animator.GetCurrentAnimatorStateInfo(0).IsName("Run"), Is.True, "Sprinting must play the run state.");
            Assert.That(Vector3.Distance(_flashlight.transform.position, _body.HoldTarget.position), Is.LessThan(0.08f), "Torch must stay in hand while running.");

            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return new WaitForSeconds(0.5f);
            Assert.That(_body.Animator.GetCurrentAnimatorStateInfo(0).IsName("Idle"), Is.True, "Stopping returns to idle.");
        }

        [UnityTest]
        public IEnumerator B05_CrouchLowersViewAndBodySmoothlyAndStandsBackUp()
        {
            float standEye = _player.CameraPivot.localPosition.y;
            float standBody = _body.transform.localPosition.y;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.C));
            yield return null;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return null;
            float firstStep = _player.CameraPivot.localPosition.y;
            Assert.That(standEye - firstStep, Is.LessThan(0.3f), "Crouch must ease down, not snap.");
            yield return new WaitForSeconds(0.8f);
            Assert.That(_player.IsCrouching, Is.True);
            Assert.That(_player.CameraPivot.localPosition.y, Is.LessThan(standEye - 0.5f));
            Assert.That(_body.transform.localPosition.y, Is.LessThan(standBody - 0.1f));
            Assert.That(_body.Animator.GetCurrentAnimatorStateInfo(0).IsName("CrouchIdle"), Is.True);

            // The crouch pose must face forward, keep the shoulders near the camera, and keep the torch in hand.
            yield return new WaitForEndOfFrame();
            Animator anim = _body.Animator;
            Vector3 r = _player.transform.InverseTransformPoint(anim.GetBoneTransform(HumanBodyBones.RightUpperArm).position);
            Vector3 l = _player.transform.InverseTransformPoint(anim.GetBoneTransform(HumanBodyBones.LeftUpperArm).position);
            Vector3 shoulderLine = (r - l).normalized;
            Assert.That(Mathf.Abs(shoulderLine.z), Is.LessThan(0.35f), "Crouched torso must face the view, not turn sideways.");
            Vector3 eye = _player.CameraPivot.localPosition;
            Assert.That(Mathf.Abs((r.z + l.z) * 0.5f - eye.z), Is.LessThan(0.3f), "Shoulders must stay just behind the camera while crouched.");
            Assert.That(Vector3.Distance(_flashlight.transform.position, _body.HoldTarget.position), Is.LessThan(0.05f), "Torch must stay in hand while crouched.");

            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.C));
            yield return null;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return new WaitForSeconds(0.9f);
            Assert.That(_player.IsCrouching, Is.False);
            Assert.That(Mathf.Abs(_player.CameraPivot.localPosition.y - standEye), Is.LessThan(0.05f));
        }

        [UnityTest]
        public IEnumerator B08_LookingDownKeepsTorchAwayFromTheLens()
        {
            var pitchField = typeof(FirstPersonController).GetField("_pitch", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            Assert.That(pitchField, Is.Not.Null);
            pitchField.SetValue(_player, 75f);
            yield return new WaitForSeconds(0.5f);
            pitchField.SetValue(_player, 75f);
            yield return new WaitForEndOfFrame();

            Camera cam = _player.GetComponentInChildren<Camera>();
            Vector3 torchInView = cam.transform.InverseTransformPoint(_flashlight.transform.position);
            Assert.That(torchInView.magnitude, Is.GreaterThan(0.3f), "The hand must not fold up against the lens when looking down.");
            Assert.That(torchInView.z, Is.GreaterThan(0.15f), "The torch must stay in front of the camera.");
            Assert.That(Vector3.Angle(_flashlight.Beam.transform.forward, cam.transform.forward), Is.LessThan(25f), "The beam still follows the look direction.");
            pitchField.SetValue(_player, 0f);
        }

        [UnityTest]
        public IEnumerator B06_FinaleLanternPutsTorchAwayAndLowersArm()
        {
            Transform lantern = _player.transform.Find("Finale_HandLantern");
            Assert.That(lantern, Is.Not.Null);
            bool wasActive = lantern.gameObject.activeSelf;
            lantern.gameObject.SetActive(true);
            yield return new WaitForSeconds(0.6f);
            Assert.That(_flashlight.IsPutAway, Is.True);
            Assert.That(_flashlight.CurrentIntensity, Is.LessThan(0.01f));
            Assert.That(_body.HoldWeight, Is.LessThan(0.05f));

            lantern.gameObject.SetActive(wasActive);
            yield return new WaitForSeconds(0.6f);
            Assert.That(_flashlight.IsPutAway, Is.EqualTo(wasActive));
        }

        [UnityTest]
        public IEnumerator B07_StutterRecoversAndBatteryRecharges()
        {
            _flashlight.UseBattery = true;
            _flashlight.Recharge(1f);
            Assert.That(_flashlight.Battery01, Is.EqualTo(1f));
            _flashlight.Stutter(0.3f);
            yield return new WaitForSeconds(0.4f);
            Assert.That(_flashlight.IsOn, Is.True, "A stutter must not switch the torch off.");
            yield return new WaitForSeconds(0.2f);
            Assert.That(_flashlight.CurrentIntensity, Is.GreaterThan(1f), "Beam recovers after a stutter.");
            _flashlight.UseBattery = false;
        }
    }
}
