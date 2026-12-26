using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using Source.Audio;
using Source.Player;

namespace Source.Combat
{
    public partial class PlayerCombat : MonoBehaviour, IPlayerAimingState
    {
        public static event UnityAction<bool> OnAimStateChanged;
        public static event UnityAction OnArrowFired;
        public static event UnityAction<Vector3, Vector3> OnDivineAstraTriggered;
        public static event UnityAction OnSpecialArrowUnlocked;
        public static event UnityAction<float> OnSpecialArrowCharging;
        public static event UnityAction OnSpecialArrowFired;

        public static void RaiseAimStateChanged(bool isAiming) => OnAimStateChanged?.Invoke(isAiming);
        public static void RaiseArrowFired() => OnArrowFired?.Invoke();
        public static void RaiseDivineAstraTriggered(Vector3 origin, Vector3 target) => OnDivineAstraTriggered?.Invoke(origin, target);

        [Header("Archery")]
        [SerializeField] private ProjectilePool _projectilePool;
        [SerializeField] private Projectile _arrowPrefab;
        [SerializeField] private Transform _arrowSpawnPoint;
        [SerializeField] private float _fireCooldown = 0.35f;
        [SerializeField] private float _maxAimDistance = 100f;
        [SerializeField] private LayerMask _aimMask = ~0;

        [Header("Divine Astra Strike (Q / F)")]
        [SerializeField] private float _astraCooldown = 2.4f;
        [SerializeField] private float _astraDamage = 48f;
        [SerializeField] private float _astraAoERadius = 4.4f;
        [SerializeField] private float _astraAoEDamage = 22f;

        [Header("Agastya Surya Special Arrow (R)")]
        [SerializeField] private float _specialArrowDamage = 72f;
        [SerializeField] private float _specialArrowSpeed = 48f;
        [SerializeField] private float _specialArrowCooldown = 7.5f;
        [SerializeField] private float _specialArrowDrawTime = 0.38f;

        [Header("Divine Guard (G / Left Bumper)")]
        [SerializeField, Min(0.1f)] private float _guardDuration = 0.9f;
        [SerializeField, Min(0f)] private float _guardRecovery = 2f;
        private float _guardUntil;
        private float _nextGuardTime;
        private GameObject _guardDisc;
        public bool IsGuarding => isActiveAndEnabled && Time.time < _guardUntil;
        public float GuardRemaining => IsGuarding ? Mathf.Max(0f, _guardUntil - Time.time) : 0f;
        public float GuardCooldownRemaining => Mathf.Max(0f, _nextGuardTime - Mathf.Max(Time.time, _guardUntil));
        public float GuardDuration => _guardDuration;
        public float GuardRecovery => _guardRecovery;

        public void TryGuard()
        {
            if (!isActiveAndEnabled || Time.timeScale <= 0f || DrawingSky || _isExecutingAstra ||
                Time.time < _nextGuardTime || _playerHealth == null || _playerHealth.IsDefeated) return;

            if (_guardDisc == null)
            {
                _guardDisc = DivineCombatVfxRuntime.Instance.CreateMandalaRingObject(
                    "Divine Guard", transform, new Vector3(0f, 1.05f, .65f), Color.white, 1.9f);
                _guardDisc.transform.localRotation = Quaternion.identity;
                var texture = Resources.Load<Texture2D>("VFX/Effekseer/Textures/RamaDivineGuard");
                if (texture != null)
                {
                    Material material = _guardDisc.GetComponent<Renderer>().sharedMaterial;
                    if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", texture);
                    if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", texture);
                }
            }
            _guardStarted = Time.time;
            _perfectAwarded = false;
            _guardUntil = Time.time + _guardDuration;
            _nextGuardTime = _guardUntil + _guardRecovery;
            _guardDisc.SetActive(true);
            GameAudioManager.Instance?.PlayParryClang(0.62f);
            DivineCombatVfxRuntime.Instance.SpawnGroundDustRing(
                transform.position,
                maxRadius: 2.35f,
                duration: 0.36f,
                tint: new Color(0.52f, 0.94f, 1.0f, 0.68f));
        }

