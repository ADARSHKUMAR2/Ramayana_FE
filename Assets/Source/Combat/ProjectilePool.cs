using System.Collections.Generic;
using UnityEngine;

namespace Source.Combat
{
    public class ProjectilePool : MonoBehaviour
    {
        [SerializeField] private Projectile _prefab;
        [SerializeField] private int _initialSize = 20;

        private readonly Queue<Projectile> _pool = new Queue<Projectile>();

        private void Awake()
        {
            Prewarm();
        }

        public Projectile Get(Vector3 position, Quaternion rotation)
        {
            Projectile instance = _pool.Count > 0 ? _pool.Dequeue() : CreateInstance();
            instance.transform.SetPositionAndRotation(position, rotation);
            instance.gameObject.SetActive(true);
            return instance;
        }

        public void Return(Projectile projectile)
        {
            if (projectile == null) return;

            projectile.gameObject.SetActive(false);
            _pool.Enqueue(projectile);
        }

        private void Prewarm()
        {
            if (_prefab == null) return;

            for (int i = 0; i < _initialSize; i++)
            {
                Projectile instance = CreateInstance();
                instance.gameObject.SetActive(false);
                _pool.Enqueue(instance);
            }
        }

        private Projectile CreateInstance()
        {
            Projectile instance = Instantiate(_prefab, transform);
            instance.SetPool(this);
            return instance;
        }
    }
}
