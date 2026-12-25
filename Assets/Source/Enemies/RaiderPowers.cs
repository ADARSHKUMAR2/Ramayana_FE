using System.Collections;
using Source.Combat;
using Source.Interaction;
using TMPro;
using UnityEngine;

namespace Source.Enemies
{
    public partial class RakshasaCombatAI
    {
        private RaiderRole _role;
        private float _nextPower, _recoverAt, _stuckSince;
        private Vector3 _lastPosition;
        private Renderer[] _body;
        private Canvas _bar;
        private bool _hidden, _introduceWave;

        internal static Color Tint(RaiderRole role) => role switch
        {
            RaiderRole.Ember => new Color(1,.28f,.04f),
            RaiderRole.Veil => new Color(.72f,.27f,1),
            _ => new Color(.09f,1,.64f)
        };

        internal void SetRole(RaiderRole role, QuestObjectiveId objective, bool introduceWave)
        {
            _role = role;
            _introduceWave = introduceWave;
            _requiredObjectiveId = objective;
            _aggroRadius = 40;
            bool heavy = role == RaiderRole.Bastion;
            bool caster = role == RaiderRole.Ember;
            _chaseSpeed = heavy ? 2.15f : caster ? 2.8f : 4.6f;
            _attackDamage = heavy ? 14 : 7;
            _rangedBoltDamage = 8;
            _attackCooldown = 2.25f;
            _leapSlamDamage = 11;
            _nextPower = Time.time + (caster ? 1.1f : 1.55f);
            _nextRangedBoltTime = float.PositiveInfinity;
            _health.InitializeSpawnHealth(heavy ? 165 : caster ? 60 : 85);
            transform.localScale *= heavy ? 1.16f : caster ? .93f : 1f;
            name = heavy ? "JADE WARDEN" : caster ? "EMBER WEAVER" : "VEIL STALKER";
            foreach (var label in GetComponentsInChildren<TMP_Text>(true))
            {
                if (label.name != "Title") continue;
                label.text = name;
                label.color = Color.Lerp(Tint(role), Color.white, .3f);
                label.enableAutoSizing = true;
                label.fontSizeMin = 8;
                label.fontSizeMax = 13;
                label.textWrappingMode = TextWrappingModes.NoWrap;
            }
            _bar = GetComponentInChildren<Canvas>(true);
            if (_bar) _bar.transform.localPosition += Vector3.up * .28f;

            var kit = Resources.Load<GameObject>("Vanguard/" + role);
            var skin = GetComponentInChildren<SkinnedMeshRenderer>();
            if (kit && skin)
            {
                var baseMaterials = skin.sharedMaterials;
                var template = baseMaterials.Length > 3 ? baseMaterials[3] : skin.sharedMaterial;
                var bones = GetComponentsInChildren<Transform>();
                foreach (var part in kit.GetComponentsInChildren<MeshRenderer>())
                {
                    string socket = part.name.EndsWith("Mask") ? "Head" : "UpperChest";
                    var bone = System.Array.Find(bones, b => b.name == socket);
                    if (!bone) continue;
                    var armour = Instantiate(part, bone, false);
                    armour.transform.localPosition = Vector3.zero;
                    var slots = armour.sharedMaterials;
                    var block = new MaterialPropertyBlock();
                    for (int i = 0; i < slots.Length; i++)
                    {
                        string metal = slots[i] ? slots[i].name : "";
                        slots[i] = template;
                        var color = metal.Contains("Jewel") ? Tint(role) * 1.7f :
                            metal.Contains("Filigree") ? new Color(.96f,.59f,.17f) : new Color(.105f,.067f,.16f);
                        block.SetColor("_BaseColor", color);
                        block.SetColor("_Color", color);
                        armour.SetPropertyBlock(block, i);
                    }
                    armour.sharedMaterials = slots;
                }
            }
            _body = GetComponentsInChildren<Renderer>(true);
            _lastPosition = transform.position;
            _stuckSince = Time.time;
        }

