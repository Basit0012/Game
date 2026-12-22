using System;
using System.Collections;
using EndlessHallway.Anomalies;
using EndlessHallway.Audio;
using EndlessHallway.Interaction;
using EndlessHallway.Lighting;
using EndlessHallway.Observer;
using EndlessHallway.Player;
using UnityEngine;

namespace EndlessHallway.Finale
{
    /// <summary>
    /// Owns the Phase 6 finale state machine: the earned attic gate, the sixteen-step climb,
    /// the wet portrait and ledger discoveries, the scripted Observer approach and face reveal,
    /// exactly two endings, the apartment epilogue, and the Loop 1 return.
    /// </summary>
    [DisallowMultipleComponent]
    public class FinaleManager : MonoBehaviour
    {
        [Header("Core Systems")]
        [SerializeField] private LoopManager loopManager;
        [SerializeField] private NoticeboardPinSystem noticeboardPinSystem;
        [SerializeField] private ObserverAI observerAI;
        [SerializeField] private ObserverFinaleController observerFinale;
        [SerializeField] private FinaleStaircase staircase;
        [SerializeField] private AtticDoor atticDoor;
        [SerializeField] private FinaleUI finaleUI;
        [SerializeField] private OutroSequence outro;
        [SerializeField] private WetPortraitEffect portraitEffect;
        [SerializeField] private FinaleLantern lantern;
        [SerializeField] private EpilogueController epilogue;
        [SerializeField] private AudioManager audioManager;
        [SerializeField] private LightingController lightingController;
        [SerializeField] private CameraHorrorController cameraHorrorController;
        [SerializeField] private FirstPersonController playerController;
        [SerializeField] private PlayerInteraction playerInteraction;
        [SerializeField] private Transform playerRoot;

        [Header("Attic Set Pieces")]
        [SerializeField] private GameObject atticBarrier;
        [SerializeField] private FinaleInteractable portraitInteractable;
        [SerializeField] private FinaleInteractable lanternInteractable;
        [SerializeField] private FinaleInteractable burnLedgerInteractable;
        [SerializeField] private FinaleInteractable leaveHimInteractable;
        [SerializeField] private InspectableProp ledgerProp;
        [SerializeField] private AtticFireEffect ledgerFire;
        [SerializeField] private GameObject ledgerObject;
        [SerializeField] private GameObject ledgerInspectObject;
        [SerializeField] private Transform ledgerBurnPoint;

        [Header("Audio")]
        [SerializeField] private AudioClip atticUnlockClip;
        [SerializeField] private AudioClip portraitDiscoverClip;
        [SerializeField] private AudioClip ledgerReadClip;
        [SerializeField] private AudioClip faceRevealClip;
        [SerializeField] private AudioClip acceptanceClip;
        [SerializeField] private AudioClip erosionClip;
        [SerializeField] private AudioSource finaleAudioSource;

        [Header("Pacing")]
        [SerializeField, Min(0.5f)] private float faceRevealHoldSeconds = 4.2f;
        [SerializeField, Min(0.5f)] private float endingHoldSeconds = 5.5f;
        [SerializeField, Min(0.1f)] private float endingFadeSeconds = 1.3f;
        [SerializeField] private bool loadPersistentStateOnStart = true;

        [Header("Attic Arrival")]
        [Tooltip("Beat between the lift setting the player down and the attic door starting to move.")]
        [SerializeField, Min(0f)] private float atticDoorRevealDelaySeconds = 1.4f;
        [Tooltip("Crossing this Z (through the attic doorway) on the attic floor starts the attic part of the finale.")]
        [SerializeField] private float atticEntryZ = 70.0f;
        [SerializeField] private float atticEntryMinY = 3.3f;

        private FinaleSaveSystem _saveSystem;
        private FinaleSaveData _saveData;
        private FinaleStage _stage = FinaleStage.Locked;
        private FinaleEnding _selectedEnding = FinaleEnding.None;
        private bool _portraitExamined;
        private bool _ledgerRead;
        private bool _lanternLit;
        private bool _approachStarted;
        private bool _faceRevealed;
        private bool _endingCommitted;
        private bool _epilogueComplete;
        private bool _suppressNewGameReset;
        private bool _atticDoorRevealStarted;
        private Coroutine _sequenceRoutine;

