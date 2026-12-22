using UnityEngine;

namespace EndlessHallway.Finale
{
    /// <summary>
    /// Attic access door controlled by the finale state machine. It stays closed while the
    /// eighth loop is unresolved, creaks open in front of the player when the lift sets them down
    /// below it, and slams shut behind them once they are inside.
    /// </summary>
    public class AtticDoor : MonoBehaviour
    {
        [SerializeField] private Transform hingePivot;
        [Tooltip("Swing toward the stairwell. Past ~90 degrees the leaf would cut into the stair wall.")]
        [SerializeField] private float openAngle = 88f;
        [SerializeField] private float swingSpeed = 3.4f;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip openClip;
        [SerializeField] private AudioClip closeClip;

        [Header("Creak-open reveal")]
        [Tooltip("The door first cracks open this far, as if something on the other side pulled it.")]
        [SerializeField] private float crackAngle = 11f;
        [SerializeField, Min(0.05f)] private float crackSeconds = 0.45f;
        [SerializeField, Min(0f)] private float crackHoldSeconds = 0.9f;
        [SerializeField, Min(0.1f)] private float swingSeconds = 2.6f;

        private bool _isOpen;
        private float _closedY;
        private float _currentY;
        private bool _initialized;
        private bool _revealing;
        private float _revealTime;

        public bool IsOpen => _isOpen;
        public bool IsRevealing => _revealing;
        public float CurrentAngle => Mathf.DeltaAngle(_closedY, _currentY);
        public float OpenAngle => openAngle;
        /// <summary>Seconds from <see cref="OpenSlowly"/> until the door is fully open.</summary>
        public float RevealDuration => crackSeconds + crackHoldSeconds + swingSeconds;

        private void Awake()
        {
            EnsureInitialized();
            _isOpen = false;
            _currentY = _closedY;
            ApplyAngle();
        }

        private void Update()
        {
            EnsureInitialized();
            if (_revealing)
            {
                TickReveal(Time.deltaTime);
                return;
            }

            float targetY = _isOpen ? _closedY + openAngle : _closedY;
            _currentY = Mathf.LerpAngle(_currentY, targetY, Time.deltaTime * swingSpeed);
            ApplyAngle();
        }

        public void SetOpen(bool open, bool immediate = false, bool playAudio = true)
        {
            EnsureInitialized();
            _revealing = false;
            if (_isOpen == open && !immediate)
            {
                return;
            }

            _isOpen = open;
            if (immediate)
            {
                _currentY = _isOpen ? _closedY + openAngle : _closedY;
                ApplyAngle();
            }

            if (playAudio)
            {
                PlayClip(_isOpen ? openClip : closeClip, 0.85f);
            }
        }

        /// <summary>
        /// Scripted reveal: a short crack open, a held beat, then a slow eased swing to fully open.
        /// </summary>
        public void OpenSlowly(bool playAudio = true)
        {
            EnsureInitialized();
            if (_isOpen && !_revealing)
            {
                return;
            }

            _isOpen = true;
            _revealing = true;
            _revealTime = 0f;
            if (playAudio)
            {
                PlayClip(openClip, 0.95f);
            }
        }

        public void Configure(Transform hinge, AudioSource source, AudioClip openSound, AudioClip closeSound)
        {
            hingePivot = hinge;
            audioSource = source;
            openClip = openSound;
            closeClip = closeSound;
            EnsureInitialized();
        }

        /// <summary>Angle of the scripted reveal at time t (seconds since it started).</summary>
        public float RevealAngleAt(float t)
        {
            if (t <= crackSeconds)
            {
                return crackAngle * Mathf.SmoothStep(0f, 1f, t / crackSeconds);
            }

            t -= crackSeconds;
            if (t <= crackHoldSeconds)
            {
                return crackAngle;
            }

            t -= crackHoldSeconds;
            float u = Mathf.Clamp01(t / swingSeconds);
            // Ease in slowly, then let the weight of the door carry it the rest of the way.
            float eased = u < 0.5f ? 2f * u * u : 1f - Mathf.Pow(-2f * u + 2f, 2f) * 0.5f;
            return Mathf.Lerp(crackAngle, openAngle, eased);
        }

        private void TickReveal(float dt)
        {
            _revealTime += dt;
            _currentY = _closedY + RevealAngleAt(_revealTime);
            ApplyAngle();
            if (_revealTime >= RevealDuration)
            {
                _revealing = false;
            }
        }

        private void PlayClip(AudioClip clip, float volume)
        {
            if (audioSource != null && clip != null)
            {
                audioSource.PlayOneShot(clip, volume);
            }
        }

        private void EnsureInitialized()
        {
            if (_initialized)
            {
                return;
            }

            if (hingePivot == null)
            {
                hingePivot = transform;
            }

            _closedY = hingePivot.localEulerAngles.y;
            _currentY = _closedY;
            _initialized = true;
        }

        private void ApplyAngle()
        {
            if (hingePivot == null)
            {
                return;
            }

            Vector3 euler = hingePivot.localEulerAngles;
            hingePivot.localEulerAngles = new Vector3(euler.x, _currentY, euler.z);
        }
    }
}