        private bool UseRaiderPower(float distance)
        {
            if (_hidden || Time.time < _recoverAt) return true;
            // Recover archers that lost sight of Rama or ended up behind cover.
            bool clearShot = _role != RaiderRole.Ember || !Physics.Linecast(transform.position + Vector3.up * 1.35f,
                _playerTransform.position + Vector3.up * 1.1f, out var block, ~0, QueryTriggerInteraction.Ignore) ||
                block.transform.IsChildOf(_playerTransform);
            if (_pendingStrike || _isCastingBolt || _isLeapSlamming) return false;
            if (distance < 5 || (transform.position - _lastPosition).sqrMagnitude > 1)
            {
                _lastPosition = transform.position;
                _stuckSince = Time.time;
            }
            if ((distance > 32 || Time.time - _stuckSince > 5) &&
                VanguardEncounter.FindOpening(_playerTransform, 35, 9, out var rally))
            {
                StartCoroutine(Shift(rally));
                _stuckSince = Time.time;
                return true;
            }
            if (clearShot && _role == RaiderRole.Ember && distance > 6 && distance < 12 && Time.time < _nextPower)
            {
                _animDriver?.SetMoveSpeed(0);
                _controller.Move(Vector3.up * (_verticalVelocity * Time.deltaTime));
                _stuckSince = Time.time;
                return true;
            }
            if (Time.time < _nextPower || Time.time < _nextAttackTime) return false;
            if (_role == RaiderRole.Veil && VanguardEncounter.FindOpening(_playerTransform, -62, 5, out var flank))
            {
                _nextPower = Time.time + 6;
                StartCoroutine(Shift(flank));
                return true;
            }
            if (clearShot && _role == RaiderRole.Ember && distance > 4 && distance < 20)
            {
                _nextPower = Time.time + 4;
                StartCoroutine(ExecuteRangedAgniBoltRoutine());
                _nextRangedBoltTime = float.PositiveInfinity;
                return true;
            }
            if (_role == RaiderRole.Bastion && distance < 4.6f)
            {
                _nextPower = Time.time + 7;
                _animDriver?.SetMoveSpeed(0);
                _recoverAt = Time.time + 1.7f;
                StartCoroutine(Quake());
                return true;
            }
            return false;
        }

        private IEnumerator Quake()
        {
            var fx = DivineCombatVfxRuntime.Instance;
            _animDriver?.PlayAttack();
            _spectacle?.PlayPose(RakshasaCombatPose.Windup, 1.1f);
            var center = transform.position;
            fx.SpawnMandalaPulse(center, Tint(_role), 10, 1.15f);
            fx.SpawnGroundDustRing(center, 5, 1, Tint(_role));
            yield return new WaitForSeconds(1.1f);
            if (_isDefeated || !_playerHealth) yield break;
            fx.SpawnHeavyGroundSlam(center, 5, Tint(_role));
            if (Vector3.Distance(center, _playerTransform.position) <= 5) _playerHealth.TakeDamage(19);
        }

        private IEnumerator Shift(Vector3 landing)
        {
            var fx = DivineCombatVfxRuntime.Instance;
            _hidden = true;
            _health.IsInvulnerable = true;
            _lungeVelocity = Vector3.zero;
            _animDriver?.SetMoveSpeed(0);
            foreach (var r in _body) if (r) r.forceRenderingOff = true;
            if (_bar) _bar.enabled = false;
            fx.SpawnShockwaveDome(transform.position, Tint(_role), 1.55f);
            fx.SpawnMandalaPulse(landing, Tint(_role), 3, 1);
            yield return new WaitForSeconds(.68f);
            if (_isDefeated) yield break;
            _controller.enabled = false;
            transform.position = landing;
            _controller.enabled = true;
            Reveal();
            fx.SpawnGroundDustRing(landing, 1.8f, .4f, Tint(_role));
            _nextAttackTime = Time.time + .72f;
        }

        private void Reveal()
        {
            if (!_hidden) return;
            _hidden = false;
            _health.IsInvulnerable = false;
            foreach (var r in _body) if (r) r.forceRenderingOff = false;
            if (_bar) _bar.enabled = true;
        }
    }
}
