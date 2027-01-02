using Astra = Source.UI.LankaAstraDisplay.Astra;
using System;
using System.Collections;
using System.Collections.Generic;
using Source.Audio;
using Source.Combat;
using Source.Player;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Source.UI
{
    public enum LankaEnemyType { Sentinel, Mayavi, Asura }

    /// <summary>
    /// Post-landing Lanka Shore Battle for Chapter IX (The Great Leap).
    /// Equips Lord Hanuman with 4 royal divine powers (Gada Prahar 3-hit combo, Bhumi Bhanjan
    /// Quake Slam, Vayu Veg Wind Dash, and Mahakaya Garjan Titan Growth Slam) against 3
    /// escalating waves of brand-new Blender-sculpted Lanka coastal Rakshasas.
    /// Uses strictly DivineCombatVfxRuntime.PlayBurst so zero looping Effekseer handles leak.
    /// </summary>
    public sealed class Chapter9ShoreBattle : MonoBehaviour
    {
        private const string IconDir = "UI/Mobile/";

        [Header("Enemy Prefabs (Wired by Chapter9LankaBattleSetupEditor)")]
        [SerializeField] private GameObject _sentinelPrefab;
        [SerializeField] private GameObject _mayaviPrefab;
        [SerializeField] private GameObject _asuraPrefab;

        [Header("Arena Tuning")]
        [SerializeField] private float _arenaRadius = 11.5f;
        [SerializeField] private float _moveSpeed = 6.8f;
        [SerializeField] private float _maxHp = 120f;

        private sealed class EnemyUnit
        {
            public GameObject Go;
            public Transform Model;
            public Transform Head;
            public Transform ArmL;
            public Transform ArmR;
            public Transform Orb1;
            public Transform Orb2;
            public Quaternion ArmLBase, ArmRBase;
            public Transform HpBar;
            public Image HpFill;
            public LankaEnemyAnimator Anim;
            public LankaEnemyType Type;
            public float Hp, MaxHp;
            public float NextAttack;
            public float StunTimer;
            public float WalkPhase;
            public bool IsBusy;
            public bool Dead;
            public Vector3 BaseLocalPos;
            public Color Accent;
        }

        private sealed class PowerBtn
        {
            public RectTransform Rect;
            public Image Frame;
            public Image Icon;
            public Image CooldownFill;
            public TMP_Text Countdown;
            public TMP_Text Label;
            public float PressScale = 1f;
            public int LastTenths = -1;
            public float MaxCd;
            public string BaseLabel;
            public string KeyHint;
        }

        private bool _active;
        private bool _defeated;
        private bool _showingAd;
        private bool _baseScaleCaptured;
        private Action _onVictory;

        private Transform _hero;
        private HanumanAnimationDriver _driver;
        private Animator _anim;
        private Camera _lens;
        private TMP_Text _header, _caption, _controls;
        private AudioSource _sound;
        private AudioClip _chime, _impact;
        private Vector3 _arenaCenter;
        private Vector3 _heroBaseScale = Vector3.one;
        private Vector3 _camEye;

        private float _hp;
        private float _invulnUntil;
        private float _titanScale = 1f;
        private float _hitStopUntil;
        private float _shakeTrauma;
        private float _shakePhase;
        private int _comboStep;
        private float _comboResetAt;
        private bool _isAttacking;
        private bool _isDashing;
        private int _waveIndex;
        private int _moveTouchId = -1;
        private Vector2 _moveOrigin;

        // Cooldowns: 0=Gada, 1=Quake, 2=WindDash, 3=Titan
        private readonly float[] _readyAt = new float[4];
        private readonly float[] _cooldowns = { 0.35f, 5.5f, 3.2f, 10.0f };
        private readonly bool[] _pressed = new bool[4];
        private readonly List<EnemyUnit> _enemies = new();

        // UI
        private GameObject _uiCanvasGo;
        private RectTransform _safe;
        private RectTransform _joyRoot, _joyThumb;
        private CanvasGroup _joyGroup;
        private Image _heroHpFill;
        private TMP_Text _heroHpText;
        private Image _bossBarFill;
        private TMP_Text _bossBarText;
        private GameObject _bossBarGo;
        private GameObject _defeatOverlayGo;
        private readonly PowerBtn[] _btns = new PowerBtn[4];
        private readonly Vector2 _joyHome = new Vector2(180f, 175f);
        private static Sprite _solidWhiteSprite;

        private static Sprite GetSolidSprite()
        {
            if (_solidWhiteSprite == null)
            {
                _solidWhiteSprite = Sprite.Create(
                    Texture2D.whiteTexture,
                    new Rect(0f, 0f, Texture2D.whiteTexture.width, Texture2D.whiteTexture.height),
                    new Vector2(0.5f, 0.5f));
            }
            return _solidWhiteSprite;
        }

        public bool IsActive => _active;

        private void Awake()
        {
            for (int i = 1; i < _cooldowns.Length; i++)
                _cooldowns[i] *= Source.Combat.PunyaSkills.Recharge;
        }

        public void BeginBattle(
            Transform hero,
            HanumanAnimationDriver driver,
            Animator anim,
            Camera lens,
            Vector3 arenaCenter,
            TMP_Text header,
            TMP_Text caption,
            TMP_Text controls,
            AudioSource sound,
            AudioClip chime,
            AudioClip impact,
            Action onVictory)
        {
            _hero = hero;
            _driver = driver;
            _anim = anim;
            _lens = lens;
            _arenaCenter = arenaCenter;
            _header = header;
            _caption = caption;
            _controls = controls;
            _sound = sound;
            _chime = chime;
            _impact = impact;
            _onVictory = onVictory;

            if (!_baseScaleCaptured)
            {
                _heroBaseScale = _hero.localScale;
                _baseScaleCaptured = true;
            }
            _hero.localScale = _heroBaseScale;
            _hp = _maxHp;
            _invulnUntil = Time.time + 1.2f;
            _titanScale = 1f;
            _waveIndex = 0;
            _comboStep = 0;
            _moveTouchId = -1;
            _showingAd = false;
            _defeated = false;
            _active = true;
            _isAttacking = false;
            _isDashing = false;
            if (_defeatOverlayGo != null) _defeatOverlayGo.SetActive(false);
            for (int i = 0; i < 4; i++) _readyAt[i] = 0f;

            _driver?.SetVictoryPose(false);
            if (_anim != null) _anim.SetBool("IsGrounded", true);
            _hero.position = _arenaCenter + new Vector3(0f, 0f, -4.0f);
            _hero.rotation = Quaternion.identity;
            _camEye = _hero.position + new Vector3(0f, 6.2f, -8.5f);

            ClearEnemies();
            BuildUi();
            var hud = FindAnyObjectByType<ChapterHud>();
            if (hud != null) hud.SetBattleMode(true);
            GameAudioManager.Instance?.SetMood(MusicMood.Battle);
            GameAudioManager.Instance?.PlayShankha(0.80f);
            if (_uiCanvasGo != null) _uiCanvasGo.SetActive(true);
            StartCoroutine(BattleLoopRoutine());
        }

        public void SetPrefabs(GameObject sentinel, GameObject mayavi, GameObject asura)
        {
            _sentinelPrefab = sentinel;
            _mayaviPrefab = mayavi;
            _asuraPrefab = asura;
        }

        private void OnDestroy()
        {
            ClearEnemies();
            if (_uiCanvasGo != null) Destroy(_uiCanvasGo);
        }

        private void ClearEnemies()
        {
            foreach (var e in _enemies)
                if (e != null && e.Go != null) Destroy(e.Go);
            _enemies.Clear();
        }

        private IEnumerator BattleLoopRoutine()
        {
            PlayBurstSafe("MechanismActivation", _arenaCenter + Vector3.up * 0.2f, 1.35f, new Color(1f, 0.78f, 0.24f), 1.4f);
            if (_header != null) _header.text = "SHORES OF LANKA     •     AMBUSH!";
            if (_caption != null) _caption.text = "Rakshasas rise from the golden coast! Unleash your Gada and Vayu powers!";
            UpdateControlHint();
            yield return new WaitForSeconds(1.8f);

            yield return RunWave(1, "WAVE 1 / 3  •  SHORE PATROL",
                LankaEnemyType.Sentinel, LankaEnemyType.Sentinel);

            yield return RunWave(2, "WAVE 2 / 3  •  GATE REINFORCEMENTS",
                LankaEnemyType.Sentinel, LankaEnemyType.Mayavi, LankaEnemyType.Sentinel);

            yield return RunWave(3, "WAVE 3 / 3  •  THE GATE CHAMPION",
                LankaEnemyType.Asura, LankaEnemyType.Mayavi);

            // Victory!
            _active = false;
            GameAudioManager.Instance?.PlayVictoryGong(0.90f);
            GameAudioManager.Instance?.SetMood(MusicMood.Exploration);
            var hud = FindAnyObjectByType<ChapterHud>();
            if (hud != null) hud.SetBattleMode(false);
            if (_uiCanvasGo != null) _uiCanvasGo.SetActive(false);
            if (_hero != null) _hero.localScale = _heroBaseScale;
            _onVictory?.Invoke();
        }

        private IEnumerator RunWave(int num, string title, params LankaEnemyType[] roster)
        {
            _waveIndex = num;
            if (_header != null) _header.text = title;
            if (num == 3)
            {
                GameAudioManager.Instance?.SetMood(MusicMood.Boss);
                GameAudioManager.Instance?.PlayShankha(0.88f);
            }
            else if (_sound != null && _chime != null) _sound.PlayOneShot(_chime, 0.55f);

            for (int i = 0; i < roster.Length; i++)
            {
                float ang = (i - (roster.Length - 1) * 0.5f) * 42f;
                Vector3 offset = Quaternion.Euler(0f, ang, 0f) * new Vector3(0f, 0f, 7.2f);
                Vector3 pos = _arenaCenter + offset;
                PlayBurstSafe("AstralChargeSigil", pos + Vector3.up * 0.8f, 1.25f, AccentFor(roster[i]), 0.85f);
                SpawnEnemy(roster[i], pos);
                yield return new WaitForSeconds(0.28f);
            }

            while (AliveCount() > 0)
            {
                while (_defeated) yield return null;
                yield return null;
            }
            if (_caption != null) _caption.text = num < 3 ? "Wave cleared! Prepare for the next assault!" : "Samudra Asura falls! The path to Ashoka Vatika opens!";
            yield return new WaitForSeconds(1.25f);
        }

        private int AliveCount()
        {
            int n = 0;
            for (int i = 0; i < _enemies.Count; i++) if (!_enemies[i].Dead) n++;
            return n;
        }

        private static Color AccentFor(LankaEnemyType t) => t switch
        {
            LankaEnemyType.Sentinel => new Color(1f, 0.36f, 0.12f, 1f),
            LankaEnemyType.Mayavi => new Color(0.76f, 0.30f, 1f, 1f),
            _ => new Color(1f, 0.22f, 0.10f, 1f)
        };

        private void SpawnEnemy(LankaEnemyType type, Vector3 pos)
        {
            GameObject prefab = type == LankaEnemyType.Sentinel ? _sentinelPrefab
                              : type == LankaEnemyType.Mayavi ? _mayaviPrefab
                              : _asuraPrefab;
            if (prefab == null) return;

            var go = Instantiate(prefab, pos, Quaternion.LookRotation(_hero.position - pos));
            var model = go.transform.Find("Model") ?? go.transform;
            float maxHp = type == LankaEnemyType.Sentinel ? 70f : type == LankaEnemyType.Mayavi ? 62f : 210f;
            Color accent = AccentFor(type);

            var anim = go.GetComponent<LankaEnemyAnimator>() ?? go.AddComponent<LankaEnemyAnimator>();
            anim.Init(type);

            var unit = new EnemyUnit
            {
                Go = go,
                Model = model,
                Head = FindPart(model, "_Head"),
                ArmL = FindPart(model, "_ArmL"),
                ArmR = FindPart(model, "_ArmR"),
                Orb1 = FindPart(model, "_Brazier1"),
                Orb2 = FindPart(model, "_Brazier2"),
                HpBar = go.transform.Find("WorldHealthBar"),
                HpFill = FindFill(go.transform),
                Anim = anim,
                Type = type,
                Hp = maxHp,
                MaxHp = maxHp,
                NextAttack = Time.time + UnityEngine.Random.Range(1.0f, 1.8f),
                BaseLocalPos = model.localPosition,
                Accent = accent
            };
            if (unit.HpFill != null)
            {
                // Image.Type.Filled requires a non-null sprite in Unity UI; without one fillAmount never renders!
                if (unit.HpFill.sprite == null) unit.HpFill.sprite = GetSolidSprite();
                unit.HpFill.type = Image.Type.Filled;
                unit.HpFill.fillMethod = Image.FillMethod.Horizontal;
                unit.HpFill.fillOrigin = (int)Image.OriginHorizontal.Left;
                unit.HpFill.fillAmount = 1f;
            }
            if (unit.ArmL != null) unit.ArmLBase = unit.ArmL.localRotation;
            if (unit.ArmR != null) unit.ArmRBase = unit.ArmR.localRotation;
            _enemies.Add(unit);
        }

        private static Transform FindPart(Transform root, string token)
        {
            if (root == null) return null;
            if (root.name.Contains(token)) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                var h = FindPart(root.GetChild(i), token);
                if (h != null) return h;
            }
            return null;
        }

        private static Image FindFill(Transform root)
        {
            foreach (var img in root.GetComponentsInChildren<Image>(true))
                if (img.name == "Fill") return img;
            return null;
        }

        private void Update()
        {
            if (!_active || _hero == null) return;

            UpdateSafeArea();
            UpdateCameraAndShake(Time.unscaledDeltaTime);

            if (_defeated || Time.unscaledTime < _hitStopUntil) return;

            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            Vector2 move = ReadInput();
            UpdatePowerButtons(Time.unscaledDeltaTime);

            // Smooth Titan Growth scale interpolation
            _hero.localScale = Vector3.Lerp(_hero.localScale, _heroBaseScale * _titanScale, dt * 8f);

            // Movement
            if (!_isDashing)
            {
                Vector3 dir = new Vector3(move.x, 0f, move.y);
                if (dir.sqrMagnitude > 0.01f)
                {
                    float spd = _isAttacking ? _moveSpeed * 0.4f : _moveSpeed;
                    Vector3 next = _hero.position + dir * (spd * dt);
                    Vector3 offset = next - _arenaCenter;
                    offset.y = 0f;
                    if (offset.magnitude > _arenaRadius) next = _arenaCenter + offset.normalized * _arenaRadius;
                    next.y = _arenaCenter.y;
                    _hero.position = next;
                    _hero.rotation = Quaternion.Slerp(_hero.rotation, Quaternion.LookRotation(dir), dt * 14f);
                }
                if (_anim != null) _anim.SetFloat("MoveSpeed", dir.magnitude, 0.08f, dt);
            }

            // Trigger powers
            if (!_isAttacking && !_isDashing)
            {
                if (_pressed[0] && Time.time >= _readyAt[0]) StartCoroutine(GadaComboRoutine());
                else if (_pressed[1] && Time.time >= _readyAt[1]) StartCoroutine(QuakeSlamRoutine());
                else if (_pressed[2] && Time.time >= _readyAt[2]) StartCoroutine(WindDashRoutine(move));
                else if (_pressed[3] && Time.time >= _readyAt[3]) StartCoroutine(TitanGrowthSlamRoutine());
            }

            TickEnemies(dt);
            UpdateHudMeters();
        }

        // =========================================================================
        // LORD HANUMAN'S 4 DIVINE POWERS
        // =========================================================================
        private IEnumerator GadaComboRoutine()
        {
            _isAttacking = true;
            if (Time.time > _comboResetAt) _comboStep = 0;
            _comboStep = (_comboStep % 3) + 1;
            _comboResetAt = Time.time + 1.0f;
            _readyAt[0] = Time.time + (_comboStep == 3 ? 0.55f : _cooldowns[0]);

            _driver?.TriggerAttack();
            // Step forward slightly toward nearest enemy for snappy feel!
            EnemyUnit nearest = FindNearestEnemy(5.5f);
            if (nearest != null)
            {
                Vector3 to = nearest.Go.transform.position - _hero.position; to.y = 0f;
                if (to.sqrMagnitude > 0.1f) _hero.rotation = Quaternion.LookRotation(to.normalized);
            }

            Color fxCol = _comboStep == 3 ? new Color(1f, 0.72f, 0.14f) : new Color(1f, 0.88f, 0.34f);
            Vector3 hitCenter = _hero.position + _hero.forward * 2.1f;
            PlayBurstSafe("BladeSlashArc", hitCenter + Vector3.up * 1.15f, _comboStep == 3 ? 1.5f : 1.15f, fxCol, 0.45f);
            GameAudioManager.Instance?.PlayGadaHit(_comboStep == 3 ? 0.92f : 0.68f);

            float dmg = _comboStep == 3 ? 34f : 22f;
            float range = _comboStep == 3 ? 4.2f : 3.4f;
            int hits = DamageEnemiesInRadius(hitCenter, range, dmg, knockback: _comboStep == 3 ? 4.5f : 1.6f, stun: _comboStep == 3 ? 0.65f : 0.25f, element: _comboStep == 3 ? Astra.Vayavya : Astra.None);
            if (hits > 0)
            {
                GameAudioManager.Instance?.PlayEnemyHit(0.75f);
                PlayBurstSafe("DirectionalSparkShower", hitCenter + Vector3.up * 1.1f, 1.0f, fxCol, 0.45f);
                TriggerImpactFeel(_comboStep == 3 ? 0.26f : 0.12f, _comboStep == 3 ? 0.065f : 0.03f);
            }

            yield return new WaitForSeconds(_comboStep == 3 ? 0.34f : 0.22f);
            _isAttacking = false;
        }

        private IEnumerator QuakeSlamRoutine()
        {
            _isAttacking = true;
            _readyAt[1] = Time.time + _cooldowns[1];
            _driver?.TriggerAttack();

            Vector3 start = _hero.position;
            float t = 0f;
            while (t < 0.32f)
            {
                t += Time.deltaTime;
                float u = t / 0.32f;
                _hero.position = new Vector3(start.x, _arenaCenter.y + Mathf.Sin(u * Mathf.PI) * 2.1f, start.z);
                yield return null;
            }
            _hero.position = new Vector3(_hero.position.x, _arenaCenter.y, _hero.position.z);

            Vector3 slamPos = _hero.position;
            PlayBurstSafe("HeavyGroundSlam", slamPos, 1.55f, new Color(1f, 0.72f, 0.18f), 1.35f);
            DivineCombatVfxRuntime.Instance.SpawnHeavyGroundSlam(slamPos, 6.2f, new Color(1f, 0.74f, 0.18f));
            GameAudioManager.Instance?.PlayQuakeSlam(0.95f);

            int hits = DamageEnemiesInRadius(slamPos, 6.2f, 44f, knockback: 5.5f, stun: 1.4f, element: Astra.Varuna);
            TriggerImpactFeel(hits > 0 ? 0.42f : 0.28f, hits > 0 ? 0.085f : 0.04f);

            yield return new WaitForSeconds(0.28f);
            _isAttacking = false;
        }

        private IEnumerator WindDashRoutine(Vector2 move)
        {
            _isDashing = true;
            _readyAt[2] = Time.time + _cooldowns[2];
            _invulnUntil = Mathf.Max(_invulnUntil, Time.time + 0.55f);

            Vector3 dir = move.sqrMagnitude > 0.05f ? new Vector3(move.x, 0f, move.y).normalized : _hero.forward;
            _hero.rotation = Quaternion.LookRotation(dir);

            PlayBurstSafe("FlameStreamBlast", _hero.position + Vector3.up * 1.0f, 1.25f, new Color(0.45f, 0.92f, 1.0f), 0.75f);
            DivineCombatVfxRuntime.Instance.SpawnGroundDustRing(_hero.position, 2.8f, 0.45f, new Color(0.55f, 0.94f, 1f));
            GameAudioManager.Instance?.PlayWindDash(0.82f);

            float t = 0f;
            var alreadyHit = new HashSet<EnemyUnit>();
            while (t < 0.28f)
            {
                t += Time.deltaTime;
                Vector3 next = _hero.position + dir * (22f * Time.deltaTime);
                Vector3 off = next - _arenaCenter; off.y = 0f;
                if (off.magnitude > _arenaRadius) next = _arenaCenter + off.normalized * _arenaRadius;
                next.y = _arenaCenter.y;
                _hero.position = next;

                foreach (var e in _enemies)
                {
                    if (e.Dead || alreadyHit.Contains(e)) continue;
                    if (Vector3.Distance(_hero.position, e.Go.transform.position) <= 3.0f)
                    {
                        alreadyHit.Add(e);
                        DamageUnit(e, 24f, dir * 5.8f, 0.85f, Astra.Vayavya);
                    }
                }
                yield return null;
            }
            _isDashing = false;
        }

        private IEnumerator TitanGrowthSlamRoutine()
        {
            _isAttacking = true;
            _readyAt[3] = Time.time + _cooldowns[3];
            _invulnUntil = Mathf.Max(_invulnUntil, Time.time + 1.6f);

            // Grow to colossal Mahakaya form!
            _titanScale = 1.85f;
            PlayBurstSafe("AstralChargeSigil", _hero.position + Vector3.up * 1.4f, 1.8f, new Color(1f, 0.68f, 0.14f), 0.95f);
            if (_caption != null) _caption.text = "JAI SHREE RAM!   •   MAHAKAYA GARJAN!";
            GameAudioManager.Instance?.PlayShankha(0.76f);

            yield return new WaitForSeconds(0.55f);

            Vector3 start = _hero.position;
            float t = 0f;
            while (t < 0.36f)
            {
                t += Time.deltaTime;
                float u = t / 0.36f;
                _hero.position = new Vector3(start.x, _arenaCenter.y + Mathf.Sin(u * Mathf.PI) * 3.8f, start.z);
                yield return null;
            }
            _hero.position = new Vector3(_hero.position.x, _arenaCenter.y, _hero.position.z);

            Vector3 slamPos = _hero.position;
            PlayBurstSafe("MechanismActivation", slamPos, 1.9f, new Color(1f, 0.72f, 0.18f), 1.4f);
            PlayBurstSafe("RakshasaInfernoSlam", slamPos, 1.6f, new Color(1f, 0.56f, 0.14f), 1.3f);
            DivineCombatVfxRuntime.Instance.SpawnHeavyGroundSlam(slamPos, 8.8f, new Color(1f, 0.66f, 0.16f));
            GameAudioManager.Instance?.PlayQuakeSlam(1.0f);
            GameAudioManager.Instance?.PlayThunderSlam(0.75f);

            DamageEnemiesInRadius(slamPos, 8.8f, 75f, knockback: 7.5f, stun: 1.9f, element: Astra.Garuda);
            TriggerImpactFeel(0.58f, 0.11f);

            yield return new WaitForSeconds(0.75f);
            _titanScale = 1.0f;
            _isAttacking = false;
        }

        private int DamageEnemiesInRadius(Vector3 center, float radius, float dmg, float knockback, float stun, Astra element)
        {
            int hits = 0;
            foreach (var e in _enemies)
            {
                if (e.Dead) continue;
                Vector3 diff = e.Go.transform.position - center; diff.y = 0f;
                if (diff.magnitude > radius) continue;
                hits++;
                Vector3 pushDir = diff.sqrMagnitude > 0.01f ? diff.normalized : _hero.forward;
                DamageUnit(e, dmg, pushDir * knockback, stun, element);
            }
            return hits;
        }

        private void DamageUnit(EnemyUnit e, float dmg, Vector3 knockVec, float stun, Astra element)
        {
            if (e.Dead) return;
            e.Hp = Mathf.Max(0f, e.Hp - dmg);
            e.StunTimer = Mathf.Max(e.StunTimer, stun);
            e.Anim?.TriggerHit();
            BattleSpectacle.Strike(_lens,e.Go.transform.position,element,e.Hp<=0f);
            if (e.HpFill != null) e.HpFill.fillAmount = e.Hp / e.MaxHp;

            Vector3 next = e.Go.transform.position + knockVec * 0.45f;
            Vector3 off = next - _arenaCenter; off.y = 0f;
            if (off.magnitude > _arenaRadius) next = _arenaCenter + off.normalized * _arenaRadius;
            next.y = _arenaCenter.y;
            e.Go.transform.position = next;

            PlayBurstSafe("CombatHitSpark", e.Go.transform.position + Vector3.up * 1.3f, 0.95f, e.Accent, 0.55f);

            if (e.Hp <= 0f)
            {
                e.Dead = true;
                e.Anim?.TriggerDeath();
                GameAudioManager.Instance?.PlayEnemyDefeat(0.82f);
                PlayBurstSafe("CombatDefeatBurst", e.Go.transform.position + Vector3.up * 1.2f, 1.35f, e.Accent, 1.35f);
                DivineCombatVfxRuntime.Instance.SpawnShockwaveDome(e.Go.transform.position, e.Accent, 3.0f);
                Destroy(e.Go, 0.62f);
            }
        }

        private EnemyUnit FindNearestEnemy(float maxDist)
        {
            EnemyUnit best = null;
            float bestSqr = maxDist * maxDist;
            foreach (var e in _enemies)
            {
                if (e.Dead) continue;
                float sq = (e.Go.transform.position - _hero.position).sqrMagnitude;
                if (sq < bestSqr) { bestSqr = sq; best = e; }
            }
            return best;
        }

        // =========================================================================
        // ENEMY AI (Lanka Sentinel, Sagara Mayavi, Samudra Asura)
        // =========================================================================
        private void TickEnemies(float dt)
        {
            float t = Time.time;
            for (int i = 0; i < _enemies.Count; i++)
            {
                var e = _enemies[i];
                if (e.Dead || e.Go == null) continue;

                // Billboard floating health bar toward the camera
                if (e.HpBar != null && _lens != null)
                {
                    Vector3 awayFromCam = e.HpBar.position - _lens.transform.position;
                    if (awayFromCam.sqrMagnitude > 0.001f)
                        e.HpBar.rotation = Quaternion.LookRotation(awayFromCam);
                }

                if (e.StunTimer > 0f)
                {
                    e.StunTimer -= dt;
                    e.Anim?.SetStunned(true);
                    continue;
                }
                e.Anim?.SetStunned(false);
                if (e.IsBusy) continue;

                Vector3 to = _hero.position - e.Go.transform.position; to.y = 0f;
                float dist = to.magnitude;
                if (dist > 0.05f)
                    e.Go.transform.rotation = Quaternion.Slerp(e.Go.transform.rotation, Quaternion.LookRotation(to.normalized), dt * 6f);

                float pref = e.Type == LankaEnemyType.Mayavi ? 8.0f : e.Type == LankaEnemyType.Asura ? 3.4f : 2.6f;
                float spd = e.Type == LankaEnemyType.Sentinel ? 4.2f : e.Type == LankaEnemyType.Mayavi ? 2.6f : 2.4f;
                Vector3 moveDir = dist > pref ? to.normalized * spd : Vector3.zero;
                e.Anim?.SetLocomotion(moveDir.sqrMagnitude > 0.01f);

                // Soft enemy-to-enemy separation so enemies fan out naturally instead of stacking
                for (int j = 0; j < _enemies.Count; j++)
                {
                    if (i == j || _enemies[j].Dead || _enemies[j].Go == null) continue;
                    Vector3 away = e.Go.transform.position - _enemies[j].Go.transform.position;
                    away.y = 0f;
                    float minGap = (e.Type == LankaEnemyType.Asura || _enemies[j].Type == LankaEnemyType.Asura) ? 3.6f : 2.7f;
                    float d = away.magnitude;
                    if (d < minGap)
                    {
                        Vector3 push = d > 0.01f ? away / d : new Vector3(i < j ? -1f : 1f, 0f, 0f);
                        moveDir += push * ((minGap - d) * 3.8f);
                    }
                }
                if (moveDir.sqrMagnitude > 0.001f)
                {
                    Vector3 next = e.Go.transform.position + moveDir * dt;
                    Vector3 off = next - _arenaCenter; off.y = 0f;
                    if (off.magnitude > _arenaRadius) next = _arenaCenter + off.normalized * _arenaRadius;
                    next.y = _arenaCenter.y;
                    e.Go.transform.position = next;
                }

                if (t >= e.NextAttack)
                {
                    e.NextAttack = t + (e.Type == LankaEnemyType.Asura ? 3.4f : e.Type == LankaEnemyType.Mayavi ? 3.6f : 2.9f);
                    StartCoroutine(EnemyAttackRoutine(e));
                }
            }
        }

        private IEnumerator EnemyAttackRoutine(EnemyUnit e)
        {
            e.IsBusy = true;
            e.Anim?.TriggerWindup();
            if (e.Type == LankaEnemyType.Mayavi)
            {
                Vector3 target = _hero.position;
                DivineCombatVfxRuntime.Instance.SpawnMandalaPulse(target, e.Accent, 2.8f, 0.95f);
                yield return new WaitForSeconds(0.95f);
                if (!e.Dead && !_defeated)
                {
                    e.Anim?.TriggerStrike();
                    PlayBurstSafe("RakshasaInfernoSlam", target, 0.8f, e.Accent, 0.9f);
                    if (Vector3.Distance(_hero.position, target) <= 2.3f) DamageHero(11f);
                    yield return new WaitForSeconds(0.24f);
                }
            }
            else if (e.Type == LankaEnemyType.Asura)
            {
                Vector3 pos = e.Go.transform.position;
                DivineCombatVfxRuntime.Instance.SpawnMandalaPulse(pos, e.Accent, 5.2f, 1.05f);
                PlayBurstSafe("PerilDangerFlash", pos + Vector3.up * 1.5f, 1.0f, e.Accent, 0.75f);
                yield return new WaitForSeconds(1.05f);
                if (!e.Dead && !_defeated)
                {
                    e.Anim?.TriggerStrike();
                    PlayBurstSafe("HeavyGroundSlam", pos, 1.2f, e.Accent, 1.1f);
                    DivineCombatVfxRuntime.Instance.SpawnHeavyGroundSlam(pos, 5.0f, e.Accent);
                    if (Vector3.Distance(_hero.position, pos) <= 4.7f) DamageHero(18f);
                    yield return new WaitForSeconds(0.28f);
                }
            }
            else
            {
                Vector3 dir = (_hero.position - e.Go.transform.position); dir.y = 0f; dir.Normalize();
                PlayBurstSafe("PerilDangerFlash", e.Go.transform.position + Vector3.up * 1.2f, 0.75f, e.Accent, 0.45f);
                yield return new WaitForSeconds(0.55f);
                if (!e.Dead && !_defeated)
                {
                    e.Anim?.TriggerStrike();
                    e.Go.transform.position += dir * 1.8f;
                    if (Vector3.Distance(_hero.position, e.Go.transform.position) <= 2.6f) DamageHero(7f);
                    yield return new WaitForSeconds(0.22f);
                }
            }
            e.Anim?.EndAttack();
            e.IsBusy = false;
        }

        private void DamageHero(float dmg)
        {
            if (_defeated || Time.time < _invulnUntil) return;
            _hp = Mathf.Max(0f, _hp - dmg * Source.Combat.PunyaSkills.Incoming);
            _driver?.TriggerHit();
            BattleSpectacle.Spark(_lens,_hero.position+Vector3.up,LankaDuelParticles.Fire);
            GameAudioManager.Instance?.PlayHeroHit(0.78f);
            TriggerImpactFeel(0.24f, 0.04f);
            if (_hp <= 0f) ShowDefeatOverlay();
        }

        private void ShowDefeatOverlay()
        {
            _defeated = true;
            _driver?.TriggerDefeat();
            if (_defeatOverlayGo != null) _defeatOverlayGo.SetActive(true);
        }

        private void ReviveHeroOnShore()
        {
            _hp = _maxHp;
            _invulnUntil = Time.time + 3.0f;
            _defeated = false;
            _driver?.SetVictoryPose(false);
            if (_anim != null) { _anim.Rebind(); _anim.SetBool("IsGrounded", true); _anim.Update(0f); }
            if (_defeatOverlayGo != null) _defeatOverlayGo.SetActive(false);
            PlayBurstSafe("MechanismActivation", _hero.position, 1.5f, new Color(1f, 0.84f, 0.28f), 1.3f);
            DivineCombatVfxRuntime.Instance.SpawnShockwaveDome(_hero.position, new Color(1f, 0.84f, 0.28f), 4.5f);
        }

        private void TriggerImpactFeel(float trauma, float hitStop)
        {
            _shakeTrauma = Mathf.Clamp01(_shakeTrauma + trauma);
            _hitStopUntil = Mathf.Max(_hitStopUntil, Time.unscaledTime + hitStop);
        }

        private void UpdateCameraAndShake(float udt)
        {
            if (_lens == null || _hero == null) return;
            Vector3 desired = _hero.position + new Vector3(0f, 6.2f + (_titanScale - 1f) * 2.5f, -8.8f - (_titanScale - 1f) * 2.2f);
            _camEye = Vector3.Lerp(_camEye, desired, 1f - Mathf.Exp(-7f * udt));
            Vector3 shake = Vector3.zero;
            if (_shakeTrauma > 0f)
            {
                _shakeTrauma = Mathf.Max(0f, _shakeTrauma - udt * 2.2f);
                _shakePhase += udt * 38f;
                float s = _shakeTrauma * _shakeTrauma * 0.55f;
                shake = new Vector3(Mathf.Sin(_shakePhase * 1.7f) * s, Mathf.Sin(_shakePhase * 2.3f) * s, 0f);
            }
            _lens.transform.position = _camEye + shake;
            _lens.transform.LookAt(_hero.position + Vector3.up * 1.4f);
            _lens.fieldOfView = Mathf.Lerp(_lens.fieldOfView, _isDashing ? 68f : 56f, udt * 6f);
        }

        // =========================================================================
        // INPUT & ROYAL MOBILE HUD
        // =========================================================================
        private Vector2 ReadInput()
        {
            var k = Keyboard.current;
            var m = Mouse.current;
            _pressed[0] = (k != null && k.jKey.wasPressedThisFrame) || (m != null && m.leftButton.wasPressedThisFrame && Touchscreen.current == null);
            _pressed[1] = k != null && k.fKey.wasPressedThisFrame;
            _pressed[2] = k != null && k.spaceKey.wasPressedThisFrame;
            _pressed[3] = k != null && k.rKey.wasPressedThisFrame;
            Vector2 move = k == null ? Vector2.zero : new Vector2(k.dKey.ReadValue() - k.aKey.ReadValue(), k.wKey.ReadValue() - k.sKey.ReadValue());

            if (Touchscreen.current != null)
            {
                bool held = false;
                float w = Mathf.Max(1f, Screen.width);
                float h = Mathf.Max(1f, Screen.height);
                foreach (var t in Touchscreen.current.touches)
                {
                    int id = t.touchId.ReadValue();
                    if (!t.press.isPressed && !t.press.wasPressedThisFrame) continue;
                    Vector2 p = t.position.ReadValue();
                    if (t.press.wasPressedThisFrame)
                    {
                        bool hitBtn = false;
                        for (int i = 0; i < 4; i++)
                        {
                            if (_btns[i] != null && HitCircle(_btns[i].Rect, p))
                            {
                                _pressed[i] = true;
                                _btns[i].PressScale = 0.86f;
                                GameHaptics.Light();
                                hitBtn = true;
                            }
                        }
                        if (!hitBtn && p.x / w < 0.48f && _moveTouchId == -1)
                        {
                            _moveTouchId = id;
                            _moveOrigin = p;
                            RectTransformUtility.ScreenPointToLocalPointInRectangle(_safe, p, null, out var loc);
                            float rad = _joyRoot.sizeDelta.x * 0.5f;
                            _joyRoot.anchoredPosition = new Vector2(
                                Mathf.Clamp(loc.x + _safe.rect.width * 0.5f, rad, _safe.rect.width - rad),
                                Mathf.Clamp(loc.y + _safe.rect.height * 0.5f, rad, _safe.rect.height - rad));
                            _joyGroup.alpha = 1f;
                        }
                    }
                    if (id == _moveTouchId && t.press.isPressed)
                    {
                        held = true;
                        float dragR = Mathf.Max(52f, 0.10f * h);
                        Vector2 stick = Vector2.ClampMagnitude((p - _moveOrigin) / dragR, 1f);
                        move = stick;
                        _joyThumb.anchoredPosition = stick * (_joyRoot.sizeDelta.x * 0.34f);
                    }
                }
                if (!held && _moveTouchId != -1)
                {
                    _moveTouchId = -1;
                    _joyThumb.anchoredPosition = Vector2.zero;
                    _joyRoot.anchoredPosition = _joyHome;
                    _joyGroup.alpha = 0.82f;
                }
            }
            return Vector2.ClampMagnitude(move, 1f);
        }

        private static bool HitCircle(RectTransform rt, Vector2 screenPoint)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, screenPoint, null, out var local);
            float r = rt.rect.width * 0.58f;
            return local.sqrMagnitude <= r * r;
        }

        private void UpdatePowerButtons(float udt)
        {
            bool isTouch = Touchscreen.current != null;
            if (_joyRoot != null) _joyRoot.gameObject.SetActive(isTouch);
            for (int i = 0; i < 4; i++)
            {
                var b = _btns[i];
                if (b == null) continue;
                b.PressScale = Mathf.MoveTowards(b.PressScale, 1f, udt * 4.5f);
                b.Rect.localScale = Vector3.one * b.PressScale;
                b.Label.text = isTouch ? b.BaseLabel : $"{b.BaseLabel} [{b.KeyHint}]";
                float rem = Mathf.Max(0f, _readyAt[i] - Time.time);
                if (rem > 0.04f && i > 0)
                {
                    b.CooldownFill.fillAmount = Mathf.Clamp01(rem / b.MaxCd);
                    b.Icon.color = new Color(0.55f, 0.55f, 0.55f, 0.72f);
                    b.Countdown.enabled = true;
                    int tenths = Mathf.CeilToInt(rem * 10f);
                    if (tenths != b.LastTenths)
                    {
                        b.LastTenths = tenths;
                        b.Countdown.SetText("{0}.{1}", (float)(tenths / 10), (float)(tenths % 10));
                    }
                }
                else
                {
                    b.CooldownFill.fillAmount = 0f;
                    b.Icon.color = Color.white;
                    b.Countdown.enabled = false;
                    b.LastTenths = -1;
                }
            }
        }

        private void UpdateHudMeters()
        {
            if (_heroHpFill != null) _heroHpFill.fillAmount = Mathf.Clamp01(_hp / Mathf.Max(1f, _maxHp));
            if (_heroHpText != null) _heroHpText.SetText("HANUMAN   {0:0} / {1:0}", _hp, _maxHp);
            var boss = _enemies.Find(e => e.Type == LankaEnemyType.Asura && !e.Dead);
            if (_bossBarGo != null)
            {
                _bossBarGo.SetActive(boss != null);
                if (boss != null && _bossBarFill != null)
                {
                    _bossBarFill.fillAmount = Mathf.Clamp01(boss.Hp / Mathf.Max(1f, boss.MaxHp));
                    if (_bossBarText != null) _bossBarText.SetText("SAMUDRA ASURA  •  {0:0} / {1:0}", boss.Hp, boss.MaxHp);
                }
            }
        }

        private void UpdateControlHint()
        {
            if (_controls == null) return;
            _controls.text = Touchscreen.current != null
                ? "DRAG LEFT   •   MOVE          USE GADA / QUAKE / WIND / TITAN MEDALLIONS"
                : "WASD   Move     •     J / LMB   Gada     •     F   Quake     •     SPACE   Wind Dash     •     R   Titan Slam";
        }

        private void UpdateSafeArea()
        {
            if (_safe == null) return;
            var sa = Screen.safeArea;
            float w = Mathf.Max(1f, Screen.width);
            float h = Mathf.Max(1f, Screen.height);
            float x0 = Mathf.Clamp01(sa.xMin / w);
            float y0 = Mathf.Clamp01(sa.yMin / h);
            float x1 = Mathf.Clamp01(sa.xMax / w);
            float y1 = Mathf.Clamp01(sa.yMax / h);
            if (x1 - x0 < 0.25f || y1 - y0 < 0.25f) { x0 = 0f; y0 = 0f; x1 = 1f; y1 = 1f; }
            RoyalFrame.Fit(_safe, x0, y0, x1, y1);
        }

        private void BuildUi()
        {
            if (_uiCanvasGo != null) return;
            var font = _controls != null ? _controls.font : null;

            _uiCanvasGo = new GameObject("Ch9ShoreBattleUI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = _uiCanvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 140;
            var scaler = _uiCanvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            _safe = new GameObject("Safe", typeof(RectTransform)).GetComponent<RectTransform>();
            _safe.SetParent(_uiCanvasGo.transform, false);
            RoyalFrame.Fit(_safe, 0f, 0f, 1f, 1f);

            // Hanuman HP Plate (top-left)
            var hpBox = new GameObject("HanumanHP", typeof(RectTransform), typeof(Image));
            hpBox.transform.SetParent(_safe, false);
            var hbr = hpBox.GetComponent<RectTransform>();
            hbr.anchorMin = hbr.anchorMax = new Vector2(0f, 1f);
            hbr.pivot = new Vector2(0f, 1f);
            hbr.anchoredPosition = new Vector2(28f, -24f);
            hbr.sizeDelta = new Vector2(360f, 66f);
            hpBox.GetComponent<Image>().color = new Color(0.10f, 0.05f, 0.06f, 0.90f);
            RoyalFrame.Mount(hpBox, RoyalFrame.Kind.Key);
            _heroHpFill = MakeFillBar(hpBox.transform, new Vector2(0.05f, 0.16f), new Vector2(0.95f, 0.42f), new Color(1f, 0.72f, 0.18f));
            _heroHpText = MakeTmp("Text", hpBox.transform, font, "HANUMAN   120 / 120", RoyalFrame.Ivory, 20f);
            RoyalFrame.Fit(_heroHpText.rectTransform, 0.05f, 0.45f, 0.95f, 0.92f);

            // Boss HP Plate (top-center, hidden until Wave 3)
            _bossBarGo = new GameObject("BossHP", typeof(RectTransform), typeof(Image));
            _bossBarGo.transform.SetParent(_safe, false);
            var br = _bossBarGo.GetComponent<RectTransform>();
            br.anchorMin = br.anchorMax = new Vector2(0.5f, 1f);
            br.pivot = new Vector2(0.5f, 1f);
            br.anchoredPosition = new Vector2(0f, -102f);
            br.sizeDelta = new Vector2(540f, 58f);
            _bossBarGo.GetComponent<Image>().color = new Color(0.12f, 0.04f, 0.05f, 0.92f);
            RoyalFrame.Mount(_bossBarGo, RoyalFrame.Kind.Key);
            _bossBarFill = MakeFillBar(_bossBarGo.transform, new Vector2(0.04f, 0.16f), new Vector2(0.96f, 0.44f), new Color(0.96f, 0.24f, 0.14f));
            _bossBarText = MakeTmp("Text", _bossBarGo.transform, font, "SAMUDRA ASURA", RoyalFrame.Gold, 19f);
            RoyalFrame.Fit(_bossBarText.rectTransform, 0.04f, 0.46f, 0.96f, 0.92f);
            _bossBarGo.SetActive(false);

            // Floating Lotus Joystick
            var joyGo = new GameObject("MoveJoystick", typeof(RectTransform), typeof(CanvasGroup));
            joyGo.transform.SetParent(_safe, false);
            _joyRoot = joyGo.GetComponent<RectTransform>();
            _joyRoot.anchorMin = _joyRoot.anchorMax = Vector2.zero;
            _joyRoot.pivot = new Vector2(0.5f, 0.5f);
            _joyRoot.anchoredPosition = _joyHome;
            _joyRoot.sizeDelta = new Vector2(236f, 236f);
            _joyGroup = joyGo.GetComponent<CanvasGroup>();
            _joyGroup.alpha = 0.82f;
            var ring = MakeImg("Ring", _joyRoot, Resources.Load<Sprite>(IconDir + "joy_ring"), Color.white);
            RoyalFrame.Fit(ring.rectTransform, 0f, 0f, 1f, 1f);
            var th = MakeImg("Thumb", _joyRoot, Resources.Load<Sprite>(IconDir + "joy_thumb"), Color.white);
            _joyThumb = th.rectTransform;
            _joyThumb.anchorMin = _joyThumb.anchorMax = new Vector2(0.5f, 0.5f);
            _joyThumb.sizeDelta = new Vector2(96f, 96f);

            // Curved 4-Power Royal Medallions (clean spacing, zero overlap with bottom bars)
            Vector2 c = new Vector2(-148f, 165f);
            _btns[0] = MakePowerBtn("GadaBtn",  font, "GADA",  "J",     "icon_gada",  158f, true,  c, _cooldowns[0]);
            _btns[1] = MakePowerBtn("QuakeBtn", font, "QUAKE", "F",     "icon_quake", 108f, false, c + Arc(176f, 186f), _cooldowns[1]);
            _btns[2] = MakePowerBtn("WindBtn",  font, "WIND",  "SPACE", "icon_wind",  108f, false, c + Arc(131f, 186f), _cooldowns[2]);
            _btns[3] = MakePowerBtn("TitanBtn", font, "TITAN", "R",     "icon_titan", 114f, false, c + Arc(86f,  186f), _cooldowns[3]);

            BuildDefeatOverlay(font);
        }

        private void BuildDefeatOverlay(TMP_FontAsset font)
        {
            _defeatOverlayGo = new GameObject("ShoreDefeatOverlay", typeof(RectTransform), typeof(Image));
            _defeatOverlayGo.transform.SetParent(_safe, false);
            RoyalFrame.Fit(_defeatOverlayGo.GetComponent<RectTransform>(), 0f, 0f, 1f, 1f);
            _defeatOverlayGo.GetComponent<Image>().color = new Color(0.03f, 0.01f, 0.02f, 0.78f);

            var card = new GameObject("Card", typeof(RectTransform), typeof(Image));
            card.transform.SetParent(_defeatOverlayGo.transform, false);
            var crt = card.GetComponent<RectTransform>();
            crt.anchorMin = crt.anchorMax = new Vector2(0.5f, 0.5f);
            crt.sizeDelta = new Vector2(680f, 320f);
            card.GetComponent<Image>().color = new Color(0.12f, 0.05f, 0.06f, 0.96f);
            RoyalFrame.Mount(card, RoyalFrame.Kind.Panel);

            var ttl = MakeTmp("Title", card.transform, font, "HANUMAN FALLS", RoyalFrame.Gold, 36f);
            RoyalFrame.Fit(ttl.rectTransform, 0.08f, 0.66f, 0.92f, 0.88f);
            var msg = MakeTmp("Msg", card.transform, font, "Revive on the shore of Lanka or retry the ambush.", RoyalFrame.Ivory, 22f);
            RoyalFrame.Fit(msg.rectTransform, 0.08f, 0.44f, 0.92f, 0.64f);

            var revBtn = MakeDialogButton("ReviveBtn", card.transform, font, "WATCH AD  •  REVIVE",
                new Vector2(0.08f, 0.14f), new Vector2(0.52f, 0.34f), new Color(0.56f, 0.24f, 0.08f, 0.98f));
            var revLbl = revBtn.GetComponentInChildren<TMP_Text>();
            revBtn.onClick.AddListener(() =>
            {
                if (_showingAd) return;
                RewardedAdManager.EnsureInstance();
                if (!RewardedAdManager.IsAdAvailable)
                {
                    RewardedAdManager.Instance.PrepareAd(forceRetry: true);
                    msg.text = "Revive ad not ready yet — retrying now. Tap again in a moment.";
                    if (revLbl) revLbl.text = "LOADING AD…  RETRY";
                    return;
                }
                _showingAd = true;
                RewardedAdManager.Instance.ShowRewardedReviveAd(
                    () => { _showingAd = false; if (revLbl) revLbl.text = "WATCH AD  •  REVIVE"; ReviveHeroOnShore(); },
                    () => { _showingAd = false; msg.text = "Ad closed before completing. Tap again to retry."; if (revLbl) revLbl.text = "WATCH AD  •  REVIVE"; });
            });

            var retryBtn = MakeDialogButton("RetryBtn", card.transform, font, "RETRY BATTLE",
                new Vector2(0.56f, 0.14f), new Vector2(0.92f, 0.34f), new Color(0.22f, 0.11f, 0.12f, 0.98f));
            retryBtn.onClick.AddListener(() =>
            {
                _defeatOverlayGo.SetActive(false);
                StopAllCoroutines();
                BeginBattle(_hero, _driver, _anim, _lens, _arenaCenter, _header, _caption, _controls, _sound, _chime, _impact, _onVictory);
            });

            _defeatOverlayGo.SetActive(false);
        }

        private static Button MakeDialogButton(string name, Transform parent, TMP_FontAsset font, string label, Vector2 aMin, Vector2 aMax, Color bg)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = aMin; rt.anchorMax = aMax; rt.offsetMin = rt.offsetMax = Vector2.zero;
            go.GetComponent<Image>().color = bg;
            RoyalFrame.Mount(go, RoyalFrame.Kind.Key);
            var t = MakeTmp("Label", go.transform, font, label, RoyalFrame.Ivory, 21f);
            RoyalFrame.Fit(t.rectTransform, 0.06f, 0.08f, 0.94f, 0.92f);
            return go.GetComponent<Button>();
        }

        private static Vector2 Arc(float deg, float r) => new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad) * r, Mathf.Sin(deg * Mathf.Deg2Rad) * r);

        private PowerBtn MakePowerBtn(string objName, TMP_FontAsset font, string label, string key, string iconName, float size, bool primary, Vector2 pos, float maxCd)
        {
            var go = new GameObject(objName, typeof(RectTransform));
            go.transform.SetParent(_safe, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(size, size);

            var frame = MakeImg("Frame", rt, Resources.Load<Sprite>(IconDir + (primary ? "btn_fire" : "btn_base")), Color.white);
            RoyalFrame.Fit(frame.rectTransform, 0f, 0f, 1f, 1f);
            var cd = MakeImg("Cooldown", rt, Resources.Load<Sprite>(IconDir + "btn_base"), new Color(0.04f, 0.02f, 0.03f, 0.74f));
            cd.type = Image.Type.Filled; cd.fillMethod = Image.FillMethod.Radial360; cd.fillOrigin = (int)Image.Origin360.Top; cd.fillClockwise = false; cd.fillAmount = 0f;
            RoyalFrame.Fit(cd.rectTransform, 0.06f, 0.06f, 0.94f, 0.94f);
            var icon = MakeImg("Icon", rt, Resources.Load<Sprite>(IconDir + iconName), Color.white);
            float pad = primary ? 0.16f : 0.19f;
            RoyalFrame.Fit(icon.rectTransform, pad, pad + 0.03f, 1f - pad, 1f - pad + 0.03f);
            var cdTxt = MakeTmp("Countdown", rt, font, "", Color.white, size * 0.28f);
            RoyalFrame.Fit(cdTxt.rectTransform, 0.1f, 0.2f, 0.9f, 0.8f);
            cdTxt.enabled = false;

            var pill = new GameObject("Pill", typeof(RectTransform), typeof(Image));
            pill.transform.SetParent(rt, false);
            var pr = pill.GetComponent<RectTransform>();
            pr.anchorMin = new Vector2(-0.10f, -0.22f); pr.anchorMax = new Vector2(1.10f, 0.05f); pr.offsetMin = pr.offsetMax = Vector2.zero;
            pill.GetComponent<Image>().color = new Color(0.10f, 0.05f, 0.06f, 0.88f);
            pill.GetComponent<Image>().raycastTarget = false;
            var ol = pill.AddComponent<Outline>(); ol.effectColor = new Color(1f, 0.80f, 0.40f, 0.82f); ol.effectDistance = new Vector2(1.2f, -1.2f);
            var lbl = MakeTmp("Label", pill.transform, font, label, new Color(1f, 0.94f, 0.78f, 1f), Mathf.Clamp(size * 0.15f, 12f, 18f));
            RoyalFrame.Fit(lbl.rectTransform, 0.05f, 0.05f, 0.95f, 0.95f);

            return new PowerBtn { Rect = rt, Frame = frame, Icon = icon, CooldownFill = cd, Countdown = cdTxt, Label = lbl, MaxCd = maxCd, BaseLabel = label, KeyHint = key };
        }

        private static Image MakeFillBar(Transform parent, Vector2 aMin, Vector2 aMax, Color col)
        {
            var bg = new GameObject("BarBg", typeof(RectTransform), typeof(Image));
            bg.transform.SetParent(parent, false);
            var bgr = bg.GetComponent<RectTransform>();
            bgr.anchorMin = aMin; bgr.anchorMax = aMax; bgr.offsetMin = bgr.offsetMax = Vector2.zero;
            bg.GetComponent<Image>().color = new Color(0.22f, 0.12f, 0.12f, 1f);
            var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fill.transform.SetParent(bg.transform, false);
            RoyalFrame.Fit(fill.GetComponent<RectTransform>(), 0f, 0f, 1f, 1f);
            var img = fill.GetComponent<Image>();
            img.sprite = GetSolidSprite();
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillOrigin = (int)Image.OriginHorizontal.Left;
            img.color = col;
            img.raycastTarget = false;
            return img;
        }

        private static Image MakeImg(string name, Transform parent, Sprite spr, Color col)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = spr; img.color = col; img.preserveAspect = true; img.raycastTarget = false;
            return img;
        }

        private static TMP_Text MakeTmp(string name, Transform parent, TMP_FontAsset font, string text, Color col, float maxSize)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<TextMeshProUGUI>();
            if (font != null) t.font = font;
            t.text = text; t.color = col; t.fontStyle = FontStyles.Bold; t.alignment = TextAlignmentOptions.Center;
            t.enableAutoSizing = true; t.fontSizeMin = 10f; t.fontSizeMax = maxSize; t.raycastTarget = false;
            return t;
        }

        private static void PlayBurstSafe(string name, Vector3 pos, float scale, Color tint, float dur)
        {
            try { DivineCombatVfxRuntime.Instance.PlayBurst(dur, name, pos, Quaternion.identity, scale, tint); }
            catch { }
        }
    }
}
