using System;
using System.Collections.Generic;
using EndlessHallway.Director;
using EndlessHallway.Player;
using UnityEngine;
using UnityEngine.AI;

namespace EndlessHallway.Observer
{
    /// <summary>
    /// Psychological horror Observer AI driven by an explicit 6-state machine,
    /// camera-frustum & occlusion visibility detection, non-repeating per-loop teleportation,
    /// Humanoid Mixamo animations, Fresnel dissolve vanishing, and TensionDirector integration.
    /// </summary>
    public class ObserverAI : MonoBehaviour, IObserverDirectorBridge
    {
        private static readonly int AnimIdle = Animator.StringToHash("Idle");
        private static readonly int AnimSlowTurn = Animator.StringToHash("SlowTurn");
        private static readonly int AnimHeadTilt = Animator.StringToHash("HeadTilt");
        private static readonly int AnimStalk = Animator.StringToHash("Stalk");
        private static readonly int AnimLunge = Animator.StringToHash("Lunge");
        private static readonly int AnimVanish = Animator.StringToHash("Vanish");

        [Header("Configuration")]
        [SerializeField] private ObserverConfig config;
        [SerializeField] private List<Transform> sceneTeleportAnchors = new List<Transform>();

        [Header("Scene & Character References")]
        [SerializeField] private TensionDirector tensionDirector;
        [SerializeField] private FirstPersonController playerController;
        [SerializeField] private Transform playerTransform;
        [SerializeField] private Camera playerCamera;
        [SerializeField] private Animator animator;
        [SerializeField] private Collider physicalCollider;
        [SerializeField] private NavMeshAgent navMeshAgent;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private bool autoBindToDirectorOnStart = true;
        [SerializeField] private bool autoRunInUpdate = true;

        [Header("Featureless Face & Fresnel Dissolve")]
        [SerializeField] private Renderer[] bodyRenderers;
        [SerializeField] private GameObject[] atticFinaleFaceObjects;
        [SerializeField] private Renderer atticFinaleHeadRenderer;
        [SerializeField] private Material atticFinaleFaceMaterial;

        private readonly ObserverVisionDetector _visionDetector = new ObserverVisionDetector();
        private readonly ObserverTeleportValidator _teleportValidator = new ObserverTeleportValidator();
        private readonly List<ObserverTeleportPattern> _runtimePatterns = new List<ObserverTeleportPattern>();
        private MaterialPropertyBlock _dissolveBlock;
        private int _dissolvePropId;
        private Material _atticOriginalHeadMaterial;

        // Optional external integrations (null-safe)
        private ILoopContextProvider _loopProvider;
        private IObserverAudioBridge _audioBridge;
        private IObserverFailureBridge _failureBridge;
        private IAnomalyDirectorBridge _anomalyBridge;

        // State machine & telemetry
        private ObserverState _currentState = ObserverState.Dormant;
        private float _stateTimer;
        private float _slowTurnTimer;
        private float _headTiltTimer;
        private float _directLookHoldTimer;
        private float _vanishProgress;
        private float _reappearanceCooldownRemaining;
        private float _chaseCooldownRemaining;
        private float _footstepTimer;
        private float _breathingTimer;
        private float _pageTurnTimer;

        private bool _isVisibleToPlayer;
        private bool _isPlayerLookingAtObserver;
        private bool _hasLoggedLooking;
        private bool _hasLoggedUnseenMoveThisStalk;
        private bool _lungeTriggeredDuringChase;
        private Vector3 _currentTargetPosition;
        private string _lastRejectedTeleportReason = "None";

        // Test/override inputs
        private bool _hasSprintOverride;
        private bool _sprintOverrideValue;
        private bool _hasLoopOverride;
        private int _loopOverrideValue = 1;
        private bool _hasDreadOverride;
        private float _dreadOverrideValue;

        public ObserverState CurrentState => _currentState;
        public bool IsVisibleToPlayer => _isVisibleToPlayer;
        public bool IsPlayerLookingAtObserver => _isPlayerLookingAtObserver;
        public bool CanSpawnObserver => _currentState == ObserverState.Dormant && _reappearanceCooldownRemaining <= 0f;
        public bool IsChaseActive => _currentState == ObserverState.Chase;
        public bool HasUnseenMovementOccurring => _currentState == ObserverState.Stalking && !_isVisibleToPlayer;
        public float DistanceFromPlayer => playerTransform != null ? Vector3.Distance(transform.position, playerTransform.position) : 0f;
        public Vector3 CurrentTargetPosition => _currentTargetPosition;
        public int CurrentLoop => GetCurrentLoop();
        public Vector3 LastTeleportPosition => _teleportValidator.LastTeleportPosition;
        public string LastTeleportPatternId => _teleportValidator.LastPatternId;
        public int TeleportsUsedThisLoop => _teleportValidator.UsedTeleportCountThisLoop;
        public IReadOnlyCollection<string> UsedTeleportPatternsThisLoop => _teleportValidator.UsedPatternsThisLoop;
        public string LastRejectedTeleportReason => _lastRejectedTeleportReason;
        public float ChaseCooldownRemaining => Mathf.Max(0f, _chaseCooldownRemaining);
        public float ReappearanceCooldownRemaining => Mathf.Max(0f, _reappearanceCooldownRemaining);
        public ObserverConfig Config => config;

        public event Action<ObserverState, ObserverState> OnStateChanged;
        public event Action<float> OnDirectorReappearScheduled;
        public event Action<ObserverAI> OnChaseInitiated;
        public event Action<ObserverAI, bool> OnChaseEnded;
        public event Action<Vector3, bool> OnObserverFootstep;
        public event Action<Vector3> OnPageTurnVoice;
        public event Action<Vector3, float> OnBreathing;
        public event Action<Vector3> OnVanishAudio;
        public event Action<Vector3> OnChaseAudio;

