using System;
using System.Collections.Generic;
using EndlessHallway.Horror;
using EndlessHallway.Player;
using UnityEngine;

namespace EndlessHallway.Director
{
    /// <summary>
    /// Snapshot of all dynamic gameplay inputs driving normalized dread (0 to 100).
    /// </summary>
    [Serializable]
    public struct DreadInputSnapshot
    {
        public float TimeSinceLastScare;
        public float MovementSpeed;
        public bool IsSprinting;
        public bool IsLookingAtObserver;
        public float NormalizedDarkness;
        public int LoopNumber;
        public int RecentFailures;
        public float StandingStillTime;
    }

    /// <summary>
    /// Describes why an individual ScareEvent is currently eligible or rejected.
    /// </summary>
    public struct EventEligibilityInfo
    {
        public ScareEvent Event;
        public bool IsEligible;
        public string RejectionReason;
        public float RemainingCooldown;
    }

    /// <summary>
    /// Data-driven Tension Director controlling horror dread pacing, weighted scare scheduling,
    /// false-safety periods, silence drops, major scare cooldowns, and clean subsystem dispatch.
    /// </summary>
    public class TensionDirector : MonoBehaviour
    {
        [Header("Configuration")]
        [SerializeField] private TensionDirectorConfig config;
        [SerializeField] private List<ScareEvent> scareEvents = new List<ScareEvent>();

        [Header("Optional Scene Telemetry")]
        [SerializeField] private FirstPersonController playerController;
        [SerializeField] private Transform playerTransform;
        [SerializeField] private bool autoRunInUpdate = true;

        private readonly Dictionary<ScareEvent, float> _lastExecutedTimeByEvent = new Dictionary<ScareEvent, float>();
        private readonly Dictionary<ScareEvent, int> _occurrenceCountByEvent = new Dictionary<ScareEvent, int>();
        private readonly List<Light> _cachedSceneLights = new List<Light>();

        // Optional external manager bridges (safe when null)
        private ILoopContextProvider _loopProvider;
        private IAudioDirectorBridge _audioBridge;
        private IAnomalyDirectorBridge _anomalyBridge;
        private IGameDirectorBridge _gameBridge;
        private IObserverDirectorBridge _observerBridge;
        private ILightingDirectorBridge _lightingBridge;

        // Simulation state
        private float _simulatedTime;
        private float _currentDread;
        private float _targetDread;
        private float _lastScareTime = -999f;
        private float _lastMajorScareTime = -9999f;
        private bool _hasAnyScareOccurred;
        private bool _hasMajorScareOccurred;
        private ScareEventType _lastMajorScareType;
        private string _lastScareId = "None";
        private bool _hasFalseSafetyCompleted;
        private float _falseSafetyTimer;
        private bool _isSilenceDropping;
        private float _silenceCountdown;
        private ScareEvent _pendingSilenceEvent;

        private ScareEvent _scheduledEvent;
        private float _scheduleDelayTimer;
        private float _evaluationTimer;
        private float _standingStillDuration;
        private float _lightCacheRefreshTimer;
        private bool _hasManualSnapshotOverride;
        private DreadInputSnapshot _manualSnapshot;
        private string _playerStateLabel = "Idle";
        private Func<float> _random01Provider;

        // Horror layer: chapter profile, external gates (story-critical guard), handlers for new event types
        private ChapterHorrorProfile _chapterProfile;
        private readonly List<Func<ScareEvent, string>> _eligibilityGates = new List<Func<ScareEvent, string>>();
        private readonly Dictionary<ScareEventType, Func<ScareEvent, bool>> _eventHandlers = new Dictionary<ScareEventType, Func<ScareEvent, bool>>();
        private readonly List<ScareEvent> _candidateBuffer = new List<ScareEvent>();
        private float _majorBusyUntil = -1f;
        private string _lastRejectionSummary = "";

        public float CurrentDread => _currentDread;
        public float TargetDread => _targetDread;
        public int CurrentLoop => GetCurrentLoop();
        public int RecentFailures => GetRecentFailures();
        public string PlayerStateLabel => _playerStateLabel;
        public string LastScareId => _lastScareId;
        public ScareEvent ScheduledNextEvent => _scheduledEvent;
        public float RemainingScheduleSeconds => _scheduledEvent != null ? Mathf.Max(0f, _scheduleDelayTimer) : 0f;
        public float MajorScareCooldownRemaining => GetMajorScareCooldownRemaining();
        public bool IsFalseSafetyActive => _falseSafetyTimer > 0f;
        public bool HasFalseSafetyForMajorScare => _hasFalseSafetyCompleted;
        public bool IsInSilenceDrop => _isSilenceDropping;
        public TensionDirectorConfig Config => config;
        public IReadOnlyList<ScareEvent> ConfiguredEvents => scareEvents;
        public float SimulatedTime => _simulatedTime;
        public ChapterHorrorProfile ActiveChapterProfile => _chapterProfile;
        public bool IsMajorEventRunning => _simulatedTime < _majorBusyUntil;
        public string LastRejectionSummary => _lastRejectionSummary;

