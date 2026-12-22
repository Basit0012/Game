using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using EndlessHallway.Director;
using EndlessHallway.Player;

namespace EndlessHallway.Lighting
{
    /// <summary>
    /// Subtle psychological camera horror controller attached to the child Main Camera transform.
    /// Applies bounded breathing, movement sway, high-dread instability, small event impacts,
    /// and URP post-processing scaling while guaranteeing clean baseline recovery and never
    /// modifying FirstPersonController rotation/physics or permanently locking FOV.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    public class CameraHorrorController : MonoBehaviour
    {
        [Header("Configuration")]
        [SerializeField] private CameraHorrorConfig config;

        [Header("Optional Scene References (Auto-Discovered if Null)")]
        [SerializeField] private Camera targetCamera;
        [SerializeField] private Volume globalVolume;
        [SerializeField] private TensionDirector tensionDirector;
        [SerializeField] private FirstPersonController firstPersonController;
        [SerializeField] private CharacterController characterController;
        [SerializeField] private bool effectsEnabled = true;

        private Vector3 _baselineLocalPosition;
        private Quaternion _baselineLocalRotation = Quaternion.identity;
        private float _baselineFieldOfView = 62f;
        private bool _cameraBaselineCaptured;

        private VolumeProfile _runtimeProfile;
        private Vignette _vignette;
        private FilmGrain _filmGrain;
        private ChromaticAberration _chromaticAberration;
        private ColorAdjustments _colorAdjustments;
        private LensDistortion _lensDistortion;

        private float _baseVignette = 0.26f;
        private float _baseGrain = 0.20f;
        private float _baseChromatic = 0.025f;
        private float _baseExposure = 0.28f;
        private float _baseSaturation = -14f;
        private Color _baseColorFilter = new Color(0.98f, 0.94f, 0.86f);
        private float _baseLensDistortion;
        private bool _volumeReady;

        private float _breathingPhase;
        private float _walkPhase;
        private float _noiseSeedX;
        private float _noiseSeedY;

        private float _impactIntensity;
        private float _externalShakeMeters;
        private float _impactTiltSign = 1f;
        private float _currentFovDelta;
        private float _foldPulseRemaining;
        private float _foldPulseDuration;

        private float _lightingExposureOffset;
        private Color _lightingTintTarget = Color.white;
        private float _lightingTintBlend;

        private float? _debugDreadOverride;
        private float _currentDread;
        private Vector3 _lastWorldPosition;
        private bool _hasLastWorldPosition;

        public CameraHorrorConfig Config => config;
        public Camera TargetCamera => targetCamera;
        public bool EffectsEnabled
        {
            get => effectsEnabled;
            set
            {
                effectsEnabled = value;
                if (!effectsEnabled)
                {
                    RestoreBaselineImmediate();
                }
            }
        }

        public bool HasVolumeProfile => _volumeReady;
        public float BaselineFieldOfView => _baselineFieldOfView;
        public float CurrentFovDelta => _currentFovDelta;
        public float CurrentImpactIntensity => _impactIntensity;
        public float CurrentVignetteIntensity => _vignette != null ? _vignette.intensity.value : 0f;
        public float CurrentFilmGrainIntensity => _filmGrain != null ? _filmGrain.intensity.value : 0f;
        public float CurrentChromaticAberrationIntensity => _chromaticAberration != null ? _chromaticAberration.intensity.value : 0f;

        private void Awake()
        {
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<CameraHorrorConfig>();
            }

            CaptureCameraBaseline();
            _noiseSeedX = Random.Range(1f, 50f);
            _noiseSeedY = Random.Range(51f, 100f);
        }

        private void Start()
        {
            BindSceneReferences();
            SetupVolumeOverrides();
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }

            CaptureCameraBaseline();

            if (!effectsEnabled)
            {
                RestoreTransformAndFovSmooth(dt);
                ApplyVolumePostProcessing(0f, dt);
                return;
            }

            float targetDread = _debugDreadOverride ?? (tensionDirector != null ? tensionDirector.CurrentDread : 0f);
            _currentDread = Mathf.MoveTowards(_currentDread, targetDread, 40f * dt);
            float dread01 = Mathf.Clamp01(_currentDread / 100f);

