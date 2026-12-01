using UnityEngine;

namespace EndlessHallway.Interaction
{
    /// <summary>
    /// Allows inspecting story props (Incident Report, Noticeboard, Ledger) to show a brief diegetic note.
    /// </summary>
    public class InspectableProp : MonoBehaviour, IInteractable
    {
        [SerializeField] private string propName = "Document";
        [SerializeField, TextArea(2, 5)] private string inspectionMessage = "Claim 4471-M: Marrow Point Residences.";

        public string PromptText => $"Inspect {propName}";

        public void Interact()
        {
            PlayerInteraction player = FindAnyObjectByType<PlayerInteraction>();
            if (player != null)
            {
                player.ShowToast(inspectionMessage, 4.5f);
            }
            Debug.Log($"[Inspect] {propName}: {inspectionMessage}");
        }
    }
}