        public event Action<float> OnDreadChanged;
        public event Action<ScareEvent> OnScareExecuted;
        public event Action<ScareEvent, string> OnScareRejected;
        public event Action<float> OnSilenceDropRequested;
        public event Action<string> OnNoEventOutcome;

        private void Awake()
        {
            if (playerController == null)
            {
                playerController = FindAnyObjectByType<FirstPersonController>();
            }
            if (playerTransform == null && playerController != null)
            {
                playerTransform = playerController.transform;
            }
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<TensionDirectorConfig>();
            }

            _random01Provider = () => UnityEngine.Random.value;
            _currentDread = Mathf.Clamp(config.BaselineDread, 0f, config.MaxDread);
            _targetDread = _currentDread;
            RefreshSceneLights();
        }

        private void Update()
        {
            if (!autoRunInUpdate)
            {
                return;
            }
            if (_gameBridge != null && _gameBridge.IsGameplayPaused)
            {
                return;
            }

            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            StepDirector(dt);
        }

        /// <summary>
        /// Registers optional external subsystem bridges without creating fake stub implementations.
        /// </summary>
        public void SetIntegrations(
            ILoopContextProvider loopProvider = null,
            IAudioDirectorBridge audioBridge = null,
            IAnomalyDirectorBridge anomalyBridge = null,
            IGameDirectorBridge gameBridge = null,
            IObserverDirectorBridge observerBridge = null,
            ILightingDirectorBridge lightingBridge = null)
        {
            _loopProvider = loopProvider;
            _audioBridge = audioBridge;
            _anomalyBridge = anomalyBridge;
            _gameBridge = gameBridge;
            _observerBridge = observerBridge;
            _lightingBridge = lightingBridge;
        }

        /// <summary>
        /// Assigns configuration and ScareEvent list at runtime (useful for setup tools and unit tests).
        /// </summary>
        public void Initialize(TensionDirectorConfig directorConfig, IEnumerable<ScareEvent> eventsList, bool autoTick = true)
        {
            if (directorConfig != null)
            {
                config = directorConfig;
            }
            scareEvents.Clear();
            if (eventsList != null)
            {
                foreach (ScareEvent ev in eventsList)
                {
                    if (ev != null)
                    {
                        scareEvents.Add(ev);
                    }
                }
            }
            autoRunInUpdate = autoTick;
            _currentDread = Mathf.Clamp(config.BaselineDread, 0f, config.MaxDread);
            _targetDread = _currentDread;
        }

        /// <summary>
        /// Activates a chapter's horror profile: its events join the candidate list, its cooldown
        /// scale applies, and categories it does not allow are refused. Null clears it.
        /// </summary>
        public void SetChapterProfile(ChapterHorrorProfile profile)
        {
            if (_chapterProfile == profile) return;
            _chapterProfile = profile;
            if (_scheduledEvent != null && !IsCandidate(_scheduledEvent))
            {
                _scheduledEvent = null;
            }
            Debug.Log($"[Director] chapter profile={(profile != null ? profile.name : "None")} intensity={(profile != null ? profile.Intensity.ToString() : "-")}");
        }

        /// <summary>
        /// Adds a gate run after the built-in checks. Return a reason string to refuse, or null/empty to allow.
        /// </summary>
        public void AddEligibilityGate(Func<ScareEvent, string> gate)
        {
            if (gate != null && !_eligibilityGates.Contains(gate)) _eligibilityGates.Add(gate);
        }

        public void RemoveEligibilityGate(Func<ScareEvent, string> gate)
        {
            _eligibilityGates.Remove(gate);
        }

        /// <summary>
        /// Registers the presenter for an event type (hauntings, Observer watch, memories, elevator,
        /// signature scares). Returning true consumes the event; false falls through to the built-in bridges.
        /// </summary>
        public void RegisterEventHandler(ScareEventType type, Func<ScareEvent, bool> handler)
        {
            if (handler == null) _eventHandlers.Remove(type);
            else _eventHandlers[type] = handler;
        }

        public void UnregisterEventHandler(ScareEventType type, Func<ScareEvent, bool> handler)
        {
            if (_eventHandlers.TryGetValue(type, out Func<ScareEvent, bool> current) && current == handler)
            {
                _eventHandlers.Remove(type);
            }
        }

