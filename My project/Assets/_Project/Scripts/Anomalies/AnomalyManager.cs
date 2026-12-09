using System;
using System.Collections.Generic;
using UnityEngine;
using EndlessHallway.Audio;
using EndlessHallway.Director;
using EndlessHallway.Lighting;
using EndlessHallway.Observer;

namespace EndlessHallway.Anomalies
{
    /// <summary>
    /// Coordinates all 20 Phase 5 anomaly definitions, controlled loop-scaled weighted selection,
    /// cooldowns, genuine >=30% no-anomaly outcomes, Director scare integration, and deterministic restoration.
    /// </summary>
    [DisallowMultipleComponent]
    public class AnomalyManager : MonoBehaviour, IAnomalyDirectorBridge
    {
        [Header("20 Anomaly Definitions")]
        [SerializeField] private List<AnomalyDefinition> definitions = new List<AnomalyDefinition>();

        [Header("Distribution & Fairness")]
        [SerializeField, Range(0.30f, 0.70f)] private float minNoAnomalyProbability = 0.35f;
        [SerializeField, Range(0.30f, 0.75f)] private float earlyLoopNoAnomalyProbability = 0.42f;
        [SerializeField, Min(1)] private int globalHistorySize = 4;

        [Header("Shared Scene References & Anomaly Assets")]
        [SerializeField] private NoticeboardPinSystem noticeboardPinSystem;
        [SerializeField] private ObserverAI observerAI;
        [SerializeField] private AudioManager audioManager;
        [SerializeField] private LightingController lightingController;
        [SerializeField] private CameraHorrorController cameraHorrorController;
        [SerializeField] private Transform playerTransform;
        [SerializeField] private Camera playerCamera;

        [Header("Materials & Prefabs for Reversibility")]
        [SerializeField] private Material alternatePortraitMaterial;
        [SerializeField] private Material wrongPlaque241Material;
        [SerializeField] private Material wrongWallpaperMaterial;
        [SerializeField] private Material bloodMarkMaterial;
        [SerializeField] private Material alteredNoticeMaterial;
        [SerializeField] private Material rewrittenReportMaterial;
        [SerializeField] private Material arachnidMaterial;
        [SerializeField] private GameObject pushPinPrefab;
        [SerializeField] private Material pushPinRedMaterial;
        [SerializeField] private Material pushPinSteelMaterial;
        [SerializeField] private AudioClip canRollClip;
        [SerializeField] private AudioClip arachnidRustleClip;

        private readonly Dictionary<AnomalyId, IAnomalyHandler> _handlers = new Dictionary<AnomalyId, IAnomalyHandler>();
        private readonly Dictionary<AnomalyId, int> _cooldownRemainingById = new Dictionary<AnomalyId, int>();
        private readonly Queue<AnomalyId> _recentHistory = new Queue<AnomalyId>();
        private readonly List<AnomalyId> _activeAnomalies = new List<AnomalyId>();
        private readonly SceneSnapshotRestorer _snapshotRestorer = new SceneSnapshotRestorer();
        private readonly AnomalyExecutionContext _context = new AnomalyExecutionContext();

        private Func<float> _random01Provider = () => UnityEngine.Random.value;
        private AnomalyDefinition _currentSelectedDefinition;
        private string _lastResetResult = "None";
        private int _totalRollsCount;
        private int _noAnomalyRollsCount;

        public event Action<AnomalyId> OnAnomalyActivated;
        public event Action OnAnomaliesRestored;

        public IReadOnlyList<AnomalyDefinition> Definitions => definitions;
        public int DefinitionCount => definitions.Count;
        public AnomalyId ActiveAnomalyId => _activeAnomalies.Count > 0 ? _activeAnomalies[0] : AnomalyId.None;
        public AnomalyDefinition CurrentSelectedDefinition => _currentSelectedDefinition;
        public bool HasActiveAnomaly => _activeAnomalies.Count > 0;
        public float ConfiguredNoAnomalyProbability => Mathf.Max(0.30f, minNoAnomalyProbability);
        public string LastResetResult => _lastResetResult;
        public int TotalRollsCount => _totalRollsCount;
        public int NoAnomalyRollsCount => _noAnomalyRollsCount;
        public SceneSnapshotRestorer SnapshotRestorer => _snapshotRestorer;

