using System;
using UnityEngine;
using EndlessHallway.Audio;
using EndlessHallway.Director;
using EndlessHallway.Interaction;
using EndlessHallway.Lighting;
using EndlessHallway.Observer;

namespace EndlessHallway.Anomalies
{
    /// <summary>
    /// Governs the 8-loop Marrow Point Hotel progression, player decision evaluation (GO ON / GO BACK),
    /// non-duplicating threshold handling, and escalating Section 9 failure consequences.
    /// </summary>
    [DisallowMultipleComponent]
    public class LoopManager : MonoBehaviour, ILoopContextProvider, IGameDirectorBridge
    {
        public const int MaxLoops = 8;

        [Header("Core Managers")]
        [SerializeField] private AnomalyManager anomalyManager;
        [SerializeField] private NoticeboardPinSystem noticeboardPinSystem;
        [SerializeField] private TensionDirector tensionDirector;
        [SerializeField] private ObserverAI observerAI;
        [SerializeField] private AudioManager audioManager;
        [SerializeField] private LightingController lightingController;
        [SerializeField] private CameraHorrorController cameraHorrorController;
        [SerializeField] private Transform playerRoot;

        [Header("Corridor & Threshold Geometry")]
        [SerializeField] private Vector3 loopStartPosition = new Vector3(0f, 0.05f, -11.5f);
        [SerializeField] private Vector3 loopStartEuler = Vector3.zero;
        [SerializeField] private float corridorMinZ = 2.0f;
        [SerializeField] private float corridorMaxZ = 62.0f;
        [SerializeField] private float observationCheckpointZ = 18.0f;
        [SerializeField] private float goOnThresholdZ = 61.8f;
        [SerializeField] private float goBackThresholdZ = 1.2f;
        [SerializeField] private bool enableMovementDecisionThresholds = true;
        [Tooltip("Legacy: walking past the stair foot (Go On) or the corridor start (Go Back) submits a decision. " +
                 "Off: Go On is the elevator ride (ElevatorLoopTransit) and Go Back is the plaque. Observation tracking still runs.")]
        [SerializeField] private bool useWalkingDecisionLines = false;
        [SerializeField] private bool autoStartFirstLoop = true;

        private int _currentLoop = 1;
        private int _recentFailedLoops;
        private int _totalFailures;
        private int _totalCorrectDecisions;
        private LoopState _loopState = LoopState.Exploring;
        private LoopDecision _lastDecision = LoopDecision.None;
        private bool _lastDecisionWasCorrect;
        private bool _hasObservationCheckpoint;
        private Vector3 _lastTrackedPlayerPos;
        private bool _hasLastTrackedPos;
        private float _decisionCooldownRemaining;
        private bool _hasFailureObserverAnchor;
        private Vector3 _failureObserverPosition;
        private Vector3 _failureObserverFacing;

        private bool _hasFourFingerBruise;
        private bool _isAtticReady;
        private bool _isGameplayPaused;
        private bool _isLoopInitialized;

        public event Action<int, AnomalyId> OnLoopStarted;
        public event Action<LoopDecision, bool, int> OnDecisionEvaluated;
        public event Action<int> OnFailureConsequenceApplied;
        public event Action OnFinalLoopReadyForAttic;
        public event Action OnNewGameStarted;

        public int CurrentLoop => _currentLoop;
        public int RecentFailedLoops => _recentFailedLoops;
        public int TotalFailures => _totalFailures;
        public int TotalCorrectDecisions => _totalCorrectDecisions;
        public bool IsPlayerInCorridor => IsPositionInsideCorridor();
        public bool IsGameplayPaused => _isGameplayPaused;
        public float CorridorMinZ => corridorMinZ;
        public float CorridorMaxZ => corridorMaxZ;
        public bool IsDecisionCoolingDown => _decisionCooldownRemaining > 0f;
        public bool UsesWalkingDecisionLines => useWalkingDecisionLines;
        public bool IsExploring => _loopState == LoopState.Exploring;
        public float ScareIntensityMultiplier => 1.0f + Mathf.Min(0.4f, _currentLoop * 0.04f);

