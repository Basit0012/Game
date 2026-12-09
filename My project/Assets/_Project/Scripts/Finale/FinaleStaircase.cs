using System;
using EndlessHallway.Audio;
using UnityEngine;

namespace EndlessHallway.Finale
{
    /// <summary>
    /// Owns the sixteen-step attic climb. The player is tracked against the real stair geometry
    /// while the Observer ascends one step at a slow, audible cadence. The climb is the finale's
    /// pressure clock: reaching the attic first is the safe version, arriving second changes the
    /// staging but never soft-locks the ending.
    /// </summary>
    public class FinaleStaircase : MonoBehaviour
    {
        [Header("Finale Systems")]
        [SerializeField] private FinaleManager finaleManager;
        [SerializeField] private ObserverFinaleController observerFinale;
        [SerializeField] private AtticDoor atticDoor;
        [SerializeField] private AudioManager audioManager;
        [SerializeField] private Transform playerRoot;

        [Header("Stair Geometry")]
        [SerializeField] private Transform[] stepMarkers = new Transform[16];
        [SerializeField] private float startTriggerZ = 62.18f;
        [SerializeField] private float atticEntryZ = 71.2f;
        [SerializeField] private float atticEntryY = 3.35f;
        [Tooltip("Legacy stair climb into the attic. Off: the elevator carries the player to the attic and the stairs are scenery.")]
        [SerializeField] private bool stairClimbEnabled = false;

        [Header("Observer Cadence")]
        [SerializeField, Min(0.05f)] private float observerStepIntervalSeconds = 1.35f;
        [SerializeField] private AudioClip stairFootstepClip;
        [SerializeField, Range(0f, 1f)] private float stairFootstepVolume = 0.95f;

        private bool _atticUnlocked;
        private bool _climbStarted;
        private bool _enteredAttic;
        private int _playerStep;
        private int _observerStep;
        private float _observerStepTimer;

        public event Action OnClimbStarted;
        public event Action<int> OnPlayerStepAdvanced;
        public event Action<int> OnObserverStepAdvanced;
        public event Action OnObserverReachedAttic;
        public event Action OnAtticEntered;

        public bool IsAtticUnlocked => _atticUnlocked;
        public bool IsClimbActive => _climbStarted && !_enteredAttic;
        public bool HasEnteredAttic => _enteredAttic;
        public int PlayerStepsClimbed => _playerStep;
        public int ObserverStepsClimbed => _observerStep;
        public int TotalSteps => stepMarkers != null ? stepMarkers.Length : 0;
        public float PlayerProgress01 => TotalSteps > 0 ? Mathf.Clamp01((float)_playerStep / TotalSteps) : 0f;
        public float ObserverProgress01 => TotalSteps > 0 ? Mathf.Clamp01((float)_observerStep / TotalSteps) : 0f;
        public bool IsObserverAtTop => TotalSteps > 0 && _observerStep >= TotalSteps;
        public float ObserverStepIntervalSeconds => observerStepIntervalSeconds;
        public bool IsStairClimbEnabled => stairClimbEnabled;

        private void Awake()
        {
            if (finaleManager == null)
            {
                finaleManager = FindFirstObjectByType<FinaleManager>();
            }
            if (observerFinale == null)
            {
                observerFinale = FindFirstObjectByType<ObserverFinaleController>();
            }
            if (audioManager == null)
            {
                audioManager = FindFirstObjectByType<AudioManager>();
            }
            if (playerRoot == null)
            {
                var fps = FindFirstObjectByType<EndlessHallway.Player.FirstPersonController>();
                if (fps != null)
                {
                    playerRoot = fps.transform;
                }
            }
        }

        private void Start()
        {
            if (atticDoor != null)
            {
                atticDoor.SetOpen(false, true, false);
            }
        }

        private void Update()
        {
            if (!_atticUnlocked || !stairClimbEnabled)
            {
                return;
            }

            if (playerRoot == null)
            {
                return;
            }

            Vector3 playerPosition = playerRoot.position;
            if (!_climbStarted)
            {
                if (playerPosition.z >= startTriggerZ && playerPosition.y < 1.6f)
                {
                    BeginClimb();
                }
                else
                {
                    return;
                }
            }

            TrackPlayerStep(playerPosition);
            TickObserverStep();

            if (!_enteredAttic && playerPosition.y >= atticEntryY && playerPosition.z >= atticEntryZ)
            {
                _enteredAttic = true;
                if (atticDoor != null)
                {
                    atticDoor.SetOpen(false);
                }

                finaleManager?.NotifyPlayerEnteredAttic();
                OnAtticEntered?.Invoke();
            }
        }

