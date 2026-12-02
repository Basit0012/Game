using UnityEngine;

namespace EndlessHallway.Interaction
{
    /// <summary>
    /// Vintage 1974 brass elevator controller that opens/closes the sliding gate doors and plays bell/door audio.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class InteractableElevator : MonoBehaviour, IInteractable
    {
        [SerializeField] private Transform leftDoor;
        [SerializeField] private Transform rightDoor;
        [SerializeField] private float slideOffset = 0.68f;
        [SerializeField] private float slideSpeed = 2.4f;
        [SerializeField] private Light cabinLight;
        [SerializeField] private AudioClip bellDingClip;
        [SerializeField] private AudioClip doorSlideClip;

        private AudioSource _audioSource;
        private Vector3 _leftClosedPos;
        private Vector3 _rightClosedPos;
        private bool _isOpen;

        public string PromptText => _isOpen ? "Close Elevator Gate" : "Call Elevator";
        public bool IsOpen => _isOpen;

        public void SetOpenState(bool open, bool immediate = false)
        {
            _isOpen = open;
            if (cabinLight != null)
            {
                cabinLight.intensity = _isOpen ? 2.4f : 1.0f;
            }
            if (immediate)
            {
                if (leftDoor != null)
                {
                    leftDoor.localPosition = _isOpen ? _leftClosedPos - Vector3.forward * slideOffset : _leftClosedPos;
                }
                if (rightDoor != null)
                {
                    rightDoor.localPosition = _isOpen ? _rightClosedPos + Vector3.forward * slideOffset : _rightClosedPos;
                }
            }
        }

        private void Awake()
        {
            _audioSource = GetComponent<AudioSource>();
            _audioSource.spatialBlend = 1f;
            _audioSource.playOnAwake = false;

            if (leftDoor != null) _leftClosedPos = leftDoor.localPosition;
            if (rightDoor != null) _rightClosedPos = rightDoor.localPosition;
        }

        private void Update()
        {
            if (leftDoor != null)
            {
                Vector3 targetL = _isOpen ? _leftClosedPos - Vector3.forward * slideOffset : _leftClosedPos;
                leftDoor.localPosition = Vector3.Lerp(leftDoor.localPosition, targetL, Time.deltaTime * slideSpeed);
            }
            if (rightDoor != null)
            {
                Vector3 targetR = _isOpen ? _rightClosedPos + Vector3.forward * slideOffset : _rightClosedPos;
                rightDoor.localPosition = Vector3.Lerp(rightDoor.localPosition, targetR, Time.deltaTime * slideSpeed);
            }
        }

        public void Interact()
        {
            _isOpen = !_isOpen;
            if (cabinLight != null)
            {
                cabinLight.intensity = _isOpen ? 2.4f : 1.0f;
            }
            if (bellDingClip != null && _isOpen)
            {
                _audioSource.PlayOneShot(bellDingClip, 0.75f);
            }
            if (doorSlideClip != null)
            {
                _audioSource.PlayOneShot(doorSlideClip, 0.65f);
            }
            Debug.Log($"[Elevator] Gate {(_isOpen ? "opened" : "closed")} at Marrow Point Floor 2.");
        }
    }
}