        public LoopState CurrentLoopState => _loopState;
        public LoopDecision LastDecision => _lastDecision;
        public bool LastDecisionWasCorrect => _lastDecisionWasCorrect;
        public bool HasFourFingerBruise => _hasFourFingerBruise;
        public bool IsAtticSequenceReady => _isAtticReady;
        public bool HasReachedObservationCheckpoint => _hasObservationCheckpoint;

        /// <summary>
        /// True only while Start() boots Loop 1 on its own, before the player has chosen New Game
        /// or Continue. The save system ignores loop starts raised during this window.
        /// </summary>
        public bool IsAutoStartingFirstLoop { get; private set; }

        private void Awake()
        {
            BindSceneIntegrations();
        }

        private void Start()
        {
            BindSceneIntegrations();
            if (autoStartFirstLoop && !_isLoopInitialized)
            {
                IsAutoStartingFirstLoop = true;
                try
                {
                    StartNewGame();
                }
                finally
                {
                    IsAutoStartingFirstLoop = false;
                }
            }
        }

        private void Update()
        {
            if (_decisionCooldownRemaining > 0f)
            {
                _decisionCooldownRemaining = Mathf.Max(0f, _decisionCooldownRemaining - Time.deltaTime);
            }

            if (enableMovementDecisionThresholds)
            {
                EvaluatePlayerMovementThresholds();
            }
        }

        public void SetDependencies(
            AnomalyManager anomMgr,
            NoticeboardPinSystem pinSys,
            TensionDirector director,
            ObserverAI observer,
            AudioManager audio,
            LightingController lighting,
            CameraHorrorController camHorror,
            Transform player)
        {
            if (anomMgr != null) anomalyManager = anomMgr;
            if (pinSys != null) noticeboardPinSystem = pinSys;
            if (director != null) tensionDirector = director;
            if (observer != null) observerAI = observer;
            if (audio != null) audioManager = audio;
            if (lighting != null) lightingController = lighting;
            if (camHorror != null) cameraHorrorController = camHorror;
            if (player != null) playerRoot = player;
            BindSceneIntegrations();
        }

        public void StartNewGame(bool? forceNoAnomaly = null, AnomalyId? forcedAnomalyId = null)
        {
            _currentLoop = 1;
            _recentFailedLoops = 0;
            _totalFailures = 0;
            _totalCorrectDecisions = 0;
            _hasFourFingerBruise = false;
            _isAtticReady = false;
            _lastDecision = LoopDecision.None;
            _lastDecisionWasCorrect = false;
            _isLoopInitialized = true;

            anomalyManager?.DeactivateAndRestoreAll(true);
            noticeboardPinSystem?.SetFailureNarrativeState(false, false);
            BeginLoop(1, forceNoAnomaly ?? true, forcedAnomalyId, false);
            OnNewGameStarted?.Invoke();
        }

        /// <summary>
        /// Captures the current run as a loop-start checkpoint for the save system.
        /// </summary>
        public LoopProgressSnapshot CaptureProgress()
        {
            return new LoopProgressSnapshot
            {
                Loop = _currentLoop,
                TotalFailures = _totalFailures,
                RecentFailedLoops = _recentFailedLoops,
                TotalCorrectDecisions = _totalCorrectDecisions,
                FourFingerBruise = _hasFourFingerBruise,
                TwelvePins = noticeboardPinSystem != null && noticeboardPinSystem.NarrativeExtraPinLocked,
                SecondSubject = noticeboardPinSystem != null && noticeboardPinSystem.NarrativeSecondSubjectLocked,
                AtticReady = _isAtticReady
            };
        }

