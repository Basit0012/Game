using System.Collections;
using EndlessHallway.Anomalies;
using EndlessHallway.Cinematics;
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
    /// The elevator is the way forward; the staircase is scenery. Covers: stairs no longer decide or
    /// teleport, early rides, consecutive journeys without respawning, the Go Back plaque, the attic
    /// by elevator, one decision per journey, and save/Continue without duplicate players.
    /// </summary>
    public class ElevatorLoopFlowTests
    {
        private const string ScenePath = "Assets/_Project/Scenes/Hotel_MarrowPoint.unity";
        private static readonly Vector3 LobbyStart = new Vector3(0f, 0.05f, -11.5f);
        private static readonly Vector3 CabinSpot = new Vector3(-7.0f, 0.05f, -1.0f);

        private LoopManager _loop;
        private InteractableElevator _elevator;
        private ElevatorLoopTransit _transit;
        private FinaleManager _finale;
        private FirstPersonController _player;
        private CharacterController _cc;

        private IEnumerator Setup()
        {
            Time.timeScale = 1f;
            AsyncOperation load = SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);
            while (!load.isDone) yield return null;
            yield return null;
            Bind();
            GameSession.Instance.DeleteSave();
            _loop.StartNewGame(true);
            yield return null;
        }

        private void Bind()
        {
            _loop = Object.FindFirstObjectByType<LoopManager>();
            _elevator = Object.FindFirstObjectByType<InteractableElevator>();
            _elevator.SetTimingsForTesting(0.4f, 0.6f, 0.25f, 0.5f);
            _transit = Object.FindFirstObjectByType<ElevatorLoopTransit>();
            _finale = Object.FindFirstObjectByType<FinaleManager>();
            _player = Object.FindFirstObjectByType<FirstPersonController>();
            _cc = _player.GetComponent<CharacterController>();
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
            GameSession.Instance?.DeleteSave();
        }

        private void Place(Vector3 p)
        {
            _cc.enabled = false;
            _player.transform.position = p;
            _cc.enabled = true;
        }

        /// <summary>Moves in short steps so LoopManager tracks it as walking, not a teleport.</summary>
        private IEnumerator WalkTo(Vector3 target)
        {
            for (int guard = 0; guard < 200; guard++)
            {
                Vector3 p = _player.transform.position;
                Vector3 d = target - p;
                if (d.magnitude < 0.05f) break;
                Place(p + Vector3.ClampMagnitude(d, 2f));
                yield return null;
            }
            yield return null;
        }

        private IEnumerator WalkTheHallway()
        {
            yield return WaitFor(() => _loop.IsExploring && !_loop.IsDecisionCoolingDown, 8f, "Loop ready to explore.");
            yield return WalkTo(new Vector3(0f, 0.05f, 2.5f));
            yield return WalkTo(new Vector3(0f, 0.05f, 30f));
            for (int i = 0; i < 5 && !_loop.HasReachedObservationCheckpoint; i++) yield return null;
            Assert.IsTrue(_loop.HasReachedObservationCheckpoint, "Walking the hallway records the observation.");
            yield return WalkTo(new Vector3(0f, 0.05f, 2.5f));
            yield return WalkTo(new Vector3(-3f, 0.05f, -1f));
        }

        private IEnumerator WaitFor(System.Func<bool> condition, float timeout, string what)
        {
            float t = 0f;
            while (!condition() && t < timeout)
            {
                t += Time.deltaTime;
                yield return null;
            }
            Assert.IsTrue(condition(), what);
        }

        /// <summary>Calls the cabin if needed, steps in, presses the cabin button, waits for the gate to open again.</summary>
        private IEnumerator Ride()
        {
            if (_elevator.State == ElevatorState.Away)
            {
                Assert.IsTrue(_elevator.PressCallButton());
            }
            yield return WaitFor(() => _elevator.State == ElevatorState.Open, 6f, "Cabin open at the lobby.");
            Place(CabinSpot);
            yield return null;
            Assert.IsTrue(_elevator.PressCabinButton(), "Cabin button starts the ride.");
            yield return WaitFor(() => _elevator.State == ElevatorState.Riding, 4f, "Ride started.");
            yield return WaitFor(() => _elevator.State == ElevatorState.Open, 6f, "Ride finished and gate opened.");
        }

        [UnityTest]
        public IEnumerator L01_StairsNoLongerDecideTeleportOrClimb()
        {
            yield return Setup();
            Assert.IsNull(GameObject.Find("DecisionPlaque_GoOn"), "No decision plaque at the stairs.");
            foreach (LoopDecisionInteractable d in Object.FindObjectsByType<LoopDecisionInteractable>(FindObjectsSortMode.None))
            {
                Assert.Less(d.transform.position.z, 55f, $"{d.name} is not in the stair area.");
            }
            foreach (Collider c in Object.FindObjectsByType<Collider>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                Assert.IsFalse(c.isTrigger && c.bounds.center.z > 55f, $"Trigger near the stairs: {c.name}");
            }
            Assert.IsFalse(_loop.UsesWalkingDecisionLines);

            yield return WalkTo(new Vector3(0f, 0.05f, 2.5f));
            yield return WalkTo(new Vector3(0f, 0.05f, 30f));
            yield return WalkTo(new Vector3(0f, 0.05f, 63f));
            for (int i = 0; i < 10; i++) yield return null;
            Assert.AreEqual(1, _loop.CurrentLoop, "Reaching the stairs is not a decision.");
            Assert.Greater(_player.transform.position.z, 60f, "The player is not sent back to the lobby.");

            yield return WalkTo(new Vector3(0f, 0.05f, 0.5f));
            for (int i = 0; i < 10; i++) yield return null;
            Assert.AreEqual(1, _loop.CurrentLoop, "Walking back past the corridor start is not a decision either.");
            Assert.Less(Vector3.Distance(_player.transform.position, new Vector3(0f, 0.05f, 0.5f)), 0.6f, "No teleport.");
        }

        [UnityTest]
        public IEnumerator L02_RidingBeforeWalkingTheHallwayDecidesNothing()
        {
            yield return Setup();
            yield return Ride();
            Assert.AreEqual(ElevatorTransitOutcome.NotObserved, _transit.LastOutcome);
            Assert.AreEqual(1, _loop.CurrentLoop);
            Assert.Greater(Vector3.Distance(_player.transform.position, LobbyStart), 5f, "Still in the cabin, not respawned.");
        }

        [UnityTest]
        public IEnumerator L03_ConsecutiveJourneysAdvanceWithoutRespawningAndDecideOncePerRide()
        {
            yield return Setup();
            int decisions = 0;
            _loop.OnDecisionEvaluated += (d, ok, n) => decisions++;

            for (int ride = 0; ride < 3; ride++)
            {
                yield return WalkTheHallway();
                bool hadAnomaly = Object.FindFirstObjectByType<AnomalyManager>().HasActiveAnomaly;
                int loopBefore = _loop.CurrentLoop;
                int journeysBefore = _transit.HandledJourneys;
                int decisionsBefore = decisions;

                yield return Ride();
                for (int i = 0; i < 20; i++) yield return null;

                Assert.AreEqual(journeysBefore + 1, _transit.HandledJourneys, "Exactly one handled journey per ride.");
                Assert.AreEqual(decisionsBefore + 1, decisions, "Exactly one decision per ride.");
                if (hadAnomaly)
                {
                    Assert.AreEqual(ElevatorTransitOutcome.FailedLoop, _transit.LastOutcome);
                    Assert.AreEqual(1, _loop.CurrentLoop);
                }
                else
                {
                    Assert.AreEqual(ElevatorTransitOutcome.AdvancedLoop, _transit.LastOutcome);
                    Assert.AreEqual(loopBefore + 1, _loop.CurrentLoop);
                }
                Assert.Less(Vector3.Distance(_player.transform.position, CabinSpot), 1.0f,
                    "The player arrives where the cabin is, never back at the lobby start.");
                Assert.AreEqual(1, Object.FindObjectsByType<FirstPersonController>(FindObjectsSortMode.None).Length, "One player.");
            }
        }

        [UnityTest]
        public IEnumerator L04_GoBackPlaqueKeepsThePlayerWhereTheyStand()
        {
            yield return Setup();
            yield return WalkTo(new Vector3(0f, 0.05f, 2.5f));
            yield return WalkTo(new Vector3(1.8f, 0.05f, 1.9f));
            Vector3 before = _player.transform.position;
            var plaque = GameObject.Find("DecisionPlaque_GoBack").GetComponent<LoopDecisionInteractable>();
            ((IInteractable)plaque).Interact();
            yield return null;
            Assert.AreEqual(1, _loop.TotalFailures, "Loop 1 has no anomaly, so Go Back was wrong.");
            Assert.Less(Vector3.Distance(_player.transform.position, before), 0.3f, "A wrong decision does not teleport the player.");
        }

        [UnityTest]
        public IEnumerator L05_AfterLoopEightTheElevatorDeliversToTheAttic()
        {
            yield return Setup();
            _loop.BeginLoop(LoopManager.MaxLoops, true, null, false);
            yield return null;
            yield return WalkTheHallway();
            yield return Ride();
            for (int i = 0; i < 10; i++) yield return null;

            Assert.AreEqual(ElevatorTransitOutcome.AdvancedLoop, _transit.LastOutcome, "Loop 8 cleared by the ride.");
            Assert.IsTrue(_loop.IsAtticSequenceReady);
            Assert.AreEqual(FinaleStage.AtticUnlocked, _finale.CurrentStage);
            Assert.IsTrue(_transit.IsAtticRoute);
            Assert.AreEqual("Press for the Attic", _elevator.InteriorPrompt);
            var door = Object.FindFirstObjectByType<AtticDoor>();
            if (door != null) Assert.IsFalse(door.IsOpen, "The stairs still end at a shut attic door.");

            yield return WalkTo(new Vector3(0f, 0.05f, 63f));
            for (int i = 0; i < 10; i++) yield return null;
            Assert.AreEqual(FinaleStage.AtticUnlocked, _finale.CurrentStage, "The stairs do not start the finale.");

            yield return WalkTo(new Vector3(-3f, 0.05f, -1f));
            yield return Ride();
            yield return WaitFor(() => _transit.LastOutcome == ElevatorTransitOutcome.DeliveredToAttic, 3f, "The lift delivers to the attic stairs.");
            Assert.Less(Vector3.Distance(_player.transform.position, _transit.AtticArrivalPosition), 0.6f, "Arrives on the attic stairs.");
            Assert.AreEqual(FinaleStage.AtticUnlocked, _finale.CurrentStage, "The attic part starts only once the player walks through the door.");
            Assert.IsTrue(_finale.IsAtticDoorRevealStarted);

            // The door creaks open in front of the player instead of the player appearing inside.
            Assert.IsNotNull(door);
            yield return WaitFor(() => door.IsOpen && !door.IsRevealing, 8f, "The attic door finishes its opening animation.");
            Assert.Greater(Mathf.Abs(door.CurrentAngle), door.OpenAngle - 2f, "The door swung fully open.");

            yield return WalkTo(new Vector3(0f, 3.7f, 71f));
            yield return WaitFor(() => _finale.CurrentStage == FinaleStage.AtticEntered, 3f, "Walking through the door enters the attic.");
            Assert.Greater(_player.transform.position.y, 3.3f, "Standing on the attic floor.");
        }

        [UnityTest]
        public IEnumerator L06_SaveAndContinueRestoreTheElevatorProgressWithOnePlayer()
        {
            yield return Setup();
            yield return WalkTheHallway();
            yield return Ride();
            Assert.AreEqual(2, _loop.CurrentLoop);
            Assert.AreEqual(2, GameSession.Instance.Saves.Load().loop, "Reaching Loop 2 by elevator writes the checkpoint.");

            AsyncOperation load = SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);
            while (!load.isDone) yield return null;
            yield return null;
            Bind();
            Object.FindFirstObjectByType<MainMenuController>().ContinueOrEnterLobby();
            yield return null;
            if (MainMenuController.IsAnyMenuOpen) Object.FindFirstObjectByType<MainMenuController>().ContinueOrEnterLobby();
            yield return null;

            Assert.AreEqual(2, _loop.CurrentLoop, "Continue restores the loop reached by elevator.");
            Assert.AreEqual(1, Object.FindObjectsByType<FirstPersonController>(FindObjectsSortMode.None).Length, "No duplicate player.");
            Assert.AreEqual(1, Object.FindObjectsByType<GameSession>(FindObjectsSortMode.None).Length, "One session.");
            Assert.AreEqual(1, Object.FindObjectsByType<ElevatorLoopTransit>(FindObjectsSortMode.None).Length, "One transit.");
            Assert.Less(Vector3.Distance(_player.transform.position, LobbyStart), 0.6f, "A checkpoint restore starts at the lobby.");

            yield return WalkTheHallway();
            bool hadAnomaly = Object.FindFirstObjectByType<AnomalyManager>().HasActiveAnomaly;
            yield return Ride();
            Assert.AreEqual(hadAnomaly ? 1 : 3, _loop.CurrentLoop, "The elevator keeps working after Continue.");
        }

        [UnityTest]
        public IEnumerator L07_AWrongRideSaysWhatChangedAndTheOpenGateAnomalyIsNeverRolled()
        {
            yield return Setup();
            Assert.IsTrue(AnomalyManager.IsRetiredFromRandomSelection(AnomalyId.Anomaly04_ElevatorOpen),
                "An open elevator gate is normal now, so it cannot be a random anomaly.");

            _loop.BeginLoop(2, false, AnomalyId.Anomaly03_WrongPainting, false);
            yield return null;
            yield return WalkTheHallway();
            yield return Ride();
            Assert.AreEqual(ElevatorTransitOutcome.FailedLoop, _transit.LastOutcome);
            StringAssert.Contains("painting", _loop.LastMissHint, "The player is told what they missed.");
            StringAssert.Contains("Go Back plaque", _loop.LastMissHint, "...and what to do next time.");

            Assert.AreEqual("Nothing had changed. When the hallway is exactly the same, take the lift up.",
                LoopManager.BuildMissHint(LoopDecision.GoBack, AnomalyId.None));
        }
    }
}