        public bool HasEventHandler(ScareEventType type) => _eventHandlers.ContainsKey(type);

        /// <summary>The director's own events plus the active chapter's, without duplicates.</summary>
        public IReadOnlyList<ScareEvent> GetCandidateEvents()
        {
            _candidateBuffer.Clear();
            foreach (ScareEvent ev in scareEvents)
            {
                if (ev != null && !_candidateBuffer.Contains(ev)) _candidateBuffer.Add(ev);
            }
            if (_chapterProfile != null)
            {
                foreach (ScareEvent ev in _chapterProfile.AllEvents())
                {
                    if (!_candidateBuffer.Contains(ev)) _candidateBuffer.Add(ev);
                }
            }
            return _candidateBuffer;
        }

        private bool IsCandidate(ScareEvent evt)
        {
            if (scareEvents.Contains(evt)) return true;
            if (_chapterProfile == null) return false;
            foreach (ScareEvent ev in _chapterProfile.AllEvents())
            {
                if (ev == evt) return true;
            }
            return false;
        }

        /// <summary>
        /// Overrides random [0..1) source for deterministic testing.
        /// </summary>
        public void SetRandomProvider(Func<float> randomProvider)
        {
            _random01Provider = randomProvider ?? (() => UnityEngine.Random.value);
        }

        /// <summary>
        /// Supplies an explicit input snapshot for deterministic automated testing.
        /// </summary>
        public void SetManualInputSnapshot(DreadInputSnapshot snapshot)
        {
            _hasManualSnapshotOverride = true;
            _manualSnapshot = snapshot;
        }

        /// <summary>
        /// Clears any manual input override and resumes live scene telemetry.
        /// </summary>
        public void ClearManualInputSnapshot()
        {
            _hasManualSnapshotOverride = false;
        }

        /// <summary>
        /// Grants or resets false-safety eligibility state for major scares.
        /// </summary>
        public void SetFalseSafetyState(bool active, bool completedWindow)
        {
            _falseSafetyTimer = active ? config.FalseSafetyRequiredSeconds : 0f;
            _hasFalseSafetyCompleted = completedWindow;
        }

        /// <summary>
        /// Advances director dread, timers, silence lead-ins, and event scheduling by deltaSeconds.
        /// </summary>
        public void StepDirector(float deltaSeconds)
        {
            if (deltaSeconds <= 0f || config == null)
            {
                return;
            }

            _simulatedTime += deltaSeconds;

            DreadInputSnapshot snapshot = _hasManualSnapshotOverride
                ? _manualSnapshot
                : SampleLiveInputs(deltaSeconds);

            UpdateDread(snapshot, deltaSeconds);
            UpdateFalseSafety(deltaSeconds);
            UpdateSilenceAndExecution(deltaSeconds);
        }

        /// <summary>
        /// Computes target dread (0 to 100) from all configured weights and curves.
        /// </summary>
        public float CalculateTargetDread(DreadInputSnapshot snapshot)
        {
            if (config == null)
            {
                return 0f;
            }

            float raw = config.BaselineDread;
            raw += config.TimeSinceScareWeight * EvaluateCurveSafe(config.TimeSinceScareCurve, snapshot.TimeSinceLastScare);
            raw += config.MovementSpeedWeight * EvaluateCurveSafe(config.MovementSpeedCurve, snapshot.MovementSpeed);
            if (snapshot.IsSprinting)
            {
                raw += config.SprintingWeight;
            }
            if (snapshot.IsLookingAtObserver)
            {
                raw += config.LookingAtObserverWeight;
            }
            raw += config.DarknessWeight * EvaluateCurveSafe(config.DarknessCurve, Mathf.Clamp01(snapshot.NormalizedDarkness));
            raw += config.LoopNumberWeight * EvaluateCurveSafe(config.LoopNumberCurve, Mathf.Max(1, snapshot.LoopNumber));
            raw += config.RecentFailuresWeight * EvaluateCurveSafe(config.RecentFailuresCurve, Mathf.Max(0, snapshot.RecentFailures));
            raw += config.StandingStillWeight * EvaluateCurveSafe(config.StandingStillCurve, Mathf.Max(0f, snapshot.StandingStillTime));

            float intensityScale = config.ScareIntensityMultiplier;
            if (_gameBridge != null)
            {
                intensityScale *= Mathf.Max(0.1f, _gameBridge.ScareIntensityMultiplier);
            }

            return Mathf.Clamp(raw * intensityScale, 0f, config.MaxDread);
        }

        /// <summary>
        /// Forces current dread directly (intended for setup/testing edge checks, always clamped 0..100).
        /// </summary>
        public void SetCurrentDreadImmediate(float value)
        {
            _currentDread = Mathf.Clamp(value, 0f, config != null ? config.MaxDread : 100f);
            _targetDread = _currentDread;
            OnDreadChanged?.Invoke(_currentDread);
        }

