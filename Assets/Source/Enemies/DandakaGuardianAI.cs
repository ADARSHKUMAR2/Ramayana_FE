using System.Collections;
using Source.Audio;
using Source.Combat;
using Source.Interaction;
using Source.Player;
using Source.Quests;
using UnityEngine;

namespace Source.Enemies
{
    public enum DandakaGuardianType
    {
        KhadgaPhantom,
        AgniYaksha,
        DandakaGolem
    }

    /// <summary>
    /// Unique Chapter 5 (Panchavati) enemy AI driving the three Blender-sculpted
    /// Dandakaranya guardians with articulated procedural animation, clear combat
    /// telegraphs, Effekseer VFX, custom projectiles, and game-feel hit-stop/shake.
    /// </summary>
    [RequireComponent(typeof(Health))]
    [RequireComponent(typeof(CharacterController))]
    public class DandakaGuardianAI : MonoBehaviour, IRecoveryEnemy
    {
        [Header("Archetype")]
        [SerializeField] private DandakaGuardianType _type = DandakaGuardianType.KhadgaPhantom;
        [SerializeField] private string _displayName = "KHADGA PHANTOM";
        [SerializeField] private QuestObjectiveId _requiredObjectiveId = QuestObjectiveId.DefendPanchavatiHermitage;
        [SerializeField] private bool _countsTowardObjective = true;

        [Header("Combat Tuning")]
        [SerializeField] private float _aggroRadius = 18f;
        [SerializeField] private float _leashRadius = 38f;
        [SerializeField] private float _moveSpeed = 4.6f;
        [SerializeField] private float _preferredRange = 2.6f;
        [SerializeField] private float _attackCooldown = 2.6f;
        [SerializeField] private float _specialCooldown = 5.6f;
        [SerializeField] private float _primaryDamage = 11f;
        [SerializeField] private float _specialDamage = 16f;

        private Health _health;
        private CharacterController _controller;
        private Transform _player;
        private PlayerController _playerController;
        private Health _playerHealth;
        private CameraController _cameraCtrl;
        private QuestManager _questManager;
        private Canvas _worldBarCanvas;
        private Vector3 _spawnPos;

        // Articulated Blender sub-parts
        private Transform _modelRoot;
        private Transform _bodyPart;
        private Transform _headPart;
        private Transform _armL;
        private Transform _armR;
        private Transform _mantle;
        private Transform[] _braziers = new Transform[3];
        private Vector3[] _brazierBasePos = new Vector3[3];
        private Quaternion _armLBase, _armRBase, _headBase, _bodyBase, _mantleBase;
        private Vector3 _bodyBasePos, _modelBaseLocalPos;

        // Runtime state
        private float _nextAttackTime;
        private float _nextSpecialTime;
        private float _verticalVelocity;
        private float _walkPhase;
        private float _hitFlashTimer;
        private bool _isBusy;
        private bool _isDefeated;
        private bool _isBlinkedOut;
        private bool _hasAggro;
        private bool _isActivated;
        private bool _dialogueActive;
        private bool _combatPausedByDialogue;
        private Renderer[] _renderers;
        private MaterialPropertyBlock _mpb;

        private Color AccentColor => _type switch
        {
            DandakaGuardianType.KhadgaPhantom => new Color(0.12f, 1.0f, 0.82f, 1f),
            DandakaGuardianType.AgniYaksha => new Color(1.0f, 0.48f, 0.10f, 1f),
            _ => new Color(0.32f, 1.0f, 0.46f, 1f)
        };

        public string DisplayName => _displayName;
        public DandakaGuardianType GuardianType => _type;
        public QuestObjectiveId RequiredObjectiveId => _requiredObjectiveId;
        public bool CountsTowardObjective => _countsTowardObjective;

        public void Configure(
            DandakaGuardianType type,
            string displayName,
            float maxHp,
            float aggroRadius,
            QuestObjectiveId objectiveId,
            bool countsTowardObjective)
        {
            _type = type;
            _displayName = displayName;
            _aggroRadius = aggroRadius;
            _requiredObjectiveId = objectiveId;
            _countsTowardObjective = countsTowardObjective;

            switch (type)
            {
                case DandakaGuardianType.KhadgaPhantom:
                    _moveSpeed = 5.1f;
                    _preferredRange = 2.4f;
                    _attackCooldown = 2.2f;
                    _specialCooldown = 5.4f;
                    _primaryDamage = 10f;
                    _specialDamage = 15f;
                    break;
                case DandakaGuardianType.AgniYaksha:
                    _moveSpeed = 2.8f;
                    _preferredRange = 10.5f;
                    _attackCooldown = 3.1f;
                    _specialCooldown = 5.8f;
                    _primaryDamage = 11f;
                    _specialDamage = 14f;
                    break;
                case DandakaGuardianType.DandakaGolem:
                    _moveSpeed = 2.5f;
                    _preferredRange = 3.6f;
                    _attackCooldown = 2.9f;
                    _specialCooldown = 6.2f;
                    _primaryDamage = 16f;
                    _specialDamage = 20f;
                    break;
            }

            if (_health == null) _health = GetComponent<Health>();
            if (_health != null) _health.InitializeSpawnHealth(maxHp);
        }