        /// <summary>
        /// Rebuilds a saved checkpoint: restores counters and failure scars, then begins the saved
        /// loop from the lobby. An attic-ready save re-opens the staircase instead of replaying Loop 8.
        /// Does not raise OnNewGameStarted, so callers that need the finale reset must do it themselves.
        /// </summary>
        public void RestoreProgress(LoopProgressSnapshot snapshot)
        {
            _totalFailures = Mathf.Max(0, snapshot.TotalFailures);
            _recentFailedLoops = Mathf.Max(0, snapshot.RecentFailedLoops);
            _totalCorrectDecisions = Mathf.Max(0, snapshot.TotalCorrectDecisions);
            _hasFourFingerBruise = snapshot.FourFingerBruise;
            _lastDecision = LoopDecision.None;
            _lastDecisionWasCorrect = false;
            _decisionCooldownRemaining = 0f;
            _isLoopInitialized = true;

            anomalyManager?.DeactivateAndRestoreAll(true);
            noticeboardPinSystem?.SetFailureNarrativeState(snapshot.TwelvePins, snapshot.SecondSubject);

            if (snapshot.AtticReady)
            {
                BeginLoop(MaxLoops, true, null, true);
                _loopState = LoopState.AtticReady;
                _isAtticReady = true;
                Debug.Log("[Loop] Checkpoint restored: Loop 8 cleared, the lift goes to the attic.");
                OnFinalLoopCompleted();
                return;
            }

            bool? forceNoAnomaly = snapshot.IsFreshRun ? true : (bool?)null;
            BeginLoop(Mathf.Clamp(snapshot.Loop, 1, MaxLoops), forceNoAnomaly, null, true);
            Debug.Log($"[Loop] Checkpoint restored: Loop {_currentLoop}, failures {_totalFailures}.");
        }

        /// <summary>
        /// Returns the player to the authored lobby start. The Phase 6 epilogue uses this after
        /// the apartment stinger so the final Loop 1 view is the same view that began the game.
        /// </summary>
        public void ReturnPlayerToLoopStart()
        {
            ResetPlayerToLobbyStart();
        }

        public void BeginLoop(
            int loopNumber,
            bool? forceNoAnomaly = null,
            AnomalyId? forcedAnomalyId = null,
            bool repositionPlayer = true)
        {
            _currentLoop = Mathf.Clamp(loopNumber, 1, MaxLoops);
            _loopState = LoopState.Exploring;
            _hasObservationCheckpoint = false;
            _hasLastTrackedPos = false;
            _isAtticReady = false;
            _isLoopInitialized = true;

            if (noticeboardPinSystem != null)
            {
                noticeboardPinSystem.SetBrassPlateLoop(_currentLoop);
            }

            if (repositionPlayer)
            {
                ResetPlayerToLobbyStart();
            }

            AnomalyId selected = AnomalyId.None;
            if (anomalyManager != null)
            {
                selected = anomalyManager.PrepareLoopOutcome(_currentLoop, forceNoAnomaly, forcedAnomalyId);
            }

            observerAI?.NotifyLoopChanged(_currentLoop);
            Debug.Log($"[Loop] Started Loop {_currentLoop}/{MaxLoops} | Anomaly={selected}");
            OnLoopStarted?.Invoke(_currentLoop, selected);
        }

