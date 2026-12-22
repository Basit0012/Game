using System;
using EndlessHallway.Anomalies;
using EndlessHallway.Finale;
using EndlessHallway.Player;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EndlessHallway.Interaction
{
    /// <summary>What one elevator journey did for the game.</summary>
    public enum ElevatorTransitOutcome
    {
        None = 0,
        AdvancedLoop = 1,      // Go On submitted and correct: next loop, same lobby, new floor number
        FailedLoop = 2,        // Go On submitted but something had changed: reset to Loop 1 around the player
        NotObserved = 3,       // Rode before walking the hallway: no decision
        DeliveredToAttic = 4,  // Loop 8 cleared: arrived at the attic landing
        PlayerNotInCabin = 5,  // Cabin rode empty
        Ignored = 6            // Loop busy / finale in another stage
    }

    /// <summary>
    /// Makes the lobby elevator the only way forward (the staircase is scenery):
    /// - a ride after walking the hallway submits Go On to LoopManager (the player is never teleported;
    ///   the hotel changes while the shaft hides the lobby, and the gate opens on the next floor);
    /// - after Loop 8 the ride delivers the player to a fixed attic arrival point and starts the finale;
    /// - each journey is handled exactly once, near its end.
    /// Uses the existing call/ride buttons; adds no buttons. Installed on the scene's elevator.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ElevatorLoopTransit : MonoBehaviour
    {
        [SerializeField] private InteractableElevator elevator;
        [SerializeField] private ElevatorMotionEffects motionEffects;
        [SerializeField] private LoopManager loopManager;
        [SerializeField] private FinaleManager finaleManager;
        [SerializeField] private FinaleUI finaleUI;
        [SerializeField] private Transform playerRoot;

        [Header("Journey timing")]
        [Tooltip("Fraction of the ride at which the decision is made (the passing shaft still hides the lobby).")]
        [SerializeField, Range(0.3f, 0.98f)] private float decisionAtProgress = 0.85f;

        [Header("Attic destination")]
        [Tooltip("On the attic stairs, below the shut attic door, so the player watches it open.")]
        [SerializeField] private Vector3 atticArrivalPosition = new Vector3(0f, 1.9f, 65.35f);
        [SerializeField] private Vector3 atticArrivalEuler = new Vector3(0f, 0f, 0f);
        [SerializeField, Min(0.05f)] private float atticFadeSeconds = 0.45f;

        [Header("Failure staging")]
        [Tooltip("Where the Observer stands if the ride's Go On was wrong: in the lobby, facing the gate.")]
        [SerializeField] private Vector3 failureObserverPosition = new Vector3(-2.4f, 0.05f, -1.0f);

        private bool _journeyActive;
        private bool _journeyHandled;
        private bool _fadingToAttic;
        private float _fadeTimer;

        public ElevatorTransitOutcome LastOutcome { get; private set; } = ElevatorTransitOutcome.None;
        public int HandledJourneys { get; private set; }
        public int LoopsAdvancedByElevator { get; private set; }
        public Vector3 AtticArrivalPosition => atticArrivalPosition;
        public event Action<ElevatorTransitOutcome> OnJourneyHandled;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void InstallForFirstScene()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            SceneManager.sceneLoaded += HandleSceneLoaded;
            EnsureForScene();
        }

        private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode) => EnsureForScene();

        /// <summary>Adds the transit to the scene's elevator when the hotel has a LoopManager.</summary>
        public static ElevatorLoopTransit EnsureForScene()
        {
            ElevatorLoopTransit existing = FindFirstObjectByType<ElevatorLoopTransit>();
            if (existing != null) return existing;
            InteractableElevator el = FindFirstObjectByType<InteractableElevator>();
            if (el == null || FindFirstObjectByType<LoopManager>() == null) return null;
            return el.gameObject.AddComponent<ElevatorLoopTransit>();
        }

        private void Awake()
        {
            Bind();
        }

        private void OnEnable()
        {
            Bind();
            if (elevator != null) elevator.OnStateChanged += HandleStateChanged;
        }

        private void OnDisable()
        {
            if (elevator != null) elevator.OnStateChanged -= HandleStateChanged;
        }

        private void Bind()
        {
            if (elevator == null) elevator = GetComponent<InteractableElevator>();
            if (elevator == null) elevator = FindFirstObjectByType<InteractableElevator>();
            if (motionEffects == null) motionEffects = FindFirstObjectByType<ElevatorMotionEffects>();
            if (loopManager == null) loopManager = FindFirstObjectByType<LoopManager>();
            if (finaleManager == null) finaleManager = FindFirstObjectByType<FinaleManager>();
            if (finaleUI == null) finaleUI = FindFirstObjectByType<FinaleUI>();
            if (playerRoot == null)
            {
                FirstPersonController fpc = FindFirstObjectByType<FirstPersonController>();
                if (fpc != null) playerRoot = fpc.transform;
            }
        }

        /// <summary>True when the next ride should go to the attic rather than the next floor.</summary>
        public bool IsAtticRoute => finaleManager != null && finaleManager.CurrentStage == FinaleStage.AtticUnlocked;

        private void Update()
        {
            if (elevator != null)
            {
                elevator.DestinationLabel = IsAtticRoute
                    ? "the Attic"
                    : "Floor " + Mathf.Min(LoopManager.MaxLoops, (loopManager != null ? loopManager.CurrentLoop : 1) + 1);
            }

            if (_journeyActive && !_journeyHandled && elevator != null && elevator.State == ElevatorState.Riding)
            {
                float p = elevator.JourneyProgress01;
                if (IsAtticRoute && PlayerInCabin() && !_fadingToAttic && p >= decisionAtProgress - 0.12f)
                {
                    _fadingToAttic = true;
                    finaleUI?.FadeToBlack(atticFadeSeconds);
                }
                if (p >= decisionAtProgress)
                {
                    HandleJourney();
                }
            }
        }

        private void HandleStateChanged(ElevatorState state)
        {
            if (state == ElevatorState.Riding)
            {
                _journeyActive = true;
                _journeyHandled = false;
                _fadingToAttic = false;
            }
            else if (_journeyActive && state != ElevatorState.Closing)
            {
                // A ride that ends before the decision point (tests with tiny timings) is still handled once.
                if (!_journeyHandled && state == ElevatorState.Opening) HandleJourney();
                _journeyActive = false;
            }
        }

        private bool PlayerInCabin()
        {
            return motionEffects != null ? motionEffects.IsPlayerInCabin : playerRoot != null;
        }

        /// <summary>Runs this journey's outcome. Guarded so one ride can never fire twice.</summary>
        private void HandleJourney()
        {
            if (_journeyHandled) return;
            _journeyHandled = true;
            HandledJourneys++;

            ElevatorTransitOutcome outcome = ResolveJourney();
            LastOutcome = outcome;
            Debug.Log($"[Elevator] Journey {HandledJourneys} outcome={outcome} loop={(loopManager != null ? loopManager.CurrentLoop : 0)}");
            OnJourneyHandled?.Invoke(outcome);
        }

        private ElevatorTransitOutcome ResolveJourney()
        {
            if (!PlayerInCabin())
            {
                if (_fadingToAttic) finaleUI?.FadeFromBlack(0.3f);
                return ElevatorTransitOutcome.PlayerNotInCabin;
            }

            if (IsAtticRoute)
            {
                return DeliverToAttic() ? ElevatorTransitOutcome.DeliveredToAttic : ElevatorTransitOutcome.Ignored;
            }

            if (loopManager == null || !loopManager.IsExploring)
            {
                return ElevatorTransitOutcome.Ignored;
            }

            if (!loopManager.HasReachedObservationCheckpoint)
            {
                Toast("The brass counter doesn't move. You haven't walked the hallway yet.", 4f);
                return ElevatorTransitOutcome.NotObserved;
            }

            Vector3 facing = elevator != null ? elevator.transform.position - failureObserverPosition : Vector3.left;
            facing.y = 0f;
            loopManager.SetFailureObserverAnchor(failureObserverPosition, facing);
            int failuresBefore = loopManager.TotalFailures;
            bool correct = loopManager.SubmitDecision(LoopDecision.GoOn, false);
            loopManager.ClearFailureObserverAnchor();
            if (correct)
            {
                LoopsAdvancedByElevator++;
                return ElevatorTransitOutcome.AdvancedLoop;
            }
            return loopManager.TotalFailures > failuresBefore ? ElevatorTransitOutcome.FailedLoop : ElevatorTransitOutcome.Ignored;
        }

        private bool DeliverToAttic()
        {
            if (playerRoot == null || finaleManager == null) return false;

            CharacterController cc = playerRoot.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            playerRoot.SetPositionAndRotation(atticArrivalPosition, Quaternion.Euler(atticArrivalEuler));
            if (cc != null) cc.enabled = true;
            Physics.SyncTransforms();

            bool accepted = finaleManager.ArriveBelowAtticByElevator();
            finaleUI?.FadeFromBlack(1.1f);
            return accepted;
        }

        private void Toast(string message, float seconds)
        {
            PlayerInteraction interaction = FindFirstObjectByType<PlayerInteraction>();
            interaction?.ShowToast(message, seconds);
        }

        /// <summary>Test hook: the decision point (0-1 of the ride).</summary>
        public void SetDecisionProgressForTesting(float progress) => decisionAtProgress = Mathf.Clamp(progress, 0.05f, 0.98f);
    }
}