        private void Awake()
        {
            _health = GetComponent<Health>();
            _controller = GetComponent<CharacterController>();
            _spawnPos = transform.position;
            _mpb = new MaterialPropertyBlock();

            CacheRigParts();
            _renderers = GetComponentsInChildren<Renderer>(true);
            _worldBarCanvas = GetComponentInChildren<Canvas>(true);
            _questManager = FindAnyObjectByType<QuestManager>();
            SetDormantState(true);
            _nextAttackTime = Time.time + Random.Range(1.0f, 1.8f);
            _nextSpecialTime = Time.time + Random.Range(2.8f, 4.2f);
        }

        private void OnEnable()
        {
            Health.OnDamageReceived += HandleDamageReceived;
            Health.OnDefeated += HandleDefeated;
            DialogueSequenceInteractable.OnDialogueRequested += HandleDialogueStarted;
            DialogueSequenceInteractable.OnDialogueSequenceCompleted += HandleDialogueCompleted;
        }

        private void OnDisable()
        {
            Health.OnDamageReceived -= HandleDamageReceived;
            Health.OnDefeated -= HandleDefeated;
            DialogueSequenceInteractable.OnDialogueRequested -= HandleDialogueStarted;
            DialogueSequenceInteractable.OnDialogueSequenceCompleted -= HandleDialogueCompleted;
        }

        private void HandleDialogueStarted(string speaker, string[] lines, System.Action onFinished)
        {
            _dialogueActive = true;
            PauseCombatForDialogue();
        }

        private void HandleDialogueCompleted(DialogueSequenceInteractable interactable)
        {
            _dialogueActive = false;
            _combatPausedByDialogue = false;
            _nextAttackTime = Mathf.Max(_nextAttackTime, Time.time + 1.15f);
            _nextSpecialTime = Mathf.Max(_nextSpecialTime, Time.time + 2.8f);
        }

        private void PauseCombatForDialogue()
        {
            if (_combatPausedByDialogue) return;
            _combatPausedByDialogue = true;
            if (_isBusy || _isBlinkedOut)
            {
                StopAllCoroutines();
                _isBusy = false;
                if (_isBlinkedOut)
                {
                    _isBlinkedOut = false;
                    SetVisible(true);
                    if (_controller != null) _controller.enabled = true;
                }
            }
            if (_armL != null) _armL.localRotation = _armLBase;
            if (_armR != null) _armR.localRotation = _armRBase;
            if (_bodyPart != null) _bodyPart.localRotation = _bodyBase;
        }

        private void SetDormantState(bool dormant)
        {
            _isActivated = !dormant;
            if (_health != null) _health.IsInvulnerable = dormant;
            if (_worldBarCanvas != null) _worldBarCanvas.enabled = !dormant;
        }

        private bool IsObjectiveActive()
        {
            if (_requiredObjectiveId == QuestObjectiveId.None) return true;
            if (_questManager == null) _questManager = FindAnyObjectByType<QuestManager>();
            if (_questManager == null) return true;
            return _questManager.IsObjectiveCurrentlyActive(_requiredObjectiveId);
        }

        private void CacheRigParts()
        {
            // Model child sits right under root
            for (int i = 0; i < transform.childCount; i++)
            {
                Transform c = transform.GetChild(i);
                if (c.name.Contains("Phantom") || c.name.Contains("Yaksha") || c.name.Contains("Golem") || c.name == "Model")
                {
                    _modelRoot = c;
                    break;
                }
            }
            if (_modelRoot == null) _modelRoot = transform;
            _modelBaseLocalPos = _modelRoot.localPosition;

            _bodyPart = FindChildContaining(_modelRoot, "_Body");
            _headPart = FindChildContaining(_modelRoot, "_Head");
            _armL = FindChildContaining(_modelRoot, "_ArmL");
            _armR = FindChildContaining(_modelRoot, "_ArmR");
            _mantle = FindChildContaining(_modelRoot, "_Mantle");

            if (_bodyPart != null) { _bodyBase = _bodyPart.localRotation; _bodyBasePos = _bodyPart.localPosition; }
            if (_headPart != null) _headBase = _headPart.localRotation;
            if (_armL != null) _armLBase = _armL.localRotation;
            if (_armR != null) _armRBase = _armR.localRotation;
            if (_mantle != null) _mantleBase = _mantle.localRotation;

            for (int i = 0; i < 3; i++)
            {
                _braziers[i] = FindChildContaining(_modelRoot, $"_Brazier{i + 1}");
                if (_braziers[i] != null) _brazierBasePos[i] = _braziers[i].localPosition;
            }
        }

        private static Transform FindChildContaining(Transform root, string token)
        {
            if (root == null) return null;
            if (root.name.Contains(token)) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform hit = FindChildContaining(root.GetChild(i), token);
                if (hit != null) return hit;
            }
            return null;
        }

        private void EnsurePlayer()
        {
            if (_player != null) return;
            GameObject p = GameObject.FindWithTag("Player");
            if (p != null)
            {
                _player = p.transform;
                _playerController = p.GetComponent<PlayerController>();
                _playerHealth = p.GetComponent<Health>();
            }
            if (_cameraCtrl == null) _cameraCtrl = FindAnyObjectByType<CameraController>();
        }