        /// <summary>
        /// Evaluates eligibility for every configured ScareEvent and populates diagnostic results.
        /// </summary>
        public void EvaluateAllEventEligibility(List<EventEligibilityInfo> results)
        {
            results.Clear();
            var candidates = new List<ScareEvent>(GetCandidateEvents());
            foreach (ScareEvent ev in candidates)
            {
                if (ev == null)
                {
                    continue;
                }
                bool ok = CheckEligibility(ev, out string reason, out float remCd);
                results.Add(new EventEligibilityInfo
                {
                    Event = ev,
                    IsEligible = ok,
                    RejectionReason = reason,
                    RemainingCooldown = remCd
                });
            }
        }

        /// <summary>
        /// Checks whether a single ScareEvent satisfies cooldown, loop, dread, occurrence, major scare, and precondition gates.
        /// </summary>
        public bool CheckEligibility(ScareEvent evt, out string rejectionReason, out float remainingCooldown)
        {
            rejectionReason = string.Empty;
            remainingCooldown = 0f;

            if (evt == null || evt.Weight <= 0f)
            {
                rejectionReason = "ZeroWeightOrNull";
                return false;
            }

            int loop = GetCurrentLoop();
            if (loop < evt.MinLoop || loop > evt.MaxLoop)
            {
                rejectionReason = "LoopRestriction";
                return false;
            }

            if (_currentDread < evt.MinDread)
            {
                rejectionReason = "InsufficientDread";
                return false;
            }

            remainingCooldown = GetRemainingEventCooldown(evt);
            if (remainingCooldown > 0f)
            {
                rejectionReason = "Cooldown";
                return false;
            }

            if (evt.MaxOccurrences > 0 && GetOccurrenceCount(evt) >= evt.MaxOccurrences)
            {
                rejectionReason = "MaxOccurrences";
                return false;
            }

            if (_chapterProfile != null && !_chapterProfile.AllowsCategory(evt.Category))
            {
                rejectionReason = "ChapterCategoryBlocked";
                return false;
            }

            if (evt.OncePerRun && ScareHistory.HasPlayed(evt))
            {
                rejectionReason = "AlreadyPlayedThisRun";
                return false;
            }

            if (!PassesStoryFlags(evt, out string flagReason))
            {
                rejectionReason = flagReason;
                return false;
            }

            if (evt.Category >= HorrorCategory.Major && IsMajorEventRunning)
            {
                remainingCooldown = _majorBusyUntil - _simulatedTime;
                rejectionReason = "MajorEventRunning";
                return false;
            }

            if (evt.IsMajorScare)
            {
                float majorRem = GetMajorScareCooldownRemaining();
                if (majorRem > 0f)
                {
                    remainingCooldown = majorRem;
                    rejectionReason = "MajorScareCooldown";
                    return false;
                }
                if (_hasMajorScareOccurred && evt.EventType == _lastMajorScareType)
                {
                    rejectionReason = "ConsecutiveMajorRepeat";
                    return false;
                }
                if (!_hasFalseSafetyCompleted)
                {
                    rejectionReason = "RequiresFalseSafety";
                    return false;
                }
            }

            if (!EvaluatePrecondition(evt, out string preReason))
            {
                rejectionReason = preReason;
                return false;
            }

            for (int i = 0; i < _eligibilityGates.Count; i++)
            {
                string gateReason = _eligibilityGates[i](evt);
                if (!string.IsNullOrEmpty(gateReason))
                {
                    rejectionReason = gateReason;
                    return false;
                }
            }

            return true;
        }

        private static bool PassesStoryFlags(ScareEvent evt, out string reason)
        {
            reason = string.Empty;
            string[] required = evt.RequiredStoryFlags;
            string[] blocked = evt.BlockedStoryFlags;
            if (required.Length == 0 && blocked.Length == 0) return true;

            EndlessHallway.Progression.GameSession session = EndlessHallway.Progression.GameSession.Instance;
            for (int i = 0; i < required.Length; i++)
            {
                if (string.IsNullOrEmpty(required[i])) continue;
                if (session == null || !session.HasStoryFlag(required[i]))
                {
                    reason = "StoryFlagMissing:" + required[i];
                    return false;
                }
            }
            for (int i = 0; i < blocked.Length; i++)
            {
                if (!string.IsNullOrEmpty(blocked[i]) && session != null && session.HasStoryFlag(blocked[i]))
                {
                    reason = "StoryFlagBlocked:" + blocked[i];
                    return false;
                }
            }
            return true;
        }