        [Header("References")]
        [SerializeField] private InputActionAsset _inputActions;
        [SerializeField] private CameraController _cameraControllerComponent;
        [SerializeField] private Camera _mainCameraComponent;

        public bool IsAiming { get; private set; }
        public bool IsExecutingAstra => _isExecutingAstra;
        private float _astraRecharge = 1f;
        public static float BaseElementCooldown(DivineAstra art) => art switch
        {
            DivineAstra.Agni => 5f,
            DivineAstra.Varuna => 10f,
            DivineAstra.Indra => 7f,
            _ => 0
        };
        public float AstraCooldown => ActiveAstra == DivineAstra.Strike ? _astraCooldown : BaseElementCooldown(ActiveAstra) * _astraRecharge;
        public float AstraCooldownRemaining => Mathf.Max(0f, _nextAstraTime - Time.time);
        public float AstraCooldownNormalized => Mathf.Clamp01((_nextAstraTime - Time.time) / Mathf.Max(0.1f, AstraCooldown));
        public bool HasSpecialArrowUnlocked { get; private set; }
        public bool IsDrawingSpecialArrow { get; private set; }
        public float SpecialArrowCooldown => _specialArrowCooldown;
        public float SpecialArrowCooldownRemaining => Mathf.Max(0f, _nextSpecialArrowTime - Time.time);

        private InputAction _aimAction;
        private InputAction _attackAction;
        private PlayerController _playerController;
        private Health _playerHealth;
        private RamaCombatSpectacle _spectacle;
        private float _nextFireTime;
        private float _nextAstraTime;
        private float _nextSpecialArrowTime;
        private int _comboCount;
        private float _lastShotTime;
        private bool _isExecutingAstra;

        private void Awake()
        {
            _astraRecharge = PunyaSkills.Recharge;
            _astraCooldown *= _astraRecharge;
            _specialArrowCooldown *= PunyaSkills.Recharge;
            _vayuCooldown *= PunyaSkills.Recharge;
            _vajraCooldown *= PunyaSkills.Recharge;
            HasStormArts = gameObject.scene.name is "Chapter1_Ayodhya" or "Forest" or "Chapter3_Mithila" or "Chapter4_Exile" or "Chapter5_Forest" or "Chapter6_GoldenDeception";
            _playerController = GetComponent<PlayerController>();
            _playerHealth = GetComponent<Health>();
            _spectacle = GetComponent<RamaCombatSpectacle>() ?? gameObject.AddComponent<RamaCombatSpectacle>();

            if (_mainCameraComponent == null)
            {
                _mainCameraComponent = Camera.main;
            }

            if (_cameraControllerComponent == null && _mainCameraComponent != null)
            {
                _cameraControllerComponent = _mainCameraComponent.GetComponent<CameraController>();
            }

            SetupInputActions();
        }

        private void Update()
        {
            if (_playerHealth != null && _playerHealth.IsDefeated) return;
            TickRecovery();
            CheckSkyInput();
            if (_guardDisc != null && _guardDisc.activeSelf && !IsGuarding) _guardDisc.SetActive(false);
            if (Keyboard.current?.gKey.wasPressedThisFrame == true ||
                Gamepad.current?.leftShoulder.wasPressedThisFrame == true) TryGuard();
            if (Keyboard.current != null &&
                (Keyboard.current.qKey.wasPressedThisFrame || Keyboard.current.fKey.wasPressedThisFrame))
            {
                TryTriggerDivineAstra();
            }
            if (HasSpecialArrowUnlocked &&
                (Keyboard.current?.rKey.wasPressedThisFrame == true || Gamepad.current?.rightTrigger.wasPressedThisFrame == true))
            {
                TryFireSpecialArrow();
            }
        }

