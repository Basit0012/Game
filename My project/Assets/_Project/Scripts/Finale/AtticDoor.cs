using UnityEngine;

namespace EndlessHallway.Finale
{
    /// <summary>
    /// Attic access door controlled by the finale state machine. It stays closed while the
    /// eighth loop is unresolved, swings open when the attic is earned, and closes behind the player.
    /// </summary>
    public class AtticDoor : MonoBehaviour
    {
        [SerializeField] private Transform hingePivot;
        [SerializeField] private float openAngle = 98f;
        [SerializeField] private float swingSpeed = 3.4f;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip openClip;
        [SerializeField] private AudioClip closeClip;

        private bool _isOpen;
        private float _closedY;
        private float _currentY;
        private bool _initialized;

        public bool IsOpen => _isOpen;
        public float CurrentAngle => _currentY - _closedY;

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
            float targetY = _isOpen ? _closedY + openAngle : _closedY;
            _currentY = Mathf.LerpAngle(_currentY, targetY, Time.deltaTime * swingSpeed);
            ApplyAngle();
        }

        public void SetOpen(bool open, bool immediate = false, bool playAudio = true)
        {
            EnsureInitialized();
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

            if (playAudio && audioSource != null)
            {
                AudioClip clip = _isOpen ? openClip : closeClip;
                if (clip != null)
                {
                    audioSource.PlayOneShot(clip, 0.85f);
                }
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
