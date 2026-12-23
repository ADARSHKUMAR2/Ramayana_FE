using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

namespace Source.Player
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        public static event UnityAction OnPlayerJumped;
        public static event UnityAction OnPlayerLanded;

        public static void RaisePlayerJumped() => OnPlayerJumped?.Invoke();
        public static void RaisePlayerLanded() => OnPlayerLanded?.Invoke();

        [Header("Movement")]
        [SerializeField] private float _walkSpeed = 4.5f;
        [SerializeField] private float _sprintSpeed = 7.5f;
        [SerializeField] private float _rotationSpeed = 12f;

        [Header("Jump & Gravity")]
        [SerializeField] private float _jumpHeight = 1.6f;
        [SerializeField] private float _gravity = -20f;

        [Header("References")]
        [SerializeField] private InputActionAsset _inputActions;
        [SerializeField] private Transform _cameraTransform;

        public bool IsGrounded { get; private set; }
        public bool IsSprinting => !IsAimLocked && _isSprinting;
        public bool IsAimLocked => _aimingState != null && _aimingState.IsAiming;
        public Vector2 MoveInput => IsAimLocked ? Vector2.zero : _rawMoveInput;

        private CharacterController _characterControllerComponent;
        private IPlayerAimingState _aimingState;
        private InputAction _moveAction;
        private InputAction _jumpAction;
        private InputAction _sprintAction;
        private Vector2 _rawMoveInput;
        private bool _isSprinting;

        private Vector3 _velocity;
        private bool _wasGrounded;
        private float _hoverTimer;

        private void Awake()
        {
            _characterControllerComponent = GetComponent<CharacterController>();
            _aimingState = GetComponentInChildren<IPlayerAimingState>();

            if (_cameraTransform == null && Camera.main != null)
            {
                _cameraTransform = Camera.main.transform;
            }

            SetupInputActions();
        }

        private void OnEnable()
        {
            MobileInputController.OnMoveInputChanged += OnMobileMoveInputChanged;
            MobileInputController.OnJumpRequested += OnMobileJumpRequested;
            MobileInputController.OnSprintStateChanged += OnMobileSprintStateChanged;

            if (_moveAction != null)
            {
                _moveAction.performed += OnMovePerformed;
                _moveAction.canceled += OnMoveCanceled;
                _moveAction.Enable();
            }

            if (_jumpAction != null)
            {
                _jumpAction.performed += OnJumpPerformed;
                _jumpAction.Enable();
            }

            if (_sprintAction != null)
            {
                _sprintAction.performed += OnSprintPerformed;
                _sprintAction.canceled += OnSprintCanceled;
                _sprintAction.Enable();
            }
        }

        private void OnDisable()
        {
            _rawMoveInput = Vector2.zero;
            _isSprinting = false;
            MobileInputController.OnMoveInputChanged -= OnMobileMoveInputChanged;
            MobileInputController.OnJumpRequested -= OnMobileJumpRequested;
            MobileInputController.OnSprintStateChanged -= OnMobileSprintStateChanged;

            if (_moveAction != null)
            {
                _moveAction.performed -= OnMovePerformed;
                _moveAction.canceled -= OnMoveCanceled;
                _moveAction.Disable();
            }

            if (_jumpAction != null)
            {
                _jumpAction.performed -= OnJumpPerformed;
                _jumpAction.Disable();
            }

            if (_sprintAction != null)
            {
                _sprintAction.performed -= OnSprintPerformed;
                _sprintAction.canceled -= OnSprintCanceled;
                _sprintAction.Disable();
            }
        }

        private void Update()
        {
            UpdateGroundedState();
            MovePlayer();
            ApplyGravity();
        }

        private void SetupInputActions()
        {
            if (_inputActions == null) return;

            InputActionMap playerMap = _inputActions.FindActionMap("Player", true);
            _moveAction = playerMap.FindAction("Move", true);
            _jumpAction = playerMap.FindAction("Jump", true);
            _sprintAction = playerMap.FindAction("Sprint", true);
        }

        private void OnMovePerformed(InputAction.CallbackContext context)
        {
            _rawMoveInput = context.ReadValue<Vector2>();
        }

        private void OnMoveCanceled(InputAction.CallbackContext context)
        {
            _rawMoveInput = Vector2.zero;
        }

        private void OnJumpPerformed(InputAction.CallbackContext context)
        {
            if (!IsGrounded || IsAimLocked) return;

            _velocity.y = Mathf.Sqrt(_jumpHeight * -2f * _gravity);
            RaisePlayerJumped();
        }

        private void OnSprintPerformed(InputAction.CallbackContext context)
        {
            _isSprinting = true;
        }

        private void OnSprintCanceled(InputAction.CallbackContext context)
        {
            _isSprinting = false;
        }

        private void OnMobileMoveInputChanged(Vector2 input)
        {
            _rawMoveInput = input;
        }

        private void OnMobileJumpRequested()
        {
            if (!IsGrounded || IsAimLocked) return;

            _velocity.y = Mathf.Sqrt(_jumpHeight * -2f * _gravity);
            RaisePlayerJumped();
        }

        private void OnMobileSprintStateChanged(bool isSprinting)
        {
            _isSprinting = isSprinting;
        }

        private void UpdateGroundedState()
        {
            // Ignore floor contact while still rising so jump leave/land don't fight.
            bool grounded = _characterControllerComponent.isGrounded && _velocity.y <= 0f;
            IsGrounded = grounded;

            if (IsGrounded && _velocity.y < 0f)
            {
                _velocity.y = -2f;
            }

            if (!_wasGrounded && IsGrounded)
            {
                RaisePlayerLanded();
            }

            _wasGrounded = IsGrounded;
        }

        private void MovePlayer()
        {
            if (IsAimLocked) return;
            if (_rawMoveInput.sqrMagnitude < 0.01f) return;

            Vector3 forward = _cameraTransform != null ? _cameraTransform.forward : Vector3.forward;
            Vector3 right = _cameraTransform != null ? _cameraTransform.right : Vector3.right;

            forward.y = 0f;
            right.y = 0f;
            forward.Normalize();
            right.Normalize();

            Vector3 moveDirection = (forward * _rawMoveInput.y + right * _rawMoveInput.x).normalized;
            float targetSpeed = _isSprinting ? _sprintSpeed : _walkSpeed;

            _characterControllerComponent.Move(moveDirection * (targetSpeed * Time.deltaTime));

            if (moveDirection.sqrMagnitude > 0.001f)
            {
                Quaternion targetRotation = Quaternion.LookRotation(moveDirection);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, _rotationSpeed * Time.deltaTime);
            }
        }

        public void ApplyCombatLeap(float verticalBoost, float hoverTime = 0.22f)
        {
            if (_characterControllerComponent == null || !_characterControllerComponent.enabled) return;
            _velocity.y = Mathf.Max(_velocity.y, verticalBoost);
            _hoverTimer = Mathf.Max(_hoverTimer, hoverTime);
            IsGrounded = false;
            RaisePlayerJumped();
        }

        private void ApplyGravity()
        {
            if (_hoverTimer > 0f && _velocity.y <= 1.2f)
            {
                _hoverTimer = Mathf.Max(0f, _hoverTimer - Time.deltaTime);
                _velocity.y = Mathf.Lerp(_velocity.y, 0.25f, Time.deltaTime * 14f);
            }
            else
            {
                _velocity.y += _gravity * Time.deltaTime;
            }
            _characterControllerComponent.Move(_velocity * Time.deltaTime);
        }
    }
}
