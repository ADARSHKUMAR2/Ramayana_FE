using UnityEngine;
using UnityEngine.Events;

namespace Source.Combat
{
    [RequireComponent(typeof(Collider))]
    public class Projectile : MonoBehaviour
    {
        public static event UnityAction<Vector3> OnProjectileImpacted;
        public static void RaiseProjectileImpacted(Vector3 position) => OnProjectileImpacted?.Invoke(position);

        [Header("Settings")]
        [SerializeField] private float _speed = 35f;
        [SerializeField] private float _damage = 25f;
        [SerializeField] private float _lifetime = 5f;

        private bool _hasImpacted;
        private float _elapsedLifetime;
        private GameObject _owner;
        private ProjectilePool _pool;

        private void OnEnable()
        {
            _hasImpacted = false;
            _elapsedLifetime = 0f;
        }

        private void Update()
        {
            if (_hasImpacted) return;

            _elapsedLifetime += Time.deltaTime;
            if (_elapsedLifetime >= _lifetime)
            {
                ReturnToPool();
                return;
            }

            transform.position += transform.forward * (_speed * Time.deltaTime);
        }

        public void SetPool(ProjectilePool pool)
        {
            _pool = pool;
        }

        public void Initialize(GameObject owner, float speedOverride = -1f, float damageOverride = -1f)
        {
            _owner = owner;
            if (speedOverride > 0f) _speed = speedOverride;
            if (damageOverride > 0f) _damage = damageOverride;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_hasImpacted) return;
            if (_owner != null && other.gameObject == _owner) return;

            _hasImpacted = true;

            other.SendMessage("TakeDamage", _damage, SendMessageOptions.DontRequireReceiver);
            RaiseProjectileImpacted(transform.position);

            ReturnToPool();
        }

        private void ReturnToPool()
        {
            if (_pool != null)
            {
                _pool.Return(this);
                return;
            }

            Destroy(gameObject);
        }
    }
}
