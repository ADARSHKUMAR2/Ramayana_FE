using UnityEngine;
using UnityEngine.Events;

namespace Source.Player
{
    public enum HanumanPoseState
    {
        Locomotion = 0,
        Namaste = 1,
        Victory = 2,
        Defeated = 3
    }

    public class HanumanAnimationDriver : MonoBehaviour
    {
        public static event UnityAction<HanumanPoseState> OnHanumanPoseChanged;

        public static void RaiseHanumanPoseChanged(HanumanPoseState state) => OnHanumanPoseChanged?.Invoke(state);

        private static readonly int MoveSpeedHash = Animator.StringToHash("MoveSpeed");
        private static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
        private static readonly int PoseStateHash = Animator.StringToHash("PoseState");
        private static readonly int JumpTriggerHash = Animator.StringToHash("Jump");
        private static readonly int AttackTriggerHash = Animator.StringToHash("Attack");
        private static readonly int HitTriggerHash = Animator.StringToHash("Hit");
        private static readonly int DefeatTriggerHash = Animator.StringToHash("Defeat");

        [Header("References")]
        [SerializeField] private Animator _animatorComponent;
        [SerializeField] private PlayerController _playerControllerComponent;
        [SerializeField] private GameObject _handGadaVisual;
        [SerializeField] private GameObject _shoulderGadaVisual;

        [Header("Tuning")]
        [SerializeField] private HanumanPoseState _initialPose = HanumanPoseState.Locomotion;
        [SerializeField] private float _speedDampTime = 0.1f;

        public HanumanPoseState CurrentPoseState { get; private set; }

        private float _smoothedMoveSpeed;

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

            SetPoseState(_initialPose);
        }

        private void OnEnable()
        {
            if (_playerControllerComponent == null) return;

            PlayerController.OnPlayerJumped += OnPlayerJumped;
            PlayerController.OnPlayerLanded += OnPlayerLanded;
        }

        private void OnDisable()
        {
            if (_playerControllerComponent == null) return;

            PlayerController.OnPlayerJumped -= OnPlayerJumped;
            PlayerController.OnPlayerLanded -= OnPlayerLanded;
        }

        private void Update()
        {
            if (CurrentPoseState == HanumanPoseState.Defeated) return;
            if (_animatorComponent == null || _playerControllerComponent == null) return;

            float inputMagnitude = Mathf.Clamp01(_playerControllerComponent.MoveInput.magnitude);
            float targetBlend = inputMagnitude < 0.05f
                ? 0f
                : (_playerControllerComponent.IsSprinting ? 1f : 0.5f * inputMagnitude);

            _smoothedMoveSpeed = Mathf.Lerp(_smoothedMoveSpeed, targetBlend, Time.deltaTime / Mathf.Max(0.01f, _speedDampTime));
            _animatorComponent.SetFloat(MoveSpeedHash, _smoothedMoveSpeed);
            _animatorComponent.SetBool(IsGroundedHash, _playerControllerComponent.IsGrounded);
        }

        public void SetPoseState(HanumanPoseState poseState)
        {
            CurrentPoseState = poseState;

            if (_animatorComponent != null)
            {
                _animatorComponent.SetInteger(PoseStateHash, (int)poseState);
                if (poseState == HanumanPoseState.Defeated)
                {
                    _animatorComponent.SetTrigger(DefeatTriggerHash);
                }
            }

            bool shoulderGadaActive = poseState == HanumanPoseState.Namaste;
            if (_handGadaVisual != null)
            {
                _handGadaVisual.SetActive(!shoulderGadaActive);
            }

            if (_shoulderGadaVisual != null)
            {
                _shoulderGadaVisual.SetActive(shoulderGadaActive);
            }

            RaiseHanumanPoseChanged(poseState);
        }

        public void SetNamastePose(bool active)
        {
            SetPoseState(active ? HanumanPoseState.Namaste : HanumanPoseState.Locomotion);
        }

        public void SetVictoryPose(bool active)
        {
            SetPoseState(active ? HanumanPoseState.Victory : HanumanPoseState.Locomotion);
        }

        public void TriggerAttack()
        {
            if (_animatorComponent == null || CurrentPoseState == HanumanPoseState.Defeated) return;

            if (CurrentPoseState == HanumanPoseState.Namaste)
            {
                SetPoseState(HanumanPoseState.Locomotion);
            }

            _animatorComponent.SetTrigger(AttackTriggerHash);
        }

        public void TriggerHit()
        {
            if (_animatorComponent == null || CurrentPoseState == HanumanPoseState.Defeated) return;
            _animatorComponent.SetTrigger(HitTriggerHash);
        }

        public void TriggerDefeat()
        {
            SetPoseState(HanumanPoseState.Defeated);
        }

        private void OnPlayerJumped()
        {
            if (_animatorComponent == null || CurrentPoseState == HanumanPoseState.Defeated) return;
            _animatorComponent.SetTrigger(JumpTriggerHash);
            _animatorComponent.SetBool(IsGroundedHash, false);
        }

        private void OnPlayerLanded()
        {
            if (_animatorComponent == null) return;
            _animatorComponent.SetBool(IsGroundedHash, true);
        }
    }
}
