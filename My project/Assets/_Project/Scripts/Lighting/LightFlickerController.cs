using System.Collections.Generic;
using UnityEngine;

namespace EndlessHallway.Lighting
{
    /// <summary>
    /// Controls an individual Light and any paired emissive fixture renderers across five
    /// non-repeating flicker profiles while preserving baseline intensity/color and respecting cooldowns.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Light))]
    public class LightFlickerController : MonoBehaviour
    {
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        [SerializeField] private Light targetLight;
        [SerializeField] private HotelLightingZone zone = HotelLightingZone.Unknown;
        [SerializeField] private List<Renderer> pairedEmissiveRenderers = new List<Renderer>();
        [SerializeField] private float baselineIntensity = 1f;
        [SerializeField] private Color baselineColor = Color.white;
        [SerializeField] private bool baselineEnabled = true;

        private MaterialPropertyBlock _emissionBlock;
        private Color _baselineEmissionColor = new Color(1.10f, 0.96f, 0.62f, 1f);
        private bool _baselineCaptured;

        private bool _isFlickering;
        private FlickerProfile _activeProfile;
        private float _flickerDuration;
        private float _flickerElapsed;
        private float _profileMinScale = 0.2f;
        private float _stepTimer;
        private float _currentStepTarget = 1f;
        private float _currentFlickerMultiplier = 1f;
        private float _cooldownRemaining;

        private float _externalIntensityMultiplier = 1f;
        private Color _externalTint = Color.white;
        private float _blackoutEmissionFloor = 0.02f;

        public Light TargetLight => targetLight;
        public HotelLightingZone Zone
        {
            get => zone;
            set => zone = value;
        }

        public float BaselineIntensity => baselineIntensity;
        public Color BaselineColor => baselineColor;
        public bool BaselineEnabled => baselineEnabled;
        public bool IsFlickering => _isFlickering;
        public FlickerProfile ActiveProfile => _activeProfile;
        public float CurrentFlickerMultiplier => _currentFlickerMultiplier;
        public float ExternalIntensityMultiplier => _externalIntensityMultiplier;
        public float CooldownRemaining => _cooldownRemaining;
        public bool IsOnCooldown => _cooldownRemaining > 0.001f;

        private void Awake()
        {
            if (_emissionBlock == null)
            {
                _emissionBlock = new MaterialPropertyBlock();
            }
            EnsureBaselineCaptured();
        }

        private void OnDisable()
        {
            RestoreImmediate();
        }

        private void OnDestroy()
        {
            RestoreImmediate();
        }

        public void EnsureBaselineCaptured()
        {
            if (targetLight == null)
            {
                targetLight = GetComponent<Light>();
            }

            if (_baselineCaptured || targetLight == null)
            {
                return;
            }

            baselineIntensity = targetLight.intensity;
            baselineColor = targetLight.color;
            baselineEnabled = targetLight.enabled;
            _baselineCaptured = true;
        }

        public void SetEmissionBaseline(Color emissionColor, float blackoutFloor)
        {
            _baselineEmissionColor = emissionColor;
            _blackoutEmissionFloor = Mathf.Clamp01(blackoutFloor);
        }

        public void RegisterPairedRenderer(Renderer renderer)
        {
            if (renderer == null || pairedEmissiveRenderers.Contains(renderer))
            {
                return;
            }

            pairedEmissiveRenderers.Add(renderer);
        }

        public void ClearPairedRenderers()
        {
            pairedEmissiveRenderers.Clear();
        }

        public bool CanTriggerFlicker(bool bypassCooldown = false)
        {
            EnsureBaselineCaptured();
            if (targetLight == null || !baselineEnabled)
            {
                return false;
            }

            return bypassCooldown || !IsOnCooldown;
        }

        public bool TriggerFlicker(
            FlickerProfile profile,
            float durationSeconds,
            float minScale = 0.2f,
            float cooldownSeconds = 8f,
            bool bypassCooldown = false)
        {
            if (!CanTriggerFlicker(bypassCooldown))
            {
                return false;
            }

            _isFlickering = true;
            _activeProfile = profile;
            _flickerDuration = Mathf.Max(0.15f, durationSeconds);
            _flickerElapsed = 0f;
            _profileMinScale = Mathf.Clamp01(minScale);
            _stepTimer = 0f;
            _cooldownRemaining = Mathf.Max(_cooldownRemaining, Mathf.Max(0.1f, cooldownSeconds));

            // Pick an immediate meaningful initial sample so single-frame checks observe response.
            _currentStepTarget = EvaluateInitialStepTarget(profile);
            _currentFlickerMultiplier = _currentStepTarget;
            ApplyOutput();
            return true;
        }

        public void SetExternalAtmosphere(float intensityMultiplier, Color tint)
        {
            EnsureBaselineCaptured();
            _externalIntensityMultiplier = Mathf.Clamp(intensityMultiplier, 0f, 1.5f);
            _externalTint = tint;
            ApplyOutput();
        }

        public void Tick(float deltaTime, float stepMin = 0.045f, float stepMax = 0.16f)
        {
            EnsureBaselineCaptured();
            if (targetLight == null)
            {
                return;
            }

            if (_cooldownRemaining > 0f)
            {
                _cooldownRemaining = Mathf.Max(0f, _cooldownRemaining - deltaTime);
            }

            if (_isFlickering)
            {
                _flickerElapsed += deltaTime;
                float normalized = Mathf.Clamp01(_flickerElapsed / _flickerDuration);
                UpdateFlickerMultiplier(normalized, deltaTime, stepMin, stepMax);

                if (normalized >= 1f)
                {
                    _isFlickering = false;
                    _currentFlickerMultiplier = 1f;
                }
            }
            else if (!Mathf.Approximately(_currentFlickerMultiplier, 1f))
            {
                _currentFlickerMultiplier = Mathf.MoveTowards(_currentFlickerMultiplier, 1f, deltaTime * 3.5f);
            }

            ApplyOutput();
        }

        public void RestoreImmediate()
        {
            _isFlickering = false;
            _currentFlickerMultiplier = 1f;
            _externalIntensityMultiplier = 1f;
            _externalTint = Color.white;
            _cooldownRemaining = 0f;

            if (_baselineCaptured && targetLight != null)
            {
                targetLight.intensity = baselineIntensity;
                targetLight.color = baselineColor;
                targetLight.enabled = baselineEnabled;
            }

            ApplyPairedEmission(1f);
        }

        private float EvaluateInitialStepTarget(FlickerProfile profile)
        {
            return profile switch
            {
                FlickerProfile.SubtleInstability => Mathf.Lerp(_profileMinScale, 0.92f, 0.4f),
                FlickerProfile.ShortIrregular => _profileMinScale,
                FlickerProfile.GradualDimming => 0.85f,
                FlickerProfile.SuddenBlackout => 0f,
                FlickerProfile.SlowRecovery => _profileMinScale,
                _ => 0.5f
            };
        }

        private void UpdateFlickerMultiplier(float t, float dt, float stepMin, float stepMax)
        {
            switch (_activeProfile)
            {
                case FlickerProfile.SubtleInstability:
                    _stepTimer -= dt;
                    if (_stepTimer <= 0f)
                    {
                        _stepTimer = Random.Range(stepMin * 1.4f, stepMax * 1.8f);
                        _currentStepTarget = Random.Range(_profileMinScale, 1.0f);
                    }
                    _currentFlickerMultiplier = Mathf.Lerp(_currentFlickerMultiplier, _currentStepTarget, Mathf.Clamp01(dt * 18f));
                    break;

                case FlickerProfile.ShortIrregular:
                    _stepTimer -= dt;
                    if (_stepTimer <= 0f)
                    {
                        _stepTimer = Random.Range(stepMin, stepMax);
                        float roll = Random.value;
                        _currentStepTarget = roll < 0.45f
                            ? _profileMinScale
                            : (roll < 0.75f ? Random.Range(_profileMinScale, 0.65f) : Random.Range(0.75f, 1.0f));
                    }
                    _currentFlickerMultiplier = Mathf.Lerp(_currentFlickerMultiplier, _currentStepTarget, Mathf.Clamp01(dt * 28f));
                    break;

                case FlickerProfile.GradualDimming:
                    // Smooth fall into low dim, holds briefly, then climbs gently back.
                    float dimCurve = t < 0.7f
                        ? Mathf.Lerp(1f, _profileMinScale, Mathf.SmoothStep(0f, 1f, t / 0.7f))
                        : Mathf.Lerp(_profileMinScale, 1f, Mathf.SmoothStep(0f, 1f, (t - 0.7f) / 0.3f));
                    _currentFlickerMultiplier = dimCurve;
                    break;

                case FlickerProfile.SuddenBlackout:
                    // Snap immediately to off, with a brief electrical sputter right before recovery completes.
                    if (t < 0.84f)
                    {
                        _currentFlickerMultiplier = 0f;
                    }
                    else
                    {
                        _stepTimer -= dt;
                        if (_stepTimer <= 0f)
                        {
                            _stepTimer = Random.Range(0.05f, 0.12f);
                            _currentStepTarget = Random.value < 0.5f ? 0.05f : 0.45f;
                        }
                        _currentFlickerMultiplier = _currentStepTarget;
                    }
                    break;

                case FlickerProfile.SlowRecovery:
                    float smooth = Mathf.SmoothStep(0f, 1f, t);
                    _currentFlickerMultiplier = Mathf.Lerp(_profileMinScale, 1.0f, smooth);
                    break;
            }
        }

        private void ApplyOutput()
        {
            if (!_baselineCaptured || targetLight == null)
            {
                return;
            }

            float composite = Mathf.Clamp(_externalIntensityMultiplier * _currentFlickerMultiplier, 0f, 1.5f);
            targetLight.enabled = baselineEnabled && composite > 0.002f;
            targetLight.intensity = baselineIntensity * composite;
            targetLight.color = baselineColor * _externalTint;

            ApplyPairedEmission(composite);
        }

        private void ApplyPairedEmission(float compositeScale)
        {
            if (pairedEmissiveRenderers == null || pairedEmissiveRenderers.Count == 0)
            {
                return;
            }

            float clampedScale = Mathf.Max(_blackoutEmissionFloor, compositeScale);
            if (compositeScale > 0.99f)
            {
                clampedScale = 1f;
            }

            if (_emissionBlock == null)
            {
                _emissionBlock = new MaterialPropertyBlock();
            }

            Color targetEmission = _baselineEmissionColor * _externalTint * clampedScale;
            targetEmission.a = 1f;

            for (int i = 0; i < pairedEmissiveRenderers.Count; i++)
            {
                Renderer r = pairedEmissiveRenderers[i];
                if (r == null) continue;
                r.GetPropertyBlock(_emissionBlock);
                _emissionBlock.SetColor(EmissionColorId, targetEmission);
                r.SetPropertyBlock(_emissionBlock);
            }
        }
    }
}