        private void Awake()
        {
            EnsureComponentReferences();
            _dissolveBlock = new MaterialPropertyBlock();
            _dissolvePropId = Shader.PropertyToID(config != null ? config.DissolveShaderProperty : "_DissolveAmount");

            if (config != null)
            {
                transform.localScale = Vector3.one * Mathf.Max(0.1f, config.CharacterScale);
            }

            if (atticFinaleHeadRenderer != null)
            {
                _atticOriginalHeadMaterial = atticFinaleHeadRenderer.sharedMaterial;
            }

            SetAtticFaceRevealVisible(false);
            RebuildPatternCache();
            ApplyDormantVisualsAndPhysics();
        }

        private void Start()
        {
            if (autoBindToDirectorOnStart)
            {
                BindAvailableSceneIntegrations();
            }
        }

        private void Update()
        {
            if (!autoRunInUpdate)
            {
                return;
            }

            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            StepObserver(dt);
        }

        private void LateUpdate()
        {
            ApplyProceduralHeadPosture();
        }

        /// <summary>
        /// Initializes configuration, scene references, and optional overrides cleanly for runtime or automated tests.
        /// </summary>
        public void Initialize(
            ObserverConfig observerConfig,
            Camera cam = null,
            Transform playerTr = null,
            FirstPersonController fpc = null,
            TensionDirector director = null,
            bool autoTick = true)
        {
            if (observerConfig != null)
            {
                config = observerConfig;
                _dissolvePropId = Shader.PropertyToID(config.DissolveShaderProperty);
                transform.localScale = Vector3.one * Mathf.Max(0.1f, config.CharacterScale);
            }
            if (cam != null) playerCamera = cam;
            if (playerTr != null) playerTransform = playerTr;
            if (fpc != null) playerController = fpc;
            if (director != null) tensionDirector = director;

            autoRunInUpdate = autoTick;
            EnsureComponentReferences();
            RebuildPatternCache();
            SetAtticFaceRevealVisible(false);
            ApplyDormantVisualsAndPhysics();
        }

        public void SetIntegrations(
            ILoopContextProvider loopProvider = null,
            IObserverAudioBridge audioBridge = null,
            IObserverFailureBridge failureBridge = null,
            IAnomalyDirectorBridge anomalyBridge = null,
            TensionDirector director = null)
        {
            if (loopProvider != null) _loopProvider = loopProvider;
            if (audioBridge != null) _audioBridge = audioBridge;
            if (failureBridge != null) _failureBridge = failureBridge;
            if (anomalyBridge != null) _anomalyBridge = anomalyBridge;
            if (director != null) tensionDirector = director;
        }

        public void SetManualLoopAndDreadOverrides(int? loopOverride, float? dreadOverride, bool? sprintOverride = null)
        {
            _hasLoopOverride = loopOverride.HasValue;
            if (loopOverride.HasValue)
            {
                _loopOverrideValue = Mathf.Max(1, loopOverride.Value);
                _teleportValidator.SyncLoop(_loopOverrideValue);
            }

            _hasDreadOverride = dreadOverride.HasValue;
            if (dreadOverride.HasValue)
            {
                _dreadOverrideValue = Mathf.Clamp(dreadOverride.Value, 0f, 100f);
            }

            _hasSprintOverride = sprintOverride.HasValue;
            if (sprintOverride.HasValue)
            {
                _sprintOverrideValue = sprintOverride.Value;
            }
        }

        public void NotifyLoopChanged(int newLoop)
        {
            _teleportValidator.SyncLoop(newLoop);
        }

        public void SetSceneTeleportAnchors(IList<Transform> anchors)
        {
            sceneTeleportAnchors.Clear();
            if (anchors != null)
            {
                for (int i = 0; i < anchors.Count; i++)
                {
                    if (anchors[i] != null) sceneTeleportAnchors.Add(anchors[i]);
                }
            }
            RebuildPatternCache();
        }

        /// <summary>
        /// Advances visibility detection, active FSM transitions, movement, dissolve shader fade, and audio timers.
        /// </summary>
        public void StepObserver(float deltaSeconds)
        {
            if (deltaSeconds <= 0f || config == null)
            {
                return;
            }

            _teleportValidator.SyncLoop(GetCurrentLoop());

            if (_reappearanceCooldownRemaining > 0f)
            {
                _reappearanceCooldownRemaining = Mathf.Max(0f, _reappearanceCooldownRemaining - deltaSeconds);
            }
            if (_chaseCooldownRemaining > 0f)
            {
                _chaseCooldownRemaining = Mathf.Max(0f, _chaseCooldownRemaining - deltaSeconds);
            }

            EvaluateVision(deltaSeconds);
            TickActiveState(deltaSeconds);
            TickAmbientAudioHooks(deltaSeconds);
        }

        #region IObserverDirectorBridge & Director Commands

        public bool TriggerObserverAppearance(ScareEvent scareEvent)
        {
            if (!CanSpawnObserver)
            {
                return false;
            }

            int currentLoop = GetCurrentLoop();
            if (scareEvent == null && currentLoop < config.AppearanceMinLoop)
            {
                return false;
            }

            if (!TrySelectAndTeleportToValidPattern(out ObserverTeleportPattern chosenPattern, out Vector3 snappedPosition))
            {
                return false;
            }

            Vector3 forward = chosenPattern.ForwardDirection.sqrMagnitude > 0.01f
                ? chosenPattern.ForwardDirection.normalized
                : ComputeFacingDirection(chosenPattern.PreferredState, snappedPosition);

            ObserverState initialState = chosenPattern.PreferredState == ObserverState.Dormant ||
                                         chosenPattern.PreferredState == ObserverState.Vanish ||
                                         chosenPattern.PreferredState == ObserverState.Chase
                ? ObserverState.Watching
                : chosenPattern.PreferredState;

            AppearAt(snappedPosition, forward, initialState, "DirectorAppearance");
            return true;
        }

