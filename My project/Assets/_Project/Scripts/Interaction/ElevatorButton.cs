using UnityEngine;

namespace EndlessHallway.Interaction
{
    /// <summary>
    /// A pressable elevator panel. It owns no elevator state: every press is forwarded to the one
    /// <see cref="InteractableElevator"/> controller, which decides whether the press is accepted.
    /// </summary>
    public class ElevatorButton : MonoBehaviour, IInteractable
    {
        public enum ButtonKind
        {
            /// <summary>Lobby call button: brings the cabin to this floor.</summary>
            ExteriorCall = 0,
            /// <summary>Cabin button: closes the gate and starts the ride.</summary>
            InteriorRide = 1
        }

        [SerializeField] private InteractableElevator elevator;
        [SerializeField] private ButtonKind kind = ButtonKind.InteriorRide;

        public InteractableElevator Elevator => elevator;
        public ButtonKind Kind => kind;

        public string PromptText
        {
            get
            {
                InteractableElevator target = Resolve();
                if (target == null)
                {
                    return string.Empty;
                }
                return kind == ButtonKind.ExteriorCall ? target.ExteriorPrompt : target.InteriorPrompt;
            }
        }

        public void Interact()
        {
            InteractableElevator target = Resolve();
            if (target == null)
            {
                return;
            }

            if (kind == ButtonKind.ExteriorCall)
            {
                target.PressCallButton();
            }
            else
            {
                target.PressCabinButton();
            }
        }

        public void Configure(InteractableElevator controller, ButtonKind buttonKind)
        {
            elevator = controller;
            kind = buttonKind;
        }

        private InteractableElevator Resolve()
        {
            if (elevator == null)
            {
                elevator = GetComponentInParent<InteractableElevator>();
                if (elevator == null)
                {
                    elevator = FindFirstObjectByType<InteractableElevator>();
                }
            }
            return elevator;
        }
    }
}
