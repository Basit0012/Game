using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using EndlessHallway.Director;
using EndlessHallway.Observer;

namespace EndlessHallway.Lighting
{
    /// <summary>
    /// Coordinates atmospheric 1974 hotel lighting, localized darkness, flicker profiles,
    /// full blackouts with gradual safe recovery, Dread progression, and Observer state reactions.
    /// </summary>
    [DisallowMultipleComponent]
    public class LightingController : MonoBehaviour, ILightingDirectorBridge
    {
        private struct LocalizedDarknessRegion
        {
            public Vector3 Position;
            public float Radius;
            public float IntensityFloor;
            public float RemainingSeconds;
            public float TotalDuration;
        }

        [Header("Configuration")]
        [SerializeField] private LightingHorrorConfig config;

        [Header("Optional Scene References (Auto-Discovered if Null)")]
        [SerializeField] private TensionDirector tensionDirector;
        [SerializeField] private ObserverAI observerAI;
        [SerializeField] private CameraHorrorController cameraHorrorController;
        [SerializeField] private Volume globalVolume;
        [SerializeField] private Transform playerTransform;
        [SerializeField] private Light playerFillLight;
        [SerializeField] private bool registerSceneLightsOnStart = true;

        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        private readonly List<LightFlickerController> _registeredLights = new List<LightFlickerController>();
        private readonly List<Renderer> _intermediateEmissiveRenderers = new List<Renderer>();
        private readonly List<LocalizedDarknessRegion> _localizedDarkness = new List<LocalizedDarknessRegion>();
        private MaterialPropertyBlock _emissiveBlock;

        private Color _baselineAmbientLight;
        private float _baselineAmbientIntensity = 1f;
        private float _baselineFogDensity = 0.026f;
        private Color _baselineFogColor;
        private bool _renderBaselineCaptured;

        private float _smoothedDread;
        private DreadTier _currentDreadTier = DreadTier.Calm;
        private float? _debugDreadOverride;

        private float _globalFlickerCooldownRemaining;
        private float _ambientInstabilityTimer = 10f;
        private float _blackoutCooldownRemaining;

        private bool _isBlackoutActive;
        private float _blackoutHoldRemaining;
        private bool _isBlackoutRecovering;
        private float _blackoutRecoveryElapsed;
        private float _blackoutFactor;

        private bool _isFalseSafetyActive;
        private float _falseSafetyRemaining;

        private ObserverState _observerState = ObserverState.Dormant;
        private Vector3 _observerLastPos;
        private float _vanishPulseRemaining;
        private float _chaseFlickerTimer;
        private bool _isSubscribedToObserver;

        private VolumeProfile _runtimeVolumeProfile;
        private ColorAdjustments _volumeColorAdjustments;
        private float _baselinePostExposure = 0.28f;
        private Color _baselineColorFilter = new Color(0.98f, 0.94f, 0.86f);
        private bool _volumeBaselineCaptured;

        public event Action<bool> OnBlackoutStateChanged;
        public event Action<FlickerProfile, int> OnFlickerExecuted;

        public LightingHorrorConfig Config => config;
        public int RegisteredLightCount => _registeredLights.Count;
        public bool IsBlackoutActive => _isBlackoutActive || _isBlackoutRecovering;
        public bool IsInFullBlackoutHold => _isBlackoutActive;
        public bool IsBlackoutRecovering => _isBlackoutRecovering;
        public float BlackoutFactor => _blackoutFactor;
        public float GlobalFlickerCooldownRemaining => _globalFlickerCooldownRemaining;
        public float BlackoutCooldownRemaining => _blackoutCooldownRemaining;
        public int ActiveLocalizedDarknessCount => _localizedDarkness.Count;
        public DreadTier CurrentDreadTier => _currentDreadTier;
        public ObserverState LastKnownObserverState => _observerState;
        public float CurrentEffectiveDread => _debugDreadOverride ?? (tensionDirector != null ? tensionDirector.CurrentDread : _smoothedDread);

        private void Awake()
        {
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<LightingHorrorConfig>();
            }

            CaptureRenderBaseline();
            _ambientInstabilityTimer = UnityEngine.Random.Range(config.AmbientInstabilityMinInterval, config.AmbientInstabilityMaxInterval);
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void Start()
        {
            BindSceneIntegrations();
            if (registerSceneLightsOnStart)
            {
                RegisterSceneLights();
            }

            SetupVolumeAccess();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }

            if (_globalFlickerCooldownRemaining > 0f)
            {
                _globalFlickerCooldownRemaining = Mathf.Max(0f, _globalFlickerCooldownRemaining - dt);
            }

            if (_blackoutCooldownRemaining > 0f)
            {
                _blackoutCooldownRemaining = Mathf.Max(0f, _blackoutCooldownRemaining - dt);
            }