        public bool TriggerFullChase(ScareEvent scareEvent)
        {
            if (_currentState == ObserverState.Vanish)
            {
                return false;
            }

            bool wasDormant = _currentState == ObserverState.Dormant;
            if (wasDormant)
            {
                if (!TrySelectAndTeleportToValidPattern(out _, out Vector3 snappedPosition))
                {
                    return false;
                }
                Vector3 towardPlayer = playerTransform != null
                    ? (playerTransform.position - snappedPosition).normalized
                    : transform.forward;
                transform.position = snappedPosition;
                if (towardPlayer.sqrMagnitude > 0.001f)
                {
                    transform.rotation = Quaternion.LookRotation(new Vector3(towardPlayer.x, 0f, towardPlayer.z));
                }
            }

            if (!TryEnterChase("DirectorFullChase", true))
            {
                return false;
            }

            if (wasDormant)
            {
                // Dormant hides the body, so a chase that starts from it has to show it again.
                SetBodyRenderersEnabled(true);
                SetDissolveAmount(0f);
                SetPhysicalColliderEnabled(true);
                SetAtticFaceRevealVisible(false);
            }

            return true;
        }

        public bool RequestDisappearance()
        {
            if (_currentState == ObserverState.Dormant || _currentState == ObserverState.Vanish)
            {
                return false;
            }

            TriggerVanish("DirectorRequestDisappearance");
            return true;
        }

        public bool EscalateStalking()
        {
            if (_currentState == ObserverState.Dormant)
            {
                if (!TrySelectAndTeleportToValidPattern(out _, out Vector3 snappedPos))
                {
                    return false;
                }
                AppearAt(snappedPos, ComputeFacingDirection(ObserverState.Stalking, snappedPos), ObserverState.Stalking, "DirectorEscalateStalking");
                return true;
            }

            if (_currentState == ObserverState.Watching || _currentState == ObserverState.Lowered)
            {
                TransitionTo(ObserverState.Stalking, "DirectorEscalateStalking");
                return true;
            }

            return false;
        }

        #endregion

        /// <summary>
        /// Places the Observer at a validated world position and enters the requested active state.
        /// </summary>
        public void AppearAt(Vector3 floorPosition, Vector3 forwardDirection, ObserverState initialState, string reason = "ManualAppear")
        {
            if (initialState == ObserverState.Dormant || initialState == ObserverState.Vanish)
            {
                initialState = ObserverState.Watching;
            }

            transform.position = floorPosition;
            Vector3 flatFwd = new Vector3(forwardDirection.x, 0f, forwardDirection.z);
            if (flatFwd.sqrMagnitude > 0.001f)
            {
                transform.rotation = Quaternion.LookRotation(flatFwd.normalized, Vector3.up);
            }

            _directLookHoldTimer = 0f;
            _hasLoggedLooking = false;
            _hasLoggedUnseenMoveThisStalk = false;
            _currentTargetPosition = playerTransform != null ? playerTransform.position : floorPosition;

            SetBodyRenderersEnabled(true);
            SetDissolveAmount(0f);
            SetPhysicalColliderEnabled(true);
            SetAtticFaceRevealVisible(false);

            TransitionTo(initialState, reason);
        }

        /// <summary>
        /// Validates and executes a teleport pattern according to loop uniqueness, geometry clearance, and camera exclusion rules.
        /// </summary>
        public TeleportValidationResult TryTeleportWithPattern(
            ObserverTeleportPattern pattern,
            ObserverState targetState = ObserverState.Watching,
            bool enforcePlayerDistance = true,
            bool enforceVisibilityExclusion = true)
        {
            TeleportValidationResult result = _teleportValidator.ValidateCandidate(
                pattern,
                GetCurrentLoop(),
                playerCamera,
                playerTransform,
                transform,
                _visionDetector,
                config,
                enforcePlayerDistance,
                enforceVisibilityExclusion);

            if (!result.IsValid)
            {
                _lastRejectedTeleportReason = result.RejectionReason;
                Debug.Log($"[Observer] Teleport rejected reason={result.RejectionReason}");
                return result;
            }

            _teleportValidator.MarkPatternUsed(result.PatternId, result.CandidatePosition);
            Vector3 dir = pattern.ForwardDirection.sqrMagnitude > 0.01f
                ? pattern.ForwardDirection
                : ComputeFacingDirection(targetState, result.CandidatePosition);
            AppearAt(result.CandidatePosition, dir, targetState, $"Teleport:{result.PatternId}");
            return result;
        }

        /// <summary>
        /// Evaluates candidate patterns in config order and teleports to the first valid unseen location.
        /// </summary>
        public bool TrySelectAndTeleportToValidPattern(out ObserverTeleportPattern selectedPattern, out Vector3 snappedPos)
        {
            RebuildPatternCacheIfEmpty();
            int loop = GetCurrentLoop();

            for (int i = 0; i < _runtimePatterns.Count; i++)
            {
                ObserverTeleportPattern candidate = _runtimePatterns[i];
                TeleportValidationResult validation = _teleportValidator.ValidateCandidate(
                    candidate,
                    loop,
                    playerCamera,
                    playerTransform,
                    transform,
                    _visionDetector,
                    config,
                    true,
                    true);

                if (validation.IsValid)
                {
                    _teleportValidator.MarkPatternUsed(validation.PatternId, validation.CandidatePosition);
                    selectedPattern = candidate;
                    snappedPos = validation.CandidatePosition;
                    return true;
                }

                _lastRejectedTeleportReason = validation.RejectionReason;
                Debug.Log($"[Observer] Teleport rejected reason={validation.RejectionReason}");
            }

            selectedPattern = default;
            snappedPos = Vector3.zero;
            return false;
        }