        private float _staggerUntil;

        public void Stagger(float seconds)
        {
            _staggerUntil = Time.time + seconds;
            _nextAttackTime = Mathf.Max(_nextAttackTime, _staggerUntil);
        }

        private void Update()
        {
            if (_isDefeated || Time.timeScale <= 0f) return;
            EnsurePlayer();
            if (_player == null) return;

            float dt = Time.deltaTime;
            UpdateHitFlash(dt);
            UpdatePassiveRigMotion(dt);
            if (Time.time < _staggerUntil) { ApplyGravity(dt); return; }

            // Gate combat cleanly behind the required quest objective AND wait for any conversation/cutscene to finish!
            bool objectiveActive = IsObjectiveActive();
            bool inConversationOrCutscene = _dialogueActive || (_playerController != null && !_playerController.isActiveAndEnabled);

            if (!objectiveActive)
            {
                if (_isActivated) SetDormantState(true);
                _hasAggro = false;
                ApplyGravity(dt);
                return;
            }

            if (inConversationOrCutscene)
            {
                PauseCombatForDialogue();
                ApplyGravity(dt);
                return;
            }

            if (!_isActivated)
            {
                SetDormantState(false);
                _nextAttackTime = Time.time + Random.Range(1.1f, 1.8f);
                _nextSpecialTime = Time.time + Random.Range(2.8f, 4.2f);
                DivineCombatVfxRuntime.Instance.SpawnMandalaPulse(transform.position, AccentColor, 2.6f, 0.7f);
            }

            if (_combatPausedByDialogue)
            {
                _combatPausedByDialogue = false;
                _nextAttackTime = Mathf.Max(_nextAttackTime, Time.time + 1.15f);
                _nextSpecialTime = Mathf.Max(_nextSpecialTime, Time.time + 2.8f);
            }

            if (_isBlinkedOut) return;

            Vector3 toPlayer = _player.position - transform.position;
            toPlayer.y = 0f;
            float dist = toPlayer.magnitude;

            if (!_hasAggro && dist <= _aggroRadius)
            {
                _hasAggro = true;
                DivineCombatVfxRuntime.Instance.SpawnMandalaPulse(transform.position, AccentColor, 2.5f, 0.7f);
            }
            else if (_hasAggro && dist > _leashRadius)
            {
                _hasAggro = false;
            }

            if (_hasAggro) GameAudioManager.Instance?.ReportCombat();
            if (!_hasAggro || _isBusy)
            {
                ApplyGravity(dt);
                return;
            }

            // Smoothly face Lord Rama
            if (dist > 0.1f)
            {
                Quaternion targetRot = Quaternion.LookRotation(toPlayer.normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, dt * 6.5f);
            }

            // Decide movement vs attack
            float moveAmount = 0f;
            if (_type == DandakaGuardianType.AgniYaksha)
            {
                // Caster maintains comfortable artillery distance
                if (dist > _preferredRange + 2.5f)
                {
                    MoveDir(toPlayer.normalized, _moveSpeed, dt);
                    moveAmount = 1f;
                }
                else if (dist < 6.0f)
                {
                    MoveDir(-toPlayer.normalized, _moveSpeed * 0.75f, dt);
                    moveAmount = 1f;
                }
            }
            else if (dist > _preferredRange)
            {
                MoveDir(toPlayer.normalized, _moveSpeed, dt);
                moveAmount = 1f;
            }

            AnimateWalk(dt, moveAmount);
            ApplyGravity(dt);

            // Trigger special signature abilities first
            if (Time.time >= _nextSpecialTime && dist <= _aggroRadius * 0.95f)
            {
                _nextSpecialTime = Time.time + _specialCooldown;
                _nextAttackTime = Time.time + 1.8f;
                switch (_type)
                {
                    case DandakaGuardianType.KhadgaPhantom:
                        StartCoroutine(PhantomShadowBlinkRoutine());
                        break;
                    case DandakaGuardianType.AgniYaksha:
                        StartCoroutine(YakshaCinderBarrageRoutine());
                        break;
                    case DandakaGuardianType.DandakaGolem:
                        if (dist > 5.0f) StartCoroutine(GolemThornSurgeRoutine());
                        else StartCoroutine(GolemRootSlamRoutine());
                        break;
                }
                return;
            }

            // Primary attack
            if (Time.time >= _nextAttackTime)
            {
                _nextAttackTime = Time.time + _attackCooldown;
                switch (_type)
                {
                    case DandakaGuardianType.KhadgaPhantom:
                        if (dist <= 3.6f) StartCoroutine(PhantomCrossSlashRoutine());
                        else StartCoroutine(PhantomBladeWaveRoutine());
                        break;
                    case DandakaGuardianType.AgniYaksha:
                        if (dist <= 5.2f) StartCoroutine(YakshaFlamePulseRoutine());
                        else StartCoroutine(YakshaCinderBarrageRoutine());
                        break;
                    case DandakaGuardianType.DandakaGolem:
                        if (dist <= 4.4f) StartCoroutine(GolemMaulSweepRoutine());
                        else StartCoroutine(GolemThornSurgeRoutine());
                        break;
                }
            }
        }