        private void Awake()
        {
            InitializeHandlers();
            SyncContext();
        }

        private void Start()
        {
            BindSceneReferences();
            SyncContext();
            if (noticeboardPinSystem != null)
            {
                noticeboardPinSystem.ConfigureRuntimeAssets(
                    alteredNoticeMaterial,
                    rewrittenReportMaterial,
                    pushPinPrefab,
                    pushPinRedMaterial,
                    pushPinSteelMaterial);
            }
        }

        private void Update()
        {
            if (_activeAnomalies.Count == 0) return;

            SyncContext();
            float dt = Time.deltaTime;
            for (int i = 0; i < _activeAnomalies.Count; i++)
            {
                if (_handlers.TryGetValue(_activeAnomalies[i], out IAnomalyHandler handler) && handler.IsActive)
                {
                    handler.Tick(_context, dt);
                }
            }
        }

        private void OnDisable()
        {
            if (gameObject.scene.isLoaded)
            {
                DeactivateAndRestoreAll(true);
            }
        }

        public void SetRandomProvider(Func<float> randomProvider)
        {
            _random01Provider = randomProvider ?? (() => UnityEngine.Random.value);
        }

        public void SetDependencies(
            NoticeboardPinSystem pinSystem,
            ObserverAI observer,
            AudioManager audio,
            LightingController lighting,
            CameraHorrorController camHorror,
            Transform player,
            Camera cam)
        {
            if (pinSystem != null) noticeboardPinSystem = pinSystem;
            if (observer != null) observerAI = observer;
            if (audio != null) audioManager = audio;
            if (lighting != null) lightingController = lighting;
            if (camHorror != null) cameraHorrorController = camHorror;
            if (player != null) playerTransform = player;
            if (cam != null) playerCamera = cam;
            SyncContext();
        }

        public void SetDefinitions(IEnumerable<AnomalyDefinition> defs)
        {
            definitions.Clear();
            if (defs != null)
            {
                foreach (AnomalyDefinition d in defs)
                {
                    if (d != null) definitions.Add(d);
                }
            }
            InitializeHandlers();
        }

        /// <summary>
        /// Ensures every one of the 20 anomaly IDs is registered with its concrete reversible handler.
        /// </summary>
        public void InitializeHandlers()
        {
            if (_handlers.Count >= 20) return;

            RegisterHandler(new PaintingEyesAnomalyHandler());
            RegisterHandler(new PaintingDisappearanceAnomalyHandler());
            RegisterHandler(new WrongPaintingAnomalyHandler());
            RegisterHandler(new ElevatorOpenAnomalyHandler());
            RegisterHandler(new ElevatorLightAnomalyHandler());
            RegisterHandler(new OpenRoomDoorAnomalyHandler());
            RegisterHandler(new WrongRoomNumberAnomalyHandler());
            RegisterHandler(new DistantFigureAnomalyHandler());
            RegisterHandler(new MovingChairAnomalyHandler());
            RegisterHandler(new MissingFurnitureAnomalyHandler());
            RegisterHandler(new WrongWallpaperAnomalyHandler());
            RegisterHandler(new BloodMarkAnomalyHandler());
            RegisterHandler(new NoticeboardChangeAnomalyHandler());
            RegisterHandler(new MissingPinAnomalyHandler());
            RegisterHandler(new ExtraPinAnomalyHandler());
            RegisterHandler(new WheelchairAnomalyHandler());
            RegisterHandler(new RollingCanAnomalyHandler());
            RegisterHandler(new BlackoutAnomalyHandler());
            RegisterHandler(new ArachnidAnomalyHandler());
            RegisterHandler(new IncidentReportRewriteAnomalyHandler());
        }