        public event Action<FinaleStage> OnStageChanged;
        public event Action<FinaleEnding> OnEndingCommitted;

        public FinaleStage CurrentStage => _stage;
        public FinaleEnding SelectedEnding => _selectedEnding;
        public FinaleSaveData SaveData => _saveData;
        public FinaleSaveSystem SaveSystem => _saveSystem;
        public bool HasAtticUnlocked => _stage >= FinaleStage.AtticUnlocked;
        public bool HasPortraitExamined => _portraitExamined;
        public bool HasReadLedger => _ledgerRead;
        public bool HasLantern => _lanternLit;
        public bool HasFaceRevealed => _faceRevealed;
        public bool IsEndingChoiceOpen => _stage == FinaleStage.EndingChoice;
        public bool HasCommittedEnding => _endingCommitted;
        public bool HasSeenEpilogue => _epilogueComplete;
        /// <summary>True once the lift has set the player down below the attic and the door reveal began.</summary>
        public bool IsAtticDoorRevealStarted => _atticDoorRevealStarted;
        public float AtticEntryZ => atticEntryZ;
        public Transform PlayerRoot => playerRoot;
        public ObserverFinaleController ObserverFinale => observerFinale;

        private void Awake()
        {
            BindSceneReferences();
            _saveSystem = new FinaleSaveSystem();
            LoadPersistentState();
        }

        private void Start()
        {
            BindSceneReferences();
            SubscribeToLoopManager();

            if (loadPersistentStateOnStart)
            {
                LoadPersistentState();
            }

            ApplyInitialRuntimeState();
        }

        private void OnDestroy()
        {
            UnsubscribeFromLoopManager();
        }

        public void SetSaveSystem(FinaleSaveSystem saveSystem)
        {
            _saveSystem = saveSystem ?? new FinaleSaveSystem();
            LoadPersistentState();
        }

        public void LoadPersistentState()
        {
            if (_saveSystem == null)
            {
                _saveSystem = new FinaleSaveSystem();
            }

            _saveData = _saveSystem.Load();
            if (_saveData == null)
            {
                _saveData = new FinaleSaveData();
            }
        }

        private void SubscribeToLoopManager()
        {
            if (loopManager == null)
            {
                return;
            }

            loopManager.OnFinalLoopReadyForAttic -= HandleFinalLoopReady;
            loopManager.OnFinalLoopReadyForAttic += HandleFinalLoopReady;
            loopManager.OnNewGameStarted -= HandleNewGameStarted;
            loopManager.OnNewGameStarted += HandleNewGameStarted;

            if (loopManager.IsAtticSequenceReady)
            {
                HandleFinalLoopReady();
            }
        }

        private void UnsubscribeFromLoopManager()
        {
            if (loopManager == null)
            {
                return;
            }

            loopManager.OnFinalLoopReadyForAttic -= HandleFinalLoopReady;
            loopManager.OnNewGameStarted -= HandleNewGameStarted;
        }

        private void HandleFinalLoopReady()
        {
            if (_stage < FinaleStage.AtticUnlocked)
            {
                UnlockAtticSequence();
            }
        }

        private void HandleNewGameStarted()
        {
            if (_suppressNewGameReset)
            {
                return;
            }

            ResetRuntimeProgress(false);
        }

        private void ApplyInitialRuntimeState()
        {
            staircase?.LockAttic();
            atticDoor?.SetOpen(false, true, false);

            if (atticBarrier != null)
            {
                atticBarrier.SetActive(true);
            }

            observerFinale?.ResetForNewGame();
            portraitEffect?.ResetEffect();
            lantern?.ResetLantern();
            ledgerFire?.Deactivate();

            if (ledgerObject != null)
            {
                ledgerObject.SetActive(true);
            }

            if (ledgerInspectObject != null)
            {
                ledgerInspectObject.SetActive(true);
            }

            if (ledgerProp != null)
            {
                ledgerProp.SetPromptOverride(string.Empty);
            }

            finaleUI?.ResetPresentation();
            if (!EndlessHallway.Cinematics.MainMenuController.IsAnyMenuOpen
                && !EndlessHallway.Cinematics.CinematicIntroDirector.IsAnyIntroPlaying)
            {
                playerController?.SetMovementLocked(false);
                playerInteraction?.SetInteractionEnabled(true);
            }
            epilogue?.HideForNewGame();
            SetStage(FinaleStage.Locked);
            Debug.Log("[Finale] Runtime initialized. The attic is sealed until Loop 8 is cleared.");
        }

