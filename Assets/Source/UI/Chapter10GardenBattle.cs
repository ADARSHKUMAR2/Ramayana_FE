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
    /// <summary>
    /// Handles Lord Hanuman's two action battles in Chapter X (Ashoka Vatika & Lanka Dahan):
    ///   1. Ashoka Vatika Stand (2 waves right after receiving the Chudamani)
    ///   2. Court of Lanka Breakout (explosive blazing-tail fight after breaking Ravana's bonds)
    /// Reuses our 3 Blender-sculpted Lanka Rakshasa prefabs, RoyalMobileBattleControls medallions,
    /// leak-free DivineCombatVfxRuntime.PlayBurst VFX, guaranteed working Filled health bars,
    /// and Watch-Ad-to-Revive / Retry Battle support.
    /// </summary>
    public sealed class Chapter10GardenBattle : MonoBehaviour
    {
        public GameObject sentinelPrefab;
        public GameObject mayaviPrefab;
        public GameObject asuraPrefab;

        private sealed class Unit
        {
            public GameObject Go;
            public Transform Model;
            public Transform ArmL, ArmR, Orb1, Orb2, HpBar;
            public Quaternion ArmLBase, ArmRBase;
            public Image HpFill;
            public LankaEnemyAnimator Anim;
            public LankaEnemyType Type;
            public float Hp, MaxHp, NextAttack, StunTimer, WalkPhase;
            public bool IsBusy, Dead;
            public Vector3 BaseLocalPos;
            public Color Accent;
        }

        private bool _active, _defeated, _showingAd, _baseScaleCaptured;
        private bool _fieryTailMode;
        private bool _isAttacking, _isDashing;
        private int _comboStep;
        private float _comboResetAt;
        private float _hp, _maxHp = 120f, _invulnUntil;
        private float _hitStopUntil, _shakeTrauma, _shakePhase;
        private readonly float[] _readyAt = new float[3]; // 0=Gada, 1=Dash, 2=Quake/AgniSlam
        private readonly float[] _cds = { 0.34f, 2.8f, 4.8f };
        private readonly List<Unit> _enemies = new();

        private Transform _hero;
        private Animator _anim;
        private Camera _lens;
        private TMP_Text _header, _caption, _controls;
        private AudioSource _sound;
        private AudioClip _bell, _alarm;
        private Vector3 _center, _heroBaseScale, _camEye, _camOffset;
        private float _xHalf, _zHalf;
        private string _battleTitle;
        private (string waveTitle, LankaEnemyType[] roster)[] _waves;

        private RoyalMobileBattleControls _mobile;
        private GameObject _uiGo, _bossBarGo, _defeatGo;
        private RectTransform _safe;
        private Image _heroHpFill, _bossBarFill;
        private TMP_Text _heroHpText, _bossBarText;
        private static Sprite _solidWhite;

        private static Sprite GetSolidSprite()
        {
            if (_solidWhite == null)
            {
                _solidWhite = Sprite.Create(
                    Texture2D.whiteTexture,
                    new Rect(0f, 0f, Texture2D.whiteTexture.width, Texture2D.whiteTexture.height),
                    new Vector2(0.5f, 0.5f));
            }
            return _solidWhite;
        }

        public IEnumerator RunBattle(
            string battleTitle,
            Transform hero,
            Animator anim,
            Camera lens,
            Vector3 arenaCenter,
            float xHalf,
            float zHalf,
            Vector3 camOffset,
            bool fieryTailMode,
            TMP_Text header,
            TMP_Text caption,
            TMP_Text controls,
            AudioSource sound,
            AudioClip bell,
            AudioClip alarm,
            (string waveTitle, LankaEnemyType[] roster)[] waves)
        {
            _battleTitle = battleTitle;
            _hero = hero;
            _anim = anim;
            _lens = lens;
            _center = arenaCenter;
            _xHalf = xHalf;
            _zHalf = zHalf;
            _camOffset = camOffset;
            _fieryTailMode = fieryTailMode;
            _header = header;
            _caption = caption;
            _controls = controls;
            _sound = sound;
            _bell = bell;
            _alarm = alarm;
            _waves = waves;

            if (!_baseScaleCaptured) { _heroBaseScale = _hero.localScale; _baseScaleCaptured = true; }
            BuildUi();
            _mobile = RoyalMobileBattleControls.Install(transform, _controls != null ? _controls.font : null);
            _mobile.ConfigureSlots(
                "GADA", "icon_ch12_gada",
                "DASH", "icon_ch14_dodge",
                _fieryTailMode ? "AGNI SLAM" : "QUAKE", "icon_ch12_quake",
                _fieryTailMode);
            _mobile.SetJoystickVisible(true);

            var hud = FindAnyObjectByType<ChapterHud>();
            if (hud != null) hud.SetBattleMode(true);
            GameAudioManager.Instance?.SetMood(MusicMood.Battle);
            GameAudioManager.Instance?.PlayShankha(0.80f);

            bool completed = false;
            while (!completed)
            {
                ResetEncounterState();
                yield return new WaitForSeconds(0.9f);

                bool failed = false;
                for (int w = 0; w < _waves.Length; w++)
                {
                    if (_header != null) _header.text = _waves[w].waveTitle;
                    if (w > 0)
                    {
                        GameAudioManager.Instance?.SetMood(MusicMood.Boss);
                        GameAudioManager.Instance?.PlayShankha(0.85f);
                    }
                    else if (_sound != null && _bell != null) _sound.PlayOneShot(_bell, 0.55f);
                    SpawnWave(_waves[w].roster);

                    while (AliveCount() > 0)
                    {
                        if (_defeated)
                        {
                            // Wait for player to pick Watch Ad to Revive or Retry Battle
                            while (_defeated && _active) yield return null;
                            if (!_active) { failed = true; break; }
                        }
                        yield return null;
                    }
                    if (failed) break;
                    if (w < _waves.Length - 1)
                    {
                        if (_caption != null) _caption.text = "Wave defeated! More warriors approach!";
                        yield return new WaitForSeconds(1.0f);
                    }
                }
                completed = !failed;
            }

            _active = false;
            _mobile.SetVisible(false);
            if (_uiGo != null) _uiGo.SetActive(false);
            if (_defeatGo != null) _defeatGo.SetActive(false);
            if (hud != null) hud.SetBattleMode(false);
            GameAudioManager.Instance?.PlayVictoryGong(0.88f);
            GameAudioManager.Instance?.SetMood(MusicMood.Exploration);
            ClearEnemies();
            _hero.localScale = _heroBaseScale;
        }

        private void ResetEncounterState()
        {
            ClearEnemies();
            _hero.localScale = _heroBaseScale;
            _hero.position = new Vector3(_center.x, _center.y, _center.z - Mathf.Min(3.4f, _zHalf * 0.55f));
            _hero.rotation = Quaternion.identity;
            _camEye = _hero.position + _camOffset;
            _hp = _maxHp;
            _invulnUntil = Time.time + 1.1f;
            _comboStep = 0;
            _isAttacking = _isDashing = _defeated = _showingAd = false;
            _active = true;
            for (int i = 0; i < 3; i++) _readyAt[i] = 0f;
            if (_anim != null) { _anim.Rebind(); _anim.SetBool("IsGrounded", true); _anim.Update(0f); }
            if (_uiGo != null) _uiGo.SetActive(true);
            if (_defeatGo != null) _defeatGo.SetActive(false);
            _mobile?.SetVisible(true);
            if (_header != null) _header.text = _battleTitle;
            if (_caption != null) _caption.text = _fieryTailMode
                ? "Your blazing tail empowers every strike! Break free from Ravana's court!"
                : "Stand your ground in Ashoka Vatika! Defeat Ravana's guards!";
            if (_controls != null) _controls.text = Touchscreen.current != null
                ? ""
                : "WASD   Move     •     J / LMB   Gada     •     SPACE   Wind Dash     •     F   " + (_fieryTailMode ? "Agni Slam" : "Quake");
            PlayBurstSafe("MechanismActivation", _hero.position + Vector3.up * 0.2f, 1.3f,
                _fieryTailMode ? new Color(1f, 0.48f, 0.12f) : new Color(1f, 0.78f, 0.24f), 1.1f);
        }

        private void SpawnWave(LankaEnemyType[] roster)
        {
            for (int i = 0; i < roster.Length; i++)
            {
                float spread = roster.Length == 1 ? 0f : (i - (roster.Length - 1) * 0.5f);
                float maxX = Mathf.Max(0.8f, _xHalf - 0.6f);
                float ox = Mathf.Clamp(spread * 2.4f, -maxX, maxX);
                float oz = Mathf.Min(_zHalf - 0.9f, 4.4f + Mathf.Abs(spread) * 0.8f);
                Vector3 pos = new Vector3(_center.x + ox, _center.y, _center.z + oz);
                Color acc = AccentFor(roster[i]);
                PlayBurstSafe("AstralChargeSigil", pos + Vector3.up * 0.8f, 1.15f, acc, 0.8f);
                SpawnUnit(roster[i], pos, acc);
            }
        }

        private void SpawnUnit(LankaEnemyType type, Vector3 pos, Color accent)
        {
            GameObject prefab = type == LankaEnemyType.Sentinel ? sentinelPrefab
                              : type == LankaEnemyType.Mayavi ? mayaviPrefab
                              : asuraPrefab;
            if (prefab == null) return;

            var go = Instantiate(prefab, pos, Quaternion.LookRotation(_hero.position - pos));
            var model = go.transform.Find("Model") ?? go.transform;
            float maxHp = type == LankaEnemyType.Sentinel ? 64f : type == LankaEnemyType.Mayavi ? 56f : 165f;
            Image fill = null;
            foreach (var img in go.GetComponentsInChildren<Image>(true))
                if (img.name == "Fill") { fill = img; break; }
            if (fill != null)
            {
                if (fill.sprite == null) fill.sprite = GetSolidSprite();
                fill.type = Image.Type.Filled;
                fill.fillMethod = Image.FillMethod.Horizontal;
                fill.fillOrigin = (int)Image.OriginHorizontal.Left;
                fill.fillAmount = 1f;
            }
            var anim = go.GetComponent<LankaEnemyAnimator>() ?? go.AddComponent<LankaEnemyAnimator>();
            anim.Init(type);

            var unit = new Unit
            {
                Go = go,
                Model = model,
                ArmL = FindPart(model, "_ArmL"),
                ArmR = FindPart(model, "_ArmR"),
                Orb1 = FindPart(model, "_Brazier1"),
                Orb2 = FindPart(model, "_Brazier2"),
                HpBar = go.transform.Find("WorldHealthBar"),
                HpFill = fill,
                Anim = anim,
                Type = type,
                Hp = maxHp,
                MaxHp = maxHp,
                NextAttack = Time.time + UnityEngine.Random.Range(0.9f, 1.6f),
                BaseLocalPos = model.localPosition,
                Accent = accent
            };
            if (unit.ArmL != null) unit.ArmLBase = unit.ArmL.localRotation;
            if (unit.ArmR != null) unit.ArmRBase = unit.ArmR.localRotation;
            _enemies.Add(unit);
        }

        private int AliveCount()
        {
            int n = 0;
            for (int i = 0; i < _enemies.Count; i++) if (!_enemies[i].Dead) n++;
            return n;
        }

        private void ClearEnemies()
        {
            foreach (var e in _enemies) if (e?.Go != null) Destroy(e.Go);
            _enemies.Clear();
        }

        private Vector3 ClampArena(Vector3 p)
        {
            p.x = Mathf.Clamp(p.x, _center.x - _xHalf, _center.x + _xHalf);
            p.z = Mathf.Clamp(p.z, _center.z - _zHalf, _center.z + _zHalf);
            p.y = _center.y;
            return p;
        }

        private void Update()
        {
            if (!_active || _hero == null) return;
            UpdateCamera(Time.unscaledDeltaTime);
            if (_defeated || Time.unscaledTime < _hitStopUntil) return;

            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            _mobile?.PollInput();
            var k = Keyboard.current;
            var m = Mouse.current;
            Vector2 move = k == null ? Vector2.zero : new Vector2(k.dKey.ReadValue() - k.aKey.ReadValue(), k.wKey.ReadValue() - k.sKey.ReadValue());
            bool atk = (k != null && k.jKey.wasPressedThisFrame) || (m != null && m.leftButton.wasPressedThisFrame && Touchscreen.current == null);
            bool dash = k != null && k.spaceKey.wasPressedThisFrame;
            bool slam = k != null && k.fKey.wasPressedThisFrame;

            if (_mobile != null && Touchscreen.current != null)
            {
                if (_mobile.Move.sqrMagnitude > 0.001f) move = _mobile.Move;
                atk |= _mobile.PrimaryPressed;
                dash |= _mobile.GuardPressed;
                slam |= _mobile.SpecialPressed;
            }
            move = Vector2.ClampMagnitude(move, 1f);

            if (!_isDashing)
            {
                Vector3 dir = new Vector3(move.x, 0f, move.y);
                if (dir.sqrMagnitude > 0.01f)
                {
                    float spd = _isAttacking ? 2.8f : 6.6f;
                    _hero.position = ClampArena(_hero.position + dir * (spd * dt));
                    _hero.rotation = Quaternion.Slerp(_hero.rotation, Quaternion.LookRotation(dir), dt * 14f);
                }
                if (_anim != null) _anim.SetFloat("MoveSpeed", dir.magnitude, 0.08f, dt);
            }

            if (!_isAttacking && !_isDashing)
            {
                if (atk && Time.time >= _readyAt[0]) StartCoroutine(GadaRoutine());
                else if (dash && Time.time >= _readyAt[1]) StartCoroutine(DashRoutine(move));
                else if (slam && Time.time >= _readyAt[2]) StartCoroutine(SlamRoutine());
            }

            if (_mobile != null)
            {
                _mobile.SetCooldown(0, Mathf.Max(0f, _readyAt[0] - Time.time), _cds[0]);
                _mobile.SetCooldown(1, Mathf.Max(0f, _readyAt[1] - Time.time), _cds[1], _isDashing);
                _mobile.SetCooldown(2, Mathf.Max(0f, _readyAt[2] - Time.time), _cds[2]);
            }

            TickEnemies(dt);
            UpdateMeters();
        }

        private IEnumerator GadaRoutine()
        {
            _isAttacking = true;
            if (Time.time > _comboResetAt) _comboStep = 0;
            _comboStep = (_comboStep % 3) + 1;
            _comboResetAt = Time.time + 1.0f;
            _readyAt[0] = Time.time + (_comboStep == 3 ? 0.52f : _cds[0]);

            _anim?.SetTrigger("Attack");
            Unit target = Nearest(5.2f);
            if (target != null)
            {
                Vector3 to = target.Go.transform.position - _hero.position; to.y = 0f;
                if (to.sqrMagnitude > 0.05f) _hero.rotation = Quaternion.LookRotation(to.normalized);
            }
            Color fx = _fieryTailMode ? new Color(1f, 0.44f, 0.12f) : new Color(1f, 0.84f, 0.30f);
            Vector3 hitCenter = _hero.position + _hero.forward * 2.0f;
            PlayBurstSafe("BladeSlashArc", hitCenter + Vector3.up * 1.15f, _comboStep == 3 ? 1.45f : 1.15f, fx, 0.45f);
            GameAudioManager.Instance?.PlayGadaHit(_comboStep == 3 ? 0.92f : 0.68f);

            float dmg = (_comboStep == 3 ? 34f : 23f) + (_fieryTailMode ? 8f : 0f);
            int hits = DamageRadius(hitCenter, _comboStep == 3 ? 4.0f : 3.3f, dmg, _comboStep == 3 ? 4.2f : 1.5f, _comboStep == 3 ? 0.6f : 0.25f,
                _comboStep != 3 ? Astra.None : _fieryTailMode ? Astra.Agneya : Astra.Vayavya);
            if (hits > 0)
            {
                GameAudioManager.Instance?.PlayEnemyHit(0.72f);
                PlayBurstSafe("DirectionalSparkShower", hitCenter + Vector3.up * 1.1f, 1.0f, fx, 0.45f);
                Feel(_comboStep == 3 ? 0.25f : 0.12f, _comboStep == 3 ? 0.06f : 0.03f);
            }
            yield return new WaitForSeconds(_comboStep == 3 ? 0.32f : 0.20f);
            _isAttacking = false;
        }

        private IEnumerator DashRoutine(Vector2 move)
        {
            _isDashing = true;
            _readyAt[1] = Time.time + _cds[1];
            _invulnUntil = Mathf.Max(_invulnUntil, Time.time + 0.50f);
            Vector3 dir = move.sqrMagnitude > 0.05f ? new Vector3(move.x, 0f, move.y).normalized : _hero.forward;
            _hero.rotation = Quaternion.LookRotation(dir);
            Color fx = _fieryTailMode ? new Color(1f, 0.52f, 0.16f) : new Color(0.46f, 0.92f, 1f);
            PlayBurstSafe("FlameStreamBlast", _hero.position + Vector3.up * 1.0f, 1.2f, fx, 0.65f);
            DivineCombatVfxRuntime.Instance.SpawnGroundDustRing(_hero.position, 2.5f, 0.42f, fx);
            GameAudioManager.Instance?.PlayWindDash(0.82f);

            var hit = new HashSet<Unit>();
            for (float t = 0f; t < 0.26f; t += Time.deltaTime)
            {
                _hero.position = ClampArena(_hero.position + dir * (19f * Time.deltaTime));
                foreach (var e in _enemies)
                {
                    if (e.Dead || hit.Contains(e)) continue;
                    if (Vector3.Distance(_hero.position, e.Go.transform.position) <= 2.8f)
                    {
                        hit.Add(e);
                        HitUnit(e, _fieryTailMode ? 28f : 20f, dir * 5.0f, 0.7f, _fieryTailMode ? Astra.Agneya : Astra.Vayavya);
                    }
                }
                yield return null;
            }
            _isDashing = false;
        }

        private IEnumerator SlamRoutine()
        {
            _isAttacking = true;
            _readyAt[2] = Time.time + _cds[2];
            _anim?.SetTrigger("Attack");
            Vector3 start = _hero.position;
            for (float t = 0f; t < 0.28f; t += Time.deltaTime)
            {
                _hero.position = new Vector3(start.x, _center.y + Mathf.Sin(t / 0.28f * Mathf.PI) * 2.0f, start.z);
                yield return null;
            }
            _hero.position = new Vector3(_hero.position.x, _center.y, _hero.position.z);
            Color fx = _fieryTailMode ? new Color(1f, 0.36f, 0.10f) : new Color(1f, 0.72f, 0.18f);
            float rad = _fieryTailMode ? 6.8f : 5.6f;
            PlayBurstSafe(_fieryTailMode ? "RakshasaInfernoSlam" : "HeavyGroundSlam", _hero.position, 1.45f, fx, 1.25f);
            DivineCombatVfxRuntime.Instance.SpawnHeavyGroundSlam(_hero.position, rad, fx);
            GameAudioManager.Instance?.PlayQuakeSlam(0.95f);
            int hits = DamageRadius(_hero.position, rad, _fieryTailMode ? 52f : 42f, 5.2f, 1.3f, _fieryTailMode ? Astra.Agneya : Astra.Garuda);
            Feel(hits > 0 ? 0.42f : 0.26f, hits > 0 ? 0.08f : 0.04f);
            yield return new WaitForSeconds(0.26f);
            _isAttacking = false;
        }

        private int DamageRadius(Vector3 origin, float rad, float dmg, float knock, float stun, Astra element)
        {
            int n = 0;
            foreach (var e in _enemies)
            {
                if (e.Dead) continue;
                Vector3 d = e.Go.transform.position - origin; d.y = 0f;
                if (d.magnitude > rad) continue;
                n++;
                HitUnit(e, dmg, (d.sqrMagnitude > 0.01f ? d.normalized : _hero.forward) * knock, stun, element);
            }
            return n;
        }

        private void HitUnit(Unit e, float dmg, Vector3 push, float stun, Astra element)
        {
            e.Hp = Mathf.Max(0f, e.Hp - dmg);
            e.StunTimer = Mathf.Max(e.StunTimer, stun);
            e.Anim?.TriggerHit();
            BattleSpectacle.Strike(_lens,e.Go.transform.position,element,e.Hp<=0f);
            if (e.HpFill != null) e.HpFill.fillAmount = Mathf.Clamp01(e.Hp / Mathf.Max(1f, e.MaxHp));
            e.Go.transform.position = ClampArena(e.Go.transform.position + push * 0.4f);
            PlayBurstSafe("CombatHitSpark", e.Go.transform.position + Vector3.up * 1.25f, 0.9f, e.Accent, 0.5f);
            if (e.Hp <= 0f)
            {
                e.Dead = true;
                e.Anim?.TriggerDeath();
                GameAudioManager.Instance?.PlayEnemyDefeat(0.82f);
                PlayBurstSafe("CombatDefeatBurst", e.Go.transform.position + Vector3.up * 1.2f, 1.3f, e.Accent, 1.25f);
                DivineCombatVfxRuntime.Instance.SpawnShockwaveDome(e.Go.transform.position, e.Accent, 2.8f);
                Destroy(e.Go, 0.62f);
            }
        }

        private Unit Nearest(float maxDist)
        {
            Unit best = null; float bestSq = maxDist * maxDist;
            foreach (var e in _enemies)
            {
                if (e.Dead) continue;
                float sq = (e.Go.transform.position - _hero.position).sqrMagnitude;
                if (sq < bestSq) { bestSq = sq; best = e; }
            }
            return best;
        }

        private void TickEnemies(float dt)
        {
            float t = Time.time;
            for (int i = 0; i < _enemies.Count; i++)
            {
                var e = _enemies[i];
                if (e.Dead || e.Go == null) continue;
                if (e.HpBar != null && _lens != null)
                {
                    Vector3 away = e.HpBar.position - _lens.transform.position;
                    if (away.sqrMagnitude > 0.001f) e.HpBar.rotation = Quaternion.LookRotation(away);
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
                if (dist > 0.05f) e.Go.transform.rotation = Quaternion.Slerp(e.Go.transform.rotation, Quaternion.LookRotation(to.normalized), dt * 6f);

                float pref = e.Type == LankaEnemyType.Mayavi ? 5.2f : e.Type == LankaEnemyType.Asura ? 3.1f : 2.3f;
                float spd = e.Type == LankaEnemyType.Sentinel ? 4.0f : 2.4f;
                Vector3 mv = dist > pref ? to.normalized * spd : Vector3.zero;
                e.Anim?.SetLocomotion(mv.sqrMagnitude > 0.01f);
                for (int j = 0; j < _enemies.Count; j++)
                {
                    if (i == j || _enemies[j].Dead || _enemies[j].Go == null) continue;
                    Vector3 away = e.Go.transform.position - _enemies[j].Go.transform.position; away.y = 0f;
                    float minG = (e.Type == LankaEnemyType.Asura || _enemies[j].Type == LankaEnemyType.Asura) ? 3.2f : 2.2f;
                    float d = away.magnitude;
                    if (d < minG) mv += (d > 0.01f ? away / d : new Vector3(i < j ? -1f : 1f, 0f, 0f)) * ((minG - d) * 3.5f);
                }
                if (mv.sqrMagnitude > 0.001f) e.Go.transform.position = ClampArena(e.Go.transform.position + mv * dt);

                if (t >= e.NextAttack)
                {
                    e.NextAttack = t + (e.Type == LankaEnemyType.Asura ? 3.3f : 2.8f);
                    StartCoroutine(EnemyAttack(e));
                }
            }
        }

        private IEnumerator EnemyAttack(Unit e)
        {
            e.IsBusy = true;
            e.Anim?.TriggerWindup();
            if (e.Type == LankaEnemyType.Mayavi)
            {
                Vector3 target = _hero.position;
                DivineCombatVfxRuntime.Instance.SpawnMandalaPulse(target, e.Accent, 2.5f, 0.95f);
                yield return new WaitForSeconds(0.95f);
                if (!e.Dead && !_defeated && _active)
                {
                    e.Anim?.TriggerStrike();
                    PlayBurstSafe("RakshasaInfernoSlam", target, 0.75f, e.Accent, 0.85f);
                    if (Vector3.Distance(_hero.position, target) <= 2.1f) HurtHero(10f);
                    yield return new WaitForSeconds(0.24f);
                }
            }
            else if (e.Type == LankaEnemyType.Asura)
            {
                Vector3 p = e.Go.transform.position;
                DivineCombatVfxRuntime.Instance.SpawnMandalaPulse(p, e.Accent, 4.4f, 1.0f);
                PlayBurstSafe("PerilDangerFlash", p + Vector3.up * 1.4f, 0.95f, e.Accent, 0.7f);
                yield return new WaitForSeconds(1.0f);
                if (!e.Dead && !_defeated && _active)
                {
                    e.Anim?.TriggerStrike();
                    PlayBurstSafe("HeavyGroundSlam", p, 1.1f, e.Accent, 1.0f);
                    DivineCombatVfxRuntime.Instance.SpawnHeavyGroundSlam(p, 4.2f, e.Accent);
                    if (Vector3.Distance(_hero.position, p) <= 4.0f) HurtHero(15f);
                    yield return new WaitForSeconds(0.28f);
                }
            }
            else
            {
                Vector3 dir = (_hero.position - e.Go.transform.position); dir.y = 0f; dir.Normalize();
                PlayBurstSafe("PerilDangerFlash", e.Go.transform.position + Vector3.up * 1.15f, 0.7f, e.Accent, 0.45f);
                yield return new WaitForSeconds(0.55f);
                if (!e.Dead && !_defeated && _active)
                {
                    e.Anim?.TriggerStrike();
                    e.Go.transform.position = ClampArena(e.Go.transform.position + dir * 1.4f);
                    if (Vector3.Distance(_hero.position, e.Go.transform.position) <= 2.5f) HurtHero(7f);
                    yield return new WaitForSeconds(0.22f);
                }
            }
            e.Anim?.EndAttack();
            e.IsBusy = false;
        }

        private void HurtHero(float dmg)
        {
            if (_defeated || Time.time < _invulnUntil) return;
            _hp = Mathf.Max(0f, _hp - dmg);
            _anim?.SetTrigger("Hit");
            BattleSpectacle.Spark(_lens,_hero.position+Vector3.up,LankaDuelParticles.Fire);
            GameAudioManager.Instance?.PlayHeroHit(0.76f);
            Feel(0.22f, 0.035f);
            if (_hp <= 0f)
            {
                _defeated = true;
                _anim?.SetTrigger("Defeat");
                _mobile?.SetVisible(false);
                if (_defeatGo != null) _defeatGo.SetActive(true);
            }
        }

        private void ReviveHere()
        {
            _hp = _maxHp;
            _invulnUntil = Time.time + 3.0f;
            _defeated = false;
            if (_anim != null) { _anim.Rebind(); _anim.SetBool("IsGrounded", true); _anim.Update(0f); }
            if (_defeatGo != null) _defeatGo.SetActive(false);
            _mobile?.SetVisible(true);
            PlayBurstSafe("MechanismActivation", _hero.position, 1.4f, new Color(1f, 0.84f, 0.28f), 1.2f);
        }

        private void Feel(float trauma, float stop)
        {
            _shakeTrauma = Mathf.Clamp01(_shakeTrauma + trauma);
            _hitStopUntil = Mathf.Max(_hitStopUntil, Time.unscaledTime + stop);
        }

        private void UpdateCamera(float udt)
        {
            if (_lens == null || _hero == null) return;
            _camEye = Vector3.Lerp(_camEye, _hero.position + _camOffset, 1f - Mathf.Exp(-7f * udt));
            Vector3 shake = Vector3.zero;
            if (_shakeTrauma > 0f)
            {
                _shakeTrauma = Mathf.Max(0f, _shakeTrauma - udt * 2.2f);
                _shakePhase += udt * 38f;
                float s = _shakeTrauma * _shakeTrauma * 0.45f;
                shake = new Vector3(Mathf.Sin(_shakePhase * 1.7f) * s, Mathf.Sin(_shakePhase * 2.3f) * s, 0f);
            }
            _lens.transform.position = _camEye + shake;
            _lens.transform.LookAt(_hero.position + Vector3.up * 1.3f);
            _lens.fieldOfView = Mathf.Lerp(_lens.fieldOfView, _isDashing ? 64f : 52f, udt * 6f);
        }

        private void UpdateMeters()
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
                    if (_bossBarText != null) _bossBarText.SetText("AKSHAKUMARA'S CHAMPION  •  {0:0}/{1:0}", boss.Hp, boss.MaxHp);
                }
            }
        }

        private void BuildUi()
        {
            if (_uiGo != null) return;
            var font = _controls != null ? _controls.font : null;
            _uiGo = new GameObject("Ch10BattleUI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var c = _uiGo.GetComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 140;
            var sc = _uiGo.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920f, 1080f); sc.matchWidthOrHeight = 0.5f;
            _safe = new GameObject("Safe", typeof(RectTransform)).GetComponent<RectTransform>();
            _safe.SetParent(_uiGo.transform, false);
            RoyalFrame.Fit(_safe, 0f, 0f, 1f, 1f);

            var hpBox = new GameObject("HanumanHP", typeof(RectTransform), typeof(Image));
            hpBox.transform.SetParent(_safe, false);
            var hr = hpBox.GetComponent<RectTransform>(); hr.anchorMin = hr.anchorMax = new Vector2(0f, 1f); hr.pivot = new Vector2(0f, 1f); hr.anchoredPosition = new Vector2(28f, -24f); hr.sizeDelta = new Vector2(360f, 66f);
            hpBox.GetComponent<Image>().color = new Color(0.10f, 0.05f, 0.06f, 0.90f); RoyalFrame.Mount(hpBox, RoyalFrame.Kind.Key);
            _heroHpFill = MakeBar(hpBox.transform, new Vector2(0.05f, 0.16f), new Vector2(0.95f, 0.42f), new Color(1f, 0.72f, 0.18f));
            _heroHpText = MakeTxt("Text", hpBox.transform, font, "HANUMAN   120 / 120", RoyalFrame.Ivory, 20f);
            RoyalFrame.Fit(_heroHpText.rectTransform, 0.05f, 0.45f, 0.95f, 0.92f);

            _bossBarGo = new GameObject("BossHP", typeof(RectTransform), typeof(Image));
            _bossBarGo.transform.SetParent(_safe, false);
            var br = _bossBarGo.GetComponent<RectTransform>(); br.anchorMin = br.anchorMax = new Vector2(0.5f, 1f); br.pivot = new Vector2(0.5f, 1f); br.anchoredPosition = new Vector2(0f, -102f); br.sizeDelta = new Vector2(540f, 58f);
            _bossBarGo.GetComponent<Image>().color = new Color(0.12f, 0.04f, 0.05f, 0.92f); RoyalFrame.Mount(_bossBarGo, RoyalFrame.Kind.Key);
            _bossBarFill = MakeBar(_bossBarGo.transform, new Vector2(0.04f, 0.16f), new Vector2(0.96f, 0.44f), new Color(0.96f, 0.24f, 0.14f));
            _bossBarText = MakeTxt("Text", _bossBarGo.transform, font, "CHAMPION", RoyalFrame.Gold, 19f);
            RoyalFrame.Fit(_bossBarText.rectTransform, 0.04f, 0.46f, 0.96f, 0.92f);
            _bossBarGo.SetActive(false);

            _defeatGo = new GameObject("DefeatOverlay", typeof(RectTransform), typeof(Image));
            _defeatGo.transform.SetParent(_safe, false); RoyalFrame.Fit(_defeatGo.GetComponent<RectTransform>(), 0f, 0f, 1f, 1f);
            _defeatGo.GetComponent<Image>().color = new Color(0.03f, 0.01f, 0.02f, 0.78f);
            var card = new GameObject("Card", typeof(RectTransform), typeof(Image));
            card.transform.SetParent(_defeatGo.transform, false);
            var cr = card.GetComponent<RectTransform>(); cr.anchorMin = cr.anchorMax = new Vector2(0.5f, 0.5f); cr.sizeDelta = new Vector2(680f, 320f);
            card.GetComponent<Image>().color = new Color(0.12f, 0.05f, 0.06f, 0.96f); RoyalFrame.Mount(card, RoyalFrame.Kind.Panel);
            var ttl = MakeTxt("Title", card.transform, font, "HANUMAN FALLS", RoyalFrame.Gold, 36f); RoyalFrame.Fit(ttl.rectTransform, 0.08f, 0.66f, 0.92f, 0.88f);
            var msg = MakeTxt("Msg", card.transform, font, "Rise again to defend Sita and break free from Lanka.", RoyalFrame.Ivory, 22f); RoyalFrame.Fit(msg.rectTransform, 0.08f, 0.44f, 0.92f, 0.64f);
            var rev = MakeBtn("ReviveBtn", card.transform, font, "WATCH AD  •  REVIVE", new Vector2(0.08f, 0.14f), new Vector2(0.52f, 0.34f), new Color(0.56f, 0.24f, 0.08f, 0.98f));
            var revLbl = rev.GetComponentInChildren<TMP_Text>();
            rev.onClick.AddListener(() => {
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
                    () => { _showingAd = false; if (revLbl) revLbl.text = "WATCH AD  •  REVIVE"; ReviveHere(); },
                    () => { _showingAd = false; msg.text = "Ad closed before completing. Tap again to retry."; if (revLbl) revLbl.text = "WATCH AD  •  REVIVE"; });
            });
            var retry = MakeBtn("RetryBtn", card.transform, font, "RETRY BATTLE", new Vector2(0.56f, 0.14f), new Vector2(0.92f, 0.34f), new Color(0.22f, 0.11f, 0.12f, 0.98f));
            retry.onClick.AddListener(() => { _defeated = false; _active = false; });
            _defeatGo.SetActive(false);
        }

        private static Image MakeBar(Transform parent, Vector2 aMin, Vector2 aMax, Color col)
        {
            var bg = new GameObject("BarBg", typeof(RectTransform), typeof(Image));
            bg.transform.SetParent(parent, false);
            var br = bg.GetComponent<RectTransform>(); br.anchorMin = aMin; br.anchorMax = aMax; br.offsetMin = br.offsetMax = Vector2.zero;
            bg.GetComponent<Image>().color = new Color(0.22f, 0.12f, 0.12f, 1f);
            var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fill.transform.SetParent(bg.transform, false); RoyalFrame.Fit(fill.GetComponent<RectTransform>(), 0f, 0f, 1f, 1f);
            var img = fill.GetComponent<Image>();
            img.sprite = GetSolidSprite(); img.type = Image.Type.Filled; img.fillMethod = Image.FillMethod.Horizontal; img.fillOrigin = (int)Image.OriginHorizontal.Left; img.color = col; img.raycastTarget = false;
            return img;
        }

        private static Button MakeBtn(string name, Transform parent, TMP_FontAsset font, string label, Vector2 aMin, Vector2 aMax, Color bg)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>(); rt.anchorMin = aMin; rt.anchorMax = aMax; rt.offsetMin = rt.offsetMax = Vector2.zero;
            go.GetComponent<Image>().color = bg; RoyalFrame.Mount(go, RoyalFrame.Kind.Key);
            var t = MakeTxt("Label", go.transform, font, label, RoyalFrame.Ivory, 21f); RoyalFrame.Fit(t.rectTransform, 0.06f, 0.08f, 0.94f, 0.92f);
            return go.GetComponent<Button>();
        }

        private static TMP_Text MakeTxt(string name, Transform parent, TMP_FontAsset font, string text, Color col, float max)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<TextMeshProUGUI>();
            if (font != null) t.font = font;
            t.text = text; t.color = col; t.fontStyle = FontStyles.Bold; t.alignment = TextAlignmentOptions.Center;
            t.enableAutoSizing = true; t.fontSizeMin = 10f; t.fontSizeMax = max; t.raycastTarget = false;
            return t;
        }

        private static Color AccentFor(LankaEnemyType t) => t switch
        {
            LankaEnemyType.Sentinel => new Color(1f, 0.36f, 0.12f),
            LankaEnemyType.Mayavi => new Color(0.76f, 0.30f, 1f),
            _ => new Color(1f, 0.22f, 0.10f)
        };

        private static Transform FindPart(Transform root, string tok)
        {
            if (root == null) return null;
            if (root.name.Contains(tok)) return root;
            for (int i = 0; i < root.childCount; i++) { var h = FindPart(root.GetChild(i), tok); if (h != null) return h; }
            return null;
        }

        private static void PlayBurstSafe(string name, Vector3 pos, float scale, Color tint, float dur)
        {
            try { DivineCombatVfxRuntime.Instance.PlayBurst(dur, name, pos, Quaternion.identity, scale, tint); }
            catch { }
        }

        private void OnDestroy()
        {
            ClearEnemies();
            if (_uiGo != null) Destroy(_uiGo);
        }
    }
}