        public void UnlockAttic()
        {
            _atticUnlocked = true;
            _enteredAttic = false;
            _climbStarted = false;
            _playerStep = 0;
            _observerStep = 0;
            _observerStepTimer = 0f;

            // With the elevator route the attic door stays shut: the stairs never lead anywhere.
            if (atticDoor != null && stairClimbEnabled)
            {
                atticDoor.SetOpen(true);
            }

            Debug.Log(stairClimbEnabled
                ? "[Finale] Attic access unsealed. The sixteen steps are open."
                : "[Finale] Attic access unsealed. The lift will carry the player up.");
        }

        public void LockAttic()
        {
            _atticUnlocked = false;
            _climbStarted = false;
            _enteredAttic = false;
            _playerStep = 0;
            _observerStep = 0;
            _observerStepTimer = 0f;

            if (atticDoor != null)
            {
                atticDoor.SetOpen(false, true, false);
            }
        }

        public void OpenAtticDoorForDeveloperPlaytest()
        {
            if (atticDoor != null)
            {
                atticDoor.SetOpen(true, true, false);
            }
        }

        public void SetObserverStepIntervalForTesting(float seconds)
        {
            observerStepIntervalSeconds = Mathf.Max(0.02f, seconds);
        }

        public Vector3 GetStepWorldPosition(int oneBasedIndex)
        {
            int index = Mathf.Clamp(oneBasedIndex - 1, 0, TotalSteps - 1);
            if (stepMarkers == null || stepMarkers.Length == 0 || stepMarkers[index] == null)
            {
                return new Vector3(0f, 0.225f * oneBasedIndex, 62f);
            }

            Transform marker = stepMarkers[index];
            float top = marker.position.y + marker.lossyScale.y * 0.5f;
            return new Vector3(marker.position.x, top, marker.position.z);
        }

        private void BeginClimb()
        {
            _climbStarted = true;
            _observerStep = 0;
            _observerStepTimer = 0f;

            Debug.Log("[Finale] Stair climb started. Observer ascent cadence engaged.");
            finaleManager?.NotifyStaircaseStarted();
            OnClimbStarted?.Invoke();

            if (observerFinale != null)
            {
                observerFinale.BeginStairClimb(this);
            }

            AdvanceObserverStep();
        }

        private void TrackPlayerStep(Vector3 playerPosition)
        {
            if (stepMarkers == null)
            {
                return;
            }

            int highest = _playerStep;
            for (int i = 0; i < stepMarkers.Length; i++)
            {
                Transform marker = stepMarkers[i];
                if (marker == null)
                {
                    continue;
                }

                float top = marker.position.y + marker.lossyScale.y * 0.5f;
                if (playerPosition.y >= top - 0.28f && playerPosition.z >= marker.position.z - 0.32f)
                {
                    highest = Mathf.Max(highest, i + 1);
                }
            }

            if (highest > _playerStep)
            {
                _playerStep = highest;
                OnPlayerStepAdvanced?.Invoke(_playerStep);
            }
        }

        private void TickObserverStep()
        {
            if (_observerStep >= TotalSteps || TotalSteps == 0)
            {
                return;
            }

            if ((finaleManager != null && finaleManager.CurrentStage >= FinaleStage.ObserverApproach)
                || (observerFinale != null && observerFinale.Mode != FinaleObserverMode.StairClimb))
            {
                return;
            }

            _observerStepTimer += Time.deltaTime;
            if (_observerStepTimer < observerStepIntervalSeconds)
            {
                return;
            }

            _observerStepTimer = 0f;
            AdvanceObserverStep();
        }

        private void AdvanceObserverStep()
        {
            if (TotalSteps == 0 || _observerStep >= TotalSteps)
            {
                return;
            }

            _observerStep++;
            Vector3 stepPosition = GetStepWorldPosition(_observerStep);
            observerFinale?.PlaceOnStairStep(this, _observerStep);

            if (audioManager != null && stairFootstepClip != null)
            {
                audioManager.PlayPositionalClip(stairFootstepClip, stepPosition, stairFootstepVolume, 0.78f);
            }
            else if (audioManager != null && observerFinale != null)
            {
                audioManager.PlayObserverFootstep(stepPosition, false);
            }

            Debug.Log($"[Finale] Observer climbed to step {_observerStep}/{TotalSteps}.");
            OnObserverStepAdvanced?.Invoke(_observerStep);

            if (_observerStep >= TotalSteps)
            {
                finaleManager?.NotifyObserverReachedAttic();
                OnObserverReachedAttic?.Invoke();
            }
        }
    }
}