        /// <summary>
        /// Evaluates GO BACK vs GO ON cleanly, preventing accidental duplicate triggers or transitions while busy.
        /// </summary>
        public bool SubmitDecision(LoopDecision decision, bool repositionPlayer = true)
        {
            if (decision == LoopDecision.None) return false;
            if (_loopState == LoopState.Transitioning || _loopState == LoopState.FailedResetting || _loopState == LoopState.AtticReady)
            {
                return false;
            }
            if (_decisionCooldownRemaining > 0f)
            {
                return false;
            }

            _loopState = LoopState.Transitioning;
            _decisionCooldownRemaining = 0.65f;
            _lastDecision = decision;

            bool hasAnomaly = anomalyManager != null && anomalyManager.HasActiveAnomaly;
            AnomalyId activeAnomaly = anomalyManager != null ? anomalyManager.ActiveAnomalyId : AnomalyId.None;
            bool correct = hasAnomaly ? decision == LoopDecision.GoBack : decision == LoopDecision.GoOn;
            _lastDecisionWasCorrect = correct;

            anomalyManager?.DeactivateAndRestoreAll(false);

            if (correct)
            {
                _totalCorrectDecisions++;
                _recentFailedLoops = Mathf.Max(0, _recentFailedLoops - 1);
                OnDecisionEvaluated?.Invoke(decision, true, _currentLoop);

                if (_currentLoop >= MaxLoops)
                {
                    _loopState = LoopState.AtticReady;
                    _isAtticReady = true;
                    Debug.Log("[Loop] Loop 8 cleared cleanly. The lift will take the player to the attic (Phase 6).");
                    ShowDiegeticToast("The brass counter settles at 8. The lift will take you up to the attic.", 4.5f);
                    OnFinalLoopCompleted();
                    return true;
                }

                int nextLoop = _currentLoop + 1;
                BeginLoop(nextLoop, null, null, repositionPlayer);
                return true;
            }

            // Incorrect decision -> Section 9 Escalating Failure Consequences -> Reset back to Loop 1
            _loopState = LoopState.FailedResetting;
            _recentFailedLoops++;
            _totalFailures++;
            OnDecisionEvaluated?.Invoke(decision, false, _currentLoop);

            // Tell the player what they missed (the anomaly was captured before it was cleared above).
            LastMissHint = BuildMissHint(decision, activeAnomaly);
            ApplyFailureConsequences(repositionPlayer);
            if (_missHintRoutine != null) StopCoroutine(_missHintRoutine);
            if (isActiveAndEnabled && Application.isPlaying)
            _missHintRoutine = StartCoroutine(ShowMissHintAfterStory(LastMissHint));
            return false;
        }

        /// <summary>
        /// One-shot: where the Observer should appear if the next decision fails (e.g. outside the
        /// elevator gate, instead of 9 m down the world z axis from a player standing in the cabin).
        /// </summary>
        public void SetFailureObserverAnchor(Vector3 position, Vector3 facing)
        {
            _hasFailureObserverAnchor = true;
            _failureObserverPosition = position;
            _failureObserverFacing = facing.sqrMagnitude > 0.001f ? facing.normalized : -Vector3.forward;
        }

        public void ClearFailureObserverAnchor()
        {
            _hasFailureObserverAnchor = false;
        }

        public void SetGameplayPaused(bool paused)
        {
            _isGameplayPaused = paused;
        }

        public void SetMovementThresholdsEnabled(bool enabled)
        {
            enableMovementDecisionThresholds = enabled;
        }

        private void OnFinalLoopCompleted()
        {
            OnFinalLoopReadyForAttic?.Invoke();
        }

        private void ApplyFailureConsequences(bool repositionPlayer)
        {
            int failedFromLoop = _currentLoop;

            // Brass plate resets back to 1 cleanly on every mistake.
            _currentLoop = 1;
            noticeboardPinSystem?.SetBrassPlateLoop(1);

            if (failedFromLoop <= 2 && _totalFailures == 1)
            {
                // Early failure: lights die + breathing behind player.
                audioManager?.TriggerBehindPlayerBreathing();
                lightingController?.TriggerBlackout(3.0f, true);
                ShowDiegeticToast("The corridor lights die behind you.", 3.5f);
            }
            else if (_totalFailures == 2 || (failedFromLoop >= 3 && failedFromLoop <= 5))
            {
                // Mid escalation: four-finger bruise + pin count rises to 12 + breathing/lights or chase.
                _hasFourFingerBruise = true;
                noticeboardPinSystem?.SetFailureNarrativeState(true, false);
                audioManager?.TriggerBehindPlayerBreathing();
                lightingController?.TriggerBlackout(3.2f, true);
                if (observerAI != null && playerRoot != null)
                {
                    observerAI.AppearAt(FailureObserverPosition(9f), FailureObserverFacing(), ObserverState.Lowered, "LoopFailureMid");
                }
                ShowDiegeticToast("A four-finger bruise aches along your wrist.", 4.0f);
            }
            else
            {
                // Severe escalation: hallway fold pulse + blackout + chase + 12 pins + Second subject rewrite.
                _hasFourFingerBruise = true;
                noticeboardPinSystem?.SetFailureNarrativeState(true, true);
                audioManager?.DropToSilence(1.0f);
                audioManager?.TriggerBehindPlayerBreathing();
                lightingController?.TriggerBlackout(3.8f, true);
                cameraHorrorController?.TriggerHallwayFoldPulse(1.5f);
                if (observerAI != null && playerRoot != null)
                {
                    observerAI.AppearAt(FailureObserverPosition(10f), FailureObserverFacing(), ObserverState.Watching, "LoopFailureFold");
                    observerAI.TriggerFullChase(null);
                }
                ShowDiegeticToast("The hallway folds around you. Second subject: I. Hale.", 4.5f);
            }

            Debug.Log($"[Loop] Incorrect decision on Loop {failedFromLoop}. TotalFailures={_totalFailures}, Bruise={_hasFourFingerBruise}, Pins={(noticeboardPinSystem != null ? noticeboardPinSystem.ActivePinCount : 11)}");
            OnFailureConsequenceApplied?.Invoke(_totalFailures);

            _hasFailureObserverAnchor = false;
            BeginLoop(1, null, null, repositionPlayer);
        }

