using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace EndlessHallway.Player
{
    /// <summary>
    /// Hand-held flashlight carried in the body's right hand (see <see cref="FirstPersonBody"/>).
    /// The spot light is a child of the flashlight's lens, so the beam always leaves the physical torch.
    /// Toggle with the "Player/Flashlight" action (F by default). Fades on and off, can drain a battery,
    /// flickers when low, and stutters now and then when dread is high.
    /// </summary>
    [DisallowMultipleComponent]
    public class PlayerFlashlight : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Light beam;
        [SerializeField] private FirstPersonBody body;
        [SerializeField] private FirstPersonController controller;
        [Tooltip("Renderers of the torch model; hidden while the torch is put away.")]
        [SerializeField] private Renderer[] modelRenderers;
        [Tooltip("While this object is active (e.g. the finale hand lantern), the torch is put away.")]
        [SerializeField] private GameObject putAwayWhileActive;
        [SerializeField] private AudioSource clickSource;
        [SerializeField] private AudioClip clickOn;
        [SerializeField] private AudioClip clickOff;

        [Header("Beam")]
        [SerializeField, Min(0f)] private float intensity = 28f;
        [SerializeField, Min(0.5f)] private float range = 20f;
        [SerializeField, Range(10f, 120f)] private float spotAngle = 50f;
        [SerializeField, Range(1f, 119f)] private float innerSpotAngle = 18f;
        [SerializeField] private Color color = new Color(1f, 0.93f, 0.8f);
        [SerializeField] private LightShadows shadows = LightShadows.Soft;
        [SerializeField, Range(0f, 1f)] private float shadowStrength = 0.85f;
        [SerializeField] private float fadeOnSeconds = 0.09f;
        [SerializeField] private float fadeOffSeconds = 0.14f;

        [Header("State")]
        [SerializeField] private bool startOn = true;

        [Header("Battery (optional)")]
        [SerializeField] private bool useBattery;
        [SerializeField, Min(1f)] private float batteryLifeSeconds = 900f;
        [SerializeField, Range(0f, 1f)] private float lowBatteryThreshold = 0.18f;
        [Tooltip("Below this charge the beam dims toward this fraction of full brightness.")]
        [SerializeField, Range(0f, 1f)] private float emptyBrightness = 0.25f;

        [Header("Malfunction (optional)")]
        [SerializeField] private bool malfunctions = true;
        [Tooltip("Stutters per minute at full dread; scales down to nothing at zero dread.")]
        [SerializeField] private float malfunctionsPerMinuteAtFullDread = 3f;

        private InputAction _toggleAction;
        private bool _isOn;
        private float _level;
        private float _battery = 1f;
        private float _flickerTimer;
        private float _flickerMultiplier = 1f;
        private float _stutterRemaining;
        private bool _putAway;
        private EndlessHallway.Director.TensionDirector _director;

        public bool IsOn => _isOn;
        public bool IsPutAway => _putAway;
        public float Battery01 => _battery;
        public float CurrentIntensity => beam != null && beam.enabled ? beam.intensity : 0f;
        public Light Beam => beam;

        public bool UseBattery
        {
            get => useBattery;
            set => useBattery = value;
        }

        private void Awake()
        {
            if (controller == null) controller = GetComponentInParent<FirstPersonController>();
            if (body == null) body = GetComponentInParent<FirstPersonBody>();
            if (putAwayWhileActive == null && controller != null)
            {
                // The finale hand lantern lives on the player root in the hotel scene.
                Transform lantern = controller.transform.Find("Finale_HandLantern");
                if (lantern != null) putAwayWhileActive = lantern.gameObject;
            }
            ApplyBeamSettings();
            _isOn = startOn;
            _level = _isOn ? 1f : 0f;
            ApplyLevel();
        }

        private void OnEnable()
        {
            BindInput();
        }

        private void Start()
        {
            _director = FindFirstObjectByType<EndlessHallway.Director.TensionDirector>();
        }

        private void BindInput()
        {
            if (InputSystem.actions == null) return;
            _toggleAction = InputSystem.actions.FindAction("Player/Flashlight");
            _toggleAction?.Enable();
        }

        private void OnValidate()
        {
            innerSpotAngle = Mathf.Min(innerSpotAngle, spotAngle - 1f);
            if (beam != null) ApplyBeamSettings();
        }

        public void ApplyBeamSettings()
        {
            if (beam == null) return;
            beam.type = LightType.Spot;
            beam.range = range;
            beam.spotAngle = spotAngle;
            beam.innerSpotAngle = innerSpotAngle;
            beam.color = color;
            beam.shadows = shadows;
            beam.shadowStrength = shadowStrength;
            beam.shadowBias = 0.03f;
            beam.shadowNormalBias = 0.25f;
            beam.shadowNearPlane = 0.08f;
            beam.renderMode = LightRenderMode.ForcePixel;
            beam.lightmapBakeType = LightmapBakeType.Realtime;
        }

        /// <summary>Switch the torch on or off (fades).</summary>
        public void SetOn(bool on, bool playClick = true)
        {
            if (_isOn == on) return;
            if (on && useBattery && _battery <= 0f) on = false;
            _isOn = on;
            if (playClick && clickSource != null)
            {
                AudioClip clip = on ? clickOn : clickOff;
                if (clip != null) clickSource.PlayOneShot(clip, 0.6f);
            }
        }

        public void Toggle() => SetOn(!_isOn);

        /// <summary>Refill the battery (0..1), e.g. from a battery pickup.</summary>
        public void Recharge(float amount01 = 1f)
        {
            _battery = Mathf.Clamp01(_battery + amount01);
        }

        /// <summary>Force a short power stutter (used by scripted scares).</summary>
        public void Stutter(float seconds = 0.6f)
        {
            _stutterRemaining = Mathf.Max(_stutterRemaining, seconds);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            UpdatePutAway();

            bool locked = controller != null && (controller.MovementLocked || controller.ExternalPauseActive);
            if (!_putAway && !locked && ToggleWasPressed()) Toggle();

            if (useBattery && _isOn)
            {
                _battery = Mathf.Max(0f, _battery - dt / batteryLifeSeconds);
                if (_battery <= 0f) SetOn(false, false);
            }

            UpdateFlicker(dt);

            float target = _isOn && !_putAway ? 1f : 0f;
            float fade = target > _level ? fadeOnSeconds : fadeOffSeconds;
            _level = Mathf.MoveTowards(_level, target, dt / Mathf.Max(0.01f, fade));
            ApplyLevel();
        }

        private bool ToggleWasPressed()
        {
            if (_toggleAction != null && _toggleAction.enabled) return _toggleAction.WasPressedThisFrame();
            return Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame;
        }

        private void UpdatePutAway()
        {
            bool putAway = putAwayWhileActive != null && putAwayWhileActive.activeInHierarchy;
            if (putAway == _putAway) return;
            _putAway = putAway;
            if (body != null) body.HoldRequested = !putAway;
            if (modelRenderers != null)
            {
                foreach (Renderer r in modelRenderers) if (r != null) r.enabled = !putAway;
            }
        }

        private void UpdateFlicker(float dt)
        {
            float dread01 = _director != null ? Mathf.Clamp01(_director.CurrentDread / 100f) : 0f;
            if (malfunctions && _isOn && _stutterRemaining <= 0f && dread01 > 0.35f)
            {
                float perSecond = malfunctionsPerMinuteAtFullDread / 60f * Mathf.InverseLerp(0.35f, 1f, dread01);
                if (Random.value < perSecond * dt) _stutterRemaining = Random.Range(0.25f, 0.9f);
            }

            bool lowBattery = useBattery && _battery < lowBatteryThreshold;
            if (_stutterRemaining > 0f || lowBattery)
            {
                _stutterRemaining = Mathf.Max(0f, _stutterRemaining - dt);
                _flickerTimer -= dt;
                if (_flickerTimer <= 0f)
                {
                    // Short irregular dips, mostly bright, sometimes nearly out.
                    _flickerTimer = Random.Range(0.03f, 0.12f);
                    float severity = _stutterRemaining > 0f ? 1f : Mathf.InverseLerp(lowBatteryThreshold, 0f, _battery);
                    _flickerMultiplier = Random.value < 0.25f + 0.35f * severity ? Random.Range(0.05f, 0.45f) : Random.Range(0.8f, 1f);
                }
            }
            else
            {
                _flickerMultiplier = Mathf.MoveTowards(_flickerMultiplier, 1f, dt * 8f);
            }
        }

        private void ApplyLevel()
        {
            if (beam == null) return;
            float batteryDim = useBattery && _battery < lowBatteryThreshold
                ? Mathf.Lerp(emptyBrightness, 1f, _battery / Mathf.Max(0.001f, lowBatteryThreshold))
                : 1f;
            // Ease-in so the filament "warms up" instead of popping.
            float eased = _level * _level * (3f - 2f * _level);
            float value = intensity * eased * batteryDim * _flickerMultiplier;
            beam.intensity = value;
            beam.enabled = value > 0.001f;
        }
    }
}