        public void TriggerVanish(string reason = "Observed")
        {
            if (_currentState == ObserverState.Dormant || _currentState == ObserverState.Vanish)
            {
                return;
            }

            Debug.Log("[Observer] Vanish triggered");
            TransitionTo(ObserverState.Vanish, reason);
        }

        public bool AreChasePreconditionsSatisfied(bool bypassDreadPrecondition = false)
        {
            if (config == null)
            {
                return false;
            }
            if (_chaseCooldownRemaining > 0f && !bypassDreadPrecondition)
            {
                return false;
            }
            if (playerTransform != null && DistanceFromPlayer > config.ChaseTriggerMaxDistanceMeters)
            {
                return false;
            }
            if (!bypassDreadPrecondition && config.ChaseMinDreadPrecondition > 0f)
            {
                float currentDread = GetEffectiveDread();
                if (currentDread < config.ChaseMinDreadPrecondition)
                {
                    return false;
                }
            }
            return true;
        }

        private void TickActiveState(float dt)
        {
            _stateTimer += dt;

            switch (_currentState)
            {
                case ObserverState.Dormant:
                    break;

                case ObserverState.Watching:
                    TickWatchingState(dt);
                    break;

                case ObserverState.Lowered:
                    TickLoweredState(dt);
                    break;

                case ObserverState.Stalking:
                    TickStalkingState(dt);
                    break;

                case ObserverState.Chase:
                    TickChaseState(dt);
                    break;

                case ObserverState.Vanish:
                    TickVanishState(dt);
                    break;
            }
        }

        private void TickWatchingState(float dt)
        {
            MaintainBackTowardPlayer(dt);

            _slowTurnTimer -= dt;
            if (_slowTurnTimer <= 0f)
            {
                _slowTurnTimer = config.WatchingSlowTurnIntervalSeconds;
                // The head tilt is procedural (ApplyProceduralHeadPosture) over the idle body; the old 180-degree
                // walking-turn clip spun the whole body round and snapped it back, which read as a glitch.
                _headTiltTimer = config.WatchingSlowTurnDurationSeconds;
                SetAnimatorBool(AnimHeadTilt, true);
            }

            if (_headTiltTimer > 0f)
            {
                _headTiltTimer -= dt;
                if (_headTiltTimer <= 0f)
                {
                    SetAnimatorBool(AnimHeadTilt, false);
                }
            }

            if (IsPlayerSprinting() && TryEnterChase("SprintDuringWatching", false))
            {
                return;
            }

            if (ShouldVanishFromObservationOrProximity())
            {
                TriggerVanish("ObservedOrApproachedWatching");
                return;
            }

            if (_stateTimer >= config.WatchingDurationSeconds)
            {
                TransitionTo(ObserverState.Stalking, "WatchingTimerEscalation");
            }
        }

        private void TickLoweredState(float dt)
        {
            if (IsPlayerSprinting() && TryEnterChase("SprintDuringLowered", false))
            {
                return;
            }

            if (ShouldVanishFromObservationOrProximity())
            {
                TriggerVanish("ObservedOrApproachedLowered");
                return;
            }

            if (_stateTimer >= config.LoweredDurationSeconds)
            {
                TriggerVanish("LoweredDurationComplete");
            }
        }

        private void TickStalkingState(float dt)
        {
            if (ShouldVanishFromObservationOrProximity())
            {
                StopMotionImmediate();
                TriggerVanish("DirectlyObservedOrApproachedStalking");
                return;
            }

            if (_isVisibleToPlayer || playerTransform == null)
            {
                // Frozen while watched: stand still in the idle pose instead of walking on the spot.
                StopMotionImmediate();
                SetAnimatorBool(AnimStalk, false);
                SetAnimatorBool(AnimIdle, true);
                return;
            }

            _currentTargetPosition = playerTransform.position;
            MoveTowardPosition(_currentTargetPosition, config.StalkSpeedMetersPerSecond, dt);

            SetAnimatorBool(AnimStalk, true);
            SetAnimatorBool(AnimIdle, false);

            if (!_hasLoggedUnseenMoveThisStalk)
            {
                _hasLoggedUnseenMoveThisStalk = true;
                Debug.Log("[Observer] Moved while unseen");
            }
        }

        private void TickChaseState(float dt)
        {
            if (playerTransform != null)
            {
                _currentTargetPosition = playerTransform.position;
                MoveTowardPosition(_currentTargetPosition, config.ChaseSpeedMetersPerSecond, dt);

                float dist = DistanceFromPlayer;
                if (!_lungeTriggeredDuringChase && dist <= config.ChaseLungeTriggerDistanceMeters)
                {
                    _lungeTriggeredDuringChase = true;
                    TriggerAnimatorTrigger(AnimLunge);
                }

                if (dist <= config.ChaseCatchDistanceMeters)
                {
                    CompleteChase(true);
                    return;
                }
            }

            if (_stateTimer >= config.ChaseTimeoutSeconds)
            {
                CompleteChase(false);
            }
        }