        /// <summary>
        /// Attempts to evaluate a corridor anomaly check. Enforces at least 30% nothing-different outcomes.
        /// Returns true if an anomaly/scare should trigger, false if nothing should change.
        /// </summary>
        public bool EvaluateCorridorAnomalyCheck(out string outcomeReason)
        {
            float noEventChance = Mathf.Max(0.30f, config != null ? config.NoEventAnomalyRatio : 0.35f);
            float roll = Mathf.Clamp01(_random01Provider != null ? _random01Provider() : UnityEngine.Random.value);
            if (roll < noEventChance)
            {
                outcomeReason = "NothingDifferentPacing";
                LogNoEvent(outcomeReason);
                OnNoEventOutcome?.Invoke(outcomeReason);
                return false;
            }

            if (_scheduledEvent != null || _falseSafetyTimer > 0f)
            {
                outcomeReason = "PacingWindowReserved";
                LogNoEvent(outcomeReason);
                OnNoEventOutcome?.Invoke(outcomeReason);
                return false;
            }

            outcomeReason = "AnomalyAllowed";
            return true;
        }

        /// <summary>
        /// Evaluates all events, logs rejections if needed, and picks one eligible event via weighted random selection.
        /// May return null when a no-event pacing outcome or no eligible event occurs.
        /// </summary>
        public ScareEvent SelectNextEligibleEvent(bool allowNoEventOutcome = true, bool logRejections = false)
        {
            if (allowNoEventOutcome)
            {
                float noEventChance = Mathf.Max(0.30f, config != null ? config.NoEventAnomalyRatio : 0.35f);
                float roll = Mathf.Clamp01(_random01Provider != null ? _random01Provider() : UnityEngine.Random.value);
                if (roll < noEventChance)
                {
                    LogNoEvent("NothingDifferentPacing");
                    OnNoEventOutcome?.Invoke("NothingDifferentPacing");
                    return null;
                }
            }

            var eligible = new List<ScareEvent>();
            float totalWeight = 0f;
            var rejectionSummary = new System.Text.StringBuilder();

            var candidates = new List<ScareEvent>(GetCandidateEvents());
            foreach (ScareEvent ev in candidates)
            {
                if (ev == null) continue;
                if (CheckEligibility(ev, out string reason, out _))
                {
                    eligible.Add(ev);
                    totalWeight += ev.Weight;
                }
                else
                {
                    if (rejectionSummary.Length < 600) rejectionSummary.Append(ev.EventId).Append('=').Append(reason).Append(' ');
                    if (logRejections)
                    {
                        LogRejected(ev, reason);
                        OnScareRejected?.Invoke(ev, reason);
                    }
                }
            }
            _lastRejectionSummary = rejectionSummary.ToString();

            // Story-critical events pre-empt everything else; otherwise selection stays weighted.
            HorrorCategory top = HorrorCategory.Ambient;
            foreach (ScareEvent ev in eligible) if (ev.Category > top) top = ev.Category;
            if (top == HorrorCategory.StoryCritical)
            {
                eligible.RemoveAll(ev => ev.Category != HorrorCategory.StoryCritical);
                totalWeight = 0f;
                foreach (ScareEvent ev in eligible) totalWeight += ev.Weight;
            }

            if (eligible.Count == 0 || totalWeight <= 0f)
            {
                LogNoEvent("NoEligibleEvents");
                OnNoEventOutcome?.Invoke("NoEligibleEvents");
                return null;
            }

            // Avoid immediate back-to-back minor pattern repetition when alternatives exist
            if (eligible.Count > 1 && !string.IsNullOrEmpty(_lastScareId))
            {
                float filteredWeight = 0f;
                var filtered = new List<ScareEvent>(eligible.Count);
                foreach (ScareEvent ev in eligible)
                {
                    if (ev.EventId != _lastScareId)
                    {
                        filtered.Add(ev);
                        filteredWeight += ev.Weight;
                    }
                }
                if (filtered.Count > 0 && filteredWeight > 0f)
                {
                    eligible = filtered;
                    totalWeight = filteredWeight;
                }
            }

            float pick = Mathf.Clamp01(_random01Provider != null ? _random01Provider() : UnityEngine.Random.value) * totalWeight;
            float accum = 0f;
            foreach (ScareEvent ev in eligible)
            {
                accum += ev.Weight;
                if (pick <= accum)
                {
                    return ev;
                }
            }
            return eligible[eligible.Count - 1];
        }