        private Vector3 FailureObserverPosition(float aheadMeters)
        {
            return _hasFailureObserverAnchor ? _failureObserverPosition : playerRoot.position + Vector3.forward * aheadMeters;
        }

        private Vector3 FailureObserverFacing()
        {
            return _hasFailureObserverAnchor ? _failureObserverFacing : -Vector3.forward;
        }

        private void EvaluatePlayerMovementThresholds()
        {
            if (playerRoot == null || _loopState != LoopState.Exploring || _decisionCooldownRemaining > 0f)
            {
                return;
            }

            Vector3 pos = playerRoot.position;
            if (_hasLastTrackedPos)
            {
                // Guard against script/test teleports > 4.5m in a single frame so smoke tests stay clean.
                if (Vector3.Distance(pos, _lastTrackedPlayerPos) > 4.5f)
                {
                    _hasObservationCheckpoint = false;
                    _lastTrackedPlayerPos = pos;
                    return;
                }
            }
            _lastTrackedPlayerPos = pos;
            _hasLastTrackedPos = true;

            if (pos.z >= observationCheckpointZ && pos.z <= 48.0f)
            {
                _hasObservationCheckpoint = true;
            }

            if (!_hasObservationCheckpoint || !useWalkingDecisionLines)
            {
                return;
            }

            if (pos.z >= goOnThresholdZ)
            {
                SubmitDecision(LoopDecision.GoOn, true);
            }
            else if (pos.z <= goBackThresholdZ)
            {
                SubmitDecision(LoopDecision.GoBack, true);
            }
        }

        /// <summary>Where every loop puts the player in the lobby.</summary>
        public Vector3 LoopStartPosition => loopStartPosition;
        public Quaternion LoopStartRotation => Quaternion.Euler(loopStartEuler);

        private void ResetPlayerToLobbyStart()
        {
            if (playerRoot == null) return;

            CharacterController cc = playerRoot.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            playerRoot.position = loopStartPosition;
            playerRoot.rotation = Quaternion.Euler(loopStartEuler);
            if (cc != null) cc.enabled = true;

            _lastTrackedPlayerPos = loopStartPosition;
            _hasLastTrackedPos = true;
            _hasObservationCheckpoint = false;
        }

        private bool IsPositionInsideCorridor()
        {
            if (playerRoot == null) return false;
            float z = playerRoot.position.z;
            return z >= corridorMinZ && z <= corridorMaxZ;
        }

        /// <summary>The last "what you missed" line shown after a wrong decision.</summary>
        public string LastMissHint { get; private set; }
        private Coroutine _missHintRoutine;

        private System.Collections.IEnumerator ShowMissHintAfterStory(string hint)
        {
            // Let the failure's story line (bruise, lights, fold) read first, then explain the mistake.
            yield return new WaitForSeconds(4.6f);
            ShowDiegeticToast(hint, 6.5f);
            _missHintRoutine = null;
        }