        private void TickVanishState(float dt)
        {
            float duration = Mathf.Max(0.1f, config.VanishDissolveDurationSeconds);
            _vanishProgress += dt / duration;
            SetDissolveAmount(Mathf.Clamp01(_vanishProgress));

            if (_vanishProgress >= 1f)
            {
                TransitionTo(ObserverState.Dormant, "DissolveCompleted");
            }
        }

        private bool TryEnterChase(string reason, bool bypassDreadPrecondition)
        {
            if (!AreChasePreconditionsSatisfied(bypassDreadPrecondition))
            {
                return false;
            }

            _chaseCooldownRemaining = config.ChaseCooldownSeconds;
            _lungeTriggeredDuringChase = false;
            Debug.Log("[Observer] Chase triggered");
            TransitionTo(ObserverState.Chase, reason);
            EmitChaseAudio();
            OnChaseInitiated?.Invoke(this);
            return true;
        }

        private void CompleteChase(bool caughtPlayer)
        {
            StopMotionImmediate();
            if (caughtPlayer)
            {
                _failureBridge?.NotifyObserverCaughtPlayer(this);
                if (_anomalyBridge != null && tensionDirector != null)
                {
                    foreach (ScareEvent ev in tensionDirector.ConfiguredEvents)
                    {
                        if (ev != null && ev.EventType == ScareEventType.FoldHallway)
                        {
                            _anomalyBridge.ExecuteAnomalyScare(ev);
                            break;
                        }
                    }
                }
            }

            OnChaseEnded?.Invoke(this, caughtPlayer);
            TriggerVanish(caughtPlayer ? "ChaseCaughtPlayer" : "ChaseTimeout");
        }

        private void TransitionTo(ObserverState nextState, string reason)
        {
            ObserverState prevState = _currentState;
            if (prevState == nextState && prevState != ObserverState.Dormant)
            {
                return;
            }

            _currentState = nextState;
            _stateTimer = 0f;
            _hasLoggedUnseenMoveThisStalk = false;

            switch (nextState)
            {
                case ObserverState.Dormant:
                    ApplyDormantVisualsAndPhysics();
                    _reappearanceCooldownRemaining = config.MinReappearanceCooldownSeconds;
                    if (prevState == ObserverState.Vanish)
                    {
                        OnDirectorReappearScheduled?.Invoke(config.DirectorReappearDelaySeconds);
                    }
                    break;

                case ObserverState.Watching:
                    EnableNavAgentIfValid(false);
                    _slowTurnTimer = config.WatchingSlowTurnIntervalSeconds;
                    _headTiltTimer = 0f;
                    SetAnimatorBool(AnimIdle, true);
                    SetAnimatorBool(AnimStalk, false);
                    SetAnimatorBool(AnimHeadTilt, false);
                    EmitBreathingAudio(0.45f);
                    EmitPageTurnVoiceAudio();
                    break;

                case ObserverState.Lowered:
                    EnableNavAgentIfValid(false);
                    SetAnimatorBool(AnimIdle, true);
                    SetAnimatorBool(AnimStalk, false);
                    SetAnimatorBool(AnimHeadTilt, true);
                    EmitBreathingAudio(0.6f);
                    break;

                case ObserverState.Stalking:
                    EnableNavAgentIfValid(true);
                    SetAnimatorBool(AnimHeadTilt, false);
                    SetAnimatorBool(AnimIdle, true);
                    SetAnimatorBool(AnimStalk, false);
                    break;

                case ObserverState.Chase:
                    EnableNavAgentIfValid(true);
                    SetAnimatorBool(AnimIdle, false);
                    SetAnimatorBool(AnimHeadTilt, false);
                    SetAnimatorBool(AnimStalk, true);
                    TriggerAnimatorTrigger(AnimLunge);
                    break;

                case ObserverState.Vanish:
                    _vanishProgress = 0f;
                    StopMotionImmediate();
                    EnableNavAgentIfValid(false);
                    SetPhysicalColliderEnabled(false);
                    SetAnimatorBool(AnimStalk, false);
                    SetAnimatorBool(AnimHeadTilt, false);
                    SetAnimatorBool(AnimIdle, true);
                    TriggerAnimatorTrigger(AnimVanish);
                    EmitVanishAudio();
                    break;
            }

            Debug.Log($"[Observer] State={nextState}");
            OnStateChanged?.Invoke(prevState, nextState);
        }

        private void EvaluateVision(float dt)
        {
            if (_currentState == ObserverState.Dormant)
            {
                _isVisibleToPlayer = false;
                _isPlayerLookingAtObserver = false;
                _directLookHoldTimer = 0f;
                return;
            }

            _visionDetector.EvaluateVisibility(
                playerCamera,
                playerTransform,
                transform,
                config,
                out _isVisibleToPlayer,
                out _isPlayerLookingAtObserver);

            if (_isPlayerLookingAtObserver)
            {
                _directLookHoldTimer += dt;
                if (!_hasLoggedLooking)
                {
                    _hasLoggedLooking = true;
                    Debug.Log("[Observer] PlayerLooking=True");
                }
            }
            else
            {
                _directLookHoldTimer = 0f;
                _hasLoggedLooking = false;
            }
        }

        private bool ShouldVanishFromObservationOrProximity()
        {
            if (playerTransform != null && DistanceFromPlayer <= config.ApproachVanishDistanceMeters)
            {
                return true;
            }

            return _isPlayerLookingAtObserver && _directLookHoldTimer >= config.DirectLookVanishDelaySeconds;
        }

        private void MaintainBackTowardPlayer(float dt)
        {
            if (playerTransform == null)
            {
                return;
            }

            Vector3 away = transform.position - playerTransform.position;
            away.y = 0f;
            if (away.sqrMagnitude > 0.001f)
            {
                Quaternion targetRot = Quaternion.LookRotation(away.normalized, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, config.TurnSpeedDegreesPerSecond * dt);
            }
        }