        /// <summary>
        /// Evaluates a loop roll: advances cooldowns, preserves >=30% genuine no-anomaly outcomes,
        /// selects an eligible weighted anomaly if triggered, and activates it cleanly.
        /// </summary>
        public AnomalyId PrepareLoopOutcome(int loopNumber, bool? forceNoAnomaly = null, AnomalyId? forcedAnomalyId = null)
        {
            DeactivateAndRestoreAll(false);
            DecrementCooldowns();
            _totalRollsCount++;

            if (forcedAnomalyId.HasValue && forcedAnomalyId.Value != AnomalyId.None)
            {
                if (ActivateAnomalyById(forcedAnomalyId.Value, true))
                {
                    return forcedAnomalyId.Value;
                }
            }

            if (forceNoAnomaly == true)
            {
                _noAnomalyRollsCount++;
                _currentSelectedDefinition = null;
                return AnomalyId.None;
            }

            float noAnomalyChance = GetEffectiveNoAnomalyProbability(loopNumber);
            if (forceNoAnomaly != false && NextRandom01() < noAnomalyChance)
            {
                _noAnomalyRollsCount++;
                _currentSelectedDefinition = null;
                return AnomalyId.None;
            }

            List<AnomalyDefinition> eligible = CollectEligibleDefinitions(loopNumber);
            if (eligible.Count == 0)
            {
                _noAnomalyRollsCount++;
                _currentSelectedDefinition = null;
                return AnomalyId.None;
            }

            AnomalyDefinition chosen = SelectWeighted(eligible);
            if (chosen == null || !ActivateAnomalyById(chosen.AnomalyId, false))
            {
                _noAnomalyRollsCount++;
                _currentSelectedDefinition = null;
                return AnomalyId.None;
            }

            return chosen.AnomalyId;
        }

        public bool ActivateAnomalyById(AnomalyId id, bool ignoreCooldown = true)
        {
            if (id == AnomalyId.None) return false;

            InitializeHandlers();
            BindSceneReferences();
            SyncContext();

            if (!ignoreCooldown && IsOnCooldown(id))
            {
                return false;
            }

            if (!IsCompatibleWithActive(id))
            {
                return false;
            }

            if (!_handlers.TryGetValue(id, out IAnomalyHandler handler))
            {
                return false;
            }

            if (!handler.Activate(_context))
            {
                return false;
            }

            if (!_activeAnomalies.Contains(id))
            {
                _activeAnomalies.Add(id);
            }

            _currentSelectedDefinition = FindDefinition(id);
            int cd = _currentSelectedDefinition != null ? _currentSelectedDefinition.CooldownLoops : 2;
            _cooldownRemainingById[id] = Mathf.Max(1, cd);

            _recentHistory.Enqueue(id);
            while (_recentHistory.Count > Mathf.Max(1, globalHistorySize))
            {
                _recentHistory.Dequeue();
            }

            OnAnomalyActivated?.Invoke(id);
            return true;
        }

        public bool AreAnomaliesCompatible(AnomalyId first, AnomalyId second)
        {
            if (first == AnomalyId.None || second == AnomalyId.None) return true;
            if (first == second) return false;

            AnomalyDefinition defA = FindDefinition(first);
            if (defA != null)
            {
                for (int i = 0; i < defA.IncompatibleAnomalies.Count; i++)
                {
                    if (defA.IncompatibleAnomalies[i] == second) return false;
                }
            }

            AnomalyDefinition defB = FindDefinition(second);
            if (defB != null)
            {
                for (int i = 0; i < defB.IncompatibleAnomalies.Count; i++)
                {
                    if (defB.IncompatibleAnomalies[i] == first) return false;
                }
            }

            return true;
        }

        public bool IsOnCooldown(AnomalyId id)
        {
            return _cooldownRemainingById.TryGetValue(id, out int rem) && rem > 0;
        }

        public int GetCooldownRemaining(AnomalyId id)
        {
            return _cooldownRemainingById.TryGetValue(id, out int rem) ? rem : 0;
        }

