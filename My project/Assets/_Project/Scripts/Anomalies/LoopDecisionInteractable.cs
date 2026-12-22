using UnityEngine;
using EndlessHallway.Interaction;

namespace EndlessHallway.Anomalies
{
    /// <summary>
    /// Diegetic threshold plaque or door trigger implementing IInteractable so players can
    /// explicitly choose GO BACK or GO ON using the existing PlayerInteraction system.
    /// </summary>
    public class LoopDecisionInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private LoopDecision decision = LoopDecision.GoOn;
        [SerializeField] private string promptOverride = string.Empty;
        [SerializeField] private LoopManager loopManager;

        public string PromptText => !string.IsNullOrWhiteSpace(promptOverride)
            ? promptOverride
            : (decision == LoopDecision.GoBack ? "Go Back (Report Anomaly)" : "Go On (Nothing Different)");

        public LoopDecision Decision => decision;

        public void Configure(LoopDecision targetDecision, LoopManager manager, string customPrompt = "")
        {
            decision = targetDecision;
            loopManager = manager;
            promptOverride = customPrompt;
        }

        public void Interact()
        {
            if (loopManager == null)
            {
                loopManager = FindFirstObjectByType<LoopManager>();
            }

            // The player stays where they are: the next loop forms around them (no lobby teleport).
            loopManager?.SubmitDecision(decision, false);
        }
    }
}