            UpdateDreadState(dt);
            UpdateFalseSafety(dt);
            UpdateLocalizedDarkness(dt);
            UpdateBlackoutLifecycle(dt);
            UpdateObserverVisualEffects(dt);
            UpdateAmbientDreadInstability(dt);
            ApplyAtmosphereToSceneAndLights(dt);
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            UnbindObserverEvents();
            ResetAllLightingImmediate();
        }

        private void OnDestroy()
        {
            UnbindObserverEvents();
            ResetAllLightingImmediate();
        }

        /// <summary>
        /// Allows tests or custom setups to provide runtime dependencies and configs cleanly.
        /// </summary>
        public void SetDependencies(
            LightingHorrorConfig overrideConfig,
            TensionDirector director,
            ObserverAI observer,
            CameraHorrorController cameraHorror,
            Transform player,
            Light fillLight,
            Volume volume = null)
        {
            if (overrideConfig != null)
            {
                config = overrideConfig;
            }

            if (director != null)
            {
                tensionDirector = director;
            }

            if (observer != null)
            {
                UnbindObserverEvents();
                observerAI = observer;
                BindObserverEvents();
            }

            if (cameraHorror != null)
            {
                cameraHorrorController = cameraHorror;
            }

            if (player != null)
            {
                playerTransform = player;
            }

            if (fillLight != null)
            {
                playerFillLight = fillLight;
            }

            if (volume != null)
            {
                globalVolume = volume;
                SetupVolumeAccess();
            }

            BindSceneIntegrations();
        }

        /// <summary>
        /// Registers lights already present in the scene and pairs ceiling fluorescent tubes where applicable.
        /// </summary>
        public void RegisterSceneLights()
        {
            _registeredLights.Clear();
            _intermediateEmissiveRenderers.Clear();
            Light[] lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
            Renderer[] allRenderers = FindObjectsByType<Renderer>(FindObjectsSortMode.None);
            List<Renderer> fluorescentTubes = new List<Renderer>();
            HashSet<Renderer> pairedTubes = new HashSet<Renderer>();

            for (int i = 0; i < allRenderers.Length; i++)
            {
                Renderer r = allRenderers[i];
                if (r != null && (r.name.Contains("FluorescentTube") || r.name.Contains("CallButtonGlow")))
                {
                    fluorescentTubes.Add(r);
                }
            }

            for (int i = 0; i < lights.Length; i++)
            {
                Light l = lights[i];
                if (l == null) continue;
                // The hand-held torch runs its own on/off, battery and flicker logic.
                if (l.GetComponentInParent<EndlessHallway.Player.PlayerFlashlight>() != null) continue;

                LightFlickerController flicker = l.GetComponent<LightFlickerController>();
                if (flicker == null)
                {
                    flicker = l.gameObject.AddComponent<LightFlickerController>();
                }

                flicker.EnsureBaselineCaptured();
                flicker.Zone = ClassifyLightZone(l);
                flicker.SetEmissionBaseline(config.FluorescentBaselineEmission, config.FluorescentBlackoutEmissionScale);
                flicker.ClearPairedRenderers();

                if (flicker.Zone == HotelLightingZone.Corridor && l.name.Contains("CorridorLight"))
                {
                    PairNearbyFluorescentTubes(flicker, l.transform.position, fluorescentTubes, 2.6f, pairedTubes);
                }

                _registeredLights.Add(flicker);
            }

            for (int i = 0; i < fluorescentTubes.Count; i++)
            {
                Renderer tube = fluorescentTubes[i];
                if (tube != null && !pairedTubes.Contains(tube))
                {
                    _intermediateEmissiveRenderers.Add(tube);
                }
            }
        }

        /// <summary>
        /// Explicitly registers an external Light in isolated test or spawned scenarios.
        /// </summary>
        public LightFlickerController RegisterLight(Light light, HotelLightingZone zone)
        {
            if (light == null)
            {
                return null;
            }

            LightFlickerController flicker = light.GetComponent<LightFlickerController>();
            if (flicker == null)
            {
                flicker = light.gameObject.AddComponent<LightFlickerController>();
            }

            flicker.EnsureBaselineCaptured();
            flicker.Zone = zone;
            flicker.SetEmissionBaseline(config.FluorescentBaselineEmission, config.FluorescentBlackoutEmissionScale);

            if (!_registeredLights.Contains(flicker))
            {
                _registeredLights.Add(flicker);
            }

            return flicker;
        }

        public void SetDebugDreadOverride(float? dreadValue)
        {
            _debugDreadOverride = dreadValue.HasValue ? Mathf.Clamp(dreadValue.Value, 0f, 100f) : null;
        }