        public System.Action SuspendForStory()
        {
            float start = Time.time;
            float guardReady = _nextGuardTime;
            SetAiming(false);
            CancelSkyDraw();
            StopAllCoroutines();
            _isExecutingAstra = IsDrawingSpecialArrow = false;
            return () =>
            {
                float delay = Time.time - start;
                _nextGuardTime = guardReady + delay;
                _nextFireTime += delay;
                _nextWind += delay;
                _nextChain += delay;
                _nextAstraTime += delay;
                _nextSpecialArrowTime += delay;
                _herbReady += delay;
            };
        }

        private void OnEnable()
        {
            Health.OnDamageReceived += InterruptHeal;
            Health.OnDefeated += DropPrana;
            MobileInputController.OnAimStateChanged += OnMobileAimStateChanged;
            MobileInputController.OnFireRequested += OnMobileFireRequested;

            if (_aimAction != null)
            {
                _aimAction.performed += OnAimPerformed;
                _aimAction.canceled += OnAimCanceled;
                _aimAction.Enable();
            }

            if (_attackAction != null)
            {
                _attackAction.performed += OnAttackPerformed;
                _attackAction.Enable();
            }
        }

        private void OnDisable()
        {
            Health.OnDamageReceived -= InterruptHeal;
            Health.OnDefeated -= DropPrana;
            EndChannel();
            CancelSkyDraw();
            _guardUntil = _nextGuardTime = 0f;
            if (_guardDisc != null) _guardDisc.SetActive(false);
            MobileInputController.OnAimStateChanged -= OnMobileAimStateChanged;
            MobileInputController.OnFireRequested -= OnMobileFireRequested;

            if (_aimAction != null)
            {
                _aimAction.performed -= OnAimPerformed;
                _aimAction.canceled -= OnAimCanceled;
                _aimAction.Disable();
            }

            if (_attackAction != null)
            {
                _attackAction.performed -= OnAttackPerformed;
                _attackAction.Disable();
            }
        }

        private void SetupInputActions()
        {
            if (_inputActions != null)
            {
                InputActionMap playerMap = _inputActions.FindActionMap("Player", true);
                _attackAction = playerMap.FindAction("Attack", true);
                _aimAction = playerMap.FindAction("Aim", false);
            }

            if (_aimAction == null)
            {
                _aimAction = new InputAction("Aim", InputActionType.Button, "<Mouse>/rightButton");
            }
        }

        private void OnAimPerformed(InputAction.CallbackContext context)
        {
            SetAiming(true);
        }

        private void OnAimCanceled(InputAction.CallbackContext context)
        {
            SetAiming(false);
        }

        private void OnAttackPerformed(InputAction.CallbackContext context)
        {
            if (Cursor.lockState != CursorLockMode.Locked &&
                EventSystem.current != null &&
                EventSystem.current.IsPointerOverGameObject())
            {
                return;
            }

            if (Time.time < _nextFireTime) return;

            FireArrow();
        }

        private void OnMobileAimStateChanged(bool isAiming)
        {
            SetAiming(isAiming);
        }

        private void OnMobileFireRequested()
        {
            if (Time.time < _nextFireTime) return;

            FireArrow();
        }

        private void SetAiming(bool aiming)
        {
            IsAiming = aiming;

            if (_cameraControllerComponent != null)
            {
                _cameraControllerComponent.SetAiming(aiming);
            }

            RaiseAimStateChanged(aiming);
        }

