using System.Collections;
using System.Collections.Generic;
using EndlessHallway.Anomalies;
using EndlessHallway.Finale;
using EndlessHallway.Interaction;
using EndlessHallway.Player;
using EndlessHallway.Progression;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace EndlessHallway.Tests.PlayMode
{
    /// <summary>
    /// The elevator's exterior call button and interior cabin button, separately and together,
    /// all driving the one InteractableElevator controller.
    /// </summary>
    public class ElevatorButtonTests
    {
        private const string ScenePath = "Assets/_Project/Scenes/Hotel_MarrowPoint.unity";
        private const float Arrival = 0.6f;
        private const float Ride = 0.8f;
        private const float Door = 0.3f;
        private const float Obstruction = 0.5f;

        private InteractableElevator _elevator;
        private ElevatorButton _exteriorBox;
        private List<ElevatorButton> _interior;
        private FirstPersonController _player;
        private CharacterController _cc;

        private IEnumerator Setup()
        {
            Time.timeScale = 1f;
            AsyncOperation load = SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);
            while (!load.isDone) yield return null;
            yield return null;
            GameSession.Instance.DeleteSave();
            Object.FindFirstObjectByType<LoopManager>().StartNewGame(true);
            yield return null;

            InteractableElevator[] controllers = Object.FindObjectsByType<InteractableElevator>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Assert.AreEqual(1, controllers.Length, "Exactly one elevator controller.");
            _elevator = controllers[0];
            _elevator.SetTimingsForTesting(Arrival, Ride, Door, Obstruction);

            _interior = new List<ElevatorButton>();
            foreach (ElevatorButton b in Object.FindObjectsByType<ElevatorButton>(FindObjectsSortMode.None))
            {
                Assert.AreSame(_elevator, b.Elevator, $"{b.name} forwards to the one controller.");
                if (b.Kind == ElevatorButton.ButtonKind.ExteriorCall) _exteriorBox = b;
                else _interior.Add(b);
            }

            _player = Object.FindFirstObjectByType<FirstPersonController>();
            _cc = _player.GetComponent<CharacterController>();
        }

        private void Teleport(Vector3 position)
        {
            _cc.enabled = false;
            _player.transform.position = position;
            _cc.enabled = true;
        }

        private IEnumerator WaitForState(ElevatorState state, float timeout)
        {
            float t = 0f;
            while (_elevator.State != state && t < timeout)
            {
                t += Time.deltaTime;
                yield return null;
            }
            Assert.AreEqual(state, _elevator.State, $"Elevator should reach {state} within {timeout}s.");
        }

        private static IInteractable AimAt(Vector3 eye, Collider target)
        {
            Vector3 dir = target.bounds.center - eye;
            Assert.IsTrue(Physics.Raycast(eye, dir.normalized, out RaycastHit hit, 2.6f, ~0, QueryTriggerInteraction.Ignore),
                $"Ray from {eye} should hit something toward {target.name}.");
            return hit.collider.GetComponentInParent<IInteractable>();
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
            GameSession.Instance?.DeleteSave();
        }

        [UnityTest]
        public IEnumerator E01_OneControllerFourPanelsNoTriggers()
        {
            yield return Setup();
            Assert.IsNotNull(_exteriorBox, "Second lobby call box is an exterior call button.");
            Assert.AreEqual(2, _interior.Count, "Both cabin panels are interior buttons.");
            Assert.AreEqual(ElevatorState.Away, _elevator.State, "The cabin starts on another floor.");
            Assert.IsFalse(_elevator.IsOpen);

            foreach (Collider c in _elevator.transform.root.GetComponentsInChildren<Collider>(true))
            {
                Assert.IsFalse(c.isTrigger, $"{c.name} must not be a trigger.");
            }

            // Every panel is reachable through the existing PlayerInteraction raycast rules.
            Vector3 lobbyEye = new Vector3(-4.9f, 1.55f, -1.0f);
            Assert.AreSame(_elevator, AimAt(lobbyEye, _elevator.GetComponent<Collider>()), "Lobby: aim at the call panel.");
            Assert.AreSame(_exteriorBox, AimAt(lobbyEye, _exteriorBox.GetComponent<Collider>()), "Lobby: aim at the second call box.");
            Assert.AreEqual("Call Elevator", _elevator.PromptText);
            Assert.AreEqual("Call Elevator", ((IInteractable)_exteriorBox).PromptText);
        }

        [UnityTest]
        public IEnumerator E02_ExteriorCallBringsTheCabinAndOpensTheGate()
        {
            yield return Setup();
            Teleport(new Vector3(-4.6f, 0.1f, -1.0f));

            float start = Time.time;
            _elevator.Interact();
            Assert.AreEqual(ElevatorState.Arriving, _elevator.State);
            Assert.IsTrue(_elevator.IsMoving);
            Assert.IsFalse(_elevator.IsOpen, "The gate stays shut while the cabin travels.");

            yield return WaitForState(ElevatorState.Open, Arrival + Door + 2f);
            Assert.GreaterOrEqual(Time.time - start, Arrival, "Arrival takes the travel time.");
            Assert.IsTrue(_elevator.IsOpen);
            Assert.IsTrue(_elevator.IsCabinAtFloor);
            Assert.AreEqual("Close Elevator Gate", _elevator.PromptText);
            Assert.AreEqual("Press for Floor 2", ((IInteractable)_interior[0]).PromptText);
        }

        [UnityTest]
        public IEnumerator E03_RepeatedCallPressesWhileMovingAreIgnored()
        {
            yield return Setup();
            int changes = 0;
            _elevator.OnStateChanged += _ => changes++;

            Assert.IsTrue(_elevator.PressCallButton());
            for (int i = 0; i < 10; i++)
            {
                Assert.IsFalse(_elevator.PressCallButton(), "Call presses are ignored while arriving.");
                _exteriorBox.Interact();
                Assert.IsFalse(_elevator.PressCabinButton(), "The cabin button cannot be used while the cabin is away.");
                yield return null;
            }
            Assert.AreEqual(ElevatorState.Arriving, _elevator.State);
            Assert.AreEqual("The elevator is coming...", _elevator.PromptText);

            yield return WaitForState(ElevatorState.Open, Arrival + Door + 2f);
            // Away -> Arriving -> Closed -> Opening -> Open: exactly one arrival, no restarts.
            Assert.AreEqual(4, changes);
        }

        [UnityTest]
        public IEnumerator E04_InteriorButtonClosesRidesAndReopens()
        {
            yield return Setup();
            _elevator.PressCallButton();
            yield return WaitForState(ElevatorState.Open, Arrival + Door + 2f);

            Teleport(new Vector3(-7.4f, 0.1f, -1.0f));
            yield return null;
            Assert.IsFalse(_elevator.IsDoorwayObstructed(), "Standing inside the cabin is clear of the gate.");

            // Use the button through the interaction system from inside the cabin.
            Vector3 cabinEye = new Vector3(-7.0f, 1.55f, -1.0f);
            ElevatorButton south = _interior.Find(b => b.name == "CabinControlPanel");
            Assert.IsNotNull(south);
            IInteractable aimed = AimAt(cabinEye, south.GetComponent<Collider>());
            Assert.AreSame(south, aimed, "Inside: aim at the cabin control panel.");
            aimed.Interact();

            Assert.AreEqual(ElevatorState.Closing, _elevator.State);
            Assert.IsFalse(_elevator.IsOpen, "The gate closes before the ride.");
            yield return WaitForState(ElevatorState.Riding, Door + 1f);
            Assert.IsTrue(_elevator.IsMoving);

            // Every button is locked mid-ride.
            Assert.IsFalse(_elevator.PressCabinButton());
            Assert.IsFalse(_elevator.PressCallButton());
            foreach (ElevatorButton b in _interior) b.Interact();
            _exteriorBox.Interact();
            Assert.AreEqual(ElevatorState.Riding, _elevator.State);
            Assert.AreEqual("The cabin is moving...", ((IInteractable)south).PromptText);

            yield return WaitForState(ElevatorState.Open, Ride + Door + 2f);
            Assert.AreEqual(1, _elevator.CompletedRides);
            Assert.IsTrue(_elevator.IsOpen, "The gate opens at the destination.");

            // Walk out of the cabin into the lobby.
            for (int i = 0; i < 30; i++)
            {
                _cc.Move(new Vector3(0.08f, -0.05f, 0f));
                yield return null;
            }
            Assert.Greater(_player.transform.position.x, -5.6f, "The player can leave the cabin after the ride.");
        }

        [UnityTest]
        public IEnumerator E05_ExteriorAndInteriorTogether()
        {
            yield return Setup();

            // Call from the lobby with the second call box, ride with the north panel, close from outside.
            _exteriorBox.Interact();
            yield return WaitForState(ElevatorState.Open, Arrival + Door + 2f);

            ElevatorButton north = _interior.Find(b => b.name == "CabinControlHousing");
            Assert.IsNotNull(north);
            Teleport(new Vector3(-7.4f, 0.1f, -1.0f));
            yield return null;
            north.Interact();
            Assert.IsFalse(_elevator.PressCallButton(), "The lobby call cannot interrupt a closing gate.");
            yield return WaitForState(ElevatorState.Riding, Door + 1f);
            yield return WaitForState(ElevatorState.Open, Ride + Door + 2f);

            Teleport(new Vector3(-4.6f, 0.1f, -1.0f));
            yield return null;
            Assert.IsTrue(_elevator.PressCallButton(), "From outside, the call button closes an open gate.");
            yield return WaitForState(ElevatorState.Closed, Door + 1f);
            Assert.IsTrue(_elevator.IsCabinAtFloor);

            // The cabin is still here, so the next call opens immediately without travel.
            Assert.IsTrue(_elevator.PressCallButton());
            Assert.AreEqual(ElevatorState.Opening, _elevator.State);
            yield return WaitForState(ElevatorState.Open, Door + 1f);
            Assert.AreEqual(1, _elevator.CompletedRides);
        }

        [UnityTest]
        public IEnumerator E06_GateNeverClosesOnThePlayer()
        {
            yield return Setup();
            _elevator.PressCallButton();
            yield return WaitForState(ElevatorState.Open, Arrival + Door + 2f);

            Teleport(new Vector3(-6.04f, 0.1f, -1.0f));
            yield return null;
            Assert.IsTrue(_elevator.IsDoorwayObstructed(), "Player standing in the doorway is detected.");

            Assert.IsTrue(_elevator.PressCabinButton());
            yield return null;
            Assert.IsTrue(_elevator.IsOpen, "The gate does not close on a player in the doorway.");
            Assert.AreEqual("Gate obstructed - step inside", ((IInteractable)_interior[0]).PromptText);
            yield return WaitForState(ElevatorState.Open, Obstruction + 1f);
            Assert.AreEqual(0, _elevator.CompletedRides, "No ride when the doorway stayed blocked.");

            // Step inside during a second attempt: the gate closes once the doorway is clear.
            Assert.IsTrue(_elevator.PressCabinButton());
            yield return null;
            Teleport(new Vector3(-7.4f, 0.1f, -1.0f));
            yield return WaitForState(ElevatorState.Riding, Obstruction + Door + 1f);
            yield return WaitForState(ElevatorState.Open, Ride + Door + 2f);
            Assert.AreEqual(1, _elevator.CompletedRides);
        }

        [UnityTest]
        public IEnumerator E07_AnomalySnapCancelsASequenceSafely()
        {
            yield return Setup();
            _elevator.PressCallButton();
            yield return null;
            Assert.IsTrue(_elevator.IsBusy);

            _elevator.SetOpenState(true, true);
            Assert.IsFalse(_elevator.IsBusy, "Anomaly snap cancels the running sequence.");
            Assert.AreEqual(ElevatorState.Open, _elevator.State);
            yield return new WaitForSeconds(Arrival + Door + 0.3f);
            Assert.AreEqual(ElevatorState.Open, _elevator.State, "The cancelled arrival does not resume.");

            _elevator.SetOpenState(false, true);
            Assert.AreEqual(ElevatorState.Closed, _elevator.State);
            Assert.IsTrue(_elevator.PressCallButton(), "Buttons work again after an anomaly restore.");
            yield return WaitForState(ElevatorState.Open, Door + 1f);
        }

        [UnityTest]
        public IEnumerator E09_GateFoldsOpenAndTheShaftShowsWhileTheCabinIsAway()
        {
            yield return Setup();
            ElevatorMotionEffects fx = Object.FindFirstObjectByType<ElevatorMotionEffects>();
            Assert.IsNotNull(fx, "Elevator motion effects are installed.");
            yield return null;
            Assert.IsTrue(fx.IsAwayShaftVisible, "With the cabin away, the empty shaft is behind the gate.");
            Assert.AreEqual(-65f, fx.NeedleAngle, 0.5f, "The dial points at a far floor.");

            Transform leftLeaf = GameObject.Find("--- ELEVATOR ---/VintageSovietElevator/GateDoor_Left").transform;
            float closedWidth = Mathf.Abs(leftLeaf.localScale.z);

            _elevator.PressCallButton();
            float halfway = 0f;
            while (_elevator.State == ElevatorState.Arriving)
            {
                if (_elevator.JourneyProgress01 > 0.3f && _elevator.JourneyProgress01 < 0.6f) halfway = fx.NeedleAngle;
                yield return null;
            }
            Assert.Greater(halfway, -65f, "The needle sweeps toward Floor 2 as the cabin comes down.");
            Assert.Less(halfway, 0f);

            // Mid-fold: the leaf is narrower than closed but not yet folded.
            float t = 0f;
            while (_elevator.GateOpen01 < 0.5f && t < 2f) { t += Time.deltaTime; yield return null; }
            float midWidth = Mathf.Abs(leftLeaf.localScale.z);
            Assert.Less(midWidth, closedWidth - 0.05f, "The gate leaf concertinas while opening.");

            yield return WaitForState(ElevatorState.Open, Door + 2f);
            yield return null;
            Assert.AreEqual(0.13f, Mathf.Abs(leftLeaf.localScale.z), 0.01f, "Fully open, the leaf is folded to its stack width.");
            Assert.IsFalse(fx.IsShaftVisible, "The cabin is here: no shaft drawn.");
            Assert.AreEqual(0f, fx.NeedleAngle, 0.5f, "The dial reads Floor 2.");

            // The doorway is genuinely clear: a ray through it reaches the cabin.
            Vector3 eye = new Vector3(-4.8f, 1.0f, -1.0f);
            Assert.IsTrue(Physics.Raycast(eye, Vector3.left, out RaycastHit hit, 5f, ~0, QueryTriggerInteraction.Ignore));
            Assert.Less(hit.point.x, -8f, $"Ray should reach the cabin's back wall, hit {hit.collider.name}.");
        }

        [UnityTest]
        public IEnumerator E10_TheShaftScrollsAndTheCameraRumblesDuringARide()
        {
            yield return Setup();
            ElevatorMotionEffects fx = Object.FindFirstObjectByType<ElevatorMotionEffects>();
            EndlessHallway.Lighting.CameraHorrorController cameraFx = Object.FindFirstObjectByType<EndlessHallway.Lighting.CameraHorrorController>();
            Assert.IsNotNull(cameraFx);
            _elevator.SetTimingsForTesting(Arrival, 2.5f, Door, Obstruction);

            _elevator.PressCallButton();
            yield return WaitForState(ElevatorState.Open, Arrival + Door + 2f);
            Teleport(new Vector3(-7.4f, 0.1f, -1.0f));
            yield return null;
            _elevator.PressCabinButton();
            yield return WaitForState(ElevatorState.Riding, Door + 1f);

            while (_elevator.JourneyProgress01 < 0.3f) yield return null;
            Assert.IsTrue(fx.IsRideShaftVisible, "The shaft passes the gate during the ride.");
            Assert.IsTrue(fx.IsShakingCamera);
            Assert.Greater(cameraFx.ExternalShakeMeters, 0f, "The camera rumbles while the player rides.");

            float[] y0 = new float[3];
            for (int i = 0; i < 3; i++) y0[i] = fx.BeamForTesting(i).localPosition.y;
            for (int f = 0; f < 10; f++) yield return null;
            bool moved = false;
            for (int i = 0; i < 3; i++) moved |= Mathf.Abs(fx.BeamForTesting(i).localPosition.y - y0[i]) > 0.01f;
            Assert.IsTrue(moved, "The shaft beams scroll past.");

            // The shaft is outside the gate, so the cabin panel stays usable target-wise.
            ElevatorButton south = _interior.Find(b => b.name == "CabinControlPanel");
            Assert.AreSame(south, AimAt(new Vector3(-7.0f, 1.55f, -1.0f), south.GetComponent<Collider>()));

            yield return WaitForState(ElevatorState.Open, 2.5f + Door + 2f);
            yield return null;
            Assert.IsFalse(fx.IsShaftVisible, "Arrived: the landing is back.");
            Assert.AreEqual(0f, cameraFx.ExternalShakeMeters, "The rumble stops on arrival.");

            foreach (Collider c in fx.GetComponentsInChildren<Collider>(true))
            {
                if (c.transform.IsChildOf(fx.transform) && c.transform.parent != null && c.transform.parent.name.StartsWith("ElevatorMotionFX"))
                {
                    Assert.IsFalse(c.enabled, $"Cosmetic {c.name} must not collide.");
                }
            }
        }

        [UnityTest]
        public IEnumerator E08_StaircaseStillDrivesTheLoopAndFinale()
        {
            yield return Setup();
            LoopManager loop = Object.FindFirstObjectByType<LoopManager>();
            FinaleStaircase stairs = Object.FindFirstObjectByType<FinaleStaircase>();
            Assert.IsNotNull(stairs, "The finale staircase controller is untouched.");
            Assert.AreEqual(16, stairs.TotalSteps);
            Assert.IsFalse(stairs.IsAtticUnlocked, "The attic stays sealed until the final loop.");

            // No trigger colliders anywhere on or around the staircase.
            foreach (Collider c in Object.FindObjectsByType<Collider>(FindObjectsSortMode.None))
            {
                if (c.isTrigger && c.bounds.center.z > 55f)
                {
                    Assert.Fail($"Unexpected trigger collider near the stairs: {c.name}");
                }
            }

            // Walking to the foot of the stairs before the attic opens does not start the climb.
            Teleport(new Vector3(0f, 0.1f, 62.5f));
            for (int i = 0; i < 10; i++) yield return null;
            Assert.IsFalse(stairs.IsClimbActive, "No climb while the attic is sealed.");
            Assert.IsNotNull(loop);
        }
    }
}