        public float GetNormalizedDarknessAt(Vector3 worldPosition)
        {
            if (_isBlackoutActive)
            {
                return 0.96f;
            }

            if (_registeredLights.Count == 0)
            {
                return 0.65f;
            }

            float illumination = 0f;
            for (int i = 0; i < _registeredLights.Count; i++)
            {
                LightFlickerController controller = _registeredLights[i];
                if (controller == null || controller.TargetLight == null) continue;
                if (controller.Zone == HotelLightingZone.Player) continue;

                Light light = controller.TargetLight;
                if (!light.enabled || light.intensity <= 0.01f) continue;

                float range = Mathf.Max(0.5f, light.range);
                float dist = Vector3.Distance(worldPosition, light.transform.position);
                if (dist > range) continue;

                float falloff = 1f - Mathf.Clamp01(dist / range);
                illumination += (light.intensity / 3.5f) * falloff * falloff;
            }

            float blackoutBias = _blackoutFactor * 0.65f;
            return Mathf.Clamp01(1f - Mathf.Clamp01(illumination) + blackoutBias);
        }

        public bool TriggerLightingEvent(ScareEvent scareEvent)
        {
            if (scareEvent == null)
            {
                return false;
            }

            switch (scareEvent.EventType)
            {
                case ScareEventType.Blackout:
                    float blackoutDuration = scareEvent.EventDurationSeconds > 0.1f
                        ? scareEvent.EventDurationSeconds
                        : config.BlackoutDefaultDuration;
                    return TriggerBlackout(blackoutDuration);

                case ScareEventType.LightFlicker:
                    Vector3 anchor = playerTransform != null ? playerTransform.position + playerTransform.forward * 5f : Vector3.zero;
                    FlickerProfile profile = CurrentEffectiveDread >= config.ElevatedDreadMin
                        ? FlickerProfile.ShortIrregular
                        : FlickerProfile.SubtleInstability;

                    LightingEvent evt = LightingEvent.CreateFlicker(
                        profile,
                        HotelLightingZone.Corridor,
                        anchor,
                        config.LocalizedDarknessDefaultRadius,
                        GetDefaultProfileDuration(profile),
                        profile == FlickerProfile.ShortIrregular ? config.ShortIrregularMinLevel : config.SubtleInstabilityMinLevel);

                    return TriggerFlickerEvent(evt);

                case ScareEventType.FalseSafety:
                    TriggerFalseSafetyWarmth(4.5f);
                    return true;

                default:
                    return false;
            }
        }

        public bool TriggerFlickerEvent(LightingEvent evt, bool bypassCooldown = false)
        {
            if (!bypassCooldown && _globalFlickerCooldownRemaining > 0f)
            {
                return false;
            }

            if (evt.IsBlackout)
            {
                return TriggerBlackout(evt.DurationSeconds, bypassCooldown);
            }

            List<LightFlickerController> candidates = SelectTargetLights(evt);
            if (candidates.Count == 0)
            {
                return false;
            }

            float duration = evt.DurationSeconds > 0.05f
                ? evt.DurationSeconds
                : GetDefaultProfileDuration(evt.Profile);
            float minScale = Mathf.Clamp01(evt.TargetIntensityMultiplier > 0.001f
                ? evt.TargetIntensityMultiplier
                : GetDefaultProfileMinScale(evt.Profile));

            int triggered = 0;
            for (int i = 0; i < candidates.Count; i++)
            {
                LightFlickerController candidate = candidates[i];
                if (!evt.AffectPlayerFillLight && candidate.Zone == HotelLightingZone.Player)
                {
                    continue;
                }

                if (candidate.TriggerFlicker(
                    evt.Profile,
                    duration,
                    minScale,
                    config.PerLightFlickerCooldownSeconds,
                    bypassCooldown))
                {
                    triggered++;
                }
            }

            if (triggered == 0)
            {
                return false;
            }

            _globalFlickerCooldownRemaining = Mathf.Max(_globalFlickerCooldownRemaining, config.MinGlobalFlickerCooldownSeconds);
            if (evt.Profile == FlickerProfile.ShortIrregular || evt.Profile == FlickerProfile.GradualDimming)
            {
                cameraHorrorController?.TriggerImpact(0.35f);
            }

            OnFlickerExecuted?.Invoke(evt.Profile, triggered);
            return true;
        }

        public void TriggerLocalizedDarkness(Vector3 worldPos, float radius = -1f, float duration = -1f, float intensityFloor = -1f)
        {
            LocalizedDarknessRegion region = new LocalizedDarknessRegion
            {
                Position = worldPos,
                Radius = radius > 0f ? radius : config.LocalizedDarknessDefaultRadius,
                TotalDuration = duration > 0f ? duration : config.LocalizedDarknessDefaultDuration,
                RemainingSeconds = duration > 0f ? duration : config.LocalizedDarknessDefaultDuration,
                IntensityFloor = intensityFloor >= 0f ? Mathf.Clamp01(intensityFloor) : config.LocalizedDarknessIntensityFloor
            };

            _localizedDarkness.Add(region);
        }

        public bool TriggerBlackout(float durationSeconds = -1f, bool bypassCooldown = false)
        {
            if (_isBlackoutActive || (!bypassCooldown && _blackoutCooldownRemaining > 0f))
            {
                return false;
            }

            _isBlackoutActive = true;
            _isBlackoutRecovering = false;
            _blackoutHoldRemaining = durationSeconds > 0f ? durationSeconds : config.BlackoutDefaultDuration;
            _blackoutRecoveryElapsed = 0f;
            _blackoutCooldownRemaining = config.BlackoutCooldownSeconds;
            _blackoutFactor = 1f;

            for (int i = 0; i < _registeredLights.Count; i++)
            {
                LightFlickerController l = _registeredLights[i];
                if (l == null) continue;
                if (l.Zone == HotelLightingZone.Player) continue;
                l.TriggerFlicker(
                    FlickerProfile.SuddenBlackout,
                    _blackoutHoldRemaining,
                    0f,
                    config.PerLightFlickerCooldownSeconds * 0.5f,
                    true);
            }

            cameraHorrorController?.TriggerImpact(0.75f);
            ApplyAtmosphereToSceneAndLights(0.016f);
            OnBlackoutStateChanged?.Invoke(true);
            return true;
        }

        public void TriggerFalseSafetyWarmth(float durationSeconds = 4.5f)
        {
            _isFalseSafetyActive = true;
            _falseSafetyRemaining = Mathf.Max(0.5f, durationSeconds);
        }

        public void ResetAllLighting()
        {
            ResetAllLightingImmediate();
        }

        public List<LightFlickerController> GetZoneLights(HotelLightingZone zone)
        {
            List<LightFlickerController> result = new List<LightFlickerController>();
            for (int i = 0; i < _registeredLights.Count; i++)
            {
                if (_registeredLights[i] != null && _registeredLights[i].Zone == zone)
                {
                    result.Add(_registeredLights[i]);
                }
            }
            return result;
        }

        private void BindSceneIntegrations()
        {
            if (tensionDirector == null)
            {
                tensionDirector = FindFirstObjectByType<TensionDirector>();
            }

            if (observerAI == null)
            {
                observerAI = FindFirstObjectByType<ObserverAI>();
            }

            if (cameraHorrorController == null)
            {
                cameraHorrorController = FindFirstObjectByType<CameraHorrorController>();
            }

            if (globalVolume == null)
            {
                globalVolume = FindFirstObjectByType<Volume>();
            }

            if (playerTransform == null)
            {
                Camera mainCam = Camera.main;
                if (mainCam != null)
                {
                    playerTransform = mainCam.transform;
                }
            }

            if (playerFillLight == null)
            {
                GameObject fillGo = GameObject.Find("PlayerFillLight");
                if (fillGo != null)
                {
                    playerFillLight = fillGo.GetComponent<Light>();
                }
            }

            if (tensionDirector != null)
            {
                ILoopContextProvider loopProvider = null;
                IAudioDirectorBridge audioBridge = null;
                IAnomalyDirectorBridge anomalyBridge = null;
                IGameDirectorBridge gameBridge = null;
                IObserverDirectorBridge observerBridge = observerAI;

                MonoBehaviour[] all = FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None);
                for (int i = 0; i < all.Length; i++)
                {
                    MonoBehaviour m = all[i];
                    if (m == null) continue;
                    if (loopProvider == null && m is ILoopContextProvider lp) loopProvider = lp;
                    if (audioBridge == null && m is IAudioDirectorBridge ab) audioBridge = ab;
                    if (anomalyBridge == null && m is IAnomalyDirectorBridge anb) anomalyBridge = anb;
                    if (gameBridge == null && m is IGameDirectorBridge gb) gameBridge = gb;
                    if (observerBridge == null && m is IObserverDirectorBridge ob) observerBridge = ob;
                }

                tensionDirector.SetIntegrations(loopProvider, audioBridge, anomalyBridge, gameBridge, observerBridge, this);
            }

