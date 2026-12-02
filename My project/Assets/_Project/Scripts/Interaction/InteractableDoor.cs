using UnityEngine;

namespace EndlessHallway.Interaction
{
    /// <summary>
    /// Hinged hotel door that swings smoothly open or closed on interaction.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class InteractableDoor : MonoBehaviour, IInteractable
    {
        [SerializeField] private string doorLabel = "Door";
        [SerializeField] private Transform hingePivot;
        [SerializeField] private float openAngle = 92f;
        [SerializeField] private float swingSpeed = 4.5f;
        [SerializeField] private AudioClip openClip;
        [SerializeField] private AudioClip closeClip;

        private AudioSource _audioSource;
        private bool _isOpen;
        private float _closedY;
        private float _currentY;

        public string PromptText => _isOpen ? $"Close {doorLabel}" : $"Open {doorLabel}";
        public bool IsOpen => _isOpen;

        public void SetOpenState(bool open, bool immediate = false)
        {
            _isOpen = open;
            if (immediate && hingePivot != null)
            {
                float targetY = _isOpen ? _closedY + openAngle : _closedY;
                _currentY = targetY;
                Vector3 e = hingePivot.localEulerAngles;
                hingePivot.localEulerAngles = new Vector3(e.x, _currentY, e.z);
            }
        }

        private void Awake()
        {
            _audioSource = GetComponent<AudioSource>();
            _audioSource.spatialBlend = 1f;
            _audioSource.playOnAwake = false;

            if (hingePivot == null)
            {
                hingePivot = transform;
            }
            _closedY = hingePivot.localEulerAngles.y;
            _currentY = _closedY;
        }

        private void Update()
        {
            float targetY = _isOpen ? _closedY + openAngle : _closedY;
            _currentY = Mathf.LerpAngle(_currentY, targetY, Time.deltaTime * swingSpeed);
            Vector3 e = hingePivot.localEulerAngles;
            hingePivot.localEulerAngles = new Vector3(e.x, _currentY, e.z);
        }

        public void Interact()
        {
            _isOpen = !_isOpen;
            AudioClip clip = _isOpen ? openClip : closeClip;
            if (clip != null)
            {
                _audioSource.PlayOneShot(clip, 0.7f);
            }
        }
    }
}
