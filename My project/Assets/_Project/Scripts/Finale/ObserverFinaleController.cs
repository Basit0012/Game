using System;
using EndlessHallway.Audio;
using EndlessHallway.Observer;
using UnityEngine;

namespace EndlessHallway.Finale
{
    public enum FinaleObserverMode
    {
        Idle = 0,
        StairClimb = 1,
        Approach = 2,
        FaceOff = 3,
        Ending = 4,
        Resting = 5
    }

    /// <summary>
    /// Authored Observer staging for Phase 6. The normal AI is suspended only for the finale.
    /// The Observer climbs behind the player, waits at the attic threshold, walks into the
    /// lantern light, and stops at a readable distance for the single face reveal.
    /// </summary>
    [DisallowMultipleComponent]
    public class ObserverFinaleController : MonoBehaviour
    {
        [Header("Core")]
        [SerializeField] private ObserverAI observer;
        [SerializeField] private FinaleManager finaleManager;
        [SerializeField] private Transform playerRoot;
        [SerializeField] private Transform atticDoorPoint;
        [SerializeField] private Transform atticRestPoint;
        [SerializeField] private AudioManager audioManager;

        [Header("Movement")]
        [SerializeField, Min(0.05f)] private float stairMoveSpeed = 1.1f;
        [SerializeField, Min(0.05f)] private float approachSpeed = 0.55f;
        [SerializeField, Min(0.5f)] private float stopDistanceMeters = 2.35f;
        [SerializeField, Min(0.05f)] private float faceRevealPauseSeconds = 3.0f;
        [SerializeField, Min(0.5f)] private float faceRevealMaxWaitSeconds = 6.0f;
        [SerializeField, Range(0.1f, 1f)] private float faceRevealLookDot = 0.7f;
        [SerializeField, Min(0.1f)] private float footstepIntervalSeconds = 0.95f;
        [SerializeField, Min(0.01f)] private float turnSpeedDegreesPerSecond = 180f;
        [SerializeField] private Vector3 stairStartPosition = new Vector3(0f, 0.05f, 61.75f);

        private Camera _playerCamera;

        private FinaleObserverMode _mode = FinaleObserverMode.Idle;
        private Vector3 _targetPosition;
        private Vector3 _restTargetPosition;
        private float _faceOffTimer;
        private float _footstepTimer;
        private bool _faceRevealTriggered;
        private bool _hasApproachTarget;

        public FinaleObserverMode Mode => _mode;
        public bool FaceRevealTriggered => _faceRevealTriggered;
        public Vector3 TargetPosition => _targetPosition;
        public Vector3 ApproachPoint => _targetPosition;
        public bool HasApproachTarget => _hasApproachTarget;

        private void Awake()
        {
            BindSceneReferences();
        }

        private void Update()
        {
            if (observer == null)
            {
                return;
            }

            switch (_mode)
            {
                case FinaleObserverMode.StairClimb:
                    TickStairClimb(Time.deltaTime);
                    break;
                case FinaleObserverMode.Approach:
                    TickApproach(Time.deltaTime);
                    break;
                case FinaleObserverMode.FaceOff:
                    TickFaceOff(Time.deltaTime);
                    break;
                case FinaleObserverMode.Ending:
                    FacePlayer(Time.deltaTime);
                    break;
                case FinaleObserverMode.Resting:
                    TickResting(Time.deltaTime);
                    break;
            }
        }

        public void BeginStairClimb(FinaleStaircase staircase)
        {
            BindSceneReferences();
            _mode = FinaleObserverMode.StairClimb;
            _targetPosition = stairStartPosition;
            _footstepTimer = 0f;
            _faceRevealTriggered = false;
            _hasApproachTarget = false;
            _restTargetPosition = stairStartPosition;

            if (observer != null)
            {
                observer.BeginAtticFinale(stairStartPosition, Vector3.forward);
                observer.SetAtticFinaleColliderEnabled(false);
                observer.SetAtticFinaleWalkAnimation(true);
            }

            if (staircase != null)
            {
                _targetPosition = staircase.GetStepWorldPosition(1);
            }

            Debug.Log("[Finale] Observer climbed into position at the bottom of the stairs.");
        }