            // 1. Decay any active event impact cleanly back to 0.
            if (_impactIntensity > 0f)
            {
                _impactIntensity = Mathf.MoveTowards(_impactIntensity, 0f, config.ImpactRecoverySpeed * dt);
            }

            // 2. Compute subtle physiological breathing (local child camera transform only).
            float breathFreq = Mathf.Lerp(config.BaseBreathingFrequencyHz, config.HighDreadBreathingFrequencyHz, dread01);
            _breathingPhase += dt * breathFreq * Mathf.PI * 2f;
            float breathWave = Mathf.Sin(_breathingPhase);
            float breathVert = breathWave * Mathf.Lerp(config.BaseBreathingVerticalMeters, config.HighDreadBreathingVerticalMeters, dread01);
            float breathPitch = Mathf.Cos(_breathingPhase) * Mathf.Lerp(config.BaseBreathingPitchDegrees, config.HighDreadBreathingPitchDegrees, dread01);

            // 3. Subtle movement sway matching walk vs sprint.
            float speedNorm = EstimateHorizontalSpeedNormalized(dt);
            bool sprinting = firstPersonController != null && firstPersonController.IsSprinting;
            float swayFreq = sprinting ? config.SprintRollFrequencyHz : config.WalkRollFrequencyHz;
            float swayAmp = (sprinting ? config.SprintRollAmplitudeDegrees : config.WalkRollAmplitudeDegrees) * speedNorm;
            _walkPhase += dt * swayFreq * Mathf.PI * 2f;
            float moveRoll = Mathf.Sin(_walkPhase) * swayAmp;

            // 4. High-dread subtle instability (bounded cleanly, never nausea-inducing).
            float instability01 = 0f;
            if (_currentDread > config.DreadInstabilityThreshold)
            {
                instability01 = Mathf.Clamp01((_currentDread - config.DreadInstabilityThreshold) / Mathf.Max(1f, 100f - config.DreadInstabilityThreshold));
            }

            float jitterTime = Time.time * 1.9f;
            float noiseX = (Mathf.PerlinNoise(_noiseSeedX, jitterTime) - 0.5f) * 2f;
            float noiseY = (Mathf.PerlinNoise(_noiseSeedY, jitterTime * 1.15f) - 0.5f) * 2f;
            Vector3 jitterPos = new Vector3(noiseX, noiseY, 0f) * (config.MaxMicroJitterPositionMeters * instability01);
            float jitterRoll = noiseX * config.MaxMicroJitterRotationDegrees * instability01;
            float jitterPitch = noiseY * (config.MaxMicroJitterRotationDegrees * 0.65f) * instability01;

            // 5. External rumble (e.g. a moving elevator cabin); 0 when nothing is shaking the player.
            Vector3 rumblePos = Vector3.zero;
            float rumbleRoll = 0f;
            if (_externalShakeMeters > 0f)
            {
                float rt = Time.time * 23f;
                rumblePos = new Vector3(
                    (Mathf.PerlinNoise(_noiseSeedX + 7.1f, rt) - 0.5f) * 2f,
                    (Mathf.PerlinNoise(_noiseSeedY + 3.3f, rt * 1.3f) - 0.5f) * 2f,
                    0f) * _externalShakeMeters;
                rumbleRoll = (Mathf.PerlinNoise(_noiseSeedX, rt * 0.7f) - 0.5f) * 2f * _externalShakeMeters * 40f;
            }

            // 6. Event micro-impact offset.
            Vector3 impactPos = new Vector3(0f, -config.MaxImpactOffsetMeters * _impactIntensity, 0f);
            float impactRoll = config.MaxImpactTiltDegrees * _impactIntensity * _impactTiltSign;
            float impactPitch = config.MaxImpactTiltDegrees * 0.55f * _impactIntensity;