        public void ResetRuntimeProgress(bool clearPersistentState)
        {
            StopSequence();
            _portraitExamined = false;
            _ledgerRead = false;
            _lanternLit = false;
            _approachStarted = false;
            _atticDoorRevealStarted = false;
            _faceRevealed = false;
            _endingCommitted = false;
            _epilogueComplete = false;
            _selectedEnding = FinaleEnding.None;

            if (clearPersistentState)
            {
                _saveData = new FinaleSaveData();
                _saveSystem?.Save(_saveData);
            }

            ApplyInitialRuntimeState();

            if (clearPersistentState)
            {
                _saveSystem?.Delete();
            }
        }

        private void StopSequence()
        {
            if (_sequenceRoutine != null)
            {
                StopCoroutine(_sequenceRoutine);
                _sequenceRoutine = null;
            }
        }

        public void UnlockAtticSequence()
        {
            if (_stage != FinaleStage.Locked)
            {
                return;
            }

            _portraitExamined = false;
            _ledgerRead = false;
            _lanternLit = false;
            _approachStarted = false;
            _atticDoorRevealStarted = false;
            _faceRevealed = false;
            _endingCommitted = false;
            _selectedEnding = FinaleEnding.None;

            if (atticBarrier != null)
            {
                atticBarrier.SetActive(false);
            }

            staircase?.UnlockAttic();
            if (staircase != null && staircase.IsStairClimbEnabled)
            {
                atticDoor?.SetOpen(true);
            }
            observerFinale?.PrepareForFinale();

            if (ledgerObject != null)
            {
                ledgerObject.SetActive(true);
            }

            if (ledgerInspectObject != null)
            {
                ledgerInspectObject.SetActive(true);
            }

            if (ledgerProp != null)
            {
                ledgerProp.SetPromptOverride(string.Empty);
            }

            SetStage(FinaleStage.AtticUnlocked);
            finaleUI?.ShowNarration(staircase != null && staircase.IsStairClimbEnabled
                ? "The brass counter settles at eight. Above you, the attic door opens."
                : "The brass counter settles at eight. The lift will take you up to the attic.", 5.0f);
            finaleUI?.ShowCenterLine("ATTIC", 3.0f);
            PlayClip(atticUnlockClip, GetAtticDoorPosition(), 0.9f);
            cameraHorrorController?.TriggerImpact(0.25f);

            _saveData.atticUnlocked = true;
            SaveProgress();

            Debug.Log("[Finale] Attic sequence unlocked. The lift goes to the attic.");
        }

        public void NotifyStaircaseStarted()
        {
            if (_stage < FinaleStage.AtticUnlocked || _stage >= FinaleStage.AtticEntered)
            {
                return;
            }

            SetStage(FinaleStage.StaircaseClimb);
            finaleUI?.ShowNarration("Sixteen steps. Behind you, a second set begins.", 5.0f);
            audioManager?.TriggerBehindPlayerBreathing();
        }

        /// <summary>
        /// Elevator route: the lift has delivered the player to the attic landing. Returns true if
        /// the finale accepted the arrival (attic unlocked and not yet entered).
        /// </summary>
        /// <summary>
        /// The lift sets the player down on the attic stairs, facing the shut door. After a beat the door
        /// creaks open on its own; walking through it starts the attic part of the finale.
        /// </summary>
        public bool ArriveBelowAtticByElevator()
        {
            if (_stage != FinaleStage.AtticUnlocked)
            {
                return false;
            }

            if (!_atticDoorRevealStarted)
            {
                _atticDoorRevealStarted = true;
                StartCoroutine(AtticDoorRevealRoutine());
            }

            return true;
        }