        public void PlaceOnStairStep(FinaleStaircase staircase, int oneBasedStep)
        {
            if (staircase == null || _mode != FinaleObserverMode.StairClimb)
            {
                return;
            }

            _targetPosition = staircase.GetStepWorldPosition(oneBasedStep);
            observer?.SetAtticFinaleWalkAnimation(true);
        }

        public void BeginAtticApproach()
        {
            BindSceneReferences();
            _mode = FinaleObserverMode.Approach;
            _footstepTimer = 0f;
            _faceRevealTriggered = false;
            _hasApproachTarget = false;

            Vector3 doorPosition = atticDoorPoint != null
                ? atticDoorPoint.position
                : new Vector3(0f, 3.6f, 69.45f);

            Vector3 playerPosition = playerRoot != null ? playerRoot.position : new Vector3(0f, 3.6f, 76.7f);
            Vector3 toPlayer = playerPosition - doorPosition;
            toPlayer.y = 0f;
            if (toPlayer.sqrMagnitude < 0.01f)
            {
                toPlayer = Vector3.forward;
            }

            Vector3 direction = toPlayer.normalized;
            Vector3 target = playerPosition - direction * stopDistanceMeters;
            target.x = Mathf.Clamp(target.x, -4.6f, 4.6f);
            target.z = Mathf.Clamp(target.z, 69.8f, 80.2f);
            target.y = doorPosition.y;
            _targetPosition = target;
            _hasApproachTarget = true;

            if (observer != null)
            {
                observer.BeginAtticFinale(doorPosition, direction);
                observer.SetAtticFinaleColliderEnabled(false);
                observer.SetAtticFinaleWalkAnimation(true);
            }

            FaceDirection(direction, 1f);
            PlayFootstep();
            Debug.Log($"[Finale] Observer approach started from {doorPosition} toward {target}.");
        }

        private Transform SubjectTransform => observer != null ? observer.transform : transform;

        private void TickStairClimb(float deltaTime)
        {
            Transform subject = SubjectTransform;
            Vector3 before = subject.position;
            subject.position = Vector3.MoveTowards(subject.position, _targetPosition, stairMoveSpeed * deltaTime);
            Vector3 delta = subject.position - before;
            if (delta.sqrMagnitude > 0.00001f)
            {
                FaceDirection(delta.normalized, deltaTime);
            }
        }

        private void TickApproach(float deltaTime)
        {
            Transform subject = SubjectTransform;
            Vector3 playerPosition = playerRoot != null ? playerRoot.position : _targetPosition + Vector3.forward;
            Vector3 flatPlayer = new Vector3(playerPosition.x, subject.position.y, playerPosition.z);
            Vector3 toPlayer = flatPlayer - subject.position;
            float playerDistance = toPlayer.magnitude;

            if (playerDistance <= stopDistanceMeters + 0.12f || Vector3.Distance(subject.position, _targetPosition) <= 0.08f)
            {
                _mode = FinaleObserverMode.FaceOff;
                _faceOffTimer = 0f;
                observer?.SetAtticFinaleWalkAnimation(false);
                FacePlayer(1f);
                return;
            }

            if (toPlayer.sqrMagnitude > 0.0001f)
            {
                Vector3 direction = toPlayer.normalized;
                float travel = Mathf.Min(approachSpeed * deltaTime, playerDistance - stopDistanceMeters);
                if (travel > 0f)
                {
                    subject.position += direction * travel;
                }
                FaceDirection(direction, deltaTime);
            }

            _footstepTimer += deltaTime;
            if (_footstepTimer >= footstepIntervalSeconds)
            {
                _footstepTimer = 0f;
                PlayFootstep();
            }
        }

        private void TickFaceOff(float deltaTime)
        {
            _faceOffTimer += deltaTime;
            FacePlayer(deltaTime);

            if (_faceRevealTriggered)
            {
                return;
            }

            bool pauseElapsed = _faceOffTimer >= faceRevealPauseSeconds;
            bool playerLooking = PlayerIsLookingAtObserver();
            if ((pauseElapsed && playerLooking) || _faceOffTimer >= faceRevealMaxWaitSeconds)
            {
                RevealFace();
            }
        }

        private bool PlayerIsLookingAtObserver()
        {
            if (_playerCamera == null)
            {
                _playerCamera = Camera.main;
            }

            if (_playerCamera == null)
            {
                return true;
            }

            Vector3 headPosition = SubjectTransform.position + Vector3.up * 1.55f;
            Vector3 toObserver = headPosition - _playerCamera.transform.position;
            if (toObserver.sqrMagnitude < 0.001f)
            {
                return true;
            }

            return Vector3.Dot(_playerCamera.transform.forward, toObserver.normalized) >= faceRevealLookDot;
        }