        public void FireArrow()
        {
            if (DrawingSky || _isExecutingAstra || IsGuarding || IsDrawingSpecialArrow) return;
            if (_playerHealth != null && _playerHealth.IsDefeated) return;
            if (_arrowSpawnPoint == null) return;
            if (_projectilePool == null) return;

            _nextFireTime = Time.time + _fireCooldown;

            if (Time.time - _lastShotTime > 1.8f)
            {
                _comboCount = 0;
            }
            _comboCount++;
            _lastShotTime = Time.time;
            bool isEmpoweredThirdShot = (_comboCount % 3) == 0;

            Vector3 aimDirection = IsAiming ? GetAimDirection() : GetQuickFireDirection();
            if (!IsAiming)
            {
                Vector3 flatDir = aimDirection;
                flatDir.y = 0f;
                if (flatDir.sqrMagnitude > 0.001f)
                {
                    transform.rotation = Quaternion.LookRotation(flatDir.normalized, Vector3.up);
                }
            }

            Quaternion spawnRotation = Quaternion.LookRotation(aimDirection);
            Projectile arrow = _projectilePool.Get(
                _arrowSpawnPoint.position,
                spawnRotation,
                transform,
                speedOverride: isEmpoweredThirdShot ? 44f : -1f,
                damageOverride: isEmpoweredThirdShot ? 36f : -1f,
                isEnemyBolt: false,
                isEmpoweredAstra: isEmpoweredThirdShot);

            if (arrow == null) return;

            // Muzzle flare on Kodanda bow
            DivineCombatVfxRuntime.Instance.SpawnRadialImpactRays(
                _arrowSpawnPoint.position,
                isEmpoweredThirdShot ? new Color(0.55f, 0.95f, 1.0f, 1f) : new Color(1.0f, 0.90f, 0.45f, 1f),
                isEmpoweredThirdShot ? new Color(0.25f, 0.70f, 1.0f, 1f) : new Color(1.0f, 0.55f, 0.12f, 1f),
                rayCount: isEmpoweredThirdShot ? 8 : 5,
                rayLength: isEmpoweredThirdShot ? 1.65f : 0.9f,
                duration: 0.16f);

            if (isEmpoweredThirdShot)
            {
                DivineCombatVfxRuntime.Instance.SpawnDirectionalSparkShower(
                    _arrowSpawnPoint.position,
                    aimDirection,
                    Color.white,
                    new Color(0.35f, 0.88f, 1.0f, 1f),
                    count: 14,
                    speed: 12f,
                    duration: 0.28f);
            }

            RaiseArrowFired();
            GameAudioManager.Instance?.PlayBowShot(0.76f);
        }

        public void UnlockSpecialArrow()
        {
            HasSpecialArrowUnlocked = true;
            _nextSpecialArrowTime = 0f;
            OnSpecialArrowUnlocked?.Invoke();
        }

        public void TryFireSpecialArrow()
        {
            if (DrawingSky || !HasSpecialArrowUnlocked || IsGuarding || _isExecutingAstra || IsDrawingSpecialArrow) return;
            if (Time.time < _nextSpecialArrowTime) return;
            if (_playerHealth != null && _playerHealth.IsDefeated) return;
            if (_arrowSpawnPoint == null || _projectilePool == null) return;

            StartCoroutine(ExecuteSpecialSuryaArrowRoutine());
        }

        private IEnumerator ExecuteSpecialSuryaArrowRoutine()
        {
            IsDrawingSpecialArrow = true;
            _nextSpecialArrowTime = Time.time + _specialArrowCooldown;

            Vector3 initialDir = IsAiming ? GetAimDirection() : GetQuickFireDirection();
            Vector3 flatInitial = initialDir;
            flatInitial.y = 0f;
            if (flatInitial.sqrMagnitude > 0.001f)
            {
                transform.rotation = Quaternion.LookRotation(flatInitial.normalized, Vector3.up);
            }

            OnSpecialArrowCharging?.Invoke(_specialArrowDrawTime);
            yield return new WaitForSeconds(_specialArrowDrawTime);

            IsDrawingSpecialArrow = false;
            if (_playerHealth != null && _playerHealth.IsDefeated) yield break;

            Vector3 aimDirection = IsAiming ? GetAimDirection() : GetQuickFireDirection();
            if (!IsAiming)
            {
                Vector3 flatDir = aimDirection;
                flatDir.y = 0f;
                if (flatDir.sqrMagnitude > 0.001f)
                {
                    transform.rotation = Quaternion.LookRotation(flatDir.normalized, Vector3.up);
                }
            }

            Quaternion spawnRotation = Quaternion.LookRotation(aimDirection);
            Projectile arrow = _projectilePool.Get(
                _arrowSpawnPoint.position,
                spawnRotation,
                transform,
                speedOverride: _specialArrowSpeed,
                damageOverride: _specialArrowDamage,
                isEnemyBolt: false,
                isEmpoweredAstra: false,
                isSpecialSuryaArrow: true);

            if (arrow == null) yield break;

            DivineCombatVfxRuntime.Instance.SpawnRadialImpactRays(
                _arrowSpawnPoint.position,
                new Color(0.55f, 1.0f, 0.65f, 1f),
                new Color(1.0f, 0.85f, 0.22f, 1f),
                rayCount: 10,
                rayLength: 2.2f,
                duration: 0.22f);

            CombatHitVfxController.Instance.TriggerCombatCameraPunch(0.18f, 3.4f, 0.22f);
            OnSpecialArrowFired?.Invoke();
            RaiseArrowFired();
            GameAudioManager.Instance?.PlayBowShot(0.76f);
        }

