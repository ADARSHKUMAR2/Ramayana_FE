using UnityEngine;
using UnityEngine.Events;
using Source.Player;

namespace Source.Combat
{
    public enum RamaAimState
    {
        Relaxed,
        Aiming,
        Releasing
    }

    public class RamaAnimationDriver : MonoBehaviour
    {
        public static event UnityAction<RamaAimState> OnRamaAimStateUpdated;

        public static void RaiseRamaAimStateUpdated(RamaAimState state) => OnRamaAimStateUpdated?.Invoke(state);

        private static readonly int MoveSpeedHash = Animator.StringToHash("MoveSpeed");
        private static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
        private static readonly int IsAimingHash = Animator.StringToHash("IsAiming");
        private static readonly int JumpTriggerHash = Animator.StringToHash("Jump");
        private static readonly int ShootTriggerHash = Animator.StringToHash("Shoot");
        private static readonly int HitTriggerHash = Animator.StringToHash("Hit");
        private static readonly int DefeatTriggerHash = Animator.StringToHash("Defeat");

        [Header("Core Components")]
        [SerializeField] private Animator _animatorComponent;
        [SerializeField] private PlayerController _playerControllerComponent;
        [SerializeField] private PlayerCombat _playerCombatComponent;
        [SerializeField] private Health _healthComponent;
        [SerializeField] private Transform _cameraTransform;

        [Header("Bow & Arrow Rig References")]
        [SerializeField] private Transform _bowRootTransform;
        [SerializeField] private Transform _bowStringMidTransform;
        [SerializeField] private Transform _spineAimTransform;
        [SerializeField] private GameObject _nockedArrowVisual;

        [Header("Tuning")]
        [SerializeField] private float _speedDampTime = 0.1f;
        [SerializeField] private float _aimTurnSpeed = 14f;
        [SerializeField] private float _renockDelay = 0.32f;
        [SerializeField] private float _maxSpinePitch = 35f;

        public RamaAimState CurrentAimState { get; private set; } = RamaAimState.Relaxed;

        private float _smoothedMoveSpeed;
        private float _renockTimer;
        private bool _isDefeated;

        private void Awake()
        {
            if (_animatorComponent == null)
            {
                _animatorComponent = GetComponent<Animator>();
            }

            if (_playerControllerComponent == null)
            {
                _playerControllerComponent = GetComponent<PlayerController>();
            }

            if (_playerCombatComponent == null)
            {
                _playerCombatComponent = GetComponent<PlayerCombat>();
            }

            if (_healthComponent == null)
            {
                _healthComponent = GetComponent<Health>();
            }

            if (_cameraTransform == null && Camera.main != null)
            {
                _cameraTransform = Camera.main.transform;
            }

            UpdateNockedArrowVisibility(false);
        }

        private void OnEnable()
        {
            PlayerController.OnPlayerJumped += OnPlayerJumped;
            PlayerController.OnPlayerLanded += OnPlayerLanded;
            PlayerCombat.OnAimStateChanged += OnAimStateChanged;
            PlayerCombat.OnArrowFired += OnArrowFired;
            PlayerCombat.OnDivineAstraTriggered += OnDivineAstraTriggered;
            PlayerCombat.OnSpecialArrowCharging += OnSpecialArrowCharging;
            Health.OnDamageReceived += OnDamageReceived;
            Health.OnDefeated += OnDefeated;
        }

        private void OnDisable()
        {
            PlayerController.OnPlayerJumped -= OnPlayerJumped;
            PlayerController.OnPlayerLanded -= OnPlayerLanded;
            PlayerCombat.OnAimStateChanged -= OnAimStateChanged;
            PlayerCombat.OnArrowFired -= OnArrowFired;
            PlayerCombat.OnDivineAstraTriggered -= OnDivineAstraTriggered;
            PlayerCombat.OnSpecialArrowCharging -= OnSpecialArrowCharging;
            Health.OnDamageReceived -= OnDamageReceived;
            Health.OnDefeated -= OnDefeated;
        }

        private void Update()
        {
            if (_isDefeated) return;
            if (_animatorComponent == null || _playerControllerComponent == null) return;

            float inputMagnitude = Mathf.Clamp01(_playerControllerComponent.MoveInput.magnitude);
            float targetBlend = inputMagnitude < 0.05f
                ? 0f
                : (_playerControllerComponent.IsSprinting ? 1f : 0.5f * inputMagnitude);

            _smoothedMoveSpeed = Mathf.Lerp(_smoothedMoveSpeed, targetBlend, Time.deltaTime / Mathf.Max(0.01f, _speedDampTime));
            _animatorComponent.SetFloat(MoveSpeedHash, _smoothedMoveSpeed);
            _animatorComponent.SetBool(IsGroundedHash, _playerControllerComponent.IsGrounded);

            if (CurrentAimState == RamaAimState.Releasing)
            {
                _renockTimer -= Time.deltaTime;
                if (_renockTimer <= 0f)
                {
                    bool stillAiming = _playerCombatComponent != null && _playerCombatComponent.IsAiming;
                    _animatorComponent.SetBool(IsAimingHash, stillAiming);
                    CurrentAimState = stillAiming ? RamaAimState.Aiming : RamaAimState.Relaxed;
                    UpdateNockedArrowVisibility(stillAiming);
                    RaiseRamaAimStateUpdated(CurrentAimState);
                }
            }

            if (CurrentAimState == RamaAimState.Aiming)
            {
                RotateTowardAimDirection();
            }
        }

