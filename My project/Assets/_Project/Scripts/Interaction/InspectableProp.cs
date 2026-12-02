using System;
using UnityEngine;

namespace EndlessHallway.Interaction
{
    /// <summary>
    /// Allows inspecting story props (Incident Report, Noticeboard, Ledger) to show a brief diegetic note.
    /// Phase 6 adds a prompt override and an inspection event so the ledger can hand its discovery
    /// and its final burn choice to the finale state machine without replacing this component.
    /// </summary>
    public class InspectableProp : MonoBehaviour, IInteractable
    {
        [SerializeField] private string propName = "Document";
        [SerializeField, TextArea(2, 5)] private string inspectionMessage = "Claim 4471-M: Marrow Point Residences.";
        [SerializeField] private string promptOverride = string.Empty;

        public event Action OnInspected;

        public string PromptText => !string.IsNullOrWhiteSpace(promptOverride)
            ? promptOverride
            : $"Inspect {propName}";

        public string PropName => propName;
        public string InspectionMessage => inspectionMessage;

        public void SetInspectionContent(string newPropName, string newMessage)
        {
            propName = newPropName;
            inspectionMessage = newMessage;
        }

        public void SetPromptOverride(string prompt)
        {
            promptOverride = prompt ?? string.Empty;
        }

        public void Interact()
        {
            PlayerInteraction player = FindAnyObjectByType<PlayerInteraction>();
            if (player != null)
            {
                player.ShowToast(inspectionMessage, 4.5f);
            }
            Debug.Log($"[Inspect] {propName}: {inspectionMessage}");
            OnInspected?.Invoke();
        }
    }
}
