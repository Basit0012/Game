using EndlessHallway.Interaction;
using UnityEngine;

namespace EndlessHallway.Finale
{
    /// <summary>
    /// Small interaction adapter for finale objects. It keeps the existing PlayerInteraction
    /// contract and routes each diegetic action into the finale state machine. Availability is
    /// derived from the current finale stage so no second input mode or hidden UI is needed.
    /// </summary>
    public class FinaleInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private FinaleInteractionKind kind = FinaleInteractionKind.Portrait;
        [SerializeField] private FinaleManager finaleManager;
        [SerializeField] private FinaleLantern lantern;
        [SerializeField] private EpilogueController epilogue;
        [SerializeField] private string promptOverride = string.Empty;
        [SerializeField] private bool oneShot = true;
        [SerializeField] private bool used;

        public FinaleInteractionKind Kind => kind;
        public bool Used => used;

        public bool IsAvailable
        {
            get
            {
                if (oneShot && used)
                {
                    return false;
                }

                if (finaleManager == null)
                {
                    finaleManager = FindFirstObjectByType<FinaleManager>();
                }

                FinaleStage stage = finaleManager != null ? finaleManager.CurrentStage : FinaleStage.Locked;

                switch (kind)
                {
                    case FinaleInteractionKind.Portrait:
                        return stage >= FinaleStage.AtticEntered && stage < FinaleStage.FaceRevealed;
                    case FinaleInteractionKind.Lantern:
                        return stage >= FinaleStage.AtticEntered && stage < FinaleStage.EndingChoice;
                    case FinaleInteractionKind.BurnLedger:
                    case FinaleInteractionKind.LeaveHim:
                        return stage == FinaleStage.EndingChoice;
                    case FinaleInteractionKind.EpilogueDoor:
                        if (epilogue == null)
                        {
                            epilogue = FindFirstObjectByType<EpilogueController>();
                        }
                        return epilogue != null && epilogue.CanReturnToLoopOne;
                    default:
                        return false;
                }
            }
        }

        public string PromptText
        {
            get
            {
                if (!IsAvailable)
                {
                    return string.Empty;
                }

                if (!string.IsNullOrWhiteSpace(promptOverride))
                {
                    return promptOverride;
                }

                switch (kind)
                {
                    case FinaleInteractionKind.Portrait:
                        return "Examine the wet portrait";
                    case FinaleInteractionKind.Lantern:
                        return "Take the lantern";
                    case FinaleInteractionKind.BurnLedger:
                        return "Burn the ledger";
                    case FinaleInteractionKind.LeaveHim:
                        return "Leave him";
                    case FinaleInteractionKind.EpilogueDoor:
                        return "Open the door";
                    default:
                        return "Interact";
                }
            }
        }

        public void Configure(
            FinaleInteractionKind interactionKind,
            FinaleManager manager,
            FinaleLantern lanternReference = null,
            EpilogueController epilogueReference = null,
            string prompt = "",
            bool singleUse = true)
        {
            kind = interactionKind;
            finaleManager = manager;
            lantern = lanternReference;
            epilogue = epilogueReference;
            promptOverride = prompt;
            oneShot = singleUse;
        }

        public void SetAvailable(bool available)
        {
            used = !available;
        }

        public void Interact()
        {
            if (!IsAvailable)
            {
                return;
            }

            if (finaleManager == null)
            {
                finaleManager = FindFirstObjectByType<FinaleManager>();
            }

            switch (kind)
            {
                case FinaleInteractionKind.Portrait:
                    used = true;
                    finaleManager?.NotifyPortraitExamined();
                    break;

                case FinaleInteractionKind.Lantern:
                    used = true;
                    if (lantern == null)
                    {
                        lantern = FindFirstObjectByType<FinaleLantern>();
                    }
                    lantern?.PickUp();
                    break;

                case FinaleInteractionKind.BurnLedger:
                    used = true;
                    finaleManager?.ChooseEnding(FinaleEnding.Acceptance);
                    break;

                case FinaleInteractionKind.LeaveHim:
                    used = true;
                    finaleManager?.ChooseEnding(FinaleEnding.Erosion);
                    break;

                case FinaleInteractionKind.EpilogueDoor:
                    used = true;
                    if (epilogue == null)
                    {
                        epilogue = FindFirstObjectByType<EpilogueController>();
                    }
                    epilogue?.ReturnToLoopOne();
                    break;
            }
        }
    }
}