        public void TryTriggerDivineAstra()
        {
            if (DrawingSky || IsGuarding || _isExecutingAstra || IsDrawingSpecialArrow || Time.time < _nextAstraTime) return;
            if (_playerHealth != null && _playerHealth.IsDefeated) return;

            StartCoroutine(ExecuteDivineAstraRoutine());
        }

        private IEnumerator ExecuteDivineAstraRoutine()
        {
            _isExecutingAstra = true;
            var art = ActiveAstra;
            _nextAstraTime = Time.time + AstraCooldown;

            Health primaryTarget = art == DivineAstra.Strike ? FindNearestActiveEnemy(34f) : ClosestAstraTarget();
            Vector3 targetPoint = primaryTarget != null
                ? primaryTarget.transform.position + Vector3.up * 1.15f
                : transform.position + transform.forward * 14f + Vector3.up * 1.0f;

            Vector3 flatToTarget = targetPoint - transform.position;
            flatToTarget.y = 0f;
            if (flatToTarget.sqrMagnitude > 0.01f)
            {
                transform.rotation = Quaternion.LookRotation(flatToTarget.normalized, Vector3.up);
            }

            _playerController?.ApplyCombatLeap(7.2f, 0.28f);
            Vector3 originEstimate = _arrowSpawnPoint != null
                ? _arrowSpawnPoint.position
                : transform.position + Vector3.up * 1.6f;

            RaiseDivineAstraTriggered(originEstimate, targetPoint);
            _spectacle?.TriggerAstraPoseVisuals(0.52f);

            // Dramatic airborne suspension / charge window matching the video's leap-to-beam flow
            yield return new WaitForSeconds(0.21f);

            if (_playerHealth != null && _playerHealth.IsDefeated)
            {
                _isExecutingAstra = false;
                yield break;
            }

            if (primaryTarget != null && !primaryTarget.IsDefeated && !primaryTarget.IsInvulnerable)
            {
                targetPoint = primaryTarget.transform.position + Vector3.up * 1.15f;
            }

            Vector3 beamOrigin = _arrowSpawnPoint != null
                ? _arrowSpawnPoint.position
                : transform.position + Vector3.up * 1.55f;

            if (art != DivineAstra.Strike)
                ElementalImpact(art, beamOrigin, targetPoint, primaryTarget);
            else
            {
                DivineCombatVfxRuntime.Instance.SpawnBlueLightningCleave(
                    beamOrigin,
                    targetPoint,
                    radius: _astraAoERadius * 0.9f,
                    coreOverride: new Color(0.45f, 0.92f, 1.0f, 1f));
                DivineCombatVfxRuntime.Instance.SpawnDebrisBurst(
                    targetPoint + Vector3.down * 0.7f,
                    count: 10,
                    radius: 2.2f,
                    launchSpeed: 9.0f);

                if (primaryTarget != null && !primaryTarget.IsDefeated && !primaryTarget.IsInvulnerable)
                {
                    primaryTarget.TakeStrike(_astraDamage, StrikeKind.Divine);
                }

                // AoE celestial shockwave damage to surrounding evil characters
                Health[] allHealths = FindObjectsByType<Health>(FindObjectsSortMode.None);
                for (int i = 0; i < allHealths.Length; i++)
                {
                    Health h = allHealths[i];
                    if (h == null || h == primaryTarget || h == _playerHealth) continue;
                    if (h.CompareTag("Player") || h.IsDefeated || h.IsInvulnerable) continue;
                    if (Vector3.Distance(h.transform.position + Vector3.up * 1.0f, targetPoint) <= _astraAoERadius)
                    {
                        h.TakeStrike(_astraAoEDamage, StrikeKind.Divine);
                    }
                }
            }

            CombatHitVfxController.Instance.TriggerHitStop(0.085f, 0.06f);
            CombatHitVfxController.Instance.TriggerCombatCameraPunch(0.30f, 6.2f, 0.34f);

            yield return new WaitForSeconds(0.18f);
            _isExecutingAstra = false;
        }