        private void MoveDir(Vector3 dir, float speed, float dt)
        {
            if (_controller == null || !_controller.enabled) return;
            _controller.Move(dir * (speed * dt));
        }

        private void ApplyGravity(float dt)
        {
            if (_controller == null || !_controller.enabled) return;
            if (_controller.isGrounded && _verticalVelocity < 0f) _verticalVelocity = -2f;
            _verticalVelocity -= 18f * dt;
            _controller.Move(Vector3.up * (_verticalVelocity * dt));
        }

        private void UpdatePassiveRigMotion(float dt)
        {
            float t = Time.time;
            if (_type == DandakaGuardianType.AgniYaksha)
            {
                // Levitating smooth hover + orbiting sacrificial fire-braziers!
                _modelRoot.localPosition = _modelBaseLocalPos + Vector3.up * (Mathf.Sin(t * 2.4f) * 0.14f);
                for (int i = 0; i < 3; i++)
                {
                    if (_braziers[i] == null) continue;
                    float ang = t * 1.65f + i * (Mathf.PI * 2f / 3f);
                    float radius = 0.96f + 0.08f * Mathf.Sin(t * 3.1f + i);
                    float heightZ = 1.98f + 0.16f * Mathf.Sin(t * 2.9f + i * 1.7f);
                    // Model local space is Blender Z-up (rotated -90 X in Unity prefab)
                    _braziers[i].localPosition = new Vector3(Mathf.Cos(ang) * radius, Mathf.Sin(ang) * radius, heightZ);
                    _braziers[i].Rotate(Vector3.forward, 85f * dt, Space.Self);
                }
            }

            if (_mantle != null && !_isBusy)
            {
                _mantle.localRotation = _mantleBase * Quaternion.Euler(Mathf.Sin(t * 3.8f) * 6f, 0f, Mathf.Cos(t * 2.1f) * 3f);
            }

            if (!_isBusy && _headPart != null)
            {
                _headPart.localRotation = _headBase * Quaternion.Euler(Mathf.Sin(t * 1.9f) * 3.5f, 0f, 0f);
            }
        }

        private void AnimateWalk(float dt, float amount)
        {
            if (amount > 0.05f)
            {
                float rate = _type == DandakaGuardianType.KhadgaPhantom ? 11f : _type == DandakaGuardianType.DandakaGolem ? 4.2f : 5.5f;
                _walkPhase += dt * rate;
                float bob = Mathf.Abs(Mathf.Sin(_walkPhase)) * (_type == DandakaGuardianType.DandakaGolem ? 0.08f : 0.05f);
                if (_type != DandakaGuardianType.AgniYaksha)
                    _modelRoot.localPosition = _modelBaseLocalPos + Vector3.up * bob;

                float swing = Mathf.Sin(_walkPhase) * (_type == DandakaGuardianType.DandakaGolem ? 18f : 26f);
                if (_armL != null) _armL.localRotation = _armLBase * Quaternion.Euler(swing, 0f, 0f);
                if (_armR != null) _armR.localRotation = _armRBase * Quaternion.Euler(-swing * 0.8f, 0f, 0f);
                if (_bodyPart != null) _bodyPart.localRotation = _bodyBase * Quaternion.Euler(0f, Mathf.Sin(_walkPhase) * 4.5f, 0f);
            }
            else
            {
                if (_type != DandakaGuardianType.AgniYaksha)
                    _modelRoot.localPosition = Vector3.Lerp(_modelRoot.localPosition, _modelBaseLocalPos, dt * 8f);
                if (_armL != null) _armL.localRotation = Quaternion.Slerp(_armL.localRotation, _armLBase, dt * 8f);
                if (_armR != null) _armR.localRotation = Quaternion.Slerp(_armR.localRotation, _armRBase, dt * 8f);
                if (_bodyPart != null) _bodyPart.localRotation = Quaternion.Slerp(_bodyPart.localRotation, _bodyBase, dt * 8f);
            }
        }

