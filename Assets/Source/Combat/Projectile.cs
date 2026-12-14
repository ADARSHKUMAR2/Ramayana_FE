using UnityEngine;
using UnityEngine.Events;
using Effekseer;
using Source.Player;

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

        private const string ArrowTrailEffectName = "ArrowTrail";

        private Rigidbody _rigidbodyComponent;
        private ProjectilePool _projectilePoolComponent;
        private Transform _ownerTransform;
        private float _remainingLifetime;
        private bool _isInitialized;
        private bool _hasImpacted;
        private EffekseerHandle _trailHandle;

        private void Awake()
        {
            _rigidbodyComponent = GetComponent<Rigidbody>();
            if (_rigidbodyComponent != null)
            {
                _rigidbodyComponent.interpolation = RigidbodyInterpolation.Interpolate;
            }
        }

        private void OnEnable()
        {
            _remainingLifetime = _lifetime;
            _hasImpacted = false;

            if (_rigidbodyComponent == null || _rigidbodyComponent.isKinematic) return;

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

            Vector3 currentPos = transform.position;
            Vector3 step = transform.forward * (_speed * Time.fixedDeltaTime);
            float stepDist = step.magnitude;

            if (stepDist > 0.0001f && TrySweepHit(currentPos, transform.forward, stepDist, out Collider hitCollider, out Vector3 hitPoint))
            {
                transform.position = hitPoint;
                HandleImpact(hitCollider, hitPoint);
                return;
            }

            Vector3 nextPos = currentPos + step;
            if (_rigidbodyComponent != null)
            {
                _rigidbodyComponent.MovePosition(nextPos);
            }
            else
            {
                transform.position = nextPos;
            }

            if (_trailHandle.exists)
            {
                _trailHandle.SetLocation(nextPos);
                _trailHandle.SetRotation(transform.rotation);
            }
        }

        private void OnDisable()
        {
            EffekseerEffectHelper.StopGracefully(ref _trailHandle);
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

            if (_rigidbodyComponent != null)
            {
                _rigidbodyComponent.position = transform.position;
                _rigidbodyComponent.rotation = transform.rotation;
                Physics.SyncTransforms();
            }

            EffekseerEffectHelper.StopGracefully(ref _trailHandle);
            _trailHandle = EffekseerEffectHelper.Play(
                ArrowTrailEffectName,
                transform.position,
                transform.rotation,
                uniformScale: 0.9f);
        }

        public void ResetForPool()
        {
            EffekseerEffectHelper.StopGracefully(ref _trailHandle);
            _ownerTransform = null;
            _isInitialized = false;
            _hasImpacted = false;
            _remainingLifetime = _lifetime;

            if (_rigidbodyComponent == null || _rigidbodyComponent.isKinematic) return;

            _rigidbodyComponent.linearVelocity = Vector3.zero;
            _rigidbodyComponent.angularVelocity = Vector3.zero;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!_isInitialized || _hasImpacted) return;
            if (!IsValidImpactCollider(other)) return;

            HandleImpact(other, transform.position);
        }

        private bool TrySweepHit(Vector3 origin, Vector3 direction, float maxDistance, out Collider hitCollider, out Vector3 hitPoint)
        {
            RaycastHit[] hits = Physics.SphereCastAll(origin, 0.04f, direction, maxDistance, ~0, QueryTriggerInteraction.Collide);
            float bestDist = float.MaxValue;
            hitCollider = null;
            hitPoint = origin;

            for (int i = 0; i < hits.Length; i++)
            {
                Collider col = hits[i].collider;
                if (!IsValidImpactCollider(col)) continue;

                if (hits[i].distance < bestDist)
                {
                    bestDist = hits[i].distance;
                    hitCollider = col;
                    hitPoint = hits[i].distance > 0f ? hits[i].point : origin;
                }
            }

            return hitCollider != null;
        }

        private bool IsValidImpactCollider(Collider other)
        {
            if (other == null || IsOwnedByProjectile(other.transform)) return false;

            IDamageable damageable = other.GetComponentInParent<IDamageable>();
            if (other.isTrigger && damageable == null) return false;

            return true;
        }

        private void HandleImpact(Collider other, Vector3 impactPosition)
        {
            if (_hasImpacted) return;
            _hasImpacted = true;

            IDamageable damageable = other != null ? other.GetComponentInParent<IDamageable>() : null;
            damageable?.TakeDamage(_damage);

            RaiseProjectileImpacted(impactPosition);
            EffekseerEffectHelper.StopGracefully(ref _trailHandle);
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