        private Vector3 ComputeFacingDirection(ObserverState state, Vector3 spawnPosition)
        {
            if (playerTransform == null)
            {
                return transform.forward;
            }

            Vector3 toPlayer = playerTransform.position - spawnPosition;
            toPlayer.y = 0f;
            if (toPlayer.sqrMagnitude < 0.001f)
            {
                return transform.forward;
            }

            return state == ObserverState.Watching ? -toPlayer.normalized : toPlayer.normalized;
        }

        private void MoveTowardPosition(Vector3 targetPos, float speed, float dt)
        {
            if (navMeshAgent != null && navMeshAgent.enabled && navMeshAgent.isOnNavMesh)
            {
                navMeshAgent.speed = speed;
                navMeshAgent.isStopped = false;
                navMeshAgent.SetDestination(targetPos);
                return;
            }

            Vector3 delta = targetPos - transform.position;
            delta.y = 0f;
            float dist = delta.magnitude;
            if (dist <= 0.05f)
            {
                return;
            }

            Vector3 dir = delta / dist;
            Quaternion targetRot = Quaternion.LookRotation(dir, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, config.TurnSpeedDegreesPerSecond * dt);

            float step = Mathf.Min(speed * dt, dist);
            Vector3 nextPos = transform.position + dir * step;

            // Simple obstacle clearance ray before stepping without NavMesh
            Vector3 chestOrigin = transform.position + Vector3.up * 1.0f;
            if (!Physics.SphereCast(chestOrigin, config.BodyRadiusMeters * 0.8f, dir, out RaycastHit hit, step + 0.1f, config.ObstacleCollisionMask, QueryTriggerInteraction.Ignore) ||
                (playerTransform != null && hit.transform.IsChildOf(playerTransform)) ||
                hit.transform.IsChildOf(transform))
            {
                transform.position = nextPos;
            }
        }

        private void StopMotionImmediate()
        {
            if (navMeshAgent != null && navMeshAgent.enabled && navMeshAgent.isOnNavMesh)
            {
                navMeshAgent.isStopped = true;
                navMeshAgent.velocity = Vector3.zero;
            }
            SetAnimatorBool(AnimStalk, false);
            SetAnimatorBool(AnimIdle, true);
        }

        private void EnableNavAgentIfValid(bool shouldEnable)
        {
            if (navMeshAgent == null)
            {
                return;
            }

            if (!shouldEnable || !config.UseNavMeshWhenAvailable)
            {
                if (navMeshAgent.enabled && navMeshAgent.isOnNavMesh)
                {
                    navMeshAgent.isStopped = true;
                }
                navMeshAgent.enabled = false;
                return;
            }

            if (NavMesh.SamplePosition(transform.position, out NavMeshHit navHit, config.NavMeshSampleRadiusMeters, NavMesh.AllAreas))
            {
                navMeshAgent.enabled = true;
                navMeshAgent.Warp(navHit.position);
                navMeshAgent.stoppingDistance = Mathf.Max(0.25f, config.ChaseCatchDistanceMeters * 0.8f);
                navMeshAgent.radius = config.BodyRadiusMeters;
                navMeshAgent.height = config.BodyHeightMeters;
                navMeshAgent.isStopped = false;
            }
            else
            {
                navMeshAgent.enabled = false;
            }
        }

        private void ApplyDormantVisualsAndPhysics()
        {
            EnableNavAgentIfValid(false);
            SetPhysicalColliderEnabled(false);
            SetBodyRenderersEnabled(false);
            SetDissolveAmount(0f);
            SetAnimatorBool(AnimStalk, false);
            SetAnimatorBool(AnimHeadTilt, false);
            SetAnimatorBool(AnimIdle, true);
        }

        private void SetPhysicalColliderEnabled(bool isEnabled)
        {
            if (physicalCollider != null)
            {
                physicalCollider.enabled = isEnabled;
            }
        }

        private void SetBodyRenderersEnabled(bool isEnabled)
        {
            if (bodyRenderers == null)
            {
                return;
            }

            for (int i = 0; i < bodyRenderers.Length; i++)
            {
                if (bodyRenderers[i] != null)
                {
                    bodyRenderers[i].enabled = isEnabled;
                }
            }
        }

        private void SetAtticFaceRevealVisible(bool visible)
        {
            if (atticFinaleFaceObjects == null)
            {
                return;
            }

            for (int i = 0; i < atticFinaleFaceObjects.Length; i++)
            {
                if (atticFinaleFaceObjects[i] != null)
                {
                    atticFinaleFaceObjects[i].SetActive(visible);
                }
            }
        }

        /// <summary>
        /// Hands the Observer to the Phase 6 finale controller. Normal AI ticking is suspended so
        /// the stair cadence, attic approach, and face reveal are fully authored.
        /// </summary>
        public void BeginAtticFinale(Vector3 floorPosition, Vector3 forwardDirection)
        {
            autoRunInUpdate = false;
            AppearAt(floorPosition, forwardDirection, ObserverState.Watching, "AtticFinale");
            SetAtticFinaleFaceReveal(false);
        }

