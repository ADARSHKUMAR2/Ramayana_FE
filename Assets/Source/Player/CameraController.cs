using UnityEngine;
using UnityEngine.InputSystem;

namespace Source.Player
{
    public class CameraController : MonoBehaviour
    {
        [Header("Target")]
        [SerializeField] private Transform _target;
        [SerializeField] private Vector3 _targetOffset = new Vector3(0f, 1.5f, 0f);

        [Header("Orbit")]
        [SerializeField] private float _sensitivity = 0.15f;
        [SerializeField] private float _minPitch = -30f;
        [SerializeField] private float _maxPitch = 65f;

        [Header("Follow & Aim Offsets")]
        [SerializeField] private float _defaultDistance = 4.5f;
        [SerializeField] private float _aimDistance = 2.6f;
        [SerializeField] private Vector3 _hipShoulderOffset = new Vector3(0.32f, 0.14f, 0f);
        [SerializeField] private Vector3 _aimShoulderOffset = new Vector3(0.65f, 0.15f, 0f);
        [SerializeField] private float _smoothSpeed = 12f;

        [Header("Collision")]
        [SerializeField] private LayerMask _collisionMask = ~0;
        [SerializeField] private float _collisionRadius = 0.25f;

        [Header("Input")]
        [SerializeField] private InputActionAsset _inputActions;

        public bool IsAiming { get; private set; }

        private InputAction _lookAction;
        private Camera _cameraComponent;
        private float _baseFov = 60f;
        private float _yaw;
        private float _pitch = 15f;
        private float _currentDistance;
        private Vector3 _currentShoulderOffset;
        private float _shakeAmplitude;
        private float _shakeDuration;
        private float _shakeTimer;
        private float _shakePhase;
        private float _fovKickPeak;
        private float _fovKickDuration;
        private float _fovKickTimer;

        private void Awake()
        {
            _cameraComponent = GetComponent<Camera>();
            if (_cameraComponent != null)
            {
                _baseFov = _cameraComponent.fieldOfView;
            }
            _currentDistance = _defaultDistance;

            if (_inputActions != null)
            {
                InputActionMap playerMap = _inputActions.FindActionMap("Player", true);
                _lookAction = playerMap.FindAction("Look", true);
            }
        }

        private void OnEnable()
        {
            MobileInputController.OnLookInputChanged += OnMobileLookInputChanged;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;

            if (_lookAction != null)
            {
                _lookAction.performed += OnLookPerformed;
                _lookAction.canceled += OnLookCanceled;
                _lookAction.Enable();
            }
        }

        private void OnDisable()
        {
            MobileInputController.OnLookInputChanged -= OnMobileLookInputChanged;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            if (_cameraComponent != null)
            {
                _cameraComponent.fieldOfView = _baseFov;
            }
            _fovKickTimer = 0f;
            _shakeTimer = 0f;

            if (_lookAction != null)
            {
                _lookAction.performed -= OnLookPerformed;
                _lookAction.canceled -= OnLookCanceled;
                _lookAction.Disable();
            }
        }

        private void LateUpdate()
        {
            if (_target == null) return;

            UpdatePosition();
            ApplyShakeOffset();
            ApplyFovKick();
        }

        public void AddShake(float amplitude, float duration)
        {
            _shakeAmplitude = Mathf.Max(_shakeAmplitude, amplitude);
            _shakeDuration = Mathf.Max(0.01f, duration);
            _shakeTimer = Mathf.Max(_shakeTimer, _shakeDuration);
        }

        public void AddFovKick(float fovDelta, float duration = 0.28f)
        {
            if (_cameraComponent == null) _cameraComponent = GetComponent<Camera>();
            if (_cameraComponent == null) return;

            _fovKickPeak = Mathf.Clamp(fovDelta, -14f, 16f);
            _fovKickDuration = Mathf.Max(0.05f, duration);
            _fovKickTimer = _fovKickDuration;
        }

        public void AddCombatPunch(float shakeAmplitude, float fovDelta, float duration = 0.28f)
        {
            AddShake(shakeAmplitude, duration);
            AddFovKick(fovDelta, duration);
        }

        public void SetAiming(bool aiming)
        {
            IsAiming = aiming;
        }

        public void GetFollowPose(float yaw, float pitch, out Vector3 position, out Quaternion rotation)
        {
            rotation = Quaternion.Euler(pitch, yaw, 0f);
            if (_target == null)
            {
                position = transform.position;
                return;
            }

            Vector3 pivot = _target.position + _targetOffset;
            position = pivot - (rotation * Vector3.forward * _defaultDistance);
        }

