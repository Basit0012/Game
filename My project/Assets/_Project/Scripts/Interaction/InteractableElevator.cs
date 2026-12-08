using System;
using System.Collections;
using UnityEngine;

namespace EndlessHallway.Interaction
{
    public enum ElevatorState
    {
        /// <summary>Cabin is on another floor; the gate is shut and the cabin is dark.</summary>
        Away = 0,
        /// <summary>Cabin is travelling to the player's floor after an exterior call.</summary>
        Arriving = 1,
        /// <summary>Cabin is here, gate shut.</summary>
        Closed = 2,
        Opening = 3,
        Open = 4,
        Closing = 5,
        /// <summary>Cabin is travelling with the player inside.</summary>
        Riding = 6
    }

    /// <summary>
    /// Vintage 1974 brass elevator controller. The single owner of the elevator's state: the gate doors,
    /// the cabin light, the bell/door/hum audio and the call/ride sequences.
    ///
    /// This component sits on the exterior call panel, so interacting with it is the exterior call
    /// button. Additional panels (the second lobby call box, the cabin control panels) forward to the
    /// same controller through <see cref="ElevatorButton"/>; there is never more than one controller.
    ///
    /// Marrow Point has one guest floor. A ride closes the gate, runs the cabin, and opens the gate
    /// again on Floor 2: the elevator never takes you anywhere else.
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

        [Header("Call & Ride")]
        [Tooltip("Whether the cabin is already on this floor when the scene starts. If false, the first call has to bring it down the shaft.")]
        [SerializeField] private bool cabinStartsAtFloor;
        [Tooltip("Seconds the cabin takes to reach the player's floor after an exterior call.")]
        [SerializeField, Min(0f)] private float arrivalSeconds = 3.2f;
        [Tooltip("Seconds of travel after the interior button closes the gate.")]
        [SerializeField, Min(0f)] private float rideSeconds = 5.5f;
        [Tooltip("Seconds the gate takes to slide fully open or shut. Buttons are locked for this long.")]
        [SerializeField, Min(0f)] private float doorPhaseSeconds = 1.25f;
        [Tooltip("How long a closing gate waits for the doorway to clear before giving up and staying open.")]
        [SerializeField, Min(0f)] private float obstructionTimeoutSeconds = 4f;
        [Tooltip("Looping motor hum played while the cabin moves. Optional.")]
        [SerializeField] private AudioClip travelHumClip;
        [SerializeField, Range(0f, 1f)] private float travelHumVolume = 0.32f;

        private const float LightAway = 0.12f;
        private const float LightClosed = 1.0f;
        private const float LightOpen = 2.4f;

        private AudioSource _audioSource;
        private AudioSource _humSource;
        private Vector3 _leftClosedPos;
        private Vector3 _rightClosedPos;
        private bool _isOpen;
        private bool _cabinAtFloor;
        private ElevatorState _state;
        private Coroutine _sequence;
        private bool _waitingForClearDoorway;
        private readonly Collider[] _overlapBuffer = new Collider[8];

        public event Action<ElevatorState> OnStateChanged;

        public ElevatorState State => _state;
        public bool IsOpen => _isOpen;
        public bool IsCabinAtFloor => _cabinAtFloor;
        public bool IsMoving => _state == ElevatorState.Arriving || _state == ElevatorState.Riding;
        /// <summary>True while any sequence (travel or a door phase) is running; button presses are refused.</summary>
        public bool IsBusy => _sequence != null;
        public int CompletedRides { get; private set; }
        public float ArrivalSeconds => arrivalSeconds;
        public float RideSeconds => rideSeconds;
        public float DoorPhaseSeconds => doorPhaseSeconds;

        /// <summary>Prompt for the exterior call button (this component's own collider).</summary>
        public string PromptText => ExteriorPrompt;

        public string ExteriorPrompt
        {
            get
            {
                switch (_state)
                {
                    case ElevatorState.Arriving: return "The elevator is coming...";
                    case ElevatorState.Riding: return "The elevator is in use...";
                    case ElevatorState.Opening:
                    case ElevatorState.Closing: return _waitingForClearDoorway ? "Gate obstructed" : string.Empty;
                    case ElevatorState.Open: return "Close Elevator Gate";
                    default: return "Call Elevator";
                }
            }
        }