            float foldRoll = 0f;
            float foldFovOffset = 0f;
            if (_foldPulseRemaining > 0f)
            {
                _foldPulseRemaining = Mathf.Max(0f, _foldPulseRemaining - dt);
                float norm = 1f - (_foldPulseRemaining / Mathf.Max(0.1f, _foldPulseDuration));
                float wave = Mathf.Sin(norm * Mathf.PI);
                foldRoll = wave * 24f;
                foldFovOffset = wave * 7.5f;
            }

            if (targetCamera != null)
            {
                transform.localPosition = _baselineLocalPosition + new Vector3(0f, breathVert, 0f) + jitterPos + impactPos + rumblePos;
                Quaternion offsetRot = Quaternion.Euler(breathPitch + jitterPitch + impactPitch, 0f, moveRoll + jitterRoll + impactRoll + foldRoll + rumbleRoll);
                transform.localRotation = _baselineLocalRotation * offsetRot;

                // Subtle, bounded FOV contraction with dread + transient impact compression.
                float targetFovDelta = (config.MaxSustainedDreadFovCompression * instability01 * 0.7f) + (config.MaxImpactFovDelta * _impactIntensity) + foldFovOffset;
                _currentFovDelta = Mathf.MoveTowards(_currentFovDelta, targetFovDelta, config.FovRecoverySpeed * 4f * dt);
                targetCamera.fieldOfView = Mathf.Clamp(_baselineFieldOfView + _currentFovDelta, 50f, 80f);
            }