        public void SnapBehindTarget(float yaw = 0f, float pitch = 15f)
        {
            _yaw = yaw;
            _pitch = Mathf.Clamp(pitch, _minPitch, _maxPitch);
            _currentDistance = _defaultDistance;
            _currentShoulderOffset = Vector3.zero;
            IsAiming = false;
            if (_target != null)
            {
                UpdatePosition();
            }
        }

        private void OnLookPerformed(InputAction.CallbackContext context)
        {
            // Ignore only actual Touchscreen events (not Mouse events when Input Debugger simulates touch!)
            if (context.control?.device is Touchscreen) return;

            Vector2 input = context.ReadValue<Vector2>();
            ApplyLookDelta(input * _sensitivity);
        }

        private void OnLookCanceled(InputAction.CallbackContext context) { }

        private void OnMobileLookInputChanged(Vector2 lookDelta)
        {
            ApplyLookDelta(lookDelta);
        }

        private void ApplyLookDelta(Vector2 lookDelta)
        {
            _yaw += lookDelta.x;
            _pitch = Mathf.Clamp(_pitch - lookDelta.y, _minPitch, _maxPitch);
        }

        private void UpdatePosition()
        {
            Quaternion rotation = Quaternion.Euler(_pitch, _yaw, 0f);

            float targetDistance = IsAiming ? _aimDistance : _defaultDistance;
            Vector3 targetShoulder = IsAiming ? _aimShoulderOffset : _hipShoulderOffset;

            _currentDistance = Mathf.Lerp(_currentDistance, targetDistance, _smoothSpeed * Time.deltaTime);
            _currentShoulderOffset = Vector3.Lerp(_currentShoulderOffset, targetShoulder, _smoothSpeed * Time.deltaTime);

            Vector3 pivot = _target.position + _targetOffset + rotation * _currentShoulderOffset;
            Vector3 desiredPosition = pivot - (rotation * Vector3.forward * _currentDistance);

            Vector3 direction = desiredPosition - pivot;
            float distance = direction.magnitude;

            if (distance > 0.01f && Physics.SphereCast(pivot, _collisionRadius, direction.normalized, out RaycastHit hit, distance, _collisionMask, QueryTriggerInteraction.Ignore))
            {
                desiredPosition = pivot + direction.normalized * Mathf.Max(hit.distance - 0.1f, 0.3f);
            }

            transform.position = desiredPosition;
            transform.rotation = rotation;
        }

        private void ApplyShakeOffset()
        {
            if (_shakeTimer <= 0f) return;

            // Use unscaled time so camera shake continues smoothly through brief hit-stop freezes.
            float dt = Time.unscaledDeltaTime;
            _shakeTimer = Mathf.Max(0f, _shakeTimer - dt);
            _shakePhase += dt * 36f;

            float normalizedRemaining = Mathf.Clamp01(_shakeTimer / Mathf.Max(0.01f, _shakeDuration));
            float strength = _shakeAmplitude * normalizedRemaining * normalizedRemaining;
            Vector3 offset = new Vector3(
                Mathf.Sin(_shakePhase * 1.7f) * 0.85f,
                Mathf.Sin(_shakePhase * 2.3f) * 0.70f,
                Mathf.Cos(_shakePhase * 1.3f) * 0.45f) * strength;
            transform.position += offset;
            transform.rotation *= Quaternion.Euler(
                Mathf.Sin(_shakePhase * 1.9f) * strength * 4.5f,
                0f,
                Mathf.Sin(_shakePhase * 1.1f) * strength * 7.5f);

            if (_shakeTimer <= 0f)
            {
                _shakeAmplitude = 0f;
            }
        }

        private void ApplyFovKick()
        {
            if (_cameraComponent == null) return;
            if (_fovKickTimer <= 0f)
            {
                if (!Mathf.Approximately(_cameraComponent.fieldOfView, _baseFov))
                {
                    _cameraComponent.fieldOfView = _baseFov;
                }
                return;
            }

            _fovKickTimer = Mathf.Max(0f, _fovKickTimer - Time.unscaledDeltaTime);
            float u = Mathf.Clamp01(_fovKickTimer / Mathf.Max(0.01f, _fovKickDuration));
            float curve = u < 0.75f ? u / 0.75f : 1f - ((u - 0.75f) / 0.25f) * 0.25f;
            _cameraComponent.fieldOfView = _baseFov + _fovKickPeak * curve;
        }
    }
}