        private Vector3 GetQuickFireDirection()
        {
            Health nearest = FindNearestActiveEnemy(28f);
            Vector3 spawnPos = _arrowSpawnPoint != null ? _arrowSpawnPoint.position : transform.position + Vector3.up * 1.42f;
            if (nearest != null)
            {
                Vector3 targetCenter = nearest.transform.position + Vector3.up * 1.22f;
                Vector3 toEnemy = targetCenter - spawnPos;
                if (toEnemy.sqrMagnitude > 0.01f) return toEnemy.normalized;
            }
            return GetAimDirection();
        }

        private Health FindNearestActiveEnemy(float maxRange)
        {
            Health[] all = FindObjectsByType<Health>(FindObjectsSortMode.None);
            Health best = null;
            float bestDist = maxRange * maxRange;
            Vector3 myPos = transform.position;

            for (int i = 0; i < all.Length; i++)
            {
                Health h = all[i];
                if (h == null || h == _playerHealth || h.CompareTag("Player")) continue;
                if (!h.gameObject.activeInHierarchy || h.IsDefeated || h.IsInvulnerable) continue;
                float sq = (h.transform.position - myPos).sqrMagnitude;
                if (sq < bestDist)
                {
                    bestDist = sq;
                    best = h;
                }
            }

            return best;
        }

        private RectTransform _aimReticle;
        private Canvas _reticleCanvas;

        public void SetAimReticle(RectTransform reticle)
        {
            _aimReticle = reticle;
            _reticleCanvas = reticle ? reticle.GetComponentInParent<Canvas>(true)?.rootCanvas : null;
        }

        private Ray GetAimRay()
        {
            // The safe area can shift the HUD away from the camera viewport center.
            if (_aimReticle && _aimReticle.gameObject.activeInHierarchy && _reticleCanvas)
            {
                Camera uiCamera = _reticleCanvas.renderMode == RenderMode.ScreenSpaceOverlay
                    ? null : _reticleCanvas.worldCamera;
                Vector3 center = _aimReticle.TransformPoint(_aimReticle.rect.center);
                return _mainCameraComponent.ScreenPointToRay(RectTransformUtility.WorldToScreenPoint(uiCamera, center));
            }

            return _mainCameraComponent.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        }

        public Vector3 GetAimDirection()
        {
            if (_mainCameraComponent == null)
            {
                return transform.forward;
            }

            Vector3 spawnPos = _arrowSpawnPoint != null ? _arrowSpawnPoint.position : transform.position + Vector3.up * 1.42f;
            Ray ray = GetAimRay();

            RaycastHit[] hits = Physics.RaycastAll(ray, _maxAimDistance, _aimMask, QueryTriggerInteraction.Collide);
            float bestDist = float.MaxValue;
            Vector3 targetPoint = ray.GetPoint(_maxAimDistance);

            for (int i = 0; i < hits.Length; i++)
            {
                RaycastHit hit = hits[i];
                if (!Projectile.CanHit(hit.collider, transform)) continue;
                if (Vector3.Dot(hit.point - spawnPos, ray.direction) <= 0f) continue;

                if (hit.distance < bestDist)
                {
                    bestDist = hit.distance;
                    targetPoint = hit.point;
                }
            }

            Vector3 dir = targetPoint - spawnPos;
            return dir.sqrMagnitude > 0.0001f ? dir.normalized : ray.direction;
        }
    }
}