        public string InteriorPrompt
        {
            get
            {
                switch (_state)
                {
                    case ElevatorState.Riding: return "The cabin is moving...";
                    case ElevatorState.Arriving: return string.Empty;
                    case ElevatorState.Opening: return string.Empty;
                    case ElevatorState.Closing: return _waitingForClearDoorway ? "Gate obstructed - step inside" : string.Empty;
                    case ElevatorState.Away: return string.Empty;
                    default: return "Press for Floor 2";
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

            _cabinAtFloor = cabinStartsAtFloor;
            _state = _cabinAtFloor ? ElevatorState.Closed : ElevatorState.Away;
            ApplyCabinLight();
        }

        private void OnDisable()
        {
            // A disabled controller cannot finish a sequence; land it in a safe resting state.
            if (_sequence != null)
            {
                StopCoroutine(_sequence);
                _sequence = null;
                StopHum();
                _waitingForClearDoorway = false;
                _cabinAtFloor = true;
                _isOpen = true;
                SetState(ElevatorState.Open);
            }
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

        /// <summary>The exterior call button.</summary>
        public void Interact()
        {
            PressCallButton();
        }

        /// <summary>
        /// Exterior call button. Brings the cabin to this floor and opens the gate; if the cabin is
        /// already here with the gate open, it closes the gate. Ignored while a sequence is running.
        /// </summary>
        public bool PressCallButton()
        {
            if (IsBusy)
            {
                Debug.Log($"[Elevator] Call button ignored: elevator is busy ({_state}).");
                return false;
            }

            switch (_state)
            {
                case ElevatorState.Open:
                    _sequence = StartCoroutine(CloseSequence(false));
                    return true;
                case ElevatorState.Closed:
                    _sequence = StartCoroutine(OpenSequence(true));
                    return true;
                case ElevatorState.Away:
                    _sequence = StartCoroutine(ArriveSequence());
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>
        /// Interior cabin button. Closes the gate, runs the ride, and opens the gate at the destination.
        /// Ignored while a sequence is running or when the cabin is not on this floor.
        /// </summary>
        public bool PressCabinButton()
        {
            if (IsBusy)
            {
                Debug.Log($"[Elevator] Cabin button ignored: elevator is busy ({_state}).");
                return false;
            }

            if (_state != ElevatorState.Open && _state != ElevatorState.Closed)
            {
                return false;
            }

            _sequence = StartCoroutine(CloseSequence(true));
            return true;
        }

        /// <summary>
        /// Snaps the gate state from outside the call/ride flow (anomalies and their restorer).
        /// Cancels any running sequence and treats the cabin as present on this floor.
        /// </summary>
        public void SetOpenState(bool open, bool immediate = false)
        {
            if (_sequence != null)
            {
                StopCoroutine(_sequence);
                _sequence = null;
            }
            StopHum();
            _waitingForClearDoorway = false;
            _cabinAtFloor = true;
            _isOpen = open;
            SetState(open ? ElevatorState.Open : ElevatorState.Closed);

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

        public void SetTimingsForTesting(float arrival, float ride, float doorPhase, float obstructionTimeout)
        {
            arrivalSeconds = Mathf.Max(0f, arrival);
            rideSeconds = Mathf.Max(0f, ride);
            doorPhaseSeconds = Mathf.Max(0f, doorPhase);
            obstructionTimeoutSeconds = Mathf.Max(0f, obstructionTimeout);
        }

        /// <summary>True when a CharacterController stands in the gate's sliding path.</summary>
        public bool IsDoorwayObstructed()
        {
            if (leftDoor == null || rightDoor == null)
            {
                return false;
            }

            Transform parent = leftDoor.parent;
            Vector3 left = parent != null ? parent.TransformPoint(_leftClosedPos) : _leftClosedPos;
            Vector3 right = parent != null ? parent.TransformPoint(_rightClosedPos) : _rightClosedPos;
            Vector3 center = (left + right) * 0.5f;
            float halfSpan = Mathf.Abs(right.z - left.z) * 0.5f + Mathf.Abs(leftDoor.lossyScale.z) * 0.5f;
            Vector3 halfExtents = new Vector3(0.08f, Mathf.Abs(leftDoor.lossyScale.y) * 0.5f, halfSpan);

            int count = Physics.OverlapBoxNonAlloc(center, halfExtents, _overlapBuffer, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (_overlapBuffer[i] is CharacterController)
                {
                    return true;
                }
            }
            return false;
        }

        private IEnumerator ArriveSequence()
        {
            SetState(ElevatorState.Arriving);
            Debug.Log("[Elevator] Called. The cabin is coming down the shaft.");
            StartHum(0.5f);

            float t = 0f;
            while (t < arrivalSeconds)
            {
                t += Time.deltaTime;
                // The cabin light warms as the car comes level with the landing.
                float k = arrivalSeconds > 0f ? Mathf.Clamp01(t / arrivalSeconds) : 1f;
                SetLight(Mathf.Lerp(LightAway, LightClosed, k * k));
                yield return null;
            }

            StopHum();
            _cabinAtFloor = true;
            SetState(ElevatorState.Closed);
            yield return OpenSequence(true);
        }

        private IEnumerator OpenSequence(bool ring)
        {
            SetState(ElevatorState.Opening);
            _isOpen = true;
            ApplyCabinLight();
            if (ring && bellDingClip != null)
            {
                _audioSource.PlayOneShot(bellDingClip, 0.75f);
            }
            if (doorSlideClip != null)
            {
                _audioSource.PlayOneShot(doorSlideClip, 0.65f);
            }
            Debug.Log("[Elevator] Gate opened at Marrow Point Floor 2.");

            yield return Wait(doorPhaseSeconds);

            SetState(ElevatorState.Open);
            _sequence = null;
        }

        private IEnumerator CloseSequence(bool thenRide)
        {
            SetState(ElevatorState.Closing);

            if (_isOpen)
            {
                // Never slide the gate through the player: wait for the doorway to clear.
                float waited = 0f;
                while (IsDoorwayObstructed())
                {
                    _waitingForClearDoorway = true;
                    if (waited >= obstructionTimeoutSeconds)
                    {
                        Debug.Log("[Elevator] Gate obstructed; staying open.");
                        _waitingForClearDoorway = false;
                        SetState(ElevatorState.Open);
                        _sequence = null;
                        yield break;
                    }
                    waited += Time.deltaTime;
                    yield return null;
                }
                _waitingForClearDoorway = false;

                _isOpen = false;
                ApplyCabinLight();
                if (doorSlideClip != null)
                {
                    _audioSource.PlayOneShot(doorSlideClip, 0.65f);
                }
                Debug.Log("[Elevator] Gate closed at Marrow Point Floor 2.");
                yield return Wait(doorPhaseSeconds);
            }

            SetState(ElevatorState.Closed);

            if (!thenRide)
            {
                _sequence = null;
                yield break;
            }

            yield return RideSequence();
        }

        private IEnumerator RideSequence()
        {
            SetState(ElevatorState.Riding);
            Debug.Log("[Elevator] Ride started.");
            StartHum(0.62f);

            float t = 0f;
            while (t < rideSeconds)
            {
                t += Time.deltaTime;
                // Old relays: the cabin light sags and stutters while the motor pulls.
                float flicker = Mathf.PerlinNoise(t * 7.3f, 0.37f);
                SetLight(Mathf.Lerp(0.55f, 1.35f, flicker));
                yield return null;
            }

            StopHum();
            CompletedRides++;
            SetState(ElevatorState.Closed);
            Debug.Log("[Elevator] Ride finished. Floor 2. It is always Floor 2.");
            yield return OpenSequence(true);
        }

        private static IEnumerator Wait(float seconds)
        {
            float t = 0f;
            while (t < seconds)
            {
                t += Time.deltaTime;
                yield return null;
            }
        }

        private void SetState(ElevatorState state)
        {
            if (_state == state)
            {
                return;
            }
            _state = state;
            if (state != ElevatorState.Arriving && state != ElevatorState.Riding)
            {
                ApplyCabinLight();
            }
            OnStateChanged?.Invoke(state);
        }

        private void ApplyCabinLight()
        {
            if (!_cabinAtFloor)
            {
                SetLight(LightAway);
                return;
            }
            SetLight(_isOpen ? LightOpen : LightClosed);
        }

        private void SetLight(float intensity)
        {
            if (cabinLight != null)
            {
                cabinLight.intensity = intensity;
            }
        }

        private void StartHum(float pitch)
        {
            if (travelHumClip == null)
            {
                return;
            }

            if (_humSource == null)
            {
                var go = new GameObject("ElevatorTravelHum");
                go.transform.SetParent(cabinLight != null ? cabinLight.transform : transform, false);
                _humSource = go.AddComponent<AudioSource>();
                _humSource.spatialBlend = 1f;
                _humSource.playOnAwake = false;
                _humSource.loop = true;
                _humSource.minDistance = 1.5f;
                _humSource.maxDistance = 18f;
                _humSource.outputAudioMixerGroup = _audioSource.outputAudioMixerGroup;
            }

            _humSource.clip = travelHumClip;
            _humSource.pitch = pitch;
            _humSource.volume = travelHumVolume;
            _humSource.Play();
        }

        private void StopHum()
        {
            if (_humSource != null)
            {
                _humSource.Stop();
            }
        }
    }
}
