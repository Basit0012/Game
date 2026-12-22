using System.Collections;
using EndlessHallway.Anomalies;
using EndlessHallway.Audio;
using EndlessHallway.Interaction;
using EndlessHallway.Lighting;
using EndlessHallway.Player;
using UnityEngine;

namespace EndlessHallway.Finale
{
    /// <summary>
    /// The apartment stinger after either ending. The player walks the same fourth-floor hallway
    /// in Imogen's building, watches 4B become 4C, and opens the end door to return to Loop 1.
    /// </summary>
    [DisallowMultipleComponent]
    public class EpilogueController : MonoBehaviour
    {
        [Header("Scene")]
        [SerializeField] private GameObject epilogueRoot;
        [SerializeField] private Transform epilogueSpawn;
        [SerializeField] private FirstPersonController playerController;
        [SerializeField] private PlayerInteraction playerInteraction;
        [SerializeField] private FinaleManager finaleManager;
        [SerializeField] private LoopManager loopManager;
        [SerializeField] private NoticeboardPinSystem noticeboardPinSystem;
        [SerializeField] private FinaleUI finaleUI;
        [SerializeField] private AudioManager audioManager;
        [SerializeField] private CameraHorrorController cameraHorrorController;

        [Header("4B to 4C")]
        [SerializeField] private Renderer plaqueRenderer;
        [SerializeField] private Material plaque4BMaterial;
        [SerializeField] private Material plaque4CMaterial;
        [SerializeField] private float plaqueTriggerLocalZ = 4.1f;
        [SerializeField] private FinaleInteractable endDoorInteractable;
        [SerializeField] private AudioClip plaqueChangeClip;
        [SerializeField] private AudioClip endDoorClip;
        [SerializeField] private Light[] hallwayLights;

        [Header("Pacing")]
        [SerializeField, Min(0.1f)] private float returnFadeSeconds = 1.0f;
        [SerializeField, Min(0.1f)] private float returnHoldSeconds = 1.2f;
        [SerializeField, Min(0.1f)] private float returnRevealSeconds = 1.8f;

        private bool _active;
        private bool _plaqueChanged;
        private bool _canReturn;
        private bool _returning;

        public bool IsActive => _active;
        public bool PlaqueChanged => _plaqueChanged;
        public bool CanReturnToLoopOne => _active && _plaqueChanged && _canReturn && !_returning;

        private void Awake()
        {
            BindSceneReferences();
        }

        private void Update()
        {
            if (!_active || _returning)
            {
                return;
            }

            if (!_plaqueChanged && playerController != null && playerController.transform.position.z >= plaqueTriggerLocalZ)
            {
                SwapPlaqueTo4C();
            }
        }

        public void BeginEpilogue(FinaleEnding ending)
        {
            BindSceneReferences();

            if (_active)
            {
                return;
            }

            _active = true;
            _plaqueChanged = false;
            _canReturn = false;
            _returning = false;

            if (epilogueRoot != null)
            {
                epilogueRoot.SetActive(true);
            }

            if (plaqueRenderer != null && plaque4BMaterial != null)
            {
                plaqueRenderer.sharedMaterial = plaque4BMaterial;
            }

            if (endDoorInteractable != null)
            {
                endDoorInteractable.SetAvailable(false);
            }

            if (hallwayLights != null)
            {
                for (int i = 0; i < hallwayLights.Length; i++)
                {
                    if (hallwayLights[i] != null)
                    {
                        hallwayLights[i].enabled = true;
                    }
                }
            }

            if (playerController != null && epilogueSpawn != null)
            {
                playerController.TeleportTo(epilogueSpawn.position, epilogueSpawn.rotation);
                playerController.SetMovementLocked(false);
            }

            playerInteraction?.SetInteractionEnabled(true);
            cameraHorrorController?.RestoreBaselineImmediate();
            finaleUI?.SetFadeImmediate(1f);
            finaleUI?.ClearCenter();
            finaleUI?.ClearNarration();
            finaleUI?.FadeFromBlack(1.6f);

            if (ending == FinaleEnding.Acceptance)
            {
                finaleUI?.ShowCenterLine("THREE WEEKS LATER", 3.0f);
                finaleUI?.ShowNarration("Her building. Fourth floor. The same carpet, the same weak light.", 5.0f);
            }
            else
            {
                finaleUI?.ShowCenterLine("THE SAME HALLWAY", 3.0f);
                finaleUI?.ShowNarration("Her building. Fourth floor. The number on the door is already wrong.", 5.0f);
            }

            Debug.Log($"[Epilogue] Started after {ending}. Player placed in the apartment hallway.");
        }

