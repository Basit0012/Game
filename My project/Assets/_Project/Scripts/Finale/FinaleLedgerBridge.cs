using EndlessHallway.Interaction;
using UnityEngine;

namespace EndlessHallway.Finale
{
    /// <summary>
    /// Bridges the existing AtticLedger_Inspect prop into the finale without replacing its
    /// InspectableProp. The same object supplies the discovery text and, after the face reveal,
    /// the Burn the ledger ending choice.
    /// </summary>
    [RequireComponent(typeof(InspectableProp))]
    public class FinaleLedgerBridge : MonoBehaviour
    {
        [SerializeField] private InspectableProp ledgerProp;
        [SerializeField] private FinaleManager finaleManager;

        private void Awake()
        {
            if (ledgerProp == null)
            {
                ledgerProp = GetComponent<InspectableProp>();
            }
        }

        private void OnEnable()
        {
            if (ledgerProp != null)
            {
                ledgerProp.OnInspected += HandleInspected;
            }

            if (finaleManager != null)
            {
                finaleManager.OnStageChanged += HandleStageChanged;
            }
        }

        private void Start()
        {
            if (finaleManager == null)
            {
                finaleManager = FindFirstObjectByType<FinaleManager>();
            }

            if (finaleManager != null)
            {
                finaleManager.OnStageChanged -= HandleStageChanged;
                finaleManager.OnStageChanged += HandleStageChanged;
                HandleStageChanged(finaleManager.CurrentStage);
            }
        }

        private void OnDisable()
        {
            if (ledgerProp != null)
            {
                ledgerProp.OnInspected -= HandleInspected;
            }

            if (finaleManager != null)
            {
                finaleManager.OnStageChanged -= HandleStageChanged;
            }
        }

        private void HandleInspected()
        {
            if (finaleManager == null)
            {
                return;
            }

            if (finaleManager.CurrentStage == FinaleStage.EndingChoice)
            {
                finaleManager.ChooseEnding(FinaleEnding.Acceptance);
                return;
            }

            finaleManager.NotifyLedgerRead();
        }

        private void HandleStageChanged(FinaleStage stage)
        {
            if (ledgerProp == null)
            {
                return;
            }

            if (stage == FinaleStage.EndingChoice)
            {
                ledgerProp.SetPromptOverride("Burn the ledger");
                ledgerProp.SetInspectionContent(
                    "Marrow Point Ledger",
                    "The pages are dry. The names are waiting. The ledger will catch.");
                return;
            }

            ledgerProp.SetPromptOverride(string.Empty);
            ledgerProp.SetInspectionContent(
                "Marrow Point Ledger",
                "Aurelio Marrow's 1974 Ledger. Pages list room occupants back to Daniel Reyes. Room 4B is written in a hand that is still wet.");
        }
    }
}
