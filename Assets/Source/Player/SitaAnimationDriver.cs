using UnityEngine;
using UnityEngine.Events;

namespace Source.Player
{
    public enum SitaPoseState
    {
        Locomotion = 0,
        Namaste = 1,
        HoldLotus = 2,
        Defeated = 3
    }

    public class SitaAnimationDriver : MonoBehaviour
    {
        public static event UnityAction<SitaPoseState> OnSitaPoseChanged;

        public static void RaiseSitaPoseChanged(SitaPoseState state) => OnSitaPoseChanged?.Invoke(state);

        private static readonly int MoveSpeedHash = Animator.StringToHash("MoveSpeed");
        private static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
        private static readonly int PoseStateHash = Animator.StringToHash("PoseState");
        private static readonly int JumpTriggerHash = Animator.StringToHash("Jump");
        private static readonly int HitTriggerHash = Animator.StringToHash("Hit");
        private static readonly int DefeatTriggerHash = Animator.StringToHash("Defeat");

        [Header("References")]
        [SerializeField] private Animator _animatorComponent;
        [SerializeField] private PlayerController _playerControllerComponent;
        [SerializeField] private GameObject _lotusVisual;

        [Header("Tuning")]
        [SerializeField] private SitaPoseState _initialPose = SitaPoseState.Locomotion;
        [SerializeField] private float _speedDampTime = 0.1f;

        public SitaPoseState CurrentPoseState { get; private set; }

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
            if (CurrentPoseState == SitaPoseState.Defeated) return;
            if (_animatorComponent == null || _playerControllerComponent == null) return;

            float inputMagnitude = Mathf.Clamp01(_playerControllerComponent.MoveInput.magnitude);
            float targetBlend = inputMagnitude < 0.05f
                ? 0f
                : (_playerControllerComponent.IsSprinting ? 1f : 0.5f * inputMagnitude);

            _smoothedMoveSpeed = Mathf.Lerp(_smoothedMoveSpeed, targetBlend, Time.deltaTime / Mathf.Max(0.01f, _speedDampTime));
            _animatorComponent.SetFloat(MoveSpeedHash, _smoothedMoveSpeed);
            _animatorComponent.SetBool(IsGroundedHash, _playerControllerComponent.IsGrounded);
        }

        public void SetPoseState(SitaPoseState poseState)
        {
            CurrentPoseState = poseState;

            if (_animatorComponent != null)
            {
                _animatorComponent.SetInteger(PoseStateHash, (int)poseState);
                if (poseState == SitaPoseState.Defeated)
                {
                    _animatorComponent.SetTrigger(DefeatTriggerHash);
                }
            }

            if (_lotusVisual != null)
            {
                _lotusVisual.SetActive(poseState == SitaPoseState.HoldLotus);
            }

            RaiseSitaPoseChanged(poseState);
        }

        public void SetMoveSpeed(float normalizedSpeed, bool isGrounded = true)
        {
            if (_animatorComponent == null) return;

            _animatorComponent.SetFloat(MoveSpeedHash, Mathf.Clamp01(normalizedSpeed));
            _animatorComponent.SetBool(IsGroundedHash, isGrounded);
        }

        public void TriggerHit()
        {
            if (CurrentPoseState == SitaPoseState.Defeated || _animatorComponent == null) return;
            _animatorComponent.SetTrigger(HitTriggerHash);
        }

        private void OnPlayerJumped()
        {
            if (CurrentPoseState == SitaPoseState.Defeated || _animatorComponent == null) return;
            _animatorComponent.SetBool(IsGroundedHash, false);
            _animatorComponent.SetTrigger(JumpTriggerHash);
        }

        private void OnPlayerLanded()
        {
            if (CurrentPoseState == SitaPoseState.Defeated || _animatorComponent == null) return;
            _animatorComponent.SetBool(IsGroundedHash, true);
        }
    }
}