        public void DeactivateAndRestoreAll(bool clearNarrativeFailureMarks = false)
        {
            SyncContext();
            for (int i = _activeAnomalies.Count - 1; i >= 0; i--)
            {
                if (_handlers.TryGetValue(_activeAnomalies[i], out IAnomalyHandler handler))
                {
                    handler.Restore(_context);
                }
            }
            _activeAnomalies.Clear();
            _currentSelectedDefinition = null;

            _snapshotRestorer.RestoreAll();
            if (noticeboardPinSystem != null)
            {
                noticeboardPinSystem.RestoreToBaseline(clearNarrativeFailureMarks);
            }

            _lastResetResult = $"Restored {_snapshotRestorer.SnapshotCount} snapshots cleanly";
            OnAnomaliesRestored?.Invoke();
        }

        public bool ExecuteAnomalyScare(ScareEvent scareEvent)
        {
            if (scareEvent == null) return false;

            // Never corrupt a genuine No-Anomaly loop's player decision state with a random Director scare.
            if (scareEvent.EventType == ScareEventType.FoldHallway)
            {
                cameraHorrorController?.TriggerHallwayFoldPulse(1.4f);
                return true;
            }

            if (scareEvent.EventType == ScareEventType.PropMove)
            {
                Vector3 cuePos = playerTransform != null ? playerTransform.position + playerTransform.forward * 7f : Vector3.zero;
                audioManager?.PlayPsychologicalCue(PsychologicalCueType.UnexplainedFootstep, cuePos);
                return true;
            }

            return false;
        }

        public AnomalyDefinition FindDefinition(AnomalyId id)
        {
            for (int i = 0; i < definitions.Count; i++)
            {
                if (definitions[i] != null && definitions[i].AnomalyId == id)
                {
                    return definitions[i];
                }
            }
            return null;
        }

        /// <summary>
        /// ANOM_04 (elevator gate standing open) is unfair now that the elevator is the way forward:
        /// the player always steps out of an open gate. It can still be forced (tests, debug), never rolled.
        /// </summary>
        public static bool IsRetiredFromRandomSelection(AnomalyId id)
        {
            return id == AnomalyId.Anomaly04_ElevatorOpen;
        }

        public float GetEffectiveNoAnomalyProbability(int loopNumber)
        {
            float baseMin = Mathf.Max(0.30f, minNoAnomalyProbability);
            float early = Mathf.Max(baseMin, earlyLoopNoAnomalyProbability);
            if (loopNumber <= 2) return early;
            float t = Mathf.Clamp01((loopNumber - 2f) / 6f);
            return Mathf.Max(0.30f, Mathf.Lerp(early, baseMin, t));
        }

        private void RegisterHandler(IAnomalyHandler handler)
        {
            if (handler != null)
            {
                _handlers[handler.Id] = handler;
            }
        }

        private List<AnomalyDefinition> CollectEligibleDefinitions(int loopNumber)
        {
            List<AnomalyDefinition> eligible = new List<AnomalyDefinition>();
            for (int i = 0; i < definitions.Count; i++)
            {
                AnomalyDefinition def = definitions[i];
                if (def == null || def.AnomalyId == AnomalyId.None) continue;
                if (IsRetiredFromRandomSelection(def.AnomalyId)) continue;
                if (loopNumber < def.MinLoop || loopNumber > def.MaxLoop) continue;
                if (noticeboardPinSystem != null && noticeboardPinSystem.HasNarrativeFailureMarks &&
                    (def.AnomalyId == AnomalyId.Anomaly14_MissingPin || def.AnomalyId == AnomalyId.Anomaly15_ExtraPin))
                {
                    continue;
                }
                if (IsOnCooldown(def.AnomalyId)) continue;
                if (_recentHistory.Contains(def.AnomalyId)) continue;
                if (!IsCompatibleWithActive(def.AnomalyId)) continue;
                if (!_handlers.ContainsKey(def.AnomalyId)) continue;
                eligible.Add(def);
            }

            // Soft fallback if cooldowns exhausted all candidates for the loop range: relax recent history only.
            if (eligible.Count == 0)
            {
                for (int i = 0; i < definitions.Count; i++)
                {
                    AnomalyDefinition def = definitions[i];
                    if (def == null || def.AnomalyId == AnomalyId.None) continue;
                if (IsRetiredFromRandomSelection(def.AnomalyId)) continue;
                    if (loopNumber < def.MinLoop || loopNumber > def.MaxLoop) continue;
                    if (!IsCompatibleWithActive(def.AnomalyId)) continue;
                    eligible.Add(def);
                }
            }

            return eligible;
        }

