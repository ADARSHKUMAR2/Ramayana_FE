using UnityEngine;
using Source.Combat;

namespace Source.Enemies
{
    /// <summary>
    /// Controls Ravana's Animator states including locomotion, sword/magic attacks,
    /// hit/defeat reactions, and smooth switching between 1-face and 10-face Dashanan forms.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public class RavanaAnimationDriver : MonoBehaviour
    {
        private static readonly int MoveSpeedHash = Animator.StringToHash("MoveSpeed");
        private static readonly int IsTenHeadsHash = Animator.StringToHash("IsTenHeads");
        private static readonly int AttackSwordHash = Animator.StringToHash("AttackSword");
        private static readonly int AttackMagicHash = Animator.StringToHash("AttackMagic");
        private static readonly int HitHash = Animator.StringToHash("Hit");
        private static readonly int DieHash = Animator.StringToHash("Die");

        [SerializeField] private Animator _animator;
        [SerializeField] private Health _health;

        public bool IsTenHeads { get; private set; }

        private void Awake()
        {
            if (_animator == null) _animator = GetComponent<Animator>();
            if (_health == null) _health = GetComponent<Health>();
        }

        private void OnEnable()
        {
            Health.OnDamageReceived += HandleDamage;
            Health.OnDefeated += HandleDefeated;
        }

        private void OnDisable()
        {
            Health.OnDamageReceived -= HandleDamage;
            Health.OnDefeated -= HandleDefeated;
        }

        public void SetMoveSpeed(float normalizedSpeed)
        {
            if (_animator == null) return;
            _animator.SetFloat(MoveSpeedHash, Mathf.Clamp01(normalizedSpeed));
        }

        public void SetTenHeadsMode(bool tenHeads)
        {
            if (_animator == null || IsTenHeads == tenHeads) return;
            IsTenHeads = tenHeads;
            _animator.SetBool(IsTenHeadsHash, tenHeads);
        }

        public void ToggleHeadsForm()
        {
            SetTenHeadsMode(!IsTenHeads);
        }

        public void PlaySwordAttack()
        {
            if (_animator != null) _animator.SetTrigger(AttackSwordHash);
            DivineCombatVfxRuntime.Instance.SpawnSlashArc(
                transform.position + Vector3.up * 1.4f + transform.forward * 0.6f,
                transform.rotation,
                new Color(1.0f, 0.25f, 0.14f, 1f),
                radius: 2.8f,
                duration: 0.26f);
        }

        public void PlayMagicAttack()
        {
            if (_animator != null) _animator.SetTrigger(AttackMagicHash);
            Vector3 origin = transform.position + Vector3.up * 1.6f;
            GameObject player = GameObject.FindWithTag("Player");
            Vector3 target = player != null ? player.transform.position + Vector3.up * 1.1f : origin + transform.forward * 10f;

            DivineCombatVfxRuntime.Instance.SpawnMandalaPulse(transform.position, new Color(0.95f, 0.22f, 0.85f, 1f), 3.4f, 0.55f);
            DivineCombatVfxRuntime.Instance.SpawnLightningBeamStrike(
                origin,
                target,
                new Color(0.95f, 0.24f, 0.82f, 1f),
                new Color(1.0f, 0.65f, 0.18f, 1f),
                beamWidth: 0.30f,
                duration: 0.38f,
                withSkyBolt: true,
                heavyExplosion: true);
        }

        private void HandleDamage(Health target, float damage)
        {
            if (_health == null || target != _health || target.IsDefeated) return;
            if (_animator != null) _animator.SetTrigger(HitHash);
        }

        private void HandleDefeated(Health target)
        {
            if (_health == null || target != _health) return;
            if (_animator != null) _animator.SetTrigger(DieHash);
        }
    }
}