        public static string BuildMissHint(LoopDecision decision, AnomalyId missed)
        {
            if (decision == LoopDecision.GoBack || missed == AnomalyId.None)
            {
                return "Nothing had changed. When the hallway is exactly the same, take the lift up.";
            }
            return "You missed it: " + DescribeAnomaly(missed) + ". If anything has changed, use the Go Back plaque by the corridor entrance.";
        }

        public static string DescribeAnomaly(AnomalyId id)
        {
            switch (id)
            {
                case AnomalyId.Anomaly01_PaintingEyes: return "the woman in the corridor painting was watching you";
                case AnomalyId.Anomaly02_PaintingDisappearance: return "the painting of the woman with the lamp was gone";
                case AnomalyId.Anomaly03_WrongPainting: return "the painting of the woman with the lamp had been swapped";
                case AnomalyId.Anomaly04_ElevatorOpen: return "the elevator gate stood open";
                case AnomalyId.Anomaly05_ElevatorLight: return "the elevator buttons glowed a sickly colour";
                case AnomalyId.Anomaly06_OpenRoomDoor: return "the door of Room 212 stood open";
                case AnomalyId.Anomaly07_WrongRoomNumber: return "Room 214's plaque read 241";
                case AnomalyId.Anomaly08_DistantFigure: return "a figure stood far down the hallway";
                case AnomalyId.Anomaly09_MovingChair: return "the lobby chair had moved into the corridor";
                case AnomalyId.Anomaly10_MissingFurniture: return "the corridor console table was gone";
                case AnomalyId.Anomaly11_WrongWallpaper: return "part of the corridor wall was stained with mould";
                case AnomalyId.Anomaly12_BloodMark: return "a dark mark had appeared on the corridor wall";
                case AnomalyId.Anomaly13_NoticeboardChange: return "a note on the lobby corkboard had changed";
                case AnomalyId.Anomaly14_MissingPin: return "one of the 11 pins on the corkboard was missing";
                case AnomalyId.Anomaly15_ExtraPin: return "a twelfth pin had appeared on the corkboard";
                case AnomalyId.Anomaly16_Wheelchair: return "the wheelchair had moved";
                case AnomalyId.Anomaly17_RollingCan: return "the tin can rolled across the floor";
                case AnomalyId.Anomaly18_Blackout: return "the corridor lights failed";
                case AnomalyId.Anomaly19_Arachnid: return "something scuttled across the wall";
                case AnomalyId.Anomaly20_IncidentReportRewrite: return "the incident report had a new line";
                default: return "something in the hallway had changed";
            }
        }

        private void ShowDiegeticToast(string msg, float duration)
        {
            PlayerInteraction interaction = FindFirstObjectByType<PlayerInteraction>();
            interaction?.ShowToast(msg, duration);
        }

        private void BindSceneIntegrations()
        {
            if (anomalyManager == null) anomalyManager = FindFirstObjectByType<AnomalyManager>();
            if (noticeboardPinSystem == null) noticeboardPinSystem = FindFirstObjectByType<NoticeboardPinSystem>();
            if (tensionDirector == null) tensionDirector = FindFirstObjectByType<TensionDirector>();
            if (observerAI == null) observerAI = FindFirstObjectByType<ObserverAI>();
            if (audioManager == null) audioManager = FindFirstObjectByType<AudioManager>();
            if (lightingController == null) lightingController = FindFirstObjectByType<LightingController>();
            if (cameraHorrorController == null) cameraHorrorController = FindFirstObjectByType<CameraHorrorController>();

            if (playerRoot == null)
            {
                var fps = FindFirstObjectByType<EndlessHallway.Player.FirstPersonController>();
                if (fps != null) playerRoot = fps.transform;
                else if (Camera.main != null) playerRoot = Camera.main.transform.root;
            }

            if (tensionDirector != null)
            {
                tensionDirector.SetIntegrations(this, audioManager, anomalyManager, this, observerAI, lightingController);
            }
        }
    }
}
