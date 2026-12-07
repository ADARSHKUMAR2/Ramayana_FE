using UnityEngine;
using UnityEngine.Events;

namespace Source.Combat
{
    public class ArcheryTrainingTarget : MonoBehaviour, IDamageable
    {
        public static event UnityAction<ArcheryTrainingTarget> OnTargetHit;

        [Header("Target Settings")]
        [SerializeField] private string _targetId = "Target_1";
        [SerializeField] private bool _requireSingleHitOnly = true;
        [SerializeField] private Transform _visualBoardTransform;
        [SerializeField] private Renderer _bullseyeRendererComponent;
        [SerializeField] private Color _hitTintColor = new Color(0.28f, 0.78f, 0.34f, 1f);
        [SerializeField] private float _recoilAngle = 18f;
        [SerializeField] private float _recoilRecoverySpeed = 6f;

        public string TargetId => _targetId;
        public bool HasBeenHit { get; private set; }

        private Quaternion _restLocalRotation;
        private Quaternion _targetLocalRotation;

        private void Awake()
        {
            if (_visualBoardTransform == null)
            {
                _visualBoardTransform = transform;
            }

            _restLocalRotation = _visualBoardTransform.localRotation;
            _targetLocalRotation = _restLocalRotation;
        }

        private void Update()
        {
            if (_visualBoardTransform == null) return;
            _visualBoardTransform.localRotation = Quaternion.Slerp(
                _visualBoardTransform.localRotation,
                _targetLocalRotation,
                Time.deltaTime * _recoilRecoverySpeed);

            _targetLocalRotation = Quaternion.Slerp(
                _targetLocalRotation,
                _restLocalRotation,
                Time.deltaTime * (_recoilRecoverySpeed * 0.5f));
        }

        public void TakeDamage(float damage)
        {
            if (damage <= 0f) return;
            if (_requireSingleHitOnly && HasBeenHit) return;

            HasBeenHit = true;
            _targetLocalRotation = _restLocalRotation * Quaternion.Euler(-_recoilAngle, 0f, 0f);

            if (_bullseyeRendererComponent != null && _bullseyeRendererComponent.material != null)
            {
                if (_bullseyeRendererComponent.material.HasProperty("_BaseColor"))
                {
                    _bullseyeRendererComponent.material.SetColor("_BaseColor", _hitTintColor);
                }
                _bullseyeRendererComponent.material.color = _hitTintColor;
            }

            OnTargetHit?.Invoke(this);
        }

        public void ResetTarget()
        {
            HasBeenHit = false;
            if (_visualBoardTransform != null)
            {
                _visualBoardTransform.localRotation = _restLocalRotation;
            }
        }
    }
}
