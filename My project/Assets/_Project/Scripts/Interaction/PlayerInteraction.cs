using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace EndlessHallway.Interaction
{
    /// <summary>
    /// Casts a short ray from the player camera and displays an on-screen prompt for IInteractable targets.
    /// </summary>
    public class PlayerInteraction : MonoBehaviour
    {
        [SerializeField] private Camera playerCamera;
        [SerializeField] private float interactDistance = 2.6f;
        [SerializeField] private Text promptLabel;
        [SerializeField] private Text statusToastLabel;
        [SerializeField] private bool interactionEnabled = true;

        private InputAction _interactAction;
        private IInteractable _currentTarget;
        private float _toastTimer;

        public bool IsInteractionEnabled => interactionEnabled;

        private void Awake()
        {
            BindAndEnableInputAction();
            if (promptLabel != null)
            {
                promptLabel.text = string.Empty;
            }
            if (statusToastLabel != null)
            {
                statusToastLabel.text = string.Empty;
            }
        }

        private void OnEnable()
        {
            BindAndEnableInputAction();
        }

        private void BindAndEnableInputAction()
        {
            if (InputSystem.actions == null)
            {
                return;
            }

            _interactAction = InputSystem.actions.FindAction("Player/Interact");
            _interactAction?.Enable();
        }

        private void Update()
        {
            if (!interactionEnabled)
            {
                _currentTarget = null;
                if (promptLabel != null)
                {
                    promptLabel.text = string.Empty;
                }
            }
            else
            {
                UpdateFocusTarget();

                bool interactPressed = (_interactAction != null && _interactAction.enabled && _interactAction.WasPressedThisFrame())
                    || (_interactAction == null && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame);
                if (_currentTarget != null && interactPressed)
                {
                    _currentTarget.Interact();
                }
            }

            if (_toastTimer > 0f)
            {
                _toastTimer -= Time.deltaTime;
                if (_toastTimer <= 0f && statusToastLabel != null)
                {
                    statusToastLabel.text = string.Empty;
                }
            }
        }

        public void ShowToast(string message, float duration = 3.5f)
        {
            if (statusToastLabel != null)
            {
                statusToastLabel.text = message;
                _toastTimer = duration;
            }
        }

        public void SetInteractionEnabled(bool enabled)
        {
            interactionEnabled = enabled;
            if (!interactionEnabled)
            {
                _currentTarget = null;
                if (promptLabel != null)
                {
                    promptLabel.text = string.Empty;
                }
            }
        }

        private void UpdateFocusTarget()
        {
            _currentTarget = null;
            if (playerCamera == null)
            {
                return;
            }

            Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
            if (Physics.Raycast(ray, out RaycastHit hit, interactDistance, ~0, QueryTriggerInteraction.Ignore))
            {
                _currentTarget = hit.collider.GetComponentInParent<IInteractable>();
            }

            if (promptLabel != null)
            {
                string prompt = _currentTarget != null ? _currentTarget.PromptText : string.Empty;
                promptLabel.text = string.IsNullOrWhiteSpace(prompt) ? string.Empty : $"[E] {prompt}";
            }
        }
    }
}
