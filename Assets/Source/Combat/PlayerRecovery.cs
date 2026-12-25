using UnityEngine;
using UnityEngine.InputSystem;

namespace Source.Combat
{
    public interface IRecoveryEnemy
    {
        void Stagger(float seconds);
    }

    public partial class PlayerCombat
    {
        [Header("Recovery")]
        [SerializeField, Min(1)] private float _herbCooldown = 45;
        [SerializeField, Min(.5f)] private float _herbDuration = 3;
        [SerializeField, Min(1)] private int _herbAmount = 35;
        [SerializeField, Min(0)] private float _perfectWindow = .4f;
        [SerializeField, Min(0)] private float _guardHeal = 8;
        private float _guardStarted, _herbStart, _herbReady, _prayerUntil;
        private bool _perfectAwarded;
        public int PerfectGuardCount { get; private set; }
        private int _delivered;
        private GameObject _vines;
        public static readonly Color Jade = new Color(.2f,1,.53f);
        public static readonly Color Amber = new Color(1,.72f,.18f);
        public event System.Action RecoveryChime;
        public float HerbDuration => _herbDuration;
        public float HerbCooldown => _herbCooldown;
        public float HerbRemaining => Mathf.Max(0, _herbReady - Time.time);
        public bool Healing { get; private set; }
        public bool Praying => Time.time < _prayerUntil;
        public float ChannelRemaining => Healing ? Mathf.Max(0, _herbStart + HerbDuration - Time.time) : 0;
        public bool Wounded => isActiveAndEnabled && _playerHealth && !_playerHealth.IsDefeated &&
            _playerHealth.CurrentHealth < _playerHealth.MaximumHealth && Time.timeScale > 0;
        public bool CanHeal => Wounded && !Healing && !Praying && !IsGuarding && !IsDrawingSpecialArrow &&
            !DrawingSky && !IsExecutingAstra && HerbRemaining <= 0;

        public void TrySanjeevani()
        {
            if (!CanHeal) return;
            _herbStart = Time.time;
            _herbReady = Time.time + HerbCooldown;
            Healing = true;
            _delivered = 0;
            _vines = new GameObject("Sanjeevani • Life spiral");
            _vines.transform.SetParent(transform, false);
            var fx = DivineCombatVfxRuntime.Instance;
            fx.SpawnMandalaPulse(transform.position, Jade, 3.3f, .65f, transform);
            for (int i = 0; i < 3; i++)
            {
                var strand = new GameObject("Leaflight");
                strand.transform.SetParent(_vines.transform, false);
                var line = fx.CreateGlowingBeamLine(strand, .044f, i == 0 ? Amber : Jade, new Color(.5f,1,.8f,0));
                line.useWorldSpace = false;
                line.positionCount = 42;
                for (int j = 0; j < 42; j++)
                {
                    float t = j/41f, a = t*7 + i*2.094f;
                    line.SetPosition(j, new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (.75f-.4f*t) + Vector3.up * (2.3f*t));
                }
            }
            RecoveryChime?.Invoke();
        }

        private void TickRecovery()
        {
            if (Keyboard.current?.hKey.wasPressedThisFrame == true) TrySanjeevani();
            if (!Healing) return;
            float t = Mathf.Clamp01((Time.time - _herbStart) / HerbDuration);
            _vines.transform.localRotation = Quaternion.Euler(0, -600*t, 0);
            _vines.transform.localScale = Vector3.one * Mathf.SmoothStep(0,1,Mathf.Min(t,1-t)*8);
            int due = Mathf.FloorToInt(t*7) * _herbAmount / 7;
            if (due > _delivered)
            {
                _playerHealth.Heal(due - _delivered);
                _delivered = due;
                DivineCombatVfxRuntime.Instance.SpawnDirectionalSparkShower(transform.position + Vector3.up*.45f,
                    Vector3.up, Jade, Amber, 6, 3, .5f);
            }
            if (t >= 1 || _playerHealth.CurrentHealth >= _playerHealth.MaximumHealth) EndChannel();
        }

        private void InterruptHeal(Health h, float damage)
        {
            if (h == _playerHealth) EndChannel();
        }

        private void EndChannel()
        {
            if (!Healing) return;
            Healing = false;
            if (_vines) Destroy(_vines);
            _vines = null;
            if (_delivered > 0) Banner("+" + _delivered + " HP", Jade);
        }

        private void Banner(string text, Color color)
        {
            CombatHitVfxController.Instance.SpawnClashBannerFeedback(transform.position + Vector3.up * .52f, text, color);
        }

        internal void BlockHit()
        {
            if (_perfectAwarded || Time.time - _guardStarted > _perfectWindow) return;
            _perfectAwarded = true;
            PerfectGuardCount++;
            float amount = _playerHealth.Heal(_guardHeal);
            var fx = DivineCombatVfxRuntime.Instance;
            fx.SpawnParryClash(transform.position + Vector3.up + transform.forward*.7f, Amber);
            fx.SpawnShockwaveDome(transform.position, Amber, 5, .42f);
            foreach (var enemy in FindObjectsByType<Health>())
            {
                if (!enemy.IsDefeated && !enemy.IsInvulnerable && (enemy.transform.position-transform.position).sqrMagnitude <= 25)
                    enemy.GetComponent<IRecoveryEnemy>()?.Stagger(.9f);
            }
            if (Mathf.Approximately(Time.timeScale, 1)) CombatHitVfxController.Instance.TriggerHitStop(.14f, .22f);
            Banner(amount > 0 ? $"PERFECT GUARD  +{amount:0}" : "PERFECT GUARD", Amber);
            RecoveryChime?.Invoke();
        }

        private void DropPrana(Health fallen)
        {
            if (!fallen || fallen.gameObject.scene != gameObject.scene || fallen.GetComponent<IRecoveryEnemy>() == null) return;
            int count = fallen.MaximumHealth >= 150 ? 2 : 1;
            for (int i = 0; i < count; i++)
            {
                Vector3 offset = count == 1 ? Vector3.zero : transform.right * (i == 0 ? -.6f : .6f);
                PranaOrb.Spawn(this, fallen.transform.position + offset, fallen.MaximumHealth >= 100 ? 15 : 10);
            }
        }

        public bool RestoreLife(float amount, bool prayer = false)
        {
            if (!Wounded) return false;
            float gain = _playerHealth.Heal(amount);
            if (gain <= 0) return false;
            if (prayer)
            {
                EndChannel();
                _prayerUntil = Time.time + 1.1f;
                DivineCombatVfxRuntime.Instance.SpawnDivineWingSurge(transform, .95f, Amber);
            }
            Banner(prayer ? "BLESSED" : $"+{gain:0} HP", Jade);
            var fx = DivineCombatVfxRuntime.Instance;
            fx.SpawnMandalaPulse(transform.position, Jade, prayer ? 4 : 1.9f, .72f, transform);
            fx.SpawnDirectionalSparkShower(transform.position+Vector3.up, Vector3.up, Jade, Amber, 14, 4, .52f);
            RecoveryChime?.Invoke();
            return true;
        }
    }
}
