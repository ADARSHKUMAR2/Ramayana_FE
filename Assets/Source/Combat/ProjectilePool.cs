using System.Collections.Generic;
using UnityEngine;

namespace Source.Combat
{
    public class ProjectilePool : MonoBehaviour
    {
        [SerializeField] private Projectile _projectilePrefab;
        [SerializeField, Min(0)] private int _initialSize = 20;

        private readonly Queue<Projectile> _availableProjectiles = new Queue<Projectile>();
        private readonly HashSet<Projectile> _pooledProjectiles = new HashSet<Projectile>();

        private void Awake()
        {
            if (_projectilePrefab == null)
            {
                Debug.LogError("ProjectilePool requires a projectile prefab.", this);
                return;
            }

            Prewarm();
        }

        public Projectile Get(
            Vector3 position,
            Quaternion rotation,
            Transform ownerTransform,
            float speedOverride = -1f,
            float damageOverride = -1f,
            bool isEnemyBolt = false,
            bool isEmpoweredAstra = false,
            bool isSpecialSuryaArrow = false)
        {
            if (_projectilePrefab == null)
            {
                Debug.LogError("Cannot get a projectile: no projectile prefab is configured.", this);
                return null;
            }

            Projectile projectileComponent = _availableProjectiles.Count > 0
                ? _availableProjectiles.Dequeue()
                : CreateProjectile();

            _pooledProjectiles.Remove(projectileComponent);
            projectileComponent.transform.SetParent(null, true);
            projectileComponent.transform.SetPositionAndRotation(position, rotation);
            projectileComponent.gameObject.SetActive(true);
            projectileComponent.Initialize(ownerTransform, speedOverride, damageOverride, isEnemyBolt, isEmpoweredAstra, isSpecialSuryaArrow);

            return projectileComponent;
        }

        public void Return(Projectile projectileComponent)
        {
            if (projectileComponent == null) return;
            if (!_pooledProjectiles.Add(projectileComponent)) return;

            projectileComponent.ResetForPool();
            projectileComponent.gameObject.SetActive(false);
            projectileComponent.transform.SetParent(transform);
            _availableProjectiles.Enqueue(projectileComponent);
        }

        private void Prewarm()
        {
            for (int index = 0; index < _initialSize; index++)
            {
                Projectile projectileComponent = CreateProjectile();
                Return(projectileComponent);
            }
        }

        private Projectile CreateProjectile()
        {
            Projectile projectileComponent = Instantiate(_projectilePrefab, transform);
            projectileComponent.SetPool(this);
            return projectileComponent;
        }
    }
}