            BindObserverEvents();
        }

        private void BindObserverEvents()
        {
            if (observerAI != null && !_isSubscribedToObserver)
            {
                observerAI.OnStateChanged += HandleObserverStateChanged;
                _observerState = observerAI.CurrentState;
                _observerLastPos = observerAI.transform.position;
                _isSubscribedToObserver = true;
            }
        }

        private void UnbindObserverEvents()
        {
            if (observerAI != null && _isSubscribedToObserver)
            {
                observerAI.OnStateChanged -= HandleObserverStateChanged;
                _isSubscribedToObserver = false;
            }
        }

        private void HandleObserverStateChanged(ObserverState previousState, ObserverState newState)
        {
            _observerState = newState;
            if (observerAI != null)
            {
                _observerLastPos = observerAI.transform.position;
            }

            switch (newState)
            {
                case ObserverState.Watching:
                case ObserverState.Lowered:
                    TriggerLocalizedDarkness(_observerLastPos, config.ObserverLightDimRadius, 4.0f, 0.35f);
                    break;

                case ObserverState.Stalking:
                    LightingEvent stalkFlicker = LightingEvent.CreateFlicker(
                        FlickerProfile.ShortIrregular,
                        HotelLightingZone.Corridor,
                        _observerLastPos,
                        config.ObserverLightDimRadius,
                        config.ShortIrregularDuration,
                        config.ShortIrregularMinLevel);
                    TriggerFlickerEvent(stalkFlicker, false);
                    break;

                case ObserverState.Chase:
                    _chaseFlickerTimer = 0.05f;
                    cameraHorrorController?.TriggerImpact(0.55f);
                    break;

                case ObserverState.Vanish:
                    _vanishPulseRemaining = config.VanishPulseDurationSeconds;
                    cameraHorrorController?.TriggerImpact(0.45f);
                    break;

                case ObserverState.Dormant:
                    break;
            }
        }

        private void UpdateDreadState(float dt)
        {
            float targetDread = _debugDreadOverride ?? (tensionDirector != null ? tensionDirector.CurrentDread : 0f);
            _smoothedDread = Mathf.MoveTowards(_smoothedDread, targetDread, config.DreadBlendSpeed * 20f * dt);
            _currentDreadTier = config.EvaluateDreadTier(_smoothedDread);
        }

        private void UpdateFalseSafety(float dt)
        {
            if (!_isFalseSafetyActive) return;

            _falseSafetyRemaining -= dt;
            if (_falseSafetyRemaining <= 0f)
            {
                _isFalseSafetyActive = false;
                _falseSafetyRemaining = 0f;
            }
        }

        private void UpdateLocalizedDarkness(float dt)
        {
            for (int i = _localizedDarkness.Count - 1; i >= 0; i--)
            {
                LocalizedDarknessRegion r = _localizedDarkness[i];
                r.RemainingSeconds -= dt;
                if (r.RemainingSeconds <= 0f)
                {
                    _localizedDarkness.RemoveAt(i);
                }
                else
                {
                    _localizedDarkness[i] = r;
                }
            }
        }

        private void UpdateBlackoutLifecycle(float dt)
        {
            if (_isBlackoutActive)
            {
                _blackoutHoldRemaining -= dt;
                _blackoutFactor = 1f;
                if (_blackoutHoldRemaining <= 0f)
                {
                    _isBlackoutActive = false;
                    _isBlackoutRecovering = true;
                    _blackoutRecoveryElapsed = 0f;

                    for (int i = 0; i < _registeredLights.Count; i++)
                    {
                        LightFlickerController l = _registeredLights[i];
                        if (l == null || l.Zone == HotelLightingZone.Player) continue;
                        l.TriggerFlicker(
                            FlickerProfile.SlowRecovery,
                            config.SlowRecoveryDuration,
                            0.08f,
                            2.0f,
                            true);
                    }
                }
            }
            else if (_isBlackoutRecovering)
            {
                _blackoutRecoveryElapsed += dt;
                float t = Mathf.Clamp01(_blackoutRecoveryElapsed / Mathf.Max(0.1f, config.BlackoutRecoverySeconds));
                _blackoutFactor = 1f - Mathf.SmoothStep(0f, 1f, t);

                if (t >= 1f)
                {
                    _isBlackoutRecovering = false;
                    _blackoutFactor = 0f;
                    OnBlackoutStateChanged?.Invoke(false);
                }
            }
            else
            {
                _blackoutFactor = 0f;
            }
        }

        private void UpdateObserverVisualEffects(float dt)
        {
            if (observerAI != null && _observerState != ObserverState.Dormant)
            {
                _observerLastPos = observerAI.transform.position;
            }

            if (_vanishPulseRemaining > 0f)
            {
                _vanishPulseRemaining = Mathf.Max(0f, _vanishPulseRemaining - dt);
            }

            if (_observerState == ObserverState.Chase && !_isBlackoutActive)
            {
                _chaseFlickerTimer -= dt;
                if (_chaseFlickerTimer <= 0f)
                {
                    _chaseFlickerTimer = config.ObserverChaseFlickerInterval;
                    LightingEvent chaseEvt = LightingEvent.CreateFlicker(
                        FlickerProfile.ShortIrregular,
                        HotelLightingZone.Corridor,
                        playerTransform != null ? playerTransform.position : _observerLastPos,
                        config.LocalizedDarknessDefaultRadius * 1.4f,
                        0.75f,
                        config.ShortIrregularMinLevel);
                    TriggerFlickerEvent(chaseEvt, true);
                }
            }
        }

        private void UpdateAmbientDreadInstability(float dt)
        {
            if (_isBlackoutActive || _isFalseSafetyActive || _registeredLights.Count == 0)
            {
                return;
            }

            if (_smoothedDread < config.AmbientInstabilityMinDread)
            {
                return;
            }

            _ambientInstabilityTimer -= dt;
            if (_ambientInstabilityTimer > 0f)
            {
                return;
            }

            float dreadNormalized = Mathf.Clamp01((_smoothedDread - config.AmbientInstabilityMinDread) / Mathf.Max(1f, 100f - config.AmbientInstabilityMinDread));
            _ambientInstabilityTimer = Mathf.Lerp(config.AmbientInstabilityMaxInterval, config.AmbientInstabilityMinInterval, dreadNormalized);

            FlickerProfile profile = _smoothedDread >= config.HighDreadMin
                ? FlickerProfile.ShortIrregular
                : (_smoothedDread >= config.ElevatedDreadMin ? FlickerProfile.GradualDimming : FlickerProfile.SubtleInstability);

            Vector3 anchor = playerTransform != null ? playerTransform.position + playerTransform.forward * 7f : Vector3.zero;
            LightingEvent evt = LightingEvent.CreateFlicker(
                profile,
                HotelLightingZone.Corridor,
                anchor,
                config.LocalizedDarknessDefaultRadius,
                GetDefaultProfileDuration(profile),
                GetDefaultProfileMinScale(profile));

            TriggerFlickerEvent(evt, false);
        }

        private void ApplyAtmosphereToSceneAndLights(float dt)
        {
            float tierScale = config.GetIntensityScaleForTier(_currentDreadTier);
            if (_isFalseSafetyActive)
            {
                tierScale = Mathf.Lerp(tierScale, 1.05f, 0.7f);
            }

            float dread01 = Mathf.Clamp01(_smoothedDread / 100f);
            Color globalTint = Color.Lerp(config.WarmBaselineTint, config.SicklyDreadTint, Mathf.Clamp01((_smoothedDread - config.SubtleDreadMin) / 60f));

            if (_observerState == ObserverState.Lowered)
            {
                globalTint = Color.Lerp(globalTint, config.LoweredColdTint, 0.65f);
            }
            else if (_isFalseSafetyActive)
            {
                globalTint = Color.Lerp(globalTint, config.WarmBaselineTint, 0.85f);
            }

            float vanishMultiplier = 1f;
            if (_vanishPulseRemaining > 0f)
            {
                float vanishT = _vanishPulseRemaining / Mathf.Max(0.05f, config.VanishPulseDurationSeconds);
                vanishMultiplier = Mathf.Lerp(1f, config.VanishPulseDropMultiplier, vanishT);
            }

            for (int i = 0; i < _registeredLights.Count; i++)
            {
                LightFlickerController controller = _registeredLights[i];
                if (controller == null || controller.TargetLight == null) continue;

                float zoneScale = config.GetZoneBaselineScale(controller.Zone);
                float lightMultiplier = tierScale * zoneScale * vanishMultiplier;
                Color lightTint = globalTint;

                if (controller.Zone == HotelLightingZone.Player)
                {
                    float playerScale = Mathf.Lerp(1.0f, config.BlackoutPlayerFillScale, _blackoutFactor);
                    controller.SetExternalAtmosphere(playerScale, Color.Lerp(Color.white, config.LoweredColdTint, _blackoutFactor * 0.45f));
                    controller.Tick(dt, config.FlickerStepMinSeconds, config.FlickerStepMaxSeconds);
                    continue;
                }

                // Localized darkness falloff
                for (int rIdx = 0; rIdx < _localizedDarkness.Count; rIdx++)
                {
                    LocalizedDarknessRegion region = _localizedDarkness[rIdx];
                    float dist = Vector3.Distance(controller.transform.position, region.Position);
                    if (dist < region.Radius)
                    {
                        float proximity = 1f - Mathf.Clamp01(dist / region.Radius);
                        float fade = Mathf.Clamp01(region.RemainingSeconds / Mathf.Max(0.25f, region.TotalDuration * 0.25f));
                        float localMult = Mathf.Lerp(1f, region.IntensityFloor, proximity * fade);
                        lightMultiplier *= localMult;
                    }
                }

                // Observer spatial proximity mood
                if (_observerState == ObserverState.Watching || _observerState == ObserverState.Lowered || _observerState == ObserverState.Stalking)
                {
                    float distToObs = Vector3.Distance(controller.transform.position, _observerLastPos);
                    if (distToObs <= config.ObserverLightDimRadius)
                    {
                        float obsTarget = _observerState == ObserverState.Lowered
                            ? config.LoweredCorridorDimMultiplier
                            : config.WatchingCorridorDimMultiplier;
                        float obsProx = 1f - Mathf.Clamp01(distToObs / config.ObserverLightDimRadius);
                        lightMultiplier *= Mathf.Lerp(1f, obsTarget, obsProx);
                    }
                }

                if (_blackoutFactor > 0.001f)
                {
                    lightMultiplier *= (1f - _blackoutFactor);
                }

                controller.SetExternalAtmosphere(lightMultiplier, lightTint);
                controller.Tick(dt, config.FlickerStepMinSeconds, config.FlickerStepMaxSeconds);
            }

            if (_renderBaselineCaptured)
            {
                float ambientScale = Mathf.Lerp(config.CalmAmbientScale, config.CriticalAmbientScale, dread01);
                ambientScale *= Mathf.Lerp(1f, 0.06f, _blackoutFactor);
                RenderSettings.ambientIntensity = _baselineAmbientIntensity * ambientScale;
                RenderSettings.ambientLight = _baselineAmbientLight * ambientScale;

                float targetFog = Mathf.Lerp(config.CalmFogDensity, config.HighDreadFogDensity, dread01);
                targetFog = Mathf.Lerp(targetFog, config.BlackoutFogDensity, _blackoutFactor);
                RenderSettings.fogDensity = targetFog;
                RenderSettings.fogColor = Color.Lerp(_baselineFogColor, Color.black, _blackoutFactor * 0.85f);
            }

            float exposureOffset = config.BlackoutPostExposureDrop * _blackoutFactor;
            if (_vanishPulseRemaining > 0f)
            {
                exposureOffset -= 0.75f * (_vanishPulseRemaining / Mathf.Max(0.05f, config.VanishPulseDurationSeconds));
            }

            if (cameraHorrorController != null)
            {
                float tintWeight = _observerState == ObserverState.Lowered ? 0.55f : (_isBlackoutActive ? 0.35f : 0f);
                cameraHorrorController.SetLightingVolumeOffsets(exposureOffset, config.LoweredColdTint, tintWeight);
            }
            else if (_volumeBaselineCaptured && _volumeColorAdjustments != null)
            {
                _volumeColorAdjustments.postExposure.value = _baselinePostExposure + exposureOffset;
                _volumeColorAdjustments.colorFilter.value = Color.Lerp(_baselineColorFilter, config.LoweredColdTint, _observerState == ObserverState.Lowered ? 0.55f : 0f);
            }

            ApplyIntermediateTubeEmission(tierScale * vanishMultiplier * (1f - _blackoutFactor), globalTint);
        }

        private void ApplyIntermediateTubeEmission(float scale, Color tint)
        {
            if (_intermediateEmissiveRenderers.Count == 0) return;
            if (_emissiveBlock == null) _emissiveBlock = new MaterialPropertyBlock();

            float clamped = Mathf.Max(config.FluorescentBlackoutEmissionScale, scale);
            Color emission = config.FluorescentBaselineEmission * tint * clamped;
            emission.a = 1f;

            for (int i = 0; i < _intermediateEmissiveRenderers.Count; i++)
            {
                Renderer r = _intermediateEmissiveRenderers[i];
                if (r == null) continue;
                r.GetPropertyBlock(_emissiveBlock);
                _emissiveBlock.SetColor(EmissionColorId, emission);
                r.SetPropertyBlock(_emissiveBlock);
            }
        }

        private List<LightFlickerController> SelectTargetLights(LightingEvent evt)
        {
            List<LightFlickerController> matches = new List<LightFlickerController>();
            bool hasPosition = evt.RadiusMeters > 0.05f;

            for (int i = 0; i < _registeredLights.Count; i++)
            {
                LightFlickerController l = _registeredLights[i];
                if (l == null || l.TargetLight == null) continue;
                if (!evt.AffectPlayerFillLight && l.Zone == HotelLightingZone.Player) continue;
                if (evt.TargetZone != HotelLightingZone.Unknown && l.Zone != evt.TargetZone) continue;

                if (hasPosition)
                {
                    float dist = Vector3.Distance(l.transform.position, evt.WorldPosition);
                    if (dist <= evt.RadiusMeters)
                    {
                        matches.Add(l);
                    }
                }
                else
                {
                    matches.Add(l);
                }
            }

            if (matches.Count == 0 && evt.TargetZone != HotelLightingZone.Unknown)
            {
                for (int i = 0; i < _registeredLights.Count; i++)
                {
                    LightFlickerController l = _registeredLights[i];
                    if (l != null && l.Zone == evt.TargetZone && l.CanTriggerFlicker(false))
                    {
                        matches.Add(l);
                        break;
                    }
                }
            }

            return matches;
        }

        private HotelLightingZone ClassifyLightZone(Light l)
        {
            string n = l.name;
            if (n.Contains("PlayerFillLight")) return HotelLightingZone.Player;
            if (n.Contains("Lobby") || n.Contains("Reception")) return HotelLightingZone.Lobby;
            if (n.Contains("Elevator") || n.Contains("Corkboard") || n.Contains("Cabin")) return HotelLightingZone.ElevatorLobby;
            if (n.Contains("Room_")) return HotelLightingZone.Rooms;
            if (n.Contains("Stair")) return HotelLightingZone.Stairwell;
            if (n.Contains("Attic")) return HotelLightingZone.Attic;
            if (n.Contains("Corridor")) return HotelLightingZone.Corridor;

            float z = l.transform.position.z;
            if (z < -2.5f) return HotelLightingZone.Lobby;
            if (z < 2.0f) return HotelLightingZone.ElevatorLobby;
            if (z < 62.0f) return HotelLightingZone.Corridor;
            if (z < 70.0f) return HotelLightingZone.Stairwell;
            return HotelLightingZone.Attic;
        }

        private static void PairNearbyFluorescentTubes(
            LightFlickerController controller,
            Vector3 lightPos,
            List<Renderer> tubes,
            float maxDistance,
            HashSet<Renderer> pairedSet)
        {
            for (int i = 0; i < tubes.Count; i++)
            {
                Renderer r = tubes[i];
                if (r == null) continue;
                if (Vector3.Distance(lightPos, r.transform.position) <= maxDistance)
                {
                    controller.RegisterPairedRenderer(r);
                    pairedSet?.Add(r);
                }
            }
        }

        private void CaptureRenderBaseline()
        {
            if (_renderBaselineCaptured) return;
            _baselineAmbientLight = RenderSettings.ambientLight;
            _baselineAmbientIntensity = RenderSettings.ambientIntensity;
            _baselineFogDensity = RenderSettings.fogDensity;
            _baselineFogColor = RenderSettings.fogColor;
            _renderBaselineCaptured = true;
        }

        private void SetupVolumeAccess()
        {
            if (globalVolume == null) return;

            if (globalVolume.profile != null)
            {
                _runtimeVolumeProfile = globalVolume.profile;
                if (_runtimeVolumeProfile.TryGet(out _volumeColorAdjustments))
                {
                    _baselinePostExposure = _volumeColorAdjustments.postExposure.value;
                    _baselineColorFilter = _volumeColorAdjustments.colorFilter.value;
                    _volumeBaselineCaptured = true;
                }
            }
        }

        private void ResetAllLightingImmediate()
        {
            _isBlackoutActive = false;
            _isBlackoutRecovering = false;
            _blackoutHoldRemaining = 0f;
            _blackoutRecoveryElapsed = 0f;
            _blackoutFactor = 0f;
            _isFalseSafetyActive = false;
            _falseSafetyRemaining = 0f;
            _vanishPulseRemaining = 0f;
            _globalFlickerCooldownRemaining = 0f;
            _blackoutCooldownRemaining = 0f;
            _localizedDarkness.Clear();
            _debugDreadOverride = null;

            for (int i = 0; i < _registeredLights.Count; i++)
            {
                if (_registeredLights[i] != null)
                {
                    _registeredLights[i].RestoreImmediate();
                }
            }

            ApplyIntermediateTubeEmission(1f, Color.white);

            if (_renderBaselineCaptured)
            {
                RenderSettings.ambientLight = _baselineAmbientLight;
                RenderSettings.ambientIntensity = _baselineAmbientIntensity;
                RenderSettings.fogDensity = _baselineFogDensity;
                RenderSettings.fogColor = _baselineFogColor;
            }

            if (_volumeBaselineCaptured && _volumeColorAdjustments != null)
            {
                _volumeColorAdjustments.postExposure.value = _baselinePostExposure;
                _volumeColorAdjustments.colorFilter.value = _baselineColorFilter;
            }
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            ResetAllLightingImmediate();
            CaptureRenderBaseline();
            if (registerSceneLightsOnStart)
            {
                RegisterSceneLights();
            }
            SetupVolumeAccess();
            BindSceneIntegrations();
        }

        private float GetDefaultProfileDuration(FlickerProfile profile)
        {
            return profile switch
            {
                FlickerProfile.SubtleInstability => config.SubtleInstabilityDuration,
                FlickerProfile.ShortIrregular => config.ShortIrregularDuration,
                FlickerProfile.GradualDimming => config.GradualDimmingDuration,
                FlickerProfile.SuddenBlackout => config.SuddenBlackoutHoldDuration,
                FlickerProfile.SlowRecovery => config.SlowRecoveryDuration,
                _ => config.ShortIrregularDuration
            };
        }

        private float GetDefaultProfileMinScale(FlickerProfile profile)
        {
            return profile switch
            {
                FlickerProfile.SubtleInstability => config.SubtleInstabilityMinLevel,
                FlickerProfile.ShortIrregular => config.ShortIrregularMinLevel,
                FlickerProfile.GradualDimming => config.GradualDimmingMinLevel,
                FlickerProfile.SuddenBlackout => 0f,
                FlickerProfile.SlowRecovery => 0.1f,
                _ => 0.25f
            };
        }
    }
}