        private AnomalyDefinition SelectWeighted(List<AnomalyDefinition> eligible)
        {
            float totalWeight = 0f;
            for (int i = 0; i < eligible.Count; i++)
            {
                totalWeight += Mathf.Max(0.01f, eligible[i].SpawnWeight);
            }

            if (totalWeight <= 0f) return eligible[0];

            float roll = NextRandom01() * totalWeight;
            float cumulative = 0f;
            for (int i = 0; i < eligible.Count; i++)
            {
                cumulative += Mathf.Max(0.01f, eligible[i].SpawnWeight);
                if (roll <= cumulative) return eligible[i];
            }

            return eligible[eligible.Count - 1];
        }

        private bool IsCompatibleWithActive(AnomalyId candidate)
        {
            for (int i = 0; i < _activeAnomalies.Count; i++)
            {
                if (!AreAnomaliesCompatible(candidate, _activeAnomalies[i]))
                {
                    return false;
                }
            }
            return true;
        }

        private void DecrementCooldowns()
        {
            List<AnomalyId> keys = new List<AnomalyId>(_cooldownRemainingById.Keys);
            for (int i = 0; i < keys.Count; i++)
            {
                AnomalyId key = keys[i];
                if (_cooldownRemainingById[key] > 0)
                {
                    _cooldownRemainingById[key]--;
                }
            }
        }

        private float NextRandom01()
        {
            float val = _random01Provider != null ? _random01Provider() : UnityEngine.Random.value;
            return Mathf.Clamp01(val);
        }

        private void BindSceneReferences()
        {
            if (noticeboardPinSystem == null) noticeboardPinSystem = FindFirstObjectByType<NoticeboardPinSystem>();
            if (observerAI == null) observerAI = FindFirstObjectByType<ObserverAI>();
            if (audioManager == null) audioManager = FindFirstObjectByType<AudioManager>();
            if (lightingController == null) lightingController = FindFirstObjectByType<LightingController>();
            if (cameraHorrorController == null) cameraHorrorController = FindFirstObjectByType<CameraHorrorController>();
            if (playerCamera == null) playerCamera = Camera.main;
            if (playerTransform == null && playerCamera != null) playerTransform = playerCamera.transform;
        }

        private void SyncContext()
        {
            _context.SnapshotRestorer = _snapshotRestorer;
            _context.NoticeboardSystem = noticeboardPinSystem;
            _context.ObserverAI = observerAI;
            _context.AudioManager = audioManager;
            _context.LightingController = lightingController;
            _context.CameraHorrorController = cameraHorrorController;
            _context.PlayerTransform = playerTransform;
            _context.PlayerCamera = playerCamera;
            _context.AlternatePortraitMaterial = alternatePortraitMaterial;
            _context.WrongPlaque241Material = wrongPlaque241Material;
            _context.WrongWallpaperMaterial = wrongWallpaperMaterial;
            _context.BloodMarkMaterial = bloodMarkMaterial;
            _context.AlteredNoticeMaterial = alteredNoticeMaterial;
            _context.RewrittenReportMaterial = rewrittenReportMaterial;
            _context.ArachnidMaterial = arachnidMaterial;
            _context.PushPinPrefab = pushPinPrefab;
            _context.PushPinRedMaterial = pushPinRedMaterial;
            _context.PushPinSteelMaterial = pushPinSteelMaterial;
            _context.CanRollClip = canRollClip;
            _context.ArachnidRustleClip = arachnidRustleClip;
        }
    }
}
