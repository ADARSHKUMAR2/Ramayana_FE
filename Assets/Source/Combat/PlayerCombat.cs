using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using Source.Player;

namespace Source.Combat
{
    public class PlayerCombat : MonoBehaviour, IPlayerAimingState
    {
        public static event UnityAction<bool> OnAimStateChanged;
        public static event UnityAction OnArrowFired;

        public static void RaiseAimStateChanged(bool isAiming) => OnAimStateChanged?.Invoke(isAiming);
        public static void RaiseArrowFired() => OnArrowFired?.Invoke();

        [Header("Archery")]
        [SerializeField] private ProjectilePool _projectilePool;
        [SerializeField] private Projectile _arrowPrefab;
        [SerializeField] private Transform _arrowSpawnPoint;
        [SerializeField] private float _fireCooldown = 0.4f;
        [SerializeField] private float _maxAimDistance = 100f;
        [SerializeField] private LayerMask _aimMask = ~0;

        [Header("References")]
        [SerializeField] private InputActionAsset _inputActions;
        [SerializeField] private CameraController _cameraControllerComponent;
        [SerializeField] private Camera _mainCameraComponent;

        public bool IsAiming { get; private set; }

        private InputAction _aimAction;
        private InputAction _attackAction;
        private float _nextFireTime;

        private void Awake()
        {
            if (_mainCameraComponent == null)
            {
                _mainCameraComponent = Camera.main;
            }

            if (_cameraControllerComponent == null && _mainCameraComponent != null)
            {
                _cameraControllerComponent = _mainCameraComponent.GetComponent<CameraController>();
            }

            SetupInputActions();
        }

        private void OnEnable()
        {
            MobileInputController.OnAimStateChanged += OnMobileAimStateChanged;
            MobileInputController.OnFireRequested += OnMobileFireRequested;

            if (_aimAction != null)
            {
                _aimAction.performed += OnAimPerformed;
                _aimAction.canceled += OnAimCanceled;
                _aimAction.Enable();
            }

            if (_attackAction != null)
            {
                _attackAction.performed += OnAttackPerformed;
                _attackAction.Enable();
            }
        }

        private void OnDisable()
        {
            MobileInputController.OnAimStateChanged -= OnMobileAimStateChanged;
            MobileInputController.OnFireRequested -= OnMobileFireRequested;

            if (_aimAction != null)
            {
                _aimAction.performed -= OnAimPerformed;
                _aimAction.canceled -= OnAimCanceled;
                _aimAction.Disable();
            }

            if (_attackAction != null)
            {
                _attackAction.performed -= OnAttackPerformed;
                _attackAction.Disable();
            }
        }

        private void SetupInputActions()
        {
            if (_inputActions != null)
            {
                InputActionMap playerMap = _inputActions.FindActionMap("Player", true);
                _attackAction = playerMap.FindAction("Attack", true);
                _aimAction = playerMap.FindAction("Aim", false);
            }

            if (_aimAction == null)
            {
                _aimAction = new InputAction("Aim", InputActionType.Button, "<Mouse>/rightButton");
            }
        }

        private void OnAimPerformed(InputAction.CallbackContext context)
        {
            SetAiming(true);
        }

        private void OnAimCanceled(InputAction.CallbackContext context)
        {
            SetAiming(false);
        }

        private void OnAttackPerformed(InputAction.CallbackContext context)
        {
            if (!IsAiming) return;
            if (Time.time < _nextFireTime) return;

            FireArrow();
        }

        private void OnMobileAimStateChanged(bool isAiming)
        {
            SetAiming(isAiming);
        }

        private void OnMobileFireRequested()
        {
            if (!IsAiming) return;
            if (Time.time < _nextFireTime) return;

            FireArrow();
        }

        private void SetAiming(bool aiming)
        {
            IsAiming = aiming;

            if (_cameraControllerComponent != null)
            {
                _cameraControllerComponent.SetAiming(aiming);
            }

            RaiseAimStateChanged(aiming);
        }

        private void FireArrow()
        {
            if (_arrowSpawnPoint == null) return;
            if (_projectilePool == null) return;

            _nextFireTime = Time.time + _fireCooldown;

            Vector3 aimDirection = GetAimDirection();
            Quaternion spawnRotation = Quaternion.LookRotation(aimDirection);

            Projectile arrow = _projectilePool.Get(
                _arrowSpawnPoint.position,
                spawnRotation,
                transform);

            if (arrow == null) return;

            RaiseArrowFired();
        }

        private Vector3 GetAimDirection()
        {
            if (_mainCameraComponent == null)
            {
                return transform.forward;
            }

            Ray ray = _mainCameraComponent.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            Vector3 targetPoint = Physics.Raycast(ray, out RaycastHit hit, _maxAimDistance, _aimMask, QueryTriggerInteraction.Ignore)
                ? hit.point
                : ray.GetPoint(_maxAimDistance);

            return (targetPoint - _arrowSpawnPoint.position).normalized;
        }
    }
}