            ApplyVolumePostProcessing(dread01, dt);
        }

        private void OnDisable()
        {
            _externalShakeMeters = 0f;
            RestoreBaselineImmediate();
        }

        private void OnDestroy()
        {
            RestoreBaselineImmediate();
            if (_runtimeProfile != null && globalVolume != null && globalVolume.sharedProfile != _runtimeProfile)
            {
                Destroy(_runtimeProfile);
                _runtimeProfile = null;
            }
        }

        public void SetDependencies(
            CameraHorrorConfig overrideConfig,
            Camera cam,
            Volume volume,
            TensionDirector director)
        {
            if (overrideConfig != null) config = overrideConfig;
            if (cam != null)
            {
                targetCamera = cam;
                _cameraBaselineCaptured = false;
                CaptureCameraBaseline();
            }
            if (volume != null)
            {
                globalVolume = volume;
                _volumeReady = false;
                SetupVolumeOverrides();
            }
            if (director != null) tensionDirector = director;
        }

        /// <summary>Sustained camera rumble in metres (clamped to 1.5 cm). Pass 0 to stop.</summary>
        public void SetExternalShake(float metres)
        {
            _externalShakeMeters = Mathf.Clamp(metres, 0f, 0.015f);
        }

        public float ExternalShakeMeters => _externalShakeMeters;

        public void TriggerImpact(float normalizedStrength = 0.5f)
        {
            if (!effectsEnabled) return;
            float clamped = Mathf.Clamp01(normalizedStrength);
            if (clamped >= _impactIntensity * 0.8f)
            {
                _impactIntensity = Mathf.Max(_impactIntensity, clamped);
                _impactTiltSign = Random.value < 0.5f ? -1f : 1f;
            }
        }

        public void TriggerHallwayFoldPulse(float durationSeconds = 1.6f)
        {
            if (!effectsEnabled) return;
            _foldPulseDuration = Mathf.Max(0.25f, durationSeconds);
            _foldPulseRemaining = _foldPulseDuration;
        }

        public void SetLightingVolumeOffsets(float exposureOffset, Color tintTarget, float tintBlend)
        {
            _lightingExposureOffset = exposureOffset;
            _lightingTintTarget = tintTarget;
            _lightingTintBlend = Mathf.Clamp01(tintBlend);
        }

        public void SetDebugDreadOverride(float? dreadValue)
        {
            _debugDreadOverride = dreadValue.HasValue ? Mathf.Clamp(dreadValue.Value, 0f, 100f) : null;
        }

        public void RestoreBaselineImmediate()
        {
            _impactIntensity = 0f;
            _foldPulseRemaining = 0f;
            _currentFovDelta = 0f;
            _lightingExposureOffset = 0f;
            _lightingTintBlend = 0f;
            _currentDread = 0f;
            _debugDreadOverride = null;

            if (_cameraBaselineCaptured && targetCamera != null)
            {
                transform.localPosition = _baselineLocalPosition;
                transform.localRotation = _baselineLocalRotation;
                targetCamera.fieldOfView = _baselineFieldOfView;
            }

            if (_volumeReady)
            {
                if (_vignette != null) _vignette.intensity.value = _baseVignette;
                if (_filmGrain != null) _filmGrain.intensity.value = _baseGrain;
                if (_chromaticAberration != null) _chromaticAberration.intensity.value = _baseChromatic;
                if (_colorAdjustments != null)
                {
                    _colorAdjustments.postExposure.value = _baseExposure;
                    _colorAdjustments.saturation.value = _baseSaturation;
                    _colorAdjustments.colorFilter.value = _baseColorFilter;
                }
                if (_lensDistortion != null) _lensDistortion.intensity.value = _baseLensDistortion;
            }
        }

        private void BindSceneReferences()
        {
            if (targetCamera == null) targetCamera = GetComponent<Camera>();
            if (tensionDirector == null) tensionDirector = FindFirstObjectByType<TensionDirector>();
            if (globalVolume == null) globalVolume = FindFirstObjectByType<Volume>();
            if (firstPersonController == null) firstPersonController = GetComponentInParent<FirstPersonController>();
            if (characterController == null) characterController = GetComponentInParent<CharacterController>();
        }

        private void CaptureCameraBaseline()
        {
            if (targetCamera == null) targetCamera = GetComponent<Camera>();
            if (_cameraBaselineCaptured || targetCamera == null) return;

            _baselineLocalPosition = transform.localPosition;
            _baselineLocalRotation = transform.localRotation;
            _baselineFieldOfView = targetCamera.fieldOfView > 1f ? targetCamera.fieldOfView : 62f;
            _cameraBaselineCaptured = true;
        }

        private void SetupVolumeOverrides()
        {
            if (_volumeReady || globalVolume == null || globalVolume.sharedProfile == null)
            {
                return;
            }

            // Always work on a runtime clone so disk VolumeProfile assets remain clean.
            _runtimeProfile = Instantiate(globalVolume.sharedProfile);
            _runtimeProfile.name = $"{globalVolume.sharedProfile.name}_Runtime";
            globalVolume.profile = _runtimeProfile;

            if (_runtimeProfile.TryGet(out _vignette))
            {
                _baseVignette = _vignette.intensity.value;
            }
            else
            {
                _vignette = _runtimeProfile.Add<Vignette>(true);
                _baseVignette = config.BaselineVignetteIntensity;
                _vignette.intensity.Override(_baseVignette);
            }

            if (_runtimeProfile.TryGet(out _filmGrain))
            {
                _baseGrain = _filmGrain.intensity.value;
            }
            else
            {
                _filmGrain = _runtimeProfile.Add<FilmGrain>(true);
                _baseGrain = config.BaselineFilmGrainIntensity;
                _filmGrain.intensity.Override(_baseGrain);
            }

            if (_runtimeProfile.TryGet(out _chromaticAberration))
            {
                _baseChromatic = _chromaticAberration.intensity.value;
            }
            else
            {
                _chromaticAberration = _runtimeProfile.Add<ChromaticAberration>(true);
                _baseChromatic = config.BaselineChromaticAberration;
                _chromaticAberration.intensity.Override(_baseChromatic);
            }

            if (_runtimeProfile.TryGet(out _colorAdjustments))
            {
                _baseExposure = _colorAdjustments.postExposure.value;
                _baseSaturation = _colorAdjustments.saturation.value;
                _baseColorFilter = _colorAdjustments.colorFilter.value;
            }
            else
            {
                _colorAdjustments = _runtimeProfile.Add<ColorAdjustments>(true);
                _baseExposure = config.BaselinePostExposure;
                _baseSaturation = config.BaselineSaturation;
                _baseColorFilter = Color.white;
                _colorAdjustments.postExposure.Override(_baseExposure);
                _colorAdjustments.saturation.Override(_baseSaturation);
            }

            if (_runtimeProfile.TryGet(out _lensDistortion))
            {
                _baseLensDistortion = _lensDistortion.intensity.value;
            }
            else
            {
                _lensDistortion = _runtimeProfile.Add<LensDistortion>(true);
                _baseLensDistortion = 0f;
                _lensDistortion.intensity.Override(0f);
            }

            _volumeReady = true;
        }

        private void RestoreTransformAndFovSmooth(float dt)
        {
            if (!_cameraBaselineCaptured || targetCamera == null) return;

            transform.localPosition = Vector3.Lerp(transform.localPosition, _baselineLocalPosition, Mathf.Clamp01(dt * 8f));
            transform.localRotation = Quaternion.Slerp(transform.localRotation, _baselineLocalRotation, Mathf.Clamp01(dt * 8f));
            _currentFovDelta = Mathf.MoveTowards(_currentFovDelta, 0f, config.FovRecoverySpeed * 5f * dt);
            targetCamera.fieldOfView = _baselineFieldOfView + _currentFovDelta;
        }

        private void ApplyVolumePostProcessing(float dread01, float dt)
        {
            if (!_volumeReady) return;

            float blend = Mathf.Clamp01(dt * config.PostProcessBlendSpeed);
            float impactBoost = _impactIntensity * 0.12f;

            if (_vignette != null)
            {
                float targetVignette = Mathf.Lerp(_baseVignette, config.MaxDreadVignetteIntensity, dread01) + impactBoost * 0.6f;
                _vignette.intensity.value = Mathf.Lerp(_vignette.intensity.value, Mathf.Clamp(targetVignette, 0f, 0.7f), blend);
            }

            if (_filmGrain != null)
            {
                float targetGrain = Mathf.Lerp(_baseGrain, config.MaxDreadFilmGrainIntensity, dread01) + impactBoost;
                _filmGrain.intensity.value = Mathf.Lerp(_filmGrain.intensity.value, Mathf.Clamp(targetGrain, 0f, 0.8f), blend);
            }

            if (_chromaticAberration != null)
            {
                float targetChromatic = Mathf.Lerp(_baseChromatic, config.MaxDreadChromaticAberration, dread01) + (_impactIntensity * 0.14f);
                _chromaticAberration.intensity.value = Mathf.Lerp(_chromaticAberration.intensity.value, Mathf.Clamp(targetChromatic, 0f, 0.45f), blend);
            }

            if (_colorAdjustments != null)
            {
                float targetExposure = _baseExposure + (config.MaxDreadExposureDrop * dread01) + _lightingExposureOffset;
                _colorAdjustments.postExposure.value = Mathf.Lerp(_colorAdjustments.postExposure.value, targetExposure, Mathf.Clamp01(dt * 6f));

                float targetSat = Mathf.Lerp(_baseSaturation, config.MaxDreadSaturation, dread01);
                _colorAdjustments.saturation.value = Mathf.Lerp(_colorAdjustments.saturation.value, targetSat, blend);

                Color targetFilter = Color.Lerp(_baseColorFilter, _lightingTintTarget, _lightingTintBlend);
                _colorAdjustments.colorFilter.value = Color.Lerp(_colorAdjustments.colorFilter.value, targetFilter, blend);
            }

            if (_lensDistortion != null)
            {
                float targetDistortion = Mathf.Lerp(_baseLensDistortion, config.MaxDreadLensDistortion, dread01 * dread01);
                _lensDistortion.intensity.value = Mathf.Lerp(_lensDistortion.intensity.value, targetDistortion, blend);
            }
        }

        private float EstimateHorizontalSpeedNormalized(float dt)
        {
            if (characterController != null)
            {
                Vector3 vel = characterController.velocity;
                vel.y = 0f;
                return Mathf.Clamp01(vel.magnitude / 5.4f);
            }

            Vector3 now = transform.position;
            if (!_hasLastWorldPosition)
            {
                _lastWorldPosition = now;
                _hasLastWorldPosition = true;
                return 0f;
            }

            Vector3 delta = now - _lastWorldPosition;
            delta.y = 0f;
            _lastWorldPosition = now;
            return Mathf.Clamp01((delta.magnitude / Mathf.Max(0.001f, dt)) / 5.4f);
        }
    }
}