        // =========================================================================
        // KHADGA PHANTOM ABILITIES
        // =========================================================================
        private IEnumerator PhantomCrossSlashRoutine()
        {
            _isBusy = true;
            Vector3 startPos = transform.position;
            PlayEffekseerSafe("PerilDangerFlash", startPos + Vector3.up * 1.4f, 0.85f, AccentColor);
            DivineCombatVfxRuntime.Instance.SpawnMandalaPulse(startPos, AccentColor, 2.2f, 0.45f);

            // Anticipation: pull both curved blades wide back
            float t = 0f;
            while (t < 0.48f)
            {
                t += Time.deltaTime;
                float u = t / 0.48f;
                if (_armL != null) _armL.localRotation = _armLBase * Quaternion.Euler(-55f * u, 0f, -45f * u);
                if (_armR != null) _armR.localRotation = _armRBase * Quaternion.Euler(-55f * u, 0f, 45f * u);
                yield return null;
            }
            if (_isDefeated) yield break;

            // Explosive lunge slash!
            Vector3 dir = (_player.position - transform.position); dir.y = 0f; dir.Normalize();
            transform.rotation = Quaternion.LookRotation(dir);
            PlayEffekseerSafe("BladeSlashArc", transform.position + dir * 1.2f + Vector3.up * 1.15f, 1.3f, AccentColor);
            PlayEffekseerSafe("DirectionalSparkShower", transform.position + dir * 1.4f + Vector3.up * 1.15f, 0.9f, AccentColor);

            t = 0f;
            bool hitDone = false;
            while (t < 0.24f)
            {
                t += Time.deltaTime;
                float u = t / 0.24f;
                MoveDir(dir, 10.5f * (1f - u * 0.5f), Time.deltaTime);
                if (_armL != null) _armL.localRotation = _armLBase * Quaternion.Euler(Mathf.Lerp(-55f, 75f, u), 0f, Mathf.Lerp(-45f, 30f, u));
                if (_armR != null) _armR.localRotation = _armRBase * Quaternion.Euler(Mathf.Lerp(-55f, 75f, u), 0f, Mathf.Lerp(45f, -30f, u));
                if (!hitDone && Vector3.Distance(transform.position, _player.position) <= 2.9f)
                {
                    hitDone = true;
                    DealDamageToPlayer(_primaryDamage, 0.16f, 0.04f);
                }
                yield return null;
            }
            yield return new WaitForSeconds(0.28f);
            _isBusy = false;
        }

        private IEnumerator PhantomShadowBlinkRoutine()
        {
            _isBusy = true;
            _isBlinkedOut = true;
            _health.IsInvulnerable = true;

            Vector3 origin = transform.position;
            PlayEffekseerSafe("AstralChargeSigil", origin + Vector3.up * 1.0f, 1.1f, AccentColor, duration: 0.85f);
            DivineCombatVfxRuntime.Instance.SpawnShockwaveDome(origin, AccentColor, 1.8f);
            SetVisible(false);

            // Compute safe flank spot behind/beside Lord Rama
            Vector3 flankDir = Quaternion.Euler(0f, Random.value > 0.5f ? 145f : -145f, 0f) * _player.forward;
            Vector3 landing = _player.position + flankDir * 3.1f;
            landing.y = origin.y;
            if (Physics.Raycast(landing + Vector3.up * 2f, Vector3.down, out var hit, 5f, ~0, QueryTriggerInteraction.Ignore))
                landing.y = hit.point.y + 0.05f;

            // Clear glowing ground warning seal before reappearing!
            DivineCombatVfxRuntime.Instance.SpawnMandalaPulse(landing, AccentColor, 3.0f, 0.72f);
            yield return new WaitForSeconds(0.72f);
            if (_isDefeated) yield break;

            _controller.enabled = false;
            transform.position = landing;
            Vector3 look = _player.position - landing; look.y = 0f;
            if (look.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(look);
            _controller.enabled = true;

            _isBlinkedOut = false;
            _health.IsInvulnerable = false;
            SetVisible(true);
            DivineCombatVfxRuntime.Instance.SpawnGroundDustRing(landing, 2.2f, 0.42f, AccentColor);

            yield return StartCoroutine(PhantomCrossSlashRoutine());
        }

        private IEnumerator PhantomBladeWaveRoutine()
        {
            _isBusy = true;
            yield return new WaitForSeconds(0.38f);
            if (_isDefeated) yield break;

            Vector3 dir = (_player.position - transform.position); dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) dir = transform.forward;
            dir.Normalize();

            Vector3 spawnPos = transform.position + dir * 1.1f + Vector3.up * 1.05f;
            PlayEffekseerSafe("BladeSlashArc", spawnPos, 1.1f, AccentColor);
            StartCoroutine(FlyCrescentWaveRoutine(spawnPos, dir, 13.5f, _primaryDamage * 0.9f, AccentColor));

            yield return new WaitForSeconds(0.35f);
            _isBusy = false;
        }

        // =========================================================================
        // AGNI YAKSHA ABILITIES
        // =========================================================================
        private IEnumerator YakshaCinderBarrageRoutine()
        {
            _isBusy = true;
            // Raise casting arms & charge orbiting braziers
            PlayEffekseerSafe("AstralChargeSigil", transform.position + Vector3.up * 2.1f, 1.25f, AccentColor, duration: 0.90f);
            float t = 0f;
            while (t < 0.65f)
            {
                t += Time.deltaTime;
                float u = t / 0.65f;
                if (_armL != null) _armL.localRotation = _armLBase * Quaternion.Euler(-75f * u, 0f, -20f * u);
                if (_armR != null) _armR.localRotation = _armRBase * Quaternion.Euler(-75f * u, 0f, 20f * u);
                yield return null;
            }
            if (_isDefeated) yield break;

            // Plant 3 clearly telegraphed fiery mortar rings near Lord Rama!
            Vector3 targetBase = _player.position;
            Vector3[] targets = {
                targetBase,
                targetBase + new Vector3(Random.Range(-3.4f, 3.4f), 0f, Random.Range(-3.4f, 3.4f)),
                targetBase + new Vector3(Random.Range(-3.4f, 3.4f), 0f, Random.Range(-3.4f, 3.4f))
            };
            for (int i = 0; i < targets.Length; i++)
            {
                if (Physics.Raycast(targets[i] + Vector3.up * 3f, Vector3.down, out var hit, 6f, ~0, QueryTriggerInteraction.Ignore))
                    targets[i].y = hit.point.y + 0.05f;
                StartCoroutine(DropCinderMeteorRoutine(targets[i], i * 0.22f));
            }

            yield return new WaitForSeconds(0.55f);
            _isBusy = false;
        }