        /// <summary>
        /// Shows the real eyes, lashes, teeth, and glasses and swaps the featureless head for
        /// Daniel Reyes' skin material. This is the only place the Observer face is revealed.
        /// </summary>
        public void SetAtticFinaleFaceReveal(bool visible)
        {
            SetAtticFaceRevealVisible(visible);

            if (atticFinaleHeadRenderer == null)
            {
                return;
            }

            if (visible && atticFinaleFaceMaterial != null)
            {
                atticFinaleHeadRenderer.sharedMaterial = atticFinaleFaceMaterial;
            }
            else if (!visible && _atticOriginalHeadMaterial != null)
            {
                atticFinaleHeadRenderer.sharedMaterial = _atticOriginalHeadMaterial;
            }
        }

        public void SetAtticFinaleWalkAnimation(bool walking)
        {
            SetAnimatorBool(AnimStalk, walking);
            SetAnimatorBool(AnimIdle, !walking);
        }

        public void SetAtticFinaleColliderEnabled(bool isEnabled)
        {
            SetPhysicalColliderEnabled(isEnabled);
        }

        /// <summary>
        /// Suspends normal AI and hides the Observer while the earned attic sequence is staged.
        /// The scripted finale controller takes over at the first stair step.
        /// </summary>
        public void PrepareAtticFinale()
        {
            autoRunInUpdate = false;
            SetAtticFinaleFaceReveal(false);
            SetAtticFinaleWalkAnimation(false);
            SetAtticFinaleColliderEnabled(false);
            ApplyDormantVisualsAndPhysics();
        }

        /// <summary>
        /// Returns the Observer to the normal AI loop after an uncommitted finale run is reset.
        /// </summary>
        public void ReleaseAtticFinaleControl()
        {
            autoRunInUpdate = true;
            SetAtticFinaleFaceReveal(false);
            SetAtticFinaleWalkAnimation(false);
            ApplyDormantVisualsAndPhysics();
        }

        /// <summary>
        /// Ends a scripted appearance (the opening cinematic's glimpse): hidden, Dormant, and back
        /// under the normal AI loop.
        /// </summary>
        public void EndScriptedAppearance()
        {
            ReleaseAtticFinaleControl();
            TransitionTo(ObserverState.Dormant, "ScriptedAppearanceEnded");
            ApplyDormantVisualsAndPhysics();
        }

        private void SetDissolveAmount(float amount01)
        {
            if (bodyRenderers == null || _dissolveBlock == null)
            {
                return;
            }

            float clamped = Mathf.Clamp01(amount01);
            for (int i = 0; i < bodyRenderers.Length; i++)
            {
                Renderer r = bodyRenderers[i];
                if (r == null) continue;
                r.GetPropertyBlock(_dissolveBlock);
                _dissolveBlock.SetFloat(_dissolvePropId, clamped);
                r.SetPropertyBlock(_dissolveBlock);
            }
        }

        private void ApplyProceduralHeadPosture()
        {
            if (animator == null || !animator.isHuman || config == null)
            {
                return;
            }

            Transform head = animator.GetBoneTransform(HumanBodyBones.Head);
            if (head == null)
            {
                return;
            }

            if (_currentState == ObserverState.Lowered)
            {
                head.localRotation *= Quaternion.Euler(config.LoweredHeadPitchDegrees, 0f, config.HeadTiltAngleDegrees * 0.5f);
            }
            else if (_currentState == ObserverState.Watching && _headTiltTimer > 0f)
            {
                head.localRotation *= Quaternion.Euler(6f, 0f, config.HeadTiltAngleDegrees);
            }
        }

        private void TickAmbientAudioHooks(float dt)
        {
            if (_currentState == ObserverState.Dormant || _currentState == ObserverState.Vanish)
            {
                return;
            }

            bool isMoving = (_currentState == ObserverState.Stalking && !_isVisibleToPlayer) || _currentState == ObserverState.Chase;
            if (isMoving)
            {
                bool running = _currentState == ObserverState.Chase;
                _footstepTimer -= dt;
                if (_footstepTimer <= 0f)
                {
                    _footstepTimer = running ? config.FootstepIntervalChaseSeconds : config.FootstepIntervalStalkSeconds;
                    EmitFootstepAudio(running);
                }
            }

            _breathingTimer -= dt;
            if (_breathingTimer <= 0f)
            {
                _breathingTimer = config.BreathingIntervalSeconds;
                float intensity = _currentState == ObserverState.Chase ? 1f : 0.45f;
                EmitBreathingAudio(intensity);
            }

            if (_currentState == ObserverState.Watching || _currentState == ObserverState.Lowered)
            {
                _pageTurnTimer -= dt;
                if (_pageTurnTimer <= 0f)
                {
                    _pageTurnTimer = config.PageTurnVoiceIntervalSeconds;
                    EmitPageTurnVoiceAudio();
                }
            }
        }

        private void EmitFootstepAudio(bool running)
        {
            OnObserverFootstep?.Invoke(transform.position, running);
            if (_audioBridge != null)
            {
                _audioBridge.PlayObserverFootstep(transform.position, running);
                return;
            }
            PlayRandomClip(config.FootstepClips, running ? 0.65f : 0.35f);
        }

        private void EmitPageTurnVoiceAudio()
        {
            OnPageTurnVoice?.Invoke(transform.position);
            if (_audioBridge != null)
            {
                _audioBridge.PlayObserverPageTurnVoice(transform.position);
                return;
            }
            PlayRandomClip(config.PageTurnVoiceClips, 0.42f);
        }

        private void EmitBreathingAudio(float intensity)
        {
            OnBreathing?.Invoke(transform.position, intensity);
            if (_audioBridge != null)
            {
                _audioBridge.PlayObserverBreathing(transform.position, intensity);
                return;
            }
            PlayRandomClip(config.BreathingClips, Mathf.Clamp01(intensity) * 0.4f);
        }