        private IEnumerator AtticDoorRevealRoutine()
        {
            finaleUI?.ShowNarration("The lift lets you out at the foot of the last flight. The attic door is at the top.", 4.5f);
            EndlessHallway.UI.StoryHud hud = FindFirstObjectByType<EndlessHallway.UI.StoryHud>();
            if (hud != null) hud.SetObjective("Climb the last flight. Go through the attic door.");
            yield return new WaitForSeconds(atticDoorRevealDelaySeconds);
            if (_stage != FinaleStage.AtticUnlocked)
            {
                yield break;
            }

            atticDoor?.OpenSlowly();
            cameraHorrorController?.TriggerImpact(0.12f);
            finaleUI?.ShowNarration("Nobody touches it. The attic door opens anyway.", 4.5f);
            Debug.Log("[Finale] Attic door creaks open in front of the player.");
        }

        private void Update()
        {
            if (_stage != FinaleStage.AtticUnlocked || !_atticDoorRevealStarted || playerRoot == null)
            {
                return;
            }

            Vector3 p = playerRoot.position;
            if (p.z >= atticEntryZ && p.y >= atticEntryMinY)
            {
                NotifyPlayerEnteredAttic();
            }
        }

        public void NotifyPlayerEnteredAttic()
        {
            if (_stage < FinaleStage.StaircaseClimb && _stage != FinaleStage.AtticUnlocked)
            {
                return;
            }

            if (_stage >= FinaleStage.AtticEntered)
            {
                return;
            }

            SetStage(FinaleStage.AtticEntered);
            atticDoor?.SetOpen(false);
            finaleUI?.ShowNarration("The attic smells of wet plaster and old smoke. Something in here remembers him.", 5.5f);
            _saveData.atticEntered = true;
            SaveProgress();
            Debug.Log("[Finale] Player entered the attic. Portrait and ledger discoveries are live.");
        }

        public void NotifyPortraitExamined()
        {
            if (_stage < FinaleStage.AtticEntered || _portraitExamined)
            {
                return;
            }

            _portraitExamined = true;
            portraitEffect?.SetExamined(true);
            _saveData.portraitExamined = true;
            SaveProgress();

            if (_stage < FinaleStage.PortraitExamined)
            {
                SetStage(FinaleStage.PortraitExamined);
            }

            finaleUI?.ShowNarration("Daniel Reyes. The portrait is wet. The water runs upward through his hair.", 6.0f);
            PlayClip(portraitDiscoverClip, GetPortraitPosition(), 0.85f);
            cameraHorrorController?.TriggerImpact(0.18f);
            TryBeginObserverApproach();
            Debug.Log("[Finale] Wet Daniel portrait examined.");
        }

        public void NotifyLedgerRead()
        {
            if (_stage < FinaleStage.AtticEntered || _ledgerRead)
            {
                return;
            }

            _ledgerRead = true;
            _saveData.ledgerRead = true;
            SaveProgress();

            if (_stage < FinaleStage.LedgerRead)
            {
                SetStage(FinaleStage.LedgerRead);
            }

            finaleUI?.ShowNarration(
                "Marrow Point Ledger, 1974. Room 4B. Daniel Reyes. Cause of death: not recorded. Cause of staying: listed.",
                7.0f);
            PlayClip(ledgerReadClip, GetLedgerPosition(), 0.85f);
            TryBeginObserverApproach();
            Debug.Log("[Finale] Ledger read. Daniel Reyes is named as the Keeper.");
        }

        public void NotifyLanternLit()
        {
            if (_stage < FinaleStage.AtticEntered || _lanternLit)
            {
                return;
            }

            _lanternLit = true;
            finaleUI?.ShowNarration("The lantern flame leans toward the portrait. It knows the way.", 4.5f);
            Debug.Log("[Finale] Lantern taken. Warm practical light is now carried.");
        }

        public void NotifyObserverReachedAttic()
        {
            Debug.Log("[Finale] The Observer has reached the attic threshold.");
        }

