using UnityEngine;
using UnityEngine.Events;

namespace Source.Combat
{
    public enum DefeatBehaviour
    {
        None,
        DeactivateGameObject
    }

    public class Health : MonoBehaviour, IDamageable
    {
        public static event UnityAction<Health, float, float> OnHealthChanged;
        public static event UnityAction<Health, float> OnDamageReceived;
        public static event UnityAction<Health> OnDefeated;

        public static void RaiseHealthChanged(Health healthComponent, float currentHealth, float maximumHealth)
        {
            OnHealthChanged?.Invoke(healthComponent, currentHealth, maximumHealth);
        }

        public static void RaiseDamageReceived(Health healthComponent, float damage)
        {
            OnDamageReceived?.Invoke(healthComponent, damage);
        }

        public static void RaiseDefeated(Health healthComponent)
        {
            OnDefeated?.Invoke(healthComponent);
        }

        [Header("Health")]
        [SerializeField] private float _maximumHealth = 100f;
        [SerializeField] private DefeatBehaviour _defeatBehaviour = DefeatBehaviour.None;

        public float CurrentHealth { get; private set; }
        public float MaximumHealth => _maximumHealth;
        public bool IsDefeated { get; private set; }
        public bool IsInvulnerable { get; set; }
        public bool IsInitialized { get; private set; }

        private void Awake()
        {
            RestoreFullHealth();
            IsInitialized = true;
        }

        private void OnEnable()
        {
            if (IsDefeated)
            {
                RestoreFullHealth();
            }
        }

        // A local encounter may own a retry without invoking global chapter defeat.
        public System.Func<bool> TryCheckpointRetry { get; set; }

        internal StrikeKind IncomingStrike { get; private set; }

        internal void TakeStrike(float damage, StrikeKind kind)
        {
            var previous = IncomingStrike;
            IncomingStrike = kind;
            try { TakeDamage(damage); }
            finally { IncomingStrike = previous; }
        }

        public void TakeDamage(float damage)
        {
            if (IsDefeated || IsInvulnerable) return;
            if (damage <= 0f) return;
            if (TryGetComponent<PlayerCombat>(out var player) && player.IsGuarding)
            {
                player.BlockHit();
                return;
            }

            if (player) damage *= PunyaSkills.Incoming;
            if (damage >= CurrentHealth && TryCheckpointRetry?.Invoke() == true) return;
            CurrentHealth = Mathf.Max(CurrentHealth - damage, 0f);
            RaiseDamageReceived(this, damage);
            RaiseHealthChanged(this, CurrentHealth, MaximumHealth);

            if (CurrentHealth > 0f) return;

            Defeat();
        }

        public float Heal(float amount)
        {
            if (amount <= 0 || IsDefeated || CurrentHealth <= 0 || CurrentHealth >= MaximumHealth) return 0;
            float gain = Mathf.Min(amount, MaximumHealth - CurrentHealth);
            CurrentHealth += gain;
            RaiseHealthChanged(this, CurrentHealth, MaximumHealth);
            return gain;
        }

        public void InitializeSpawnHealth(float maximum)
        {
            _maximumHealth = Mathf.Max(1, maximum);
            RestoreFullHealth();
        }

        public void RestoreFullHealth()
        {
            IsDefeated = false;
            CurrentHealth = MaximumHealth;
            RaiseHealthChanged(this, CurrentHealth, MaximumHealth);
        }

        private void Defeat()
        {
            IsDefeated = true;
            RaiseDefeated(this);

            if (_defeatBehaviour != DefeatBehaviour.DeactivateGameObject) return;

            gameObject.SetActive(false);
        }
    }
}