        /// <summary>
        /// Evaluates preconditions and executes a scare event immediately (or rejects if ineligible).
        /// </summary>
        public bool TryExecuteScare(ScareEvent evt, bool bypassScheduleCheck = false)
        {
            if (evt == null)
            {
                return false;
            }

            if (!CheckEligibility(evt, out string reason, out _))
            {
                LogRejected(evt, reason);
                OnScareRejected?.Invoke(evt, reason);
                return false;
            }

            if (!bypassScheduleCheck && evt.RequiresSilenceDrop && !_isSilenceDropping)
            {
                BeginSilenceDrop(evt);
                return true;
            }

            ExecuteDispatchedEvent(evt);
            return true;
        }

        private void UpdateDread(DreadInputSnapshot snapshot, float dt)
        {
            _targetDread = CalculateTargetDread(snapshot);
            float rate = _targetDread >= _currentDread ? config.DreadRiseRatePerSecond : config.DreadDecayRatePerSecond;
            float prev = _currentDread;
            _currentDread = Mathf.Clamp(Mathf.MoveTowards(_currentDread, _targetDread, rate * dt), 0f, config.MaxDread);
            if (!Mathf.Approximately(prev, _currentDread))
            {
                OnDreadChanged?.Invoke(_currentDread);
            }
        }

        private void UpdateFalseSafety(float dt)
        {
            if (_falseSafetyTimer > 0f)
            {
                _falseSafetyTimer -= dt;
                if (_falseSafetyTimer <= 0f)
                {
                    _falseSafetyTimer = 0f;
                    _hasFalseSafetyCompleted = true;
                }
            }
        }

        private void UpdateSilenceAndExecution(float dt)
        {
            if (_isSilenceDropping)
            {
                _silenceCountdown -= dt;
                if (_silenceCountdown <= 0f)
                {
                    _isSilenceDropping = false;
                    ScareEvent ready = _pendingSilenceEvent;
                    _pendingSilenceEvent = null;
                    if (ready != null)
                    {
                        if (CheckEligibility(ready, out string reason, out _))
                        {
                            ExecuteDispatchedEvent(ready);
                        }
                        else
                        {
                            LogRejected(ready, reason);
                            OnScareRejected?.Invoke(ready, reason);
                        }
                    }
                }
                return;
            }

            if (_scheduledEvent != null)
            {
                _scheduleDelayTimer -= dt;
                if (_scheduleDelayTimer <= 0f)
                {
                    ScareEvent toRun = _scheduledEvent;
                    _scheduledEvent = null;

                    if (toRun.RequiresSilenceDrop)
                    {
                        BeginSilenceDrop(toRun);
                    }
                    else
                    {
                        TryExecuteScare(toRun, true);
                    }
                }
                return;
            }

            if (_falseSafetyTimer > 0f)
            {
                return;
            }

            _evaluationTimer -= dt;
            if (_evaluationTimer <= 0f)
            {
                _evaluationTimer = config.EvaluationIntervalSeconds;
                ScareEvent picked = SelectNextEligibleEvent(true, false);
                if (picked != null)
                {
                    ScheduleEvent(picked);
                }
            }
        }

        private void ScheduleEvent(ScareEvent evt)
        {
            _scheduledEvent = evt;
            float t = Mathf.Clamp01(_random01Provider != null ? _random01Provider() : UnityEngine.Random.value);
            _scheduleDelayTimer = Mathf.Lerp(config.MinScheduleDelaySeconds, config.MaxScheduleDelaySeconds, t);
            Debug.Log($"[Director] dread={Mathf.RoundToInt(_currentDread)} next={evt.EventId} in {Mathf.CeilToInt(_scheduleDelayTimer)}s");
        }

        private void BeginSilenceDrop(ScareEvent evt)
        {
            float lead = evt.SilenceLeadSeconds > 0f ? evt.SilenceLeadSeconds : config.DefaultSilenceDropSeconds;
            _isSilenceDropping = true;
            _silenceCountdown = lead;
            _pendingSilenceEvent = evt;
            _audioBridge?.TriggerSilenceDrop(lead);
            OnSilenceDropRequested?.Invoke(lead);
        }

        private void ExecuteDispatchedEvent(ScareEvent evt)
        {
            _lastExecutedTimeByEvent[evt] = _simulatedTime;
            _occurrenceCountByEvent[evt] = GetOccurrenceCount(evt) + 1;
            _lastScareTime = _simulatedTime;
            _hasAnyScareOccurred = true;
            _lastScareId = evt.EventId;

            if (evt.OncePerRun)
            {
                ScareHistory.MarkPlayed(evt);
            }
            if (evt.Category >= HorrorCategory.Major)
            {
                _majorBusyUntil = _simulatedTime + Mathf.Max(1f, evt.EventDurationSeconds);
            }

            if (evt.EventType == ScareEventType.FalseSafety)
            {
                _falseSafetyTimer = evt.EventDurationSeconds > 0f ? evt.EventDurationSeconds : config.FalseSafetyRequiredSeconds;
                _hasFalseSafetyCompleted = false;
            }
            else if (evt.IsMajorScare)
            {
                _lastMajorScareTime = _simulatedTime;
                _hasMajorScareOccurred = true;
                _lastMajorScareType = evt.EventType;
                _hasFalseSafetyCompleted = false;
            }

            DispatchToIntegrations(evt);
            Debug.Log($"[Director] event={evt.EventId} type={evt.EventType} category={evt.Category} chapter={(_chapterProfile != null ? _chapterProfile.Chapter : 0)} executed");
            OnScareExecuted?.Invoke(evt);
        }