        private void TryBeginObserverApproach()
        {
            if (_approachStarted || !_portraitExamined || !_ledgerRead || _stage < FinaleStage.LedgerRead)
            {
                return;
            }

            _approachStarted = true;
            SetStage(FinaleStage.ObserverApproach);
            atticDoor?.SetOpen(true);
            finaleUI?.ShowNarration("The attic door opens. He climbs the last step.", 5.0f);
            StartCoroutine(BlinkTransition());
            observerFinale?.BeginAtticApproach();
            lightingController?.TriggerFlickerEvent(
                LightingEvent.CreateFlicker(
                    FlickerProfile.ShortIrregular,
                    HotelLightingZone.Attic,
                    GetAtticDoorPosition(),
                    4.5f,
                    0.8f,
                    0.2f),
                true);
            Debug.Log("[Finale] Scripted Observer approach started.");
        }

        public void NotifyFaceRevealed()
        {
            if (_stage < FinaleStage.ObserverApproach || _faceRevealed)
            {
                return;
            }

            _faceRevealed = true;
            SetStage(FinaleStage.FaceRevealed);
            _saveData.faceRevealed = true;
            SaveProgress();

            finaleUI?.ShowCenterLine("Dan.", 4.0f);
            finaleUI?.ShowNarration("The blank face is a face. It has always been his.", 6.0f);
            PlayClip(faceRevealClip, GetObserverPosition(), 1.0f);
            cameraHorrorController?.TriggerImpact(1.0f);
            lightingController?.TriggerFlickerEvent(
                LightingEvent.CreateFlicker(
                    FlickerProfile.ShortIrregular,
                    HotelLightingZone.Attic,
                    GetObserverPosition(),
                    5.0f,
                    0.9f,
                    0.55f),
                true);
            playerController?.SetMovementLocked(true);
            Debug.Log("[Finale] Face revealed. The Observer is Daniel Reyes.");

            StopSequence();
            _sequenceRoutine = StartCoroutine(OpenChoiceAfterDelay());
        }

        private IEnumerator OpenChoiceAfterDelay()
        {
            yield return new WaitForSeconds(faceRevealHoldSeconds);
            playerController?.SetMovementLocked(false);
            OpenEndingChoice();
        }

        private IEnumerator BlinkTransition()
        {
            finaleUI?.FadeToBlack(0.22f);
            yield return new WaitForSeconds(0.28f);
            finaleUI?.FadeFromBlack(1.05f);
        }

        public void OpenEndingChoice()
        {
            if (_stage < FinaleStage.FaceRevealed || _endingCommitted)
            {
                return;
            }

            SetStage(FinaleStage.EndingChoice);
            finaleUI?.ShowNarration("Burn the ledger, or leave him in the dark. There is no third door.", 7.0f);
            finaleUI?.ShowCenterLine("CHOOSE", 3.0f);
            observerFinale?.EnterChoicePose();
            Debug.Log("[Finale] Ending choice open: Acceptance or Erosion.");
        }

        public bool ChooseEnding(FinaleEnding ending)
        {
            if (ending == FinaleEnding.None || _endingCommitted || _stage != FinaleStage.EndingChoice)
            {
                return false;
            }

            _endingCommitted = true;
            _selectedEnding = ending;

            if (ending == FinaleEnding.Acceptance)
            {
                _saveData.acceptanceSeen = true;
            }
            else
            {
                _saveData.erosionSeen = true;
            }

            _saveData.lastEnding = ending.ToString();
            _saveData.lastSavedLoop = loopManager != null ? loopManager.CurrentLoop : 8;
            SaveProgress();

            SetStage(ending == FinaleEnding.Acceptance ? FinaleStage.Acceptance : FinaleStage.Erosion);
            OnEndingCommitted?.Invoke(ending);
            playerController?.SetMovementLocked(true);
            playerInteraction?.SetInteractionEnabled(false);
            StopSequence();
            _sequenceRoutine = StartCoroutine(RunEndingSequence(ending));
            Debug.Log($"[Finale] Ending committed: {ending}.");
            return true;
        }

        private IEnumerator RunEndingSequence(FinaleEnding ending)
        {
            if (ending == FinaleEnding.Acceptance)
            {
                ApplyAcceptanceEnding();
            }
            else
            {
                ApplyErosionEnding();
            }

            yield return new WaitForSeconds(endingHoldSeconds);
            finaleUI?.FadeToBlack(endingFadeSeconds);
            yield return new WaitForSeconds(endingFadeSeconds + 0.15f);

            if (epilogue != null)
            {
                SetStage(FinaleStage.Epilogue);
                epilogue.BeginEpilogue(ending);
            }
            else
            {
                CompleteEpilogueAndRestartLoop();
            }
        }