        private void LateUpdate()
        {
            if (_isDefeated) return;

            if (CurrentAimState != RamaAimState.Relaxed)
            {
                if (_playerCombatComponent && _playerCombatComponent.DrawingSky && _spineAimTransform)
                    _spineAimTransform.Rotate(transform.right, -72 * _playerCombatComponent.SkyLift, Space.World);
                else ApplyAimPitch();
            }

            AlignNockedArrow();
        }

        private void OnPlayerJumped()
        {
            if (_isDefeated || _animatorComponent == null) return;
            _animatorComponent.SetBool(IsGroundedHash, false);
            _animatorComponent.SetTrigger(JumpTriggerHash);
        }

        private void OnPlayerLanded()
        {
            if (_isDefeated || _animatorComponent == null) return;
            _animatorComponent.SetBool(IsGroundedHash, true);
        }

        internal void SetSkyAim(bool active) => OnAimStateChanged(active);

        private void OnAimStateChanged(bool isAiming)
        {
            if (_isDefeated || _animatorComponent == null) return;

            _animatorComponent.SetBool(IsAimingHash, isAiming);
            CurrentAimState = isAiming ? RamaAimState.Aiming : RamaAimState.Relaxed;
            UpdateNockedArrowVisibility(isAiming);
            RaiseRamaAimStateUpdated(CurrentAimState);
        }

        private void OnArrowFired()
        {
            if (_isDefeated || _animatorComponent == null) return;

            _animatorComponent.SetBool(IsAimingHash, true);
            _animatorComponent.SetTrigger(ShootTriggerHash);
            CurrentAimState = RamaAimState.Releasing;
            _renockTimer = _renockDelay;
            UpdateNockedArrowVisibility(false);
            RaiseRamaAimStateUpdated(CurrentAimState);
        }

        private void OnSpecialArrowCharging(float duration)
        {
            if (_isDefeated || _animatorComponent == null) return;

            _animatorComponent.SetBool(IsAimingHash, true);
            CurrentAimState = RamaAimState.Aiming;
            UpdateNockedArrowVisibility(true);
            RaiseRamaAimStateUpdated(CurrentAimState);
        }

        private void OnDivineAstraTriggered(Vector3 origin, Vector3 target)
        {
            if (_isDefeated || _animatorComponent == null) return;

            _animatorComponent.SetBool(IsAimingHash, true);
            _animatorComponent.SetTrigger(ShootTriggerHash);
            CurrentAimState = RamaAimState.Releasing;
            _renockTimer = 0.50f;
            UpdateNockedArrowVisibility(true);
            RaiseRamaAimStateUpdated(CurrentAimState);
        }

        private void OnDamageReceived(Health healthComponent, float damage)
        {
            if (_isDefeated || _animatorComponent == null) return;
            if (_healthComponent == null || healthComponent != _healthComponent) return;

            _animatorComponent.SetTrigger(HitTriggerHash);
        }

        private void OnDefeated(Health healthComponent)
        {
            if (_animatorComponent == null) return;
            if (_healthComponent == null || healthComponent != _healthComponent) return;

            _isDefeated = true;
            UpdateNockedArrowVisibility(false);
            if (_playerControllerComponent != null) _playerControllerComponent.enabled = false;
            if (_playerCombatComponent != null) _playerCombatComponent.enabled = false;
            _animatorComponent.SetTrigger(DefeatTriggerHash);
        }

        public void Revive()
        {
            _isDefeated = false;
            _smoothedMoveSpeed = 0f;
            _renockTimer = 0f;
            CurrentAimState = RamaAimState.Relaxed;
            UpdateNockedArrowVisibility(false);

            if (_animatorComponent != null)
            {
                _animatorComponent.ResetTrigger(DefeatTriggerHash);
                _animatorComponent.ResetTrigger(HitTriggerHash);
                _animatorComponent.ResetTrigger(ShootTriggerHash);
                _animatorComponent.ResetTrigger(JumpTriggerHash);
                _animatorComponent.Rebind();
                _animatorComponent.SetFloat(MoveSpeedHash, 0f);
                _animatorComponent.SetBool(IsGroundedHash, true);
                _animatorComponent.SetBool(IsAimingHash, false);
                _animatorComponent.Update(0f);
            }
        }

        private void RotateTowardAimDirection()
        {
            if (_cameraTransform == null) return;

            Vector3 flatForward = _cameraTransform.forward;
            flatForward.y = 0f;
            if (flatForward.sqrMagnitude < 0.001f) return;

            Quaternion targetRotation = Quaternion.LookRotation(flatForward.normalized);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, _aimTurnSpeed * Time.deltaTime);
        }

        private void ApplyAimPitch()
        {
            if (_spineAimTransform == null || _cameraTransform == null) return;

            float pitch = _cameraTransform.eulerAngles.x;
            if (pitch > 180f) pitch -= 360f;
            pitch = Mathf.Clamp(pitch, -_maxSpinePitch, _maxSpinePitch);

            _spineAimTransform.Rotate(transform.right, pitch * 0.55f, Space.World);
        }

        private void AlignNockedArrow()
        {
            if (_nockedArrowVisual == null || !_nockedArrowVisual.activeSelf) return;
            if (_bowRootTransform == null || _bowStringMidTransform == null) return;

            Vector3 drawVector = _bowRootTransform.position - _bowStringMidTransform.position;
            if (drawVector.sqrMagnitude < 0.0001f) return;

            Vector3 forward = drawVector.normalized;
            Vector3 up = _bowRootTransform.up;
            _nockedArrowVisual.transform.rotation = Quaternion.LookRotation(forward, up);
            _nockedArrowVisual.transform.position = _bowStringMidTransform.position + forward * 0.44f;
        }

        private void UpdateNockedArrowVisibility(bool visible)
        {
            if (_nockedArrowVisual == null) return;
            _nockedArrowVisual.SetActive(visible);
        }
    }
}
