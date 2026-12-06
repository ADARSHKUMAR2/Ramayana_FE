using UnityEngine;
using UnityEngine.Events;
using Source.Combat;

namespace Source.Enemies
{
    public enum EnemyAnimationState
    {
        Idle,
        Patrol,
        Walk,
        Run,
        Attack,
        Defense,
        Die,
        Win
    }

    [RequireComponent(typeof(Animator))]
    public class EnemyAnimationDriver : MonoBehaviour
    {
        public static event UnityAction<EnemyAnimationDriver, EnemyAnimationState> OnEnemyAnimationStateChanged;

        public static void RaiseEnemyAnimationStateChanged(EnemyAnimationDriver driverComponent, EnemyAnimationState state)
        {
            OnEnemyAnimationStateChanged?.Invoke(driverComponent, state);
        }

        private static readonly int MoveSpeedParameterId = Animator.StringToHash("MoveSpeed");
        private static readonly int IsPatrollingParameterId = Animator.StringToHash("IsPatrolling");
        private static readonly int IsDefendingParameterId = Animator.StringToHash("IsDefending");
        private static readonly int AttackParameterId = Animator.StringToHash("Attack");
        private static readonly int VictoryParameterId = Animator.StringToHash("Victory");
        private static readonly int DieParameterId = Animator.StringToHash("Die");

        [SerializeField] private Animator _animatorComponent;
        [SerializeField] private Health _healthComponent;

        public EnemyAnimationState CurrentState { get; private set; } = EnemyAnimationState.Idle;

        private bool _isDefeated;

        private void Awake()
        {
            if (_animatorComponent == null)
            {
                _animatorComponent = GetComponent<Animator>();
            }

            if (_healthComponent == null)
            {
                _healthComponent = GetComponent<Health>();
            }
        }

        private void OnEnable()
        {
            Health.OnDefeated += OnHealthDefeated;
        }

        private void OnDisable()
        {
            Health.OnDefeated -= OnHealthDefeated;
        }

        public void SetMoveSpeed(float normalizedSpeed)
        {
            if (_isDefeated || _animatorComponent == null) return;

            float clamped = Mathf.Clamp01(normalizedSpeed);
            _animatorComponent.SetFloat(MoveSpeedParameterId, clamped);

            if (clamped < 0.05f)
            {
                UpdateState(EnemyAnimationState.Idle);
            }
            else if (clamped < 0.45f)
            {
                UpdateState(EnemyAnimationState.Patrol);
            }
            else if (clamped < 0.80f)
            {
                UpdateState(EnemyAnimationState.Walk);
            }
            else
            {
                UpdateState(EnemyAnimationState.Run);
            }
        }

        public void SetPatrolling(bool isPatrolling)
        {
            if (_isDefeated || _animatorComponent == null) return;

            _animatorComponent.SetBool(IsPatrollingParameterId, isPatrolling);
            if (isPatrolling)
            {
                _animatorComponent.SetFloat(MoveSpeedParameterId, 0.33f);
                UpdateState(EnemyAnimationState.Patrol);
            }
        }

        public void SetDefending(bool isDefending)
        {
            if (_isDefeated || _animatorComponent == null) return;

            _animatorComponent.SetBool(IsDefendingParameterId, isDefending);
            UpdateState(isDefending ? EnemyAnimationState.Defense : EnemyAnimationState.Idle);
        }

        public void PlayAttack()
        {
            if (_isDefeated || _animatorComponent == null) return;

            _animatorComponent.SetBool(IsDefendingParameterId, false);
            _animatorComponent.SetTrigger(AttackParameterId);
            UpdateState(EnemyAnimationState.Attack);
        }

        public void PlayVictory()
        {
            if (_isDefeated || _animatorComponent == null) return;

            _animatorComponent.SetBool(IsDefendingParameterId, false);
            _animatorComponent.ResetTrigger(DieParameterId);
            _animatorComponent.SetTrigger(VictoryParameterId);
            UpdateState(EnemyAnimationState.Win);
        }

        public void PlayDeath()
        {
            if (_isDefeated || _animatorComponent == null) return;

            _isDefeated = true;
            _animatorComponent.SetBool(IsDefendingParameterId, false);
            _animatorComponent.ResetTrigger(VictoryParameterId);
            _animatorComponent.ResetTrigger(AttackParameterId);
            _animatorComponent.SetTrigger(DieParameterId);
            UpdateState(EnemyAnimationState.Die);
        }

        public void SetState(EnemyAnimationState state)
        {
            switch (state)
            {
                case EnemyAnimationState.Idle:
                    SetDefending(false);
                    SetPatrolling(false);
                    SetMoveSpeed(0f);
                    break;
                case EnemyAnimationState.Patrol:
                    SetDefending(false);
                    SetPatrolling(true);
                    break;
                case EnemyAnimationState.Walk:
                    SetDefending(false);
                    SetPatrolling(false);
                    SetMoveSpeed(0.66f);
                    break;
                case EnemyAnimationState.Run:
                    SetDefending(false);
                    SetPatrolling(false);
                    SetMoveSpeed(1f);
                    break;
                case EnemyAnimationState.Attack:
                    PlayAttack();
                    break;
                case EnemyAnimationState.Defense:
                    SetDefending(true);
                    break;
                case EnemyAnimationState.Die:
                    PlayDeath();
                    break;
                case EnemyAnimationState.Win:
                    PlayVictory();
                    break;
            }
        }

        private void OnHealthDefeated(Health healthComponent)
        {
            if (_healthComponent == null || healthComponent != _healthComponent) return;
            PlayDeath();
        }

        private void UpdateState(EnemyAnimationState newState)
        {
            if (CurrentState == newState) return;
            CurrentState = newState;
            RaiseEnemyAnimationStateChanged(this, newState);
        }
    }
}