        private void ApplyAcceptanceEnding()
        {
            finaleUI?.ShowEndingTitle("ACCEPTANCE", "The ledger burns. Daniel Reyes is allowed to rest.");
            audioManager?.DropToSilence(0.8f);
            PlayClip(acceptanceClip, GetLedgerPosition(), 0.9f);
            lightingController?.TriggerFalseSafetyWarmth(6.0f);
            if (ledgerObject != null && ledgerBurnPoint != null)
            {
                ledgerObject.transform.position = ledgerBurnPoint.position;
                ledgerObject.transform.rotation = ledgerBurnPoint.rotation;
            }
            ledgerFire?.Activate();
            portraitEffect?.SetExamined(false);
            observerFinale?.PlayEnding(FinaleEnding.Acceptance);
            StartCoroutine(RemoveLedgerAfterBurn());

            if (ledgerProp != null)
            {
                ledgerProp.SetPromptOverride(" ");
            }

            if (burnLedgerInteractable != null)
            {
                burnLedgerInteractable.SetAvailable(false);
            }

            if (leaveHimInteractable != null)
            {
                leaveHimInteractable.SetAvailable(false);
            }

            Debug.Log("[Finale] Acceptance. The ledger burns and the Observer rests.");
        }

        private IEnumerator RemoveLedgerAfterBurn()
        {
            yield return new WaitForSeconds(2.2f);
            if (ledgerObject != null)
            {
                ledgerObject.SetActive(false);
            }

            if (ledgerInspectObject != null)
            {
                ledgerInspectObject.SetActive(false);
            }
        }

        private void ApplyErosionEnding()
        {
            finaleUI?.ShowEndingTitle("EROSION", "The loop closes. The pins remember.");
            audioManager?.DropToSilence(0.4f);
            PlayClip(erosionClip, GetObserverPosition(), 1.0f);
            lightingController?.TriggerBlackout(4.5f, true);
            cameraHorrorController?.TriggerHallwayFoldPulse(1.8f);
            noticeboardPinSystem?.SetFailureNarrativeState(true, false);
            observerFinale?.PlayEnding(FinaleEnding.Erosion);

            if (burnLedgerInteractable != null)
            {
                burnLedgerInteractable.SetAvailable(false);
            }

            if (leaveHimInteractable != null)
            {
                leaveHimInteractable.SetAvailable(false);
            }

            Debug.Log("[Finale] Erosion. The loop restarts and the twelfth pin rises.");
        }

        public void CompleteEpilogueAndRestartLoop()
        {
            if (_epilogueComplete)
            {
                return;
            }

            _epilogueComplete = true;
            _saveData.epilogueSeen = true;
            _saveData.returnedToLoopOne = true;
            _saveData.lastSavedLoop = 1;
            SaveProgress();

            _suppressNewGameReset = true;
            loopManager?.StartNewGame();
            _suppressNewGameReset = false;

            if (_selectedEnding == FinaleEnding.Erosion)
            {
                noticeboardPinSystem?.SetFailureNarrativeState(true, false);
            }

            loopManager?.ReturnPlayerToLoopStart();
            lightingController?.ResetAllLighting();
            cameraHorrorController?.RestoreBaselineImmediate();
            SealAtticForNewLoop();
            playerController?.SetMovementLocked(false);
            playerInteraction?.SetInteractionEnabled(true);
            SetStage(FinaleStage.Complete);
            Debug.Log("[Finale] Epilogue complete. The hotel returns to Loop 1.");

            if (outro == null) outro = FindFirstObjectByType<OutroSequence>(FindObjectsInactive.Include);
            if (outro != null && outro.isActiveAndEnabled)
            {
                // The outro plays over black; the hotel is already back at Loop 1 behind it.
                playerController?.SetMovementLocked(true);
                playerInteraction?.SetInteractionEnabled(false);
                outro.Play(_selectedEnding, AnnounceLoopOne);
                return;
            }

            AnnounceLoopOne();
        }

