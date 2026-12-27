using Source.Audio;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using Source.Combat;
using Source.Interaction;
using Source.Quests;

namespace Source.Enemies
{
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(Health))]
    public partial class RakshasaCombatAI : MonoBehaviour, IStormTarget, IRecoveryEnemy
    {
        public static event UnityAction<RakshasaCombatAI, Transform> OnRakshasaChargeStarted;
        public static event UnityAction<RakshasaCombatAI, Transform> OnRakshasaBoltFired;

        [Header("Combat & Movement")]
        [SerializeField] private float _aggroRadius = 18f;
        [SerializeField] private float _attackRange = 2.6f;
        [SerializeField] private float _hitReach = 3.3f;
        [SerializeField] private float _chaseSpeed = 4.4f;
        [SerializeField] private float _turnSpeed = 9.0f;
        [SerializeField] private float _attackDamage = 12f;
        [SerializeField] private float _attackCooldown = 1.65f;
        [SerializeField] private float _strikeDelay = 0.42f;
        [SerializeField] private float _gravity = -18f;

        [Header("Special Evil Attacks")]
        [SerializeField] private float _rangedBoltCooldown = 4.2f;
        [SerializeField] private float _rangedBoltDamage = 10f;
        [SerializeField] private float _leapSlamDamage = 16f;
        [SerializeField] private float _leapSlamRadius = 3.6f;

        [Header("Quest Gating")]
        [SerializeField] private bool _waitForObjectiveActivation = true;
        [SerializeField] private QuestObjectiveId _requiredObjectiveId = QuestObjectiveId.DefeatForestHostile;

        private CharacterController _controller;
        private Health _health;
        private EnemyAnimationDriver _animDriver;
        private RakshasaCombatSpectacle _spectacle;
        private QuestManager _questManager;
        private Transform _playerTransform;
        private Health _playerHealth;

        private bool _isAggroed;
        private bool _isChasing;
        private bool _isDefeated;
        private bool _pendingStrike;
        private bool _isLeapSlamming;
        private bool _isCastingBolt;
        private int _meleeAttackCounter;
        private float _nextAttackTime;
        private float _nextRangedBoltTime;
        private float _strikeTime;
        private float _verticalVelocity;
        private Vector3 _lungeVelocity;
        private Vector3 _knockbackVelocity;
        private float _knockbackUntil;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _health = GetComponent<Health>();
            _animDriver = GetComponent<EnemyAnimationDriver>();
            _spectacle = GetComponent<RakshasaCombatSpectacle>() ?? gameObject.AddComponent<RakshasaCombatSpectacle>();
            _questManager = FindAnyObjectByType<QuestManager>();
            ResolvePlayer();
        }

        private void OnEnable()
        {
            Health.OnDamageReceived += OnAnyDamageReceived;
            Health.OnDefeated += OnAnyDefeated;
        }

        private void OnDisable()
        {
            Health.OnDamageReceived -= OnAnyDamageReceived;
            Health.OnDefeated -= OnAnyDefeated;
        }

        public void Stagger(float seconds)
        {
            _pendingStrike = false;
            _lungeVelocity = Vector3.zero;
            _knockbackUntil = Time.time + seconds;
            _nextAttackTime = Mathf.Max(_nextAttackTime, _knockbackUntil + .35f);
            _knockbackVelocity = -transform.forward * 6;
            _animDriver?.SetMoveSpeed(0);
        }

        private void Update()
        {
            if (_isDefeated) return;

            bool combatUnlocked = IsCombatUnlocked();
            if (_health != null)
            {
                _health.IsInvulnerable = !combatUnlocked || _hidden;
            }

            if (!combatUnlocked)
            {
                _isAggroed = false;
                _isChasing = false;
                _pendingStrike = false;
                ApplyGravity();
                _controller.Move(new Vector3(0f, _verticalVelocity, 0f) * Time.deltaTime);
                _animDriver?.SetMoveSpeed(0f);
                return;
            }

            if (_playerTransform == null)
            {
                ResolvePlayer();
                if (_playerTransform == null) return;
            }

            if (_pendingStrike && Time.time >= _strikeTime)
            {
                _pendingStrike = false;
                ExecuteMeleeCleaveImpact();
            }

            if (Time.time < _knockbackUntil)
            {
                ApplyGravity();
                Vector3 recoil = _knockbackVelocity;
                recoil.y = _verticalVelocity;
                _controller.Move(recoil * Time.deltaTime);
                _knockbackVelocity = Vector3.Lerp(_knockbackVelocity, Vector3.zero, Time.deltaTime * 12f);
                _animDriver?.SetMoveSpeed(0f);
                return;
            }

            if (_lungeVelocity.sqrMagnitude > 0.01f)
            {
                // Stop the lunge before it carries the enemy past the target.
                Vector3 remaining = _playerTransform.position - transform.position;
                remaining.y = 0f;
                if (Vector3.Dot(_lungeVelocity, remaining) > 0f)
                    _controller.Move(Vector3.ClampMagnitude(_lungeVelocity * Time.deltaTime, remaining.magnitude));
                else
                    _lungeVelocity = Vector3.zero;
                _lungeVelocity = Vector3.Lerp(_lungeVelocity, Vector3.zero, Time.deltaTime * 8.5f);
            }

            Vector3 toPlayer = _playerTransform.position - transform.position;
            toPlayer.y = 0f;
            float dist = toPlayer.magnitude;

            if (!_isAggroed && dist <= _aggroRadius)
            {
                _isAggroed = true;
                _nextRangedBoltTime = _role == RaiderRole.None ? Time.time + 1.4f : float.PositiveInfinity;
                if (dist > _attackRange && (_role == RaiderRole.None || _introduceWave))
                {
                    OnRakshasaChargeStarted?.Invoke(this, _playerTransform);
                }
            }

            ApplyGravity();

            if (!_isAggroed)
            {
                _animDriver?.SetMoveSpeed(0f);
                return;
            }

            GameAudioManager.Instance?.ReportCombat();
            if (dist > 0.05f)
            {
                Quaternion targetRot = Quaternion.LookRotation(toPlayer.normalized, Vector3.up);
                // The chase moves directly toward Rama. Match the facing to that
                // direction so a running pose never travels sideways or backward.
                transform.rotation = dist > _attackRange
                    ? targetRot
                    : Quaternion.Slerp(transform.rotation, targetRot, _turnSpeed * Time.deltaTime);
            }

            if (_role != RaiderRole.None && UseRaiderPower(dist)) return;

            if (_isLeapSlamming || _isCastingBolt)
            {
                _controller.Move(new Vector3(0f, _verticalVelocity, 0f) * Time.deltaTime);
                _animDriver?.SetMoveSpeed(0f);
                return;
            }

            // Separate stopping and restarting distances to avoid alternating
            // between running and standing at the edge of the stopping radius.
            if (dist <= _attackRange) _isChasing = false;
            else if (dist > _attackRange + 0.35f) _isChasing = true;

            if (_isChasing)
            {
                _lungeVelocity = Vector3.zero;
                if (dist >= 6.2f && dist <= 16.5f && Time.time >= _nextRangedBoltTime && Time.time >= _nextAttackTime)
                {
                    StartCoroutine(ExecuteRangedAgniBoltRoutine());
                    return;
                }

                float stepSpeed = Mathf.Min(_chaseSpeed,
                    Mathf.Max(0f, dist - _attackRange + 0.01f) / Mathf.Max(Time.deltaTime, 0.001f));
                Vector3 move = toPlayer.normalized * stepSpeed;
                move.y = _verticalVelocity;
                _controller.Move(move * Time.deltaTime);
                _animDriver?.SetMoveSpeed(1f);
            }
            else
            {
                _controller.Move(new Vector3(0f, _verticalVelocity, 0f) * Time.deltaTime);
                _animDriver?.SetMoveSpeed(0f);

                if (dist <= _attackRange && Time.time >= _nextAttackTime)
                {
                    _meleeAttackCounter++;
                    if (_meleeAttackCounter % 3 == 0)
                    {
                        StartCoroutine(ExecuteLeapInfernoSlamRoutine());
                    }
                    else
                    {
                        _nextAttackTime = Time.time + _attackCooldown;
                        _strikeTime = Time.time + _strikeDelay;
                        _pendingStrike = true;
                        _lungeVelocity = toPlayer.normalized * 6.4f;
                        _spectacle?.PlayPose(RakshasaCombatPose.Windup, _strikeDelay);
                        _animDriver?.PlayAttack();
                    }
                }
            }
        }

        private void ExecuteMeleeCleaveImpact()
        {
            Vector3 forward = transform.forward;
            Vector3 strikeCenter = transform.position + Vector3.up * 1.2f + forward * 0.45f;
            Quaternion strikeRot = Quaternion.LookRotation(forward, Vector3.up);

            GameAudioManager.Instance?.PlayEffect(CombatSfx.SwordSlash, .38f);
            _spectacle?.PlayPose(RakshasaCombatPose.SlashFollowThrough, 0.28f);
            DivineCombatVfxRuntime.Instance.SpawnVolumetricFlameArc(
                strikeCenter,
                strikeRot,
                new Color(1.0f, 0.86f, 0.36f, 1f),
                new Color(1.0f, 0.26f, 0.08f, 1f),
                radius: 2.55f,
                duration: 0.28f,
                puffCount: 7);
            DivineCombatVfxRuntime.Instance.SpawnDirectionalSparkShower(
                strikeCenter + forward * 1.1f,
                forward + Vector3.up * 0.3f,
                new Color(1.0f, 0.92f, 0.55f, 1f),
                new Color(1.0f, 0.30f, 0.08f, 1f),
                count: 16,
                speed: 11f,
                duration: 0.34f);

            float hitDist = Vector3.Distance(transform.position, _playerTransform.position);
            if (hitDist <= _hitReach && _playerHealth != null && !_playerHealth.IsDefeated)
            {
                _playerHealth.TakeDamage(_attackDamage);
            }
        }

        private IEnumerator ExecuteLeapInfernoSlamRoutine()
        {
            _isLeapSlamming = true;
            _nextAttackTime = Time.time + _attackCooldown + 0.55f;

            _spectacle?.PlayPose(RakshasaCombatPose.LeapApex, 0.52f);
            _animDriver?.PlayAttack();
            _verticalVelocity = 7.4f;
            DivineCombatVfxRuntime.Instance.SpawnGroundDustRing(transform.position, maxRadius: 2.8f, duration: 0.38f);
            DivineCombatVfxRuntime.Instance.SpawnPerilDangerGlint(
                transform.position + Vector3.up * 2.2f,
                glyphText: "संकट",
                duration: 0.52f);

            Vector3 targetDir = _playerTransform != null
                ? (_playerTransform.position - transform.position)
                : transform.forward;
            targetDir.y = 0f;
            if (targetDir.sqrMagnitude > 0.01f) targetDir.Normalize();
            _lungeVelocity = targetDir * 7.2f;

            yield return new WaitForSeconds(0.52f);

            _isLeapSlamming = false;
            if (_isDefeated) yield break;

            Vector3 slamCenter = transform.position;
            GameAudioManager.Instance?.PlayEffect(CombatSfx.FireBurst, .62f);
            _spectacle?.PlayPose(RakshasaCombatPose.InfernoSlam, 0.32f);
            DivineCombatVfxRuntime.Instance.SpawnHeavyGroundSlam(
                slamCenter,
                radius: _leapSlamRadius,
                flameTint: new Color(1.0f, 0.34f, 0.08f, 1f),
                withDebris: true);
            CombatHitVfxController.Instance.TriggerCombatCameraPunch(0.32f, 5.4f, 0.34f);

            if (_playerTransform != null && _playerHealth != null && !_playerHealth.IsDefeated)
            {
                float dist = Vector3.Distance(_playerTransform.position, slamCenter);
                bool playerDodgedHigh = _playerTransform.position.y - slamCenter.y > 1.35f;
                if (dist <= _leapSlamRadius && !playerDodgedHigh)
                {
                    _playerHealth.TakeDamage(_leapSlamDamage);
                }
            }
        }

        private IEnumerator ExecuteRangedAgniBoltRoutine()
        {
            _isCastingBolt = true;
            _nextRangedBoltTime = Time.time + _rangedBoltCooldown;
            _nextAttackTime = Time.time + 1.15f;

            GameAudioManager.Instance?.PlayEffect(CombatSfx.ShadowBolt, .52f);
            _spectacle?.PlayPose(RakshasaCombatPose.CastBolt, 0.42f);
            _animDriver?.PlayAttack();

            yield return new WaitForSeconds(0.36f);

            _isCastingBolt = false;
            if (_isDefeated || _playerTransform == null) yield break;

            Vector3 spawnPos = transform.position + Vector3.up * 1.45f + transform.forward * 0.75f;
            Vector3 targetPos = _playerTransform.position + Vector3.up * 1.10f;
            Vector3 dir = (targetPos - spawnPos).normalized;

            SpawnDemonFireBolt(spawnPos, dir, targetPos);
        }

        private static Material _boltCore, _boltTrail;

        private void SpawnDemonFireBolt(Vector3 spawnPos, Vector3 dir, Vector3 targetPos)
        {
            DivineCombatVfxRuntime.Instance.SpawnLightningBeamStrike(
                spawnPos,
                spawnPos + dir * 2.1f,
                new Color(1.0f, 0.42f, 0.12f, 1f),
                new Color(1.0f, 0.78f, 0.25f, 1f),
                beamWidth: 0.16f,
                duration: 0.18f,
                withSkyBolt: false,
                heavyExplosion: false);

            GameObject bolt = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bolt.name = "DemonAgniBolt";
            bolt.transform.position = spawnPos;
            bolt.transform.localScale = Vector3.one * 0.42f;

            Collider col = bolt.GetComponent<Collider>();
            if (col != null) Destroy(col);

            // Give the bolt an independent lifetime if its caster is removed on replay.
            Destroy(bolt, 1.5f);
            Renderer rend = bolt.GetComponent<Renderer>();
            if (rend != null)
            {
                if (!_boltCore)
                {
                    var shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
                    _boltCore = new Material(shader) { color = new Color(1f, .68f, .21f) };
                }
                rend.sharedMaterial = _boltCore;
                rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            TrailRenderer tr = bolt.AddComponent<TrailRenderer>();
            tr.time = 0.34f;
            tr.startWidth = 0.72f;
            tr.endWidth = 0.04f;
            tr.startColor = new Color(1.0f, 0.78f, 0.24f, 1f);
            tr.endColor = new Color(0.95f, 0.14f, 0.02f, 0f);
            if (!_boltTrail)
            {
                Shader trailShader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
                _boltTrail = new Material(trailShader);
                _boltTrail.SetOverrideTag("RenderType", "Transparent");
                _boltTrail.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                if (_boltTrail.HasProperty("_Surface")) _boltTrail.SetFloat("_Surface", 1f);
                if (_boltTrail.HasProperty("_Blend")) _boltTrail.SetFloat("_Blend", 2f);
                if (_boltTrail.HasProperty("_ZWrite")) _boltTrail.SetFloat("_ZWrite", 0f);
                _boltTrail.renderQueue = 3150;
            }
            tr.sharedMaterial = _boltTrail;

            Light boltLight = bolt.AddComponent<Light>();
            boltLight.type = LightType.Point;
            boltLight.color = new Color(1.0f, 0.48f, 0.12f, 1f);
            boltLight.intensity = 4.5f;
            boltLight.range = 6f;
            boltLight.shadows = LightShadows.None;

            StartCoroutine(MoveDemonBoltRoutine(bolt, dir, speed: 18f, maxLife: 1.4f));
            // Keep the camera on the player while a wave is firing from several directions.
            if (_role == RaiderRole.None) OnRakshasaBoltFired?.Invoke(this, bolt.transform);
        }

        private IEnumerator MoveDemonBoltRoutine(GameObject bolt, Vector3 dir, float speed, float maxLife)
        {
            float elapsed = 0f;
            float puffTimer = 0f;
            while (elapsed < maxLife && bolt != null)
            {
                float dt = Time.deltaTime;
                elapsed += dt;
                puffTimer -= dt;
                bolt.transform.position += dir * (speed * dt);

                if (puffTimer <= 0f)
                {
                    puffTimer = 0.038f;
                    DivineCombatVfxRuntime.Instance.SpawnBillowingFirePuff(
                        bolt.transform.position + Random.insideUnitSphere * 0.16f,
                        -dir * 1.4f + Vector3.up * Random.Range(0.5f, 1.5f),
                        Random.value > 0.4f ? new Color(1.0f, 0.56f, 0.12f, 0.92f) : new Color(1.0f, 0.24f, 0.06f, 0.85f),
                        startScale: 0.48f,
                        endScale: 1.45f,
                        duration: 0.34f,
                        additive: true);
                }

                if (_playerTransform != null && _playerHealth != null && !_playerHealth.IsDefeated)
                {
                    Vector3 playerCenter = _playerTransform.position + Vector3.up * 1.05f;
                    if (Vector3.Distance(bolt.transform.position, playerCenter) <= 1.15f)
                    {
                        DivineCombatVfxRuntime.Instance.SpawnInfernoBurst(bolt.transform.position, 2.4f);
                        _playerHealth.TakeDamage(_rangedBoltDamage);
                        Destroy(bolt);
                        yield break;
                    }
                }

                yield return null;
            }

            if (bolt != null)
            {
                DivineCombatVfxRuntime.Instance.SpawnInfernoBurst(bolt.transform.position, 1.8f);
                Destroy(bolt);
            }
        }

        private void ApplyGravity()
        {
            if (_controller.isGrounded && _verticalVelocity < 0f)
            {
                _verticalVelocity = -2f;
            }
            else
            {
                _verticalVelocity += _gravity * Time.deltaTime;
            }
        }

        private bool IsCombatUnlocked()
        {
            if (!_waitForObjectiveActivation) return true;
            if (_questManager == null)
            {
                _questManager = FindAnyObjectByType<QuestManager>();
            }

            if (_questManager == null) return true;
            return _questManager.IsObjectiveCurrentlyActive(_requiredObjectiveId);
        }

        private void OnAnyDamageReceived(Health damagedHealth, float damage)
        {
            if (_isDefeated || damagedHealth != _health || !IsCombatUnlocked()) return;
            _isAggroed = true;

            if (_playerTransform != null && !_isLeapSlamming)
            {
                Vector3 pushDir = transform.position - _playerTransform.position;
                pushDir.y = 0f;
                if (pushDir.sqrMagnitude > 0.001f)
                {
                    _lungeVelocity = Vector3.zero;
                    _knockbackVelocity = pushDir.normalized * (damage >= 35f ? 5.2f : 2.8f);
                    _knockbackUntil = Time.time + 0.18f;
                }
            }
        }

        private void OnAnyDefeated(Health defeatedHealth)
        {
            if (defeatedHealth != _health || _isDefeated) return;
            _isDefeated = true;
            if (_role != RaiderRole.None)
            {
                Reveal();
                Destroy(gameObject, 3f);
            }
            _pendingStrike = false;
            _isLeapSlamming = false;
            _isCastingBolt = false;
            if (_controller != null) _controller.enabled = false;
        }

        private void ResolvePlayer()
        {
            GameObject player = GameObject.FindWithTag("Player");
            if (player == null) return;
            _playerTransform = player.transform;
            _playerHealth = player.GetComponent<Health>();
        }
    }
}
