using UnityEngine;
using UnityEngine.Events;

namespace Source.Combat
{
    [RequireComponent(typeof(Collider))]
    [RequireComponent(typeof(Rigidbody))]
    public class Projectile : MonoBehaviour
    {
        public static event UnityAction<Vector3> OnProjectileImpacted;

        public static void RaiseProjectileImpacted(Vector3 position)
        {
            OnProjectileImpacted?.Invoke(position);
        }

        [Header("Projectile Settings")]
        [SerializeField, Min(0.01f)] private float _speed = 35f;
        [SerializeField, Min(0f)] private float _damage = 25f;
        [SerializeField, Min(0.01f)] private float _lifetime = 5f;

        private Rigidbody _rigidbodyComponent;
        private ProjectilePool _projectilePoolComponent;
        private Transform _ownerTransform;
        private float _remainingLifetime;
        private bool _isInitialized;
        private bool _hasImpacted;

        private void Awake()
        {
            _rigidbodyComponent = GetComponent<Rigidbody>();
        }

        private void OnEnable()
        {
            _remainingLifetime = _lifetime;
            _hasImpacted = false;

            if (_rigidbodyComponent == null) return;

            _rigidbodyComponent.linearVelocity = Vector3.zero;
            _rigidbodyComponent.angularVelocity = Vector3.zero;
        }

        private void FixedUpdate()
        {
            if (!_isInitialized || _hasImpacted) return;

            _remainingLifetime -= Time.fixedDeltaTime;
            if (_remainingLifetime <= 0f)
            {
                ReturnToPool();
                return;
            }

            _rigidbodyComponent.MovePosition(
                _rigidbodyComponent.position + transform.forward * (_speed * Time.fixedDeltaTime));
        }

        public void SetPool(ProjectilePool projectilePoolComponent)
        {
            _projectilePoolComponent = projectilePoolComponent;
        }

        public void Initialize(Transform ownerTransform, float speedOverride = -1f, float damageOverride = -1f)
        {
            _ownerTransform = ownerTransform;

            if (speedOverride > 0f) _speed = speedOverride;
            if (damageOverride > 0f) _damage = damageOverride;

            _remainingLifetime = _lifetime;
            _hasImpacted = false;
            _isInitialized = true;
        }

        public void ResetForPool()
        {
            _ownerTransform = null;
            _isInitialized = false;
            _hasImpacted = false;
            _remainingLifetime = _lifetime;

            if (_rigidbodyComponent == null) return;

            _rigidbodyComponent.linearVelocity = Vector3.zero;
            _rigidbodyComponent.angularVelocity = Vector3.zero;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!_isInitialized || _hasImpacted) return;
            if (other == null || IsOwnedByProjectile(other.transform)) return;

            IDamageable damageable = other.GetComponentInParent<IDamageable>();
            if (other.isTrigger && damageable == null) return;

            _hasImpacted = true;
            damageable?.TakeDamage(_damage);

            RaiseProjectileImpacted(transform.position);
            ReturnToPool();
        }

        private bool IsOwnedByProjectile(Transform targetTransform)
        {
            return _ownerTransform != null &&
                   (targetTransform == _ownerTransform || targetTransform.IsChildOf(_ownerTransform));
        }

        private void ReturnToPool()
        {
            if (_projectilePoolComponent != null)
            {
                _projectilePoolComponent.Return(this);
                return;
            }

            gameObject.SetActive(false);
        }
    }
}