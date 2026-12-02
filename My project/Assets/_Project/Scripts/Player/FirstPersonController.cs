using UnityEngine;
using UnityEngine.InputSystem;

namespace EndlessHallway.Player
{
    /// <summary>
    /// First-person CharacterController supporting walking, sprinting, jumping, crouching, mouse look, and surface-aware footsteps.
    /// Reads Unity 6 Input System project-wide actions ("Player/Move", "Player/Look", "Player/Sprint", "Player/Crouch", "Player/Jump").
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(AudioSource))]
    public class FirstPersonController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform cameraPivot;

        [Header("Movement Speeds (m/s)")]
        [SerializeField] private float walkSpeed = 3.2f;
        [SerializeField] private float sprintSpeed = 5.4f;
        [SerializeField] private float crouchSpeed = 1.8f;
        [SerializeField] private float jumpHeight = 0.9f;
        [SerializeField] private float gravity = -18.0f;

        [Header("Crouch Geometry")]
        [SerializeField] private float standingHeight = 1.8f;
        [SerializeField] private float crouchHeight = 1.05f;
        [SerializeField] private float standingEyeY = 1.62f;
        [SerializeField] private float crouchEyeY = 0.88f;
        [SerializeField] private float crouchTransitionSpeed = 10f;

        [Header("Mouse Look")]
        [SerializeField] private float lookSensitivity = 0.14f;
        [SerializeField] private float minPitch = -80f;
        [SerializeField] private float maxPitch = 80f;

        [Header("Footsteps & Headbob")]
        [SerializeField] private float walkStepInterval = 0.52f;
        [SerializeField] private float sprintStepInterval = 0.34f;
        [SerializeField] private float crouchStepInterval = 0.72f;
        [SerializeField] private float bobAmplitude = 0.025f;
        [SerializeField] private AudioClip[] carpetClips;
        [SerializeField] private AudioClip[] woodClips;
        [SerializeField] private AudioClip[] stoneClips;
        [SerializeField] private AudioClip[] metalClips;

        private CharacterController _controller;
        private AudioSource _audioSource;
        private InputActionMap _playerActionMap;
        private InputAction _moveAction;
        private InputAction _lookAction;
        private InputAction _sprintAction;
        private InputAction _crouchAction;
        private InputAction _jumpAction;

        private float _pitch;
        private float _verticalVelocity;
        private bool _isCrouching;
        private float _stepTimer;
        private float _bobPhase;
        private bool _pauseMenuHandlesEscape;

        public bool IsCrouching => _isCrouching;
        public bool IsSprinting { get; private set; }
        public bool MovementLocked { get; private set; }
        public bool ExternalPauseActive { get; private set; }
        public Transform CameraPivot => cameraPivot;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _audioSource = GetComponent<AudioSource>();
            _audioSource.spatialBlend = 0f;
            _audioSource.playOnAwake = false;

            BindAndEnableInputActions();
        }

        private void OnEnable()
        {
            BindAndEnableInputActions();
        }

        private void BindAndEnableInputActions()
        {
            if (InputSystem.actions == null)
            {
                return;
            }

            _playerActionMap = InputSystem.actions.FindActionMap("Player", false);
            _moveAction = InputSystem.actions.FindAction("Player/Move");
            _lookAction = InputSystem.actions.FindAction("Player/Look");
            _sprintAction = InputSystem.actions.FindAction("Player/Sprint");
            _crouchAction = InputSystem.actions.FindAction("Player/Crouch");
            _jumpAction = InputSystem.actions.FindAction("Player/Jump");

            if (_playerActionMap != null && !_playerActionMap.enabled)
            {
                _playerActionMap.Enable();
            }

            _moveAction?.Enable();
            _lookAction?.Enable();
            _sprintAction?.Enable();
            _crouchAction?.Enable();
            _jumpAction?.Enable();
        }

        private void Start()
        {
            if (!ExternalPauseActive && !MovementLocked)
            {
                LockCursor(true);
            }
            if (cameraPivot != null)
            {
                Vector3 lp = cameraPivot.localPosition;
                lp.y = standingEyeY;
                cameraPivot.localPosition = lp;
            }
        }

        private void Update()
        {
            if (ExternalPauseActive)
            {
                return;
            }

            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            HandleCursorToggle();
            HandleLook();
            HandleCrouch(dt);
            HandleMovement(dt);
        }

        private void HandleCursorToggle()
        {
            if (!_pauseMenuHandlesEscape && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                LockCursor(false);
            }
            else if (!MovementLocked && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked)
            {
                LockCursor(true);
            }
        }

        public void RegisterPauseMenu(bool active)
        {
            _pauseMenuHandlesEscape = active;
        }

        public void SetExternalPauseActive(bool paused)
        {
            ExternalPauseActive = paused;
            if (!paused && !MovementLocked)
            {
                LockCursor(true);
            }
        }

        private void LockCursor(bool locked)
        {
            if (!Application.isPlaying || Application.isBatchMode)
            {
                return;
            }
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        private void HandleLook()
        {
            if (MovementLocked || cameraPivot == null)
            {
                return;
            }

            Vector2 lookDelta = ReadLookInput();
            transform.Rotate(Vector3.up, lookDelta.x * lookSensitivity);
            _pitch = Mathf.Clamp(_pitch - lookDelta.y * lookSensitivity, minPitch, maxPitch);
            cameraPivot.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
        }

        public void SetMovementLocked(bool locked)
        {
            MovementLocked = locked;
        }

        public void TeleportTo(Vector3 position, Quaternion rotation, bool resetLook = true)
        {
            if (_controller == null)
            {
                _controller = GetComponent<CharacterController>();
            }

            bool wasEnabled = _controller != null && _controller.enabled;
            if (_controller != null)
            {
                _controller.enabled = false;
            }

            transform.position = position;
            transform.rotation = rotation;
            _verticalVelocity = 0f;

            if (resetLook)
            {
                _pitch = 0f;
                if (cameraPivot != null)
                {
                    cameraPivot.localRotation = Quaternion.identity;
                }
            }

            if (_controller != null)
            {
                _controller.enabled = wasEnabled;
            }
        }

        private void HandleCrouch(float dt)
        {
            if (_crouchAction != null && _crouchAction.WasPressedThisFrame())
            {
                if (_isCrouching && CanStandUp())
                {
                    _isCrouching = false;
                }
                else if (!_isCrouching)
                {
                    _isCrouching = true;
                }
            }

            float targetHeight = _isCrouching ? crouchHeight : standingHeight;
            _controller.height = Mathf.Lerp(_controller.height, targetHeight, dt * crouchTransitionSpeed);
            _controller.center = new Vector3(0f, _controller.height * 0.5f, 0f);

            if (cameraPivot != null)
            {
                float targetEye = _isCrouching ? crouchEyeY : standingEyeY;
                Vector3 lp = cameraPivot.localPosition;
                lp.y = Mathf.Lerp(lp.y, targetEye, dt * crouchTransitionSpeed);
                cameraPivot.localPosition = lp;
            }
        }

        private bool CanStandUp()
        {
            float clearance = standingHeight - crouchHeight;
            Vector3 origin = transform.position + Vector3.up * crouchHeight;
            return !Physics.SphereCast(origin, _controller.radius * 0.85f, Vector3.up, out _, clearance, ~0, QueryTriggerInteraction.Ignore);
        }

        private void HandleMovement(float dt)
        {
            Vector2 moveInput = !MovementLocked ? ReadMoveInput() : Vector2.zero;
            Vector3 moveDir = (transform.right * moveInput.x + transform.forward * moveInput.y);
            if (moveDir.sqrMagnitude > 1f)
            {
                moveDir.Normalize();
            }

            bool wantsSprint = !MovementLocked && ReadSprintInput();
            IsSprinting = !_isCrouching && wantsSprint && moveInput.y > 0.1f;

            float speed = _isCrouching ? crouchSpeed : (IsSprinting ? sprintSpeed : walkSpeed);

            if (_controller.isGrounded)
            {
                if (_verticalVelocity < 0f)
                {
                    _verticalVelocity = -2f;
                }

                if (!MovementLocked && ReadJumpPressed())
                {
                    _verticalVelocity = Mathf.Sqrt(Mathf.Max(0.1f, jumpHeight) * -2f * gravity);
                }
            }
            _verticalVelocity += gravity * dt;

            Vector3 velocity = moveDir * speed + Vector3.up * _verticalVelocity;
            _controller.Move(velocity * dt);

            UpdateFootstepsAndBob(moveDir.magnitude, dt);
        }

        private Vector2 ReadMoveInput()
        {
            if (_moveAction != null && _moveAction.enabled)
            {
                return _moveAction.ReadValue<Vector2>();
            }

            Keyboard kb = Keyboard.current;
            if (kb == null)
            {
                return Vector2.zero;
            }

            float x = 0f;
            float y = 0f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) x += 1f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) x -= 1f;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) y += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) y -= 1f;
            return new Vector2(x, y);
        }

        private Vector2 ReadLookInput()
        {
            if (_lookAction != null && _lookAction.enabled)
            {
                return _lookAction.ReadValue<Vector2>();
            }

            return Mouse.current != null ? Mouse.current.delta.ReadValue() : Vector2.zero;
        }

        private bool ReadSprintInput()
        {
            if (_sprintAction != null && _sprintAction.enabled)
            {
                return _sprintAction.IsPressed();
            }

            return Keyboard.current != null && Keyboard.current.leftShiftKey.isPressed;
        }

        private bool ReadJumpPressed()
        {
            if (_jumpAction != null && _jumpAction.enabled)
            {
                return _jumpAction.WasPressedThisFrame();
            }

            return Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
        }

        private void UpdateFootstepsAndBob(float horizontalInputMag, float dt)
        {
            if (!_controller.isGrounded || horizontalInputMag < 0.1f)
            {
                _stepTimer = 0.12f;
                return;
            }

            float interval = _isCrouching ? crouchStepInterval : (IsSprinting ? sprintStepInterval : walkStepInterval);
            _stepTimer -= dt;
            _bobPhase += dt / interval * Mathf.PI * 2f;

            if (cameraPivot != null)
            {
                float baseEye = _isCrouching ? crouchEyeY : standingEyeY;
                Vector3 lp = cameraPivot.localPosition;
                lp.y = baseEye + Mathf.Sin(_bobPhase) * bobAmplitude * (IsSprinting ? 1.4f : 1f);
                cameraPivot.localPosition = lp;
            }

            if (_stepTimer <= 0f)
            {
                _stepTimer = interval;
                PlayFootstep();
            }
        }

        private void PlayFootstep()
        {
            SurfaceMaterialType surface = DetectSurface();
            AudioClip[] pool = surface switch
            {
                SurfaceMaterialType.Wood => woodClips,
                SurfaceMaterialType.Stone => stoneClips,
                SurfaceMaterialType.Metal => metalClips,
                _ => carpetClips
            };

            if (pool == null || pool.Length == 0)
            {
                pool = carpetClips;
            }
            if (pool == null || pool.Length == 0)
            {
                return;
            }

            AudioClip clip = pool[Random.Range(0, pool.Length)];
            if (clip != null)
            {
                _audioSource.pitch = Random.Range(0.94f, 1.06f);
                _audioSource.PlayOneShot(clip, _isCrouching ? 0.25f : (IsSprinting ? 0.65f : 0.45f));
            }
        }

        private SurfaceMaterialType DetectSurface()
        {
            Vector3 origin = transform.position + Vector3.up * 0.25f;
            if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 0.8f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.TryGetComponent(out FootstepSurface surface))
                {
                    return surface.SurfaceType;
                }
                FootstepSurface parentSurface = hit.collider.GetComponentInParent<FootstepSurface>();
                if (parentSurface != null)
                {
                    return parentSurface.SurfaceType;
                }
            }
            return SurfaceMaterialType.Carpet;
        }
    }
}