        private IEnumerator DropCinderMeteorRoutine(Vector3 groundPos, float extraDelay)
        {
            float telegraphDur = 0.95f + extraDelay;
            DivineCombatVfxRuntime.Instance.SpawnMandalaPulse(groundPos, AccentColor, 3.2f, telegraphDur);
            DivineCombatVfxRuntime.Instance.SpawnGroundDustRing(groundPos, 2.8f, telegraphDur, AccentColor);

            // Falling flaming ember sphere visual
            GameObject meteor = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            meteor.name = "AgniMeteor";
            Destroy(meteor.GetComponent<Collider>());
            var r = meteor.GetComponent<Renderer>();
            Shader sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            if (sh != null)
            {
                var mat = new Material(sh);
                mat.color = new Color(1f, 0.52f, 0.10f, 1f);
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", new Color(1f, 0.52f, 0.10f, 1f));
                r.sharedMaterial = mat;
            }
            meteor.transform.localScale = Vector3.one * 0.55f;
            Vector3 startPos = groundPos + Vector3.up * 9.5f + Vector3.right * Random.Range(-1.4f, 1.4f);
            meteor.transform.position = startPos;

            float t = 0f;
            while (t < telegraphDur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / telegraphDur);
                meteor.transform.position = Vector3.Lerp(startPos, groundPos + Vector3.up * 0.2f, u * u);
                yield return null;
            }
            Destroy(meteor);

            // Impact!
            PlayEffekseerSafe("RakshasaInfernoSlam", groundPos, 0.95f, AccentColor);
            DivineCombatVfxRuntime.Instance.SpawnHeavyGroundSlam(groundPos, 3.0f, AccentColor);
            if (_cameraCtrl != null) _cameraCtrl.AddShake(0.18f, 0.24f);

