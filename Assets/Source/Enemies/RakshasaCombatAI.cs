using UnityEngine;
using Source.Combat;
using Source.Interaction;
using Source.Quests;

namespace Source.Enemies
{
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(Health))]
    public class RakshasaCombatAI : MonoBehaviour
    {
        [Header("Combat & Movement")]
        [SerializeField] private float _aggroRadius = 18f;
        [SerializeField] private float _attackRange = 2.4f;
        [SerializeField] private float _hitReach = 3.1f;
        [SerializeField] private float _chaseSpeed = 4.2f;
        [SerializeField] private float _turnSpeed = 8.0f;
        [SerializeField] private float _attackDamage = 12f;
        [SerializeField] private float _attackCooldown = 1.65f;
        [SerializeField] private float _strikeDelay = 0.42f;
        [SerializeField] private float _gravity = -18f;

        [Header("Quest Gating")]
        [SerializeField] private bool _waitForObjectiveActivation = true;
        [SerializeField] private QuestObjectiveId _requiredObjectiveId = QuestObjectiveId.DefeatForestHostile;

        private CharacterController _controller;
        private Health _health;
        private EnemyAnimationDriver _animDriver;
        private QuestManager _questManager;
        private Transform _playerTransform;
        private Health _playerHealth;

        private bool _isAggroed;
        private bool _isDefeated;
        private bool _pendingStrike;
        private float _nextAttackTime;
        private float _strikeTime;
        private float _verticalVelocity;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _health = GetComponent<Health>();
            _animDriver = GetComponent<EnemyAnimationDriver>();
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

        private void Update()
        {
            if (_isDefeated) return;

            bool combatUnlocked = IsCombatUnlocked();
            if (_health != null)
            {
                _health.IsInvulnerable = !combatUnlocked;
            }

            if (!combatUnlocked)
            {
                _isAggroed = false;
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
                float hitDist = Vector3.Distance(transform.position, _playerTransform.position);
                if (hitDist <= _hitReach && _playerHealth != null && !_playerHealth.IsDefeated)
                {
                    _playerHealth.TakeDamage(_attackDamage);
                }
            }

            Vector3 toPlayer = _playerTransform.position - transform.position;
            toPlayer.y = 0f;
            float dist = toPlayer.magnitude;

            if (!_isAggroed && dist <= _aggroRadius)
            {
                _isAggroed = true;
            }

            ApplyGravity();

            if (!_isAggroed)
            {
                _animDriver?.SetMoveSpeed(0f);
                return;
            }

            if (dist > 0.05f)
            {
                Quaternion targetRot = Quaternion.LookRotation(toPlayer.normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, _turnSpeed * Time.deltaTime);
            }

            if (dist > _attackRange)
            {
                Vector3 move = toPlayer.normalized * _chaseSpeed;
                move.y = _verticalVelocity;
                _controller.Move(move * Time.deltaTime);
                _animDriver?.SetMoveSpeed(1f);
            }
            else
            {
                _controller.Move(new Vector3(0f, _verticalVelocity, 0f) * Time.deltaTime);
                _animDriver?.SetMoveSpeed(0f);

                if (Time.time >= _nextAttackTime)
                {
                    _nextAttackTime = Time.time + _attackCooldown;
                    _strikeTime = Time.time + _strikeDelay;
                    _pendingStrike = true;
                    _animDriver?.PlayAttack();
                }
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
        }

        private void OnAnyDefeated(Health defeatedHealth)
        {
            if (defeatedHealth != _health || _isDefeated) return;
            _isDefeated = true;
            _pendingStrike = false;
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