        private void DispatchToIntegrations(ScareEvent evt)
        {
            if (_eventHandlers.TryGetValue(evt.EventType, out Func<ScareEvent, bool> handler))
            {
                bool handled = false;
                try
                {
                    handled = handler(evt);
                }
                catch (Exception ex)
                {
                    Debug.LogException(ex);
                }
                if (handled)
                {
                    return;
                }
                // Declined: fall through to the built-in bridges (e.g. AudioManager for plain stingers).
            }

            switch (evt.EventType)
            {
                case ScareEventType.AudioStinger:
                    _audioBridge?.PlayScareAudio(evt);
                    break;

                case ScareEventType.LightFlicker:
                case ScareEventType.Blackout:
                    _lightingBridge?.TriggerLightingEvent(evt);
                    _audioBridge?.PlayScareAudio(evt);
                    break;

                case ScareEventType.ObserverAppearance:
                    _observerBridge?.TriggerObserverAppearance(evt);
                    _audioBridge?.PlayScareAudio(evt);
                    break;

                case ScareEventType.FullChase:
                    _observerBridge?.TriggerFullChase(evt);
                    _audioBridge?.PlayScareAudio(evt);
                    break;

                case ScareEventType.PropMove:
                case ScareEventType.FoldHallway:
                    _anomalyBridge?.ExecuteAnomalyScare(evt);
                    _audioBridge?.PlayScareAudio(evt);
                    break;

                case ScareEventType.FalseSafety:
                    _lightingBridge?.TriggerLightingEvent(evt);
                    break;
            }
        }

        private bool EvaluatePrecondition(ScareEvent evt, out string failureReason)
        {
            failureReason = string.Empty;
            switch (evt.RequiredPrecondition)
            {
                case ScarePrecondition.None:
                    return true;

                case ScarePrecondition.RequiresCorridorLocation:
                    bool inCorridor = _loopProvider != null
                        ? _loopProvider.IsPlayerInCorridor
                        : IsPlayerPhysicallyInCorridor();
                    if (!inCorridor)
                    {
                        failureReason = "Precondition_NotInCorridor";
                        return false;
                    }
                    return true;

                case ScarePrecondition.RequiresMinimumDarkness:
                    float darkness = _hasManualSnapshotOverride
                        ? _manualSnapshot.NormalizedDarkness
                        : SampleEnvironmentDarkness();
                    if (darkness < evt.RequiredMinDarkness)
                    {
                        failureReason = "Precondition_TooBright";
                        return false;
                    }
                    return true;

                case ScarePrecondition.RequiresPriorMinorScare:
                    if (!_hasAnyScareOccurred)
                    {
                        failureReason = "Precondition_NoPriorScare";
                        return false;
                    }
                    return true;

                case ScarePrecondition.RequiresLoopFailureHistory:
                    if (GetRecentFailures() <= 0)
                    {
                        failureReason = "Precondition_NoFailureHistory";
                        return false;
                    }
                    return true;

                case ScarePrecondition.RequiresFalseSafetyActive:
                    if (!_hasFalseSafetyCompleted)
                    {
                        failureReason = "Precondition_FalseSafetyNotCompleted";
                        return false;
                    }
                    return true;

                case ScarePrecondition.RequiresObserverReady:
                    if (_observerBridge != null && !_observerBridge.CanSpawnObserver)
                    {
                        failureReason = "Precondition_ObserverNotReady";
                        return false;
                    }
                    return true;

                default:
                    return true;
            }
        }

        private DreadInputSnapshot SampleLiveInputs(float dt)
        {
            float speed = 0f;
            bool isSprinting = false;
            bool isCrouching = false;

            if (playerController != null)
            {
                isSprinting = playerController.IsSprinting;
                isCrouching = playerController.IsCrouching;
                var cc = playerController.GetComponent<CharacterController>();
                if (cc != null)
                {
                    Vector3 hv = new Vector3(cc.velocity.x, 0f, cc.velocity.z);
                    speed = hv.magnitude;
                }
            }

            if (speed < config.StandingStillSpeedThreshold)
            {
                _standingStillDuration += dt;
                _playerStateLabel = isCrouching ? "Crouching (Still)" : $"Standing Still ({_standingStillDuration:F0}s)";
            }
            else
            {
                _standingStillDuration = 0f;
                _playerStateLabel = isSprinting ? "Sprinting" : (isCrouching ? "Crouching" : "Walking");
            }

            float timeSinceScare = _hasAnyScareOccurred ? (_simulatedTime - _lastScareTime) : _simulatedTime;

            return new DreadInputSnapshot
            {
                TimeSinceLastScare = timeSinceScare,
                MovementSpeed = speed,
                IsSprinting = isSprinting,
                IsLookingAtObserver = _observerBridge != null && _observerBridge.IsPlayerLookingAtObserver,
                NormalizedDarkness = SampleEnvironmentDarkness(),
                LoopNumber = GetCurrentLoop(),
                RecentFailures = GetRecentFailures(),
                StandingStillTime = _standingStillDuration
            };
        }

        private float SampleEnvironmentDarkness()
        {
            if (_lightingBridge != null && playerTransform != null)
            {
                return Mathf.Clamp01(_lightingBridge.GetNormalizedDarknessAt(playerTransform.position));
            }
            if (playerTransform == null)
            {
                return 0.5f;
            }

            _lightCacheRefreshTimer -= Time.deltaTime;
            if (_lightCacheRefreshTimer <= 0f || _cachedSceneLights.Count == 0)
            {
                RefreshSceneLights();
                _lightCacheRefreshTimer = 5f;
            }

            Vector3 pos = playerTransform.position + Vector3.up;
            float accumLight = 0f;
            float radius = config.LightSampleRadiusMeters;

            for (int i = 0; i < _cachedSceneLights.Count; i++)
            {
                Light l = _cachedSceneLights[i];
                if (l == null || !l.enabled || l.type != LightType.Point) continue;
                float d = Vector3.Distance(pos, l.transform.position);
                float maxRange = Mathf.Min(radius, l.range);
                if (d < maxRange)
                {
                    float atten = 1f - (d / Mathf.Max(0.1f, maxRange));
                    accumLight += l.intensity * atten * atten;
                }
            }

            float normalizedBrightness = Mathf.Clamp01(accumLight / Mathf.Max(0.1f, config.ReferenceBrightLightIntensity));
            return 1f - normalizedBrightness;
        }

        private void RefreshSceneLights()
        {
            _cachedSceneLights.Clear();
            Light[] all = FindObjectsByType<Light>(FindObjectsSortMode.None);
            _cachedSceneLights.AddRange(all);
        }

        private bool IsPlayerPhysicallyInCorridor()
        {
            if (playerTransform == null)
            {
                return true;
            }
            Vector3 p = playerTransform.position;
            return p.z >= 2f && p.z <= 62f && Mathf.Abs(p.x) <= 2.3f;
        }

        private int GetCurrentLoop()
        {
            return _loopProvider != null ? Mathf.Max(1, _loopProvider.CurrentLoop) : 1;
        }

        private int GetRecentFailures()
        {
            return _loopProvider != null ? Mathf.Max(0, _loopProvider.RecentFailedLoops) : 0;
        }

        public float GetRemainingEventCooldown(ScareEvent evt)
        {
            if (evt == null || evt.CooldownSeconds <= 0f) return 0f;
            if (!_lastExecutedTimeByEvent.TryGetValue(evt, out float lastTime)) return 0f;
            float scale = _chapterProfile != null ? _chapterProfile.CooldownScale : 1f;
            return Mathf.Max(0f, (lastTime + evt.CooldownSeconds * scale) - _simulatedTime);
        }

        public float GetMajorScareCooldownRemaining()
        {
            if (!_hasMajorScareOccurred || config == null) return 0f;
            return Mathf.Max(0f, (_lastMajorScareTime + config.MajorScareMinCooldownSeconds) - _simulatedTime);
        }

        public int GetOccurrenceCount(ScareEvent evt)
        {
            return evt != null && _occurrenceCountByEvent.TryGetValue(evt, out int count) ? count : 0;
        }

        private static float EvaluateCurveSafe(AnimationCurve curve, float value)
        {
            return curve != null && curve.length > 0 ? Mathf.Clamp01(curve.Evaluate(value)) : 0f;
        }

        private static void LogRejected(ScareEvent evt, string reason)
        {
            Debug.Log($"[Director] event={evt.EventId} rejected reason={reason}");
        }

        private static void LogNoEvent(string reason)
        {
            Debug.Log($"[Director] event=None reason={reason}");
        }
    }
}