            if (_player != null && Vector3.Distance(new Vector3(_player.position.x, 0, _player.position.z), new Vector3(groundPos.x, 0, groundPos.z)) <= 2.65f)
            {
                DealDamageToPlayer(_specialDamage, 0.22f, 0.05f);
            }
        }

        private IEnumerator YakshaFlamePulseRoutine()
        {
            _isBusy = true;
            Vector3 center = transform.position;
            DivineCombatVfxRuntime.Instance.SpawnMandalaPulse(center, AccentColor, 5.2f, 0.72f);
            PlayEffekseerSafe("PerilDangerFlash", center + Vector3.up * 1.6f, 1.0f, AccentColor);
            yield return new WaitForSeconds(0.72f);
            if (_isDefeated) yield break;

            PlayEffekseerSafe("FlameStreamBlast", center + Vector3.up * 1.0f, 1.35f, AccentColor);
            DivineCombatVfxRuntime.Instance.SpawnShockwaveDome(center, AccentColor, 4.6f);
            if (Vector3.Distance(center, _player.position) <= 4.7f)
                DealDamageToPlayer(_primaryDamage, 0.20f, 0.04f);

            yield return new WaitForSeconds(0.35f);
            _isBusy = false;
        }

        // =========================================================================
        // DANDAKA GOLEM ABILITIES
        // =========================================================================
        private IEnumerator GolemMaulSweepRoutine()
        {
            _isBusy = true;
            DivineCombatVfxRuntime.Instance.SpawnGroundDustRing(transform.position, 4.0f, 0.78f, AccentColor);
            float t = 0f;
            while (t < 0.78f)
            {
                t += Time.deltaTime;
                float u = t / 0.78f;
                if (_armR != null) _armR.localRotation = _armRBase * Quaternion.Euler(-110f * u, 0f, 20f * u);
                if (_bodyPart != null) _bodyPart.localRotation = _bodyBase * Quaternion.Euler(-12f * u, 0f, 0f);
                yield return null;
            }
            if (_isDefeated) yield break;

            // Thunderous maul slam!
            Vector3 impactPos = transform.position + transform.forward * 2.1f;
            t = 0f;
            while (t < 0.16f)
            {
                t += Time.deltaTime;
                float u = t / 0.16f;
                if (_armR != null) _armR.localRotation = _armRBase * Quaternion.Euler(Mathf.Lerp(-110f, 55f, u), 0f, 0f);
                if (_bodyPart != null) _bodyPart.localRotation = _bodyBase * Quaternion.Euler(Mathf.Lerp(-12f, 18f, u), 0f, 0f);
                yield return null;
            }
            PlayEffekseerSafe("HeavyGroundSlam", impactPos, 1.1f, AccentColor);
            DivineCombatVfxRuntime.Instance.SpawnHeavyGroundSlam(impactPos, 3.8f, AccentColor);
            if (_cameraCtrl != null) _cameraCtrl.AddShake(0.28f, 0.30f);

            if (Vector3.Distance(impactPos, _player.position) <= 3.5f)
                DealDamageToPlayer(_primaryDamage, 0.30f, 0.06f);

            yield return new WaitForSeconds(0.55f);
            _isBusy = false;
        }

        private IEnumerator GolemRootSlamRoutine()
        {
            _isBusy = true;
            Vector3 center = transform.position;
            DivineCombatVfxRuntime.Instance.SpawnMandalaPulse(center, AccentColor, 6.2f, 1.15f);
            DivineCombatVfxRuntime.Instance.SpawnGroundDustRing(center, 6.0f, 1.15f, AccentColor);
            PlayEffekseerSafe("AstralChargeSigil", center + Vector3.up * 1.4f, 1.6f, AccentColor, duration: 1.15f);

            float t = 0f;
            while (t < 1.15f)
            {
                t += Time.deltaTime;
                float u = t / 1.15f;
                if (_armL != null) _armL.localRotation = _armLBase * Quaternion.Euler(-125f * u, 0f, 0f);
                if (_armR != null) _armR.localRotation = _armRBase * Quaternion.Euler(-125f * u, 0f, 0f);
                yield return null;
            }
            if (_isDefeated) yield break;

            if (_armL != null) _armL.localRotation = _armLBase * Quaternion.Euler(45f, 0f, 0f);
            if (_armR != null) _armR.localRotation = _armRBase * Quaternion.Euler(45f, 0f, 0f);

            PlayEffekseerSafe("MechanismActivation", center, 1.4f, AccentColor);
            DivineCombatVfxRuntime.Instance.SpawnHeavyGroundSlam(center, 6.2f, AccentColor);
            if (_cameraCtrl != null) _cameraCtrl.AddShake(0.36f, 0.38f);

            if (Vector3.Distance(center, _player.position) <= 5.8f)
                DealDamageToPlayer(_specialDamage, 0.38f, 0.08f);

            yield return new WaitForSeconds(0.85f);
            _isBusy = false;
        }

        private IEnumerator GolemThornSurgeRoutine()
        {
            _isBusy = true;
            Vector3 dir = (_player.position - transform.position); dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) dir = transform.forward;
            dir.Normalize();
            transform.rotation = Quaternion.LookRotation(dir);

            DivineCombatVfxRuntime.Instance.SpawnGroundDustRing(transform.position + dir * 1.5f, 2.5f, 0.65f, AccentColor);
            yield return new WaitForSeconds(0.65f);
            if (_isDefeated) yield break;

            PlayEffekseerSafe("HeavyGroundSlam", transform.position + dir * 1.6f, 0.9f, AccentColor);
            Shader spikeShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Sprites/Default");
            Material spikeMat = spikeShader != null ? new Material(spikeShader) : null;
            if (spikeMat != null)
            {
                if (spikeMat.HasProperty("_BaseColor")) spikeMat.SetColor("_BaseColor", new Color(0.24f, 0.18f, 0.12f, 1f));
                if (spikeMat.HasProperty("_EmissionColor")) { spikeMat.EnableKeyword("_EMISSION"); spikeMat.SetColor("_EmissionColor", AccentColor * 1.6f); }
            }

            // Spawn 6 erupting emerald root spikes in a straight line toward Lord Rama!
            for (int i = 1; i <= 6; i++)
            {
                Vector3 pos = transform.position + dir * (i * 2.15f);
                if (Physics.Raycast(pos + Vector3.up * 2f, Vector3.down, out var hit, 5f, ~0, QueryTriggerInteraction.Ignore))
                    pos.y = hit.point.y;
                StartCoroutine(EruptSpikeRoutine(pos, spikeMat));
                yield return new WaitForSeconds(0.11f);
            }
            yield return new WaitForSeconds(0.55f);
            _isBusy = false;
        }

        private IEnumerator EruptSpikeRoutine(Vector3 groundPos, Material mat)
        {
            GameObject spike = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            spike.name = "DandakaRootSpike";
            Destroy(spike.GetComponent<Collider>());
            if (mat != null) spike.GetComponent<Renderer>().sharedMaterial = mat;
            spike.transform.position = groundPos - Vector3.up * 0.9f;
            spike.transform.localScale = new Vector3(0.42f, 1.05f, 0.42f);
            spike.transform.rotation = Quaternion.Euler(Random.Range(-14f, 14f), Random.Range(0f, 360f), Random.Range(-14f, 14f));

            DivineCombatVfxRuntime.Instance.SpawnGroundDustRing(groundPos, 1.2f, 0.35f, AccentColor);
            if (_player != null && Vector3.Distance(new Vector3(_player.position.x, 0, _player.position.z), new Vector3(groundPos.x, 0, groundPos.z)) <= 1.35f)
            {
                DealDamageToPlayer(_specialDamage * 0.72f, 0.16f, 0.04f);
            }

            float t = 0f;
            while (t < 0.14f) { t += Time.deltaTime; spike.transform.position = Vector3.Lerp(groundPos - Vector3.up * 0.9f, groundPos + Vector3.up * 0.65f, t / 0.14f); yield return null; }
            yield return new WaitForSeconds(0.32f);
            t = 0f;
            while (t < 0.25f) { t += Time.deltaTime; spike.transform.position = Vector3.Lerp(groundPos + Vector3.up * 0.65f, groundPos - Vector3.up * 1.1f, t / 0.25f); yield return null; }
            Destroy(spike);
        }

        private IEnumerator FlyCrescentWaveRoutine(Vector3 start, Vector3 dir, float speed, float dmg, Color col)
        {
            GameObject wave = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wave.name = "PhantomBladeWave";
            Destroy(wave.GetComponent<Collider>());
            Shader sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            if (sh != null)
            {
                var m = new Material(sh);
                m.color = col;
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
                wave.GetComponent<Renderer>().sharedMaterial = m;
            }
            wave.transform.position = start;
            wave.transform.rotation = Quaternion.LookRotation(dir);
            wave.transform.localScale = new Vector3(1.85f, 0.16f, 0.48f);

            float t = 0f;
            bool hit = false;
            while (t < 1.35f && !hit)
            {
                t += Time.deltaTime;
                wave.transform.position += dir * (speed * Time.deltaTime);
                wave.transform.Rotate(Vector3.up, 260f * Time.deltaTime, Space.Self);
                if (_player != null && Vector3.Distance(wave.transform.position, _player.position + Vector3.up * 1.0f) <= 1.35f)
                {
                    hit = true;
                    DealDamageToPlayer(dmg, 0.15f, 0.03f);
                    PlayEffekseerSafe("CombatHitSpark", wave.transform.position, 0.9f, col);
                }
                yield return null;
            }
            Destroy(wave);
        }

        private void DealDamageToPlayer(float dmg, float shakeAmp, float hitStop)
        {
            if (_playerHealth == null || _playerHealth.IsDefeated) return;
            if (Time.time < _staggerUntil) return;
            _playerHealth.TakeDamage(dmg);
            if (_playerHealth.TryGetComponent<PlayerCombat>(out var player) && player.IsGuarding)
            {
                GameAudioManager.Instance?.PlayParryClang(0.80f);
                return;
            }
            GameAudioManager.Instance?.PlayHeroHit(0.75f);
            if (_cameraCtrl != null) _cameraCtrl.AddShake(shakeAmp, 0.22f);
            CombatHitVfxController.Instance.TriggerHitStop(hitStop, 0.08f);
        }

        private void SetVisible(bool visible)
        {
            if (_renderers == null) return;
            foreach (var r in _renderers) if (r != null) r.forceRenderingOff = !visible;
        }

        private void HandleDamageReceived(Health h, float dmg)
        {
            if (h != _health || _isDefeated || !_isActivated) return;
            _hasAggro = true;
            _hitFlashTimer = 0.13f;
        }

        private void UpdateHitFlash(float dt)
        {
            if (_hitFlashTimer <= 0f) return;
            _hitFlashTimer -= dt;
            float s = _hitFlashTimer > 0f ? 1f : 0f;
            Color flash = Color.Lerp(Color.black, Color.white * 0.55f, s);
            foreach (var r in _renderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(_mpb);
                _mpb.SetColor("_EmissionColor", flash);
                r.SetPropertyBlock(_mpb);
            }
        }

        private void HandleDefeated(Health h)
        {
            if (h != _health || _isDefeated) return;
            _isDefeated = true;
            StopAllCoroutines();
            SetVisible(true);
            if (_controller != null) _controller.enabled = false;
            StartCoroutine(DefeatRoutine());
        }

        private IEnumerator DefeatRoutine()
        {
            // CombatHitVfxController.HandleDefeated already spawns CombatDefeatBurst, ground slam, hit-stop & camera punch.
            DivineCombatVfxRuntime.Instance.SpawnShockwaveDome(transform.position, AccentColor, 3.2f);

            float t = 0f;
            Quaternion startRot = _modelRoot.localRotation;
            Vector3 startScale = _modelRoot.localScale;
            while (t < 0.72f)
            {
                t += Time.deltaTime;
                float u = t / 0.72f;
                _modelRoot.localRotation = startRot * Quaternion.Euler(u * 85f, 0f, 0f);
                _modelRoot.localScale = startScale * Mathf.Lerp(1f, 0.05f, u * u);
                yield return null;
            }
            gameObject.SetActive(false);
        }

        private static void PlayEffekseerSafe(string name, Vector3 pos, float scale, Color tint, float duration = 1.4f)
        {
            try
            {
                // PlayBurst automatically stops looping Effekseer handles (e.g. AstralChargeSigil) after duration so nothing leaks!
                var audio = GameAudioManager.Instance;
                switch (name)
                {
                    case "BladeSlashArc": audio?.PlayEffect(CombatSfx.SwordSlash, .42f); break;
                    case "AstralChargeSigil": audio?.PlayEffect(CombatSfx.ShadowCharge, .42f); break;
                    case "RakshasaInfernoSlam":
                    case "FlameStreamBlast": audio?.PlayEffect(CombatSfx.FireBurst, .62f); break;
                    case "HeavyGroundSlam": audio?.PlayEffect(CombatSfx.QuakeSlam, .52f); break;
                }
                DivineCombatVfxRuntime.Instance.PlayBurst(duration, name, pos, Quaternion.identity, scale, tint);
            }
            catch { }
        }
    }
}