        private void AnnounceLoopOne()
        {
            finaleUI?.ShowCenterLine("LOOP 1", 4.0f);
            finaleUI?.ShowNarration("Marrow Point Hotel. Lobby. Loop 1.", 4.5f);
        }

        private void SealAtticForNewLoop()
        {
            staircase?.LockAttic();
            atticDoor?.SetOpen(false, true, false);

            if (atticBarrier != null)
            {
                atticBarrier.SetActive(true);
            }

            observerFinale?.ResetForNewGame();
            portraitEffect?.ResetEffect();
            lantern?.ResetLantern();
            ledgerFire?.Deactivate();

            if (ledgerObject != null)
            {
                ledgerObject.SetActive(true);
            }

            if (ledgerInspectObject != null)
            {
                ledgerInspectObject.SetActive(true);
            }

            if (ledgerProp != null)
            {
                ledgerProp.SetPromptOverride(string.Empty);
            }
        }

        private void SetStage(FinaleStage nextStage)
        {
            if (_stage == nextStage)
            {
                return;
            }

            _stage = nextStage;
            OnStageChanged?.Invoke(nextStage);
        }

        private void SaveProgress()
        {
            if (_saveData == null)
            {
                return;
            }

            _saveData.lastSavedLoop = loopManager != null ? loopManager.CurrentLoop : _saveData.lastSavedLoop;
            _saveSystem?.Save(_saveData);
        }

        private void PlayClip(AudioClip clip, Vector3 position, float volume)
        {
            if (clip == null)
            {
                return;
            }

            if (audioManager != null)
            {
                audioManager.PlayPositionalClip(clip, position, volume, 1.0f);
                return;
            }

            if (finaleAudioSource != null)
            {
                finaleAudioSource.transform.position = position;
                finaleAudioSource.PlayOneShot(clip, volume);
            }
        }

        private Vector3 GetAtticDoorPosition()
        {
            return atticDoor != null ? atticDoor.transform.position : new Vector3(0f, 3.6f, 69.2f);
        }

        private Vector3 GetPortraitPosition()
        {
            if (portraitEffect != null)
            {
                return portraitEffect.transform.position;
            }

            return new Vector3(-5.37f, 5.5f, 76.4f);
        }

        private Vector3 GetLedgerPosition()
        {
            if (ledgerObject != null)
            {
                return ledgerObject.transform.position;
            }

            return new Vector3(-0.22f, 4.43f, 76.7f);
        }

        private Vector3 GetObserverPosition()
        {
            return observerAI != null ? observerAI.transform.position : new Vector3(0f, 3.6f, 72f);
        }

        private void BindSceneReferences()
        {
            if (loopManager == null) loopManager = FindFirstObjectByType<LoopManager>();
            if (noticeboardPinSystem == null) noticeboardPinSystem = FindFirstObjectByType<NoticeboardPinSystem>();
            if (observerAI == null) observerAI = FindFirstObjectByType<ObserverAI>();
            if (observerFinale == null) observerFinale = FindFirstObjectByType<ObserverFinaleController>();
            if (staircase == null) staircase = FindFirstObjectByType<FinaleStaircase>();
            if (atticDoor == null) atticDoor = FindFirstObjectByType<AtticDoor>();
            if (finaleUI == null) finaleUI = FindFirstObjectByType<FinaleUI>();
            if (portraitEffect == null) portraitEffect = FindFirstObjectByType<WetPortraitEffect>();
            if (lantern == null) lantern = FindFirstObjectByType<FinaleLantern>();
            if (epilogue == null) epilogue = FindFirstObjectByType<EpilogueController>();
            if (audioManager == null) audioManager = FindFirstObjectByType<AudioManager>();
            if (lightingController == null) lightingController = FindFirstObjectByType<LightingController>();
            if (cameraHorrorController == null) cameraHorrorController = FindFirstObjectByType<CameraHorrorController>();
            if (playerController == null) playerController = FindFirstObjectByType<FirstPersonController>();
            if (playerInteraction == null) playerInteraction = FindFirstObjectByType<PlayerInteraction>();
            if (playerRoot == null && playerController != null) playerRoot = playerController.transform;
        }
    }
}