        private void EmitVanishAudio()
        {
            OnVanishAudio?.Invoke(transform.position);
            if (_audioBridge != null)
            {
                _audioBridge.PlayObserverVanish(transform.position);
                return;
            }
            PlaySingleClip(config.VanishClip, 0.55f);
        }

        private void EmitChaseAudio()
        {
            OnChaseAudio?.Invoke(transform.position);
            if (_audioBridge != null)
            {
                _audioBridge.PlayObserverChase(transform.position);
                return;
            }
            PlaySingleClip(config.ChaseClip, 0.72f);
        }

        private void PlayRandomClip(AudioClip[] pool, float volume)
        {
            if (audioSource == null || pool == null || pool.Length == 0)
            {
                return;
            }
            AudioClip clip = pool[UnityEngine.Random.Range(0, pool.Length)];
            if (clip != null)
            {
                audioSource.PlayOneShot(clip, volume);
            }
        }

        private void PlaySingleClip(AudioClip clip, float volume)
        {
            if (audioSource != null && clip != null)
            {
                audioSource.PlayOneShot(clip, volume);
            }
        }

        private bool IsPlayerSprinting()
        {
            if (_hasSprintOverride)
            {
                return _sprintOverrideValue;
            }
            return playerController != null && playerController.IsSprinting;
        }

        private int GetCurrentLoop()
        {
            if (_hasLoopOverride)
            {
                return _loopOverrideValue;
            }
            if (_loopProvider != null)
            {
                return Mathf.Max(1, _loopProvider.CurrentLoop);
            }
            if (tensionDirector != null)
            {
                return Mathf.Max(1, tensionDirector.CurrentLoop);
            }
            return 1;
        }

        private float GetEffectiveDread()
        {
            if (_hasDreadOverride)
            {
                return _dreadOverrideValue;
            }
            return tensionDirector != null ? tensionDirector.CurrentDread : 50f;
        }

        private void RebuildPatternCacheIfEmpty()
        {
            if (_runtimePatterns.Count == 0)
            {
                RebuildPatternCache();
            }
        }

        private void RebuildPatternCache()
        {
            _runtimePatterns.Clear();
            if (sceneTeleportAnchors != null)
            {
                for (int i = 0; i < sceneTeleportAnchors.Count; i++)
                {
                    Transform tr = sceneTeleportAnchors[i];
                    if (tr == null) continue;
                    _runtimePatterns.Add(new ObserverTeleportPattern
                    {
                        PatternId = tr.name,
                        Position = tr.position,
                        ForwardDirection = tr.forward,
                        PreferredState = ObserverState.Watching,
                        MinLoop = 1
                    });
                }
            }

            if (config != null && config.DefaultTeleportPatterns != null)
            {
                for (int i = 0; i < config.DefaultTeleportPatterns.Count; i++)
                {
                    _runtimePatterns.Add(config.DefaultTeleportPatterns[i]);
                }
            }
        }

        private void EnsureComponentReferences()
        {
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<ObserverConfig>();
            }
            if (playerController == null)
            {
                playerController = FindAnyObjectByType<FirstPersonController>();
            }
            if (playerTransform == null && playerController != null)
            {
                playerTransform = playerController.transform;
            }
            if (playerCamera == null)
            {
                playerCamera = Camera.main;
            }
            if (tensionDirector == null)
            {
                tensionDirector = FindAnyObjectByType<TensionDirector>();
            }
            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }
            if (animator != null)
            {
                animator.applyRootMotion = false;
            }
            if (physicalCollider == null)
            {
                physicalCollider = GetComponent<Collider>();
            }
            if (navMeshAgent == null)
            {
                navMeshAgent = GetComponent<NavMeshAgent>();
            }
            if (audioSource == null)
            {
                audioSource = GetComponent<AudioSource>();
            }
            if (bodyRenderers == null || bodyRenderers.Length == 0)
            {
                bodyRenderers = GetComponentsInChildren<Renderer>(true);
            }
        }

        private void BindAvailableSceneIntegrations()
        {
            if (tensionDirector == null)
            {
                return;
            }

            ILoopContextProvider foundLoop = _loopProvider;
            IAudioDirectorBridge foundAudio = null;
            IAnomalyDirectorBridge foundAnomaly = _anomalyBridge;
            IGameDirectorBridge foundGame = null;
            ILightingDirectorBridge foundLighting = null;

            MonoBehaviour[] behaviours = FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None);
            for (int i = 0; i < behaviours.Length; i++)
            {
                MonoBehaviour b = behaviours[i];
                if (b == null) continue;
                if (foundLoop == null && b is ILoopContextProvider lp) foundLoop = lp;
                if (foundAudio == null && b is IAudioDirectorBridge ab) foundAudio = ab;
                if (foundAnomaly == null && b is IAnomalyDirectorBridge an) foundAnomaly = an;
                if (foundGame == null && b is IGameDirectorBridge gb) foundGame = gb;
                if (foundLighting == null && b is ILightingDirectorBridge lb) foundLighting = lb;
                if (_audioBridge == null && b is IObserverAudioBridge oa) _audioBridge = oa;
                if (_failureBridge == null && b is IObserverFailureBridge ofb) _failureBridge = ofb;
            }

            tensionDirector.SetIntegrations(foundLoop, foundAudio, foundAnomaly, foundGame, this, foundLighting);
        }

        private void SetAnimatorBool(int paramHash, bool value)
        {
            if (animator != null && animator.runtimeAnimatorController != null)
            {
                animator.SetBool(paramHash, value);
            }
        }

        private void TriggerAnimatorTrigger(int paramHash)
        {
            if (animator != null && animator.runtimeAnimatorController != null)
            {
                animator.SetTrigger(paramHash);
            }
        }
    }
}
