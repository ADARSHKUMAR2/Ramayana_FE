using UnityEngine;

namespace Source.Enemies
{
    [RequireComponent(typeof(Animator))]
    public class EnemyAnimationDriver : MonoBehaviour
    {
        private static readonly int MoveSpeedParameterId = Animator.StringToHash("MoveSpeed");
        private static readonly int VictoryParameterId = Animator.StringToHash("Victory");
        private static readonly int DieParameterId = Animator.StringToHash("Die");

        [SerializeField] private Animator _animatorComponent;

        private void Awake()
        {
            if (_animatorComponent == null)
            {
                _animatorComponent = GetComponent<Animator>();
            }
        }

        public void SetMoveSpeed(float normalizedSpeed)
        {
            if (_animatorComponent == null) return;
            _animatorComponent.SetFloat(MoveSpeedParameterId, Mathf.Clamp01(normalizedSpeed));
        }

        public void PlayVictory()
        {
            if (_animatorComponent == null) return;
            _animatorComponent.ResetTrigger(DieParameterId);
            _animatorComponent.SetTrigger(VictoryParameterId);
        }

        public void PlayDeath()
        {
            if (_animatorComponent == null) return;
            _animatorComponent.ResetTrigger(VictoryParameterId);
            _animatorComponent.SetTrigger(DieParameterId);
        }
    }
}