        private void RevealFace()
        {
            _faceRevealTriggered = true;
            observer?.SetAtticFinaleWalkAnimation(false);
            observer?.SetAtticFinaleFaceReveal(true);
            finaleManager?.NotifyFaceRevealed();
            Debug.Log("[Finale] Observer face reveal triggered: Dan.");
        }

        public void EnterChoicePose()
        {
            _mode = FinaleObserverMode.Ending;
            observer?.SetAtticFinaleWalkAnimation(false);
            FacePlayer(1f);
        }

        public void PlayEnding(FinaleEnding ending)
        {
            if (ending == FinaleEnding.Acceptance)
            {
                _mode = FinaleObserverMode.Resting;
                _restTargetPosition = atticRestPoint != null
                    ? atticRestPoint.position
                    : new Vector3(0f, 3.6f, 78.4f);
                observer?.SetAtticFinaleWalkAnimation(true);
                Debug.Log("[Finale] Observer is allowed to rest.");
                return;
            }

            _mode = FinaleObserverMode.Ending;
            observer?.SetAtticFinaleWalkAnimation(false);
            FacePlayer(1f);
            Debug.Log("[Finale] Observer remains standing as the loop closes.");
        }

        private void TickResting(float deltaTime)
        {
            Transform subject = SubjectTransform;
            Vector3 toTarget = _restTargetPosition - subject.position;
            if (toTarget.magnitude > 0.05f)
            {
                Vector3 step = toTarget.normalized * Mathf.Min(0.45f * deltaTime, toTarget.magnitude);
                subject.position += step;
                FaceDirection(toTarget.normalized, deltaTime);
                return;
            }

            observer?.SetAtticFinaleWalkAnimation(false);
            FacePlayer(deltaTime);
        }

        public void PrepareForFinale()
        {
            BindSceneReferences();
            _mode = FinaleObserverMode.Idle;
            _faceRevealTriggered = false;
            _hasApproachTarget = false;
            _faceOffTimer = 0f;
            _footstepTimer = 0f;
            observer?.PrepareAtticFinale();
        }

        public void ResetForNewGame()
        {
            BindSceneReferences();
            _mode = FinaleObserverMode.Idle;
            _faceRevealTriggered = false;
            _hasApproachTarget = false;
            _faceOffTimer = 0f;
            _footstepTimer = 0f;
            observer?.ReleaseAtticFinaleControl();
        }

        private void FacePlayer(float deltaTime)
        {
            if (playerRoot == null)
            {
                return;
            }

            Vector3 flat = playerRoot.position - SubjectTransform.position;
            flat.y = 0f;
            if (flat.sqrMagnitude <= 0.0001f)
            {
                return;
            }

            FaceDirection(flat.normalized, deltaTime);
        }

        private void FaceDirection(Vector3 direction, float deltaTime)
        {
            Vector3 flat = new Vector3(direction.x, 0f, direction.z);
            if (flat.sqrMagnitude <= 0.0001f)
            {
                return;
            }

            Transform subject = SubjectTransform;
            Quaternion targetRotation = Quaternion.LookRotation(flat.normalized, Vector3.up);
            subject.rotation = Quaternion.RotateTowards(
                subject.rotation,
                targetRotation,
                turnSpeedDegreesPerSecond * Mathf.Max(0.001f, deltaTime));
        }

        private void PlayFootstep()
        {
            if (audioManager == null)
            {
                return;
            }

            audioManager.PlayObserverFootstep(SubjectTransform.position, false);
        }

        private void BindSceneReferences()
        {
            if (observer == null) observer = FindFirstObjectByType<ObserverAI>();
            if (finaleManager == null) finaleManager = FindFirstObjectByType<FinaleManager>();
            if (audioManager == null) audioManager = FindFirstObjectByType<AudioManager>();
            if (_playerCamera == null) _playerCamera = Camera.main;

            if (playerRoot == null)
            {
                var player = FindFirstObjectByType<EndlessHallway.Player.FirstPersonController>();
                if (player != null)
                {
                    playerRoot = player.transform;
                }
            }
        }
    }
}
