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
        public static event UnityAction<Projectile, Health> DirectAimHit;
        public static long ReleaseCount { get; private set; }
        public long ReleaseId { get; private set; }
        public void CancelFlight() { if (_isInitialized && !_hasImpacted) ReturnToPool(); }
        public Transform Owner => _ownerTransform;
        public Vector3 LaunchPosition { get; private set; }
        public static event UnityAction<Projectile, Health, Vector3> OnLethalArrow;
        private Health _pendingTarget;
        private Vector3 _pendingPoint;
        private float _remainingLifetime;
        private float _defaultSpeed;
        private float _defaultDamage;
        private bool _isInitialized;
        private bool _hasImpacted;
        private bool _isEnemyBolt;
        private bool _precisionShot;
        private bool _isEmpoweredAstra;
        private bool _isSpecialSuryaArrow;
        private EffekseerHandle _trailHandle;
        private bool _hasTrail;

        private void StopTrail()
        {
            if (_hasTrail && EffekseerSystem.IsValid && _trailHandle.exists)
                _trailHandle.Stop();
            _hasTrail = false;
        }
        private TrailRenderer _trailRenderer;

        private void Awake()
        {
            _defaultSpeed = _speed;
            _defaultDamage = _damage;
            _rigidbodyComponent = GetComponent<Rigidbody>();
            if (_rigidbodyComponent != null)
            {
                _rigidbodyComponent.interpolation = RigidbodyInterpolation.Interpolate;
            }
            EnsureTrailRenderer();
        }

        private void OnEnable()
        {
            _remainingLifetime = _lifetime;
            _hasImpacted = false;

            if (_rigidbodyComponent == null) return;
            _rigidbodyComponent.interpolation = RigidbodyInterpolation.None;
            if (_rigidbodyComponent.isKinematic) return;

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

            if (_hasTrail && _trailHandle.exists)
            {
                _trailHandle.SetLocation(nextPos);
                _trailHandle.SetRotation(transform.rotation);
            }
        }

        private void OnDisable()
        {
            StopTrail();
        }

        public void SetPool(ProjectilePool projectilePoolComponent)
        {
            _projectilePoolComponent = projectilePoolComponent;
        }

        public void Initialize(
            Transform ownerTransform,
            float speedOverride = -1f,
            float damageOverride = -1f,
            bool isEnemyBolt = false,
            bool isEmpoweredAstra = false,
            bool isSpecialSuryaArrow = false)
        {
            ReleaseId = ++ReleaseCount;
            LaunchPosition = transform.position;
            _ownerTransform = ownerTransform;
            _isEnemyBolt = isEnemyBolt;
            _precisionShot = !isEnemyBolt && ownerTransform &&
                ownerTransform.TryGetComponent<PlayerCombat>(out _);
            _isEmpoweredAstra = isEmpoweredAstra;
            _isSpecialSuryaArrow = isSpecialSuryaArrow;

            _speed = speedOverride > 0f ? speedOverride : (_defaultSpeed > 0f ? _defaultSpeed : 35f);
            _damage = damageOverride > 0f ? damageOverride : (_defaultDamage > 0f ? _defaultDamage : 25f);

            if (!isEnemyBolt && ownerTransform && ownerTransform.TryGetComponent<PlayerCombat>(out _))
                _damage *= PunyaSkills.ArrowPower;
            _remainingLifetime = _lifetime;
            _hasImpacted = false;
            _isInitialized = true;

            if (_rigidbodyComponent != null)
            {
                // Disable interpolation while teleporting out of the pool so reused arrows never streak
                // visually from their previous impact point across the screen.
                _rigidbodyComponent.interpolation = RigidbodyInterpolation.None;
                _rigidbodyComponent.position = transform.position;
                _rigidbodyComponent.rotation = transform.rotation;
                Physics.SyncTransforms();
                _rigidbodyComponent.interpolation = RigidbodyInterpolation.Interpolate;
            }

            ConfigureVisualTrail(isEnemyBolt, isEmpoweredAstra, isSpecialSuryaArrow);

            StopTrail();
            _hasTrail = EffekseerEffectHelper.TryPlay(out _trailHandle,
                ArrowTrailEffectName,
                transform.position,
                transform.rotation,
                uniformScale: isSpecialSuryaArrow ? 2.15f : (isEmpoweredAstra ? 1.55f : (isEnemyBolt ? 1.35f : 1.0f)),
                tint: isEnemyBolt
                    ? new Color(1.0f, 0.30f, 0.08f, 1f)
                    : (isSpecialSuryaArrow
                        ? new Color(0.42f, 1.0f, 0.58f, 1f)
                        : (isEmpoweredAstra ? new Color(0.55f, 0.92f, 1.0f, 1f) : (Color?)null)));
        }

        public void ResetForPool()
        {
            StopTrail();
            _pendingTarget = null;
            _ownerTransform = null;
            _isInitialized = false;
            _hasImpacted = false;
            _isEnemyBolt = false;
            _isEmpoweredAstra = false;
            _isSpecialSuryaArrow = false;
            _remainingLifetime = _lifetime;
            if (_trailRenderer != null)
            {
                _trailRenderer.Clear();
                _trailRenderer.emitting = false;
            }

            if (_rigidbodyComponent == null) return;
            _rigidbodyComponent.interpolation = RigidbodyInterpolation.None;
            if (_rigidbodyComponent.isKinematic) return;

            _rigidbodyComponent.linearVelocity = Vector3.zero;
            _rigidbodyComponent.angularVelocity = Vector3.zero;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!_isInitialized || _hasImpacted) return;
            // The long arrow trigger can overlap before the flight path reaches the surface.
            if (_precisionShot || !IsValidImpactCollider(other)) return;

            HandleImpact(other, transform.position);
        }

        private bool TrySweepHit(Vector3 origin, Vector3 direction, float maxDistance, out Collider hitCollider, out Vector3 hitPoint)
        {
            RaycastHit[] hits = _precisionShot
                ? Physics.RaycastAll(origin, direction, maxDistance, ~0, QueryTriggerInteraction.Collide)
                : Physics.SphereCastAll(origin, 0.04f, direction, maxDistance, ~0, QueryTriggerInteraction.Collide);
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
            if (!CanHit(other, _ownerTransform)) return false;

            if (_isEnemyBolt && other.GetComponentInParent<IDamageable>() is IDamageable damageable)
            {
                // Enemy projectiles only strike non-enemy (player) damageables so allies don't friendly-fire.
                Component dmgComp = damageable as Component;
                if (dmgComp != null && !dmgComp.CompareTag("Player")) return false;
            }

            return true;
        }

        private void HandleImpact(Collider other, Vector3 impactPosition)
        {
            if (_hasImpacted) return;
            _hasImpacted = true;

            IDamageable damageable = other != null ? other.GetComponentInParent<IDamageable>() : null;
            if (_precisionShot && !_isSpecialSuryaArrow && damageable is Health direct)
                DirectAimHit?.Invoke(this, direct);
            if (!_isEnemyBolt && damageable is Health target && !target.IsDefeated &&
                !target.IsInvulnerable && target.CurrentHealth <= _damage && _ownerTransform != null &&
                _ownerTransform.TryGetComponent<PlayerCombat>(out _))
            {
                OnLethalArrow?.Invoke(this, target, impactPosition);
                if (_pendingTarget != null) return;
            }

            ResolveImpact(damageable, impactPosition, false);
        }

        public void HoldForFinisher(Health target, Vector3 point)
        {
            _pendingTarget = target;
            _pendingPoint = point;
            StopTrail();
            _trailRenderer.Clear();
            _rigidbodyComponent.interpolation = RigidbodyInterpolation.None;
        }

        public void FinishArrow()
        {
            Health target = _pendingTarget;
            _pendingTarget = null;
            transform.position = _pendingPoint;
            _rigidbodyComponent.interpolation = RigidbodyInterpolation.Interpolate;
            ResolveImpact(target, _pendingPoint, true);
        }

        private void ResolveImpact(IDamageable damageable, Vector3 impactPosition, bool cinematic)
        {
            if (!_isEnemyBolt && _ownerTransform && _ownerTransform.TryGetComponent<PlayerCombat>(out _) && damageable is Health victim)
                victim.TakeStrike(_damage, cinematic ? StrikeKind.Scripted : _isSpecialSuryaArrow ? StrikeKind.Solar :
                    _isEmpoweredAstra ? StrikeKind.Empowered : StrikeKind.Arrow);
            else damageable?.TakeDamage(_damage);

            if (_isSpecialSuryaArrow && !cinematic)
            {
                Vector3 strikeOrigin = _ownerTransform != null
                    ? _ownerTransform.position + Vector3.up * 1.48f
                    : impactPosition - transform.forward * 8f;
                DivineCombatVfxRuntime.Instance.SpawnSuryaArrowImpact(strikeOrigin, impactPosition, radius: 4.2f);
                ApplySuryaSplashDamage(damageable, impactPosition, radius: 3.8f, splashDamage: 26f);
                CombatHitVfxController.Instance.TriggerHitStop(0.095f, 0.06f);
                CombatHitVfxController.Instance.TriggerCombatCameraPunch(0.32f, -5.5f, 0.36f);
            }
            else if (_isEmpoweredAstra && !cinematic)
            {
                Vector3 strikeOrigin = _ownerTransform != null
                    ? _ownerTransform.position + Vector3.up * 1.45f
                    : impactPosition - transform.forward * 6f;
                DivineCombatVfxRuntime.Instance.SpawnLightningBeamStrike(
                    strikeOrigin,
                    impactPosition,
                    new Color(0.45f, 0.90f, 1.0f, 1f),
                    new Color(1.0f, 0.86f, 0.35f, 1f),
                    beamWidth: 0.24f,
                    duration: 0.32f,
                    withSkyBolt: true,
                    heavyExplosion: false);
            }
            else if (_isEnemyBolt)
            {
                DivineCombatVfxRuntime.Instance.SpawnInfernoBurst(impactPosition, radius: 2.5f);
            }

            RaiseProjectileImpacted(impactPosition);
            StopTrail();
            ReturnToPool();
        }

        private void ApplySuryaSplashDamage(IDamageable primaryTarget, Vector3 impactPosition, float radius, float splashDamage)
        {
            Health[] all = FindObjectsByType<Health>(FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
            {
                Health h = all[i];
                if (h == null || h == (primaryTarget as Health) || h.CompareTag("Player")) continue;
                if ((_ownerTransform && h.transform.IsChildOf(_ownerTransform)) || h.IsDefeated || h.IsInvulnerable) continue;
                if (Vector3.Distance(h.transform.position + Vector3.up * 1.0f, impactPosition) <= radius)
                {
                    h.TakeStrike(splashDamage, StrikeKind.Solar);
                }
            }
        }

        private void EnsureTrailRenderer()
        {
            _trailRenderer = GetComponent<TrailRenderer>();
            if (_trailRenderer == null)
            {
                _trailRenderer = gameObject.AddComponent<TrailRenderer>();
            }

            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                ?? Shader.Find("Particles/Standard Unlit")
                ?? Shader.Find("Sprites/Default");
            Material mat = new Material(shader);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 2f);
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            mat.renderQueue = 3150;
            _trailRenderer.sharedMaterial = mat;
            _trailRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _trailRenderer.receiveShadows = false;
            _trailRenderer.minVertexDistance = 0.08f;
            _trailRenderer.emitting = false;
        }

        private void ConfigureVisualTrail(bool isEnemyBolt, bool isEmpoweredAstra, bool isSpecialSuryaArrow)
        {
            if (_trailRenderer == null) EnsureTrailRenderer();
            _trailRenderer.Clear();
            _trailRenderer.emitting = true;
            _trailRenderer.time = isSpecialSuryaArrow ? 0.38f : (isEmpoweredAstra ? 0.28f : (isEnemyBolt ? 0.26f : 0.18f));
            _trailRenderer.startWidth = isSpecialSuryaArrow ? 0.42f : (isEmpoweredAstra ? 0.26f : (isEnemyBolt ? 0.28f : 0.11f));
            _trailRenderer.endWidth = 0.01f;

            if (isEnemyBolt)
            {
                _trailRenderer.startColor = new Color(1.0f, 0.68f, 0.22f, 0.95f);
                _trailRenderer.endColor = new Color(0.95f, 0.14f, 0.04f, 0f);
            }
            else if (isSpecialSuryaArrow)
            {
                _trailRenderer.startColor = new Color(0.60f, 1.0f, 0.68f, 1.0f);
                _trailRenderer.endColor = new Color(1.0f, 0.85f, 0.18f, 0f);
            }
            else if (isEmpoweredAstra)
            {
                _trailRenderer.startColor = new Color(0.85f, 0.98f, 1.0f, 1.0f);
                _trailRenderer.endColor = new Color(0.28f, 0.72f, 1.0f, 0f);
            }
            else
            {
                _trailRenderer.startColor = new Color(1.0f, 0.92f, 0.45f, 0.88f);
                _trailRenderer.endColor = new Color(0.45f, 0.88f, 1.0f, 0f);
            }
        }

        internal static bool CanHit(Collider other, Transform owner)
        {
            if (!other || (owner && other.transform.IsChildOf(owner))) return false;
            return !other.isTrigger || other.GetComponentInParent<IDamageable>() != null;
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