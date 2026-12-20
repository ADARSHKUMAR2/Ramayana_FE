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
            Vector3 strikePos = transform.position + Vector3.up * 1.4f + transform.forward * 0.7f;
            DivineCombatVfxRuntime.Instance.SpawnPerilDangerGlint(
                transform.position + Vector3.up * 2.15f,
                glyphText: null,
                duration: 0.36f);
            DivineCombatVfxRuntime.Instance.SpawnVolumetricFlameArc(
                strikePos,
                transform.rotation,
                new Color(1.0f, 0.88f, 0.36f, 1f),
                new Color(1.0f, 0.20f, 0.12f, 1f),
                radius: 3.1f,
                duration: 0.30f,
                puffCount: 9);
            DivineCombatVfxRuntime.Instance.SpawnDirectionalSparkShower(
                strikePos + transform.forward * 1.2f,
                transform.forward + Vector3.up * 0.25f,
                Color.white,
                new Color(1.0f, 0.36f, 0.12f, 1f),
                count: 24,
                speed: 13.5f,
                duration: 0.42f);
        }

        public void PlayMagicAttack()
        {
            if (_animator != null) _animator.SetTrigger(AttackMagicHash);
            Vector3 origin = transform.position + Vector3.up * 1.6f;
            GameObject player = GameObject.FindWithTag("Player");
            Vector3 target = player != null ? player.transform.position + Vector3.up * 1.1f : origin + transform.forward * 10f;

            DivineCombatVfxRuntime.Instance.SpawnSkyMoodShift(
                new Color(0.28f, 0.05f, 0.12f, 1f),
                0.015f,
                holdSeconds: 0.65f,
                blendOutSeconds: 0.85f);
            DivineCombatVfxRuntime.Instance.SpawnPerilDangerGlint(
                origin + Vector3.up * 0.75f,
                glyphText: "संकट",
                duration: 0.56f);
            DivineCombatVfxRuntime.Instance.SpawnMandalaPulse(transform.position, new Color(0.95f, 0.22f, 0.85f, 1f), 3.9f, 0.62f);
            DivineCombatVfxRuntime.Instance.SpawnBlueLightningCleave(
                origin,
                target,
                radius: 3.6f,
                coreOverride: new Color(0.98f, 0.26f, 0.78f, 1f));
            DivineCombatVfxRuntime.Instance.SpawnHeavyGroundSlam(
                new Vector3(target.x, Mathf.Max(0.02f, target.y - 1.0f), target.z),
                radius: 3.6f,
                flameTint: new Color(0.95f, 0.22f, 0.65f, 1f),
                withDebris: true);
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
