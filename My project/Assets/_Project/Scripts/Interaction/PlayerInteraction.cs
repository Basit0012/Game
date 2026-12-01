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

        private InputAction _interactAction;
        private IInteractable _currentTarget;
        private float _toastTimer;

        private void Awake()
        {
            if (InputSystem.actions != null)
            {
                _interactAction = InputSystem.actions.FindAction("Player/Interact");
            }
            if (promptLabel != null)
            {
                promptLabel.text = string.Empty;
            }
            if (statusToastLabel != null)
            {
                statusToastLabel.text = string.Empty;
            }
        }

        private void Update()
        {
            UpdateFocusTarget();

            if (_currentTarget != null && _interactAction != null && _interactAction.WasPressedThisFrame())
            {
                _currentTarget.Interact();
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
                promptLabel.text = _currentTarget != null ? $"[E] {_currentTarget.PromptText}" : string.Empty;
            }
        }
    }
}