        private void SwapPlaqueTo4C()
        {
            _plaqueChanged = true;

            if (plaqueRenderer != null && plaque4CMaterial != null)
            {
                plaqueRenderer.sharedMaterial = plaque4CMaterial;
            }

            finaleUI?.ShowCenterLine("4C.", 3.0f);
            finaleUI?.ShowNarration("It was 4B. The brass is still warm. The hallway has not moved.", 5.5f);
            PlayEpilogueClip(plaqueChangeClip, plaqueRenderer != null ? plaqueRenderer.transform.position : transform.position, 0.9f);
            cameraHorrorController?.TriggerImpact(0.35f);

            if (hallwayLights != null)
            {
                for (int i = 0; i < hallwayLights.Length; i++)
                {
                    if (hallwayLights[i] != null)
                    {
                        StartCoroutine(FlickerHallwayLight(hallwayLights[i]));
                    }
                }
            }

            _canReturn = true;
            if (endDoorInteractable != null)
            {
                endDoorInteractable.SetAvailable(true);
            }

            Debug.Log("[Epilogue] Plaque changed from 4B to 4C.");
        }

        private IEnumerator FlickerHallwayLight(Light target)
        {
            if (target == null)
            {
                yield break;
            }

            float baseline = target.intensity;
            for (int i = 0; i < 6; i++)
            {
                target.intensity = baseline * (i % 2 == 0 ? 0.18f : 0.85f);
                yield return new WaitForSeconds(0.07f);
            }

            target.intensity = baseline;
        }

        public void ReturnToLoopOne()
        {
            if (!CanReturnToLoopOne)
            {
                return;
            }

            _returning = true;
            playerController?.SetMovementLocked(true);
            playerInteraction?.SetInteractionEnabled(false);
            finaleUI?.FadeToBlack(returnFadeSeconds);
            PlayEpilogueClip(endDoorClip, transform.position, 0.95f);
            StartCoroutine(ReturnAfterFade());
        }

        private IEnumerator ReturnAfterFade()
        {
            yield return new WaitForSeconds(returnFadeSeconds + 0.15f);
            yield return new WaitForSeconds(returnHoldSeconds);

            _active = false;
            if (epilogueRoot != null)
            {
                epilogueRoot.SetActive(false);
            }

            finaleManager?.CompleteEpilogueAndRestartLoop();
            finaleUI?.SetFadeImmediate(1f);
            while (OutroSequence.IsAnyOutroPlaying)
            {
                yield return null;
            }
            yield return new WaitForSeconds(0.2f);
            finaleUI?.FadeFromBlack(returnRevealSeconds);
            playerController?.SetMovementLocked(false);
            playerInteraction?.SetInteractionEnabled(true);
            _returning = false;

            Debug.Log("[Epilogue] End door opened. Returned to the hotel at Loop 1.");
        }

        public void HideForNewGame()
        {
            _active = false;
            _plaqueChanged = false;
            _canReturn = false;
            _returning = false;

            if (epilogueRoot != null)
            {
                epilogueRoot.SetActive(false);
            }
        }

        public void ForcePlaqueChangeForTesting()
        {
            if (!_active)
            {
                return;
            }

            SwapPlaqueTo4C();
        }

        private void PlayEpilogueClip(AudioClip clip, Vector3 position, float volume)
        {
            if (clip == null)
            {
                return;
            }

            if (audioManager != null)
            {
                audioManager.PlayPositionalClip(clip, position, volume, 1.0f);
            }
        }

        private void BindSceneReferences()
        {
            if (playerController == null) playerController = FindFirstObjectByType<FirstPersonController>();
            if (playerInteraction == null) playerInteraction = FindFirstObjectByType<PlayerInteraction>();
            if (finaleManager == null) finaleManager = FindFirstObjectByType<FinaleManager>();
            if (loopManager == null) loopManager = FindFirstObjectByType<LoopManager>();
            if (noticeboardPinSystem == null) noticeboardPinSystem = FindFirstObjectByType<NoticeboardPinSystem>();
            if (finaleUI == null) finaleUI = FindFirstObjectByType<FinaleUI>();
            if (audioManager == null) audioManager = FindFirstObjectByType<AudioManager>();
            if (cameraHorrorController == null) cameraHorrorController = FindFirstObjectByType<CameraHorrorController>();
        }
    }
}
