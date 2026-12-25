using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Source.Combat;
using Source.Enemies;
using Source.Interaction;
using Source.Player;
using Source.Quests;

namespace Source.UI
{
    /// <summary>
    /// Plays the Chapter 2 encounter reveal when the Rakshasa objective becomes active.
    /// The guardian enters the clearing, exchanges lines with Rama, then combat resumes.
    /// A short defeat scene plays after the guardian is killed before gameplay resumes.
    /// </summary>
    public class ForestRakshasaIntroCutsceneController : MonoBehaviour
    {
        [Header("Encounter")]
        [SerializeField] private QuestObjectiveId _encounterObjectiveId = QuestObjectiveId.DefeatForestHostile;
        [SerializeField, Min(1f)] private float _entryDistance = 7f;
        [SerializeField, Min(0.5f)] private float _entryDuration = 2.6f;
        [SerializeField, Min(1f)] private float _lineDuration = 3.1f;
        [SerializeField] private bool _allowSkip = true;

        [Header("Cinematic")]
        [SerializeField, Min(0f)] private float _letterboxHeight = 82f;
        [SerializeField, Min(1f)] private float _gameplayCameraPitch = 15f;

        private static readonly int MoveSpeedHash = Animator.StringToHash("MoveSpeed");
        private static readonly int IsAimingHash = Animator.StringToHash("IsAiming");

        private Transform _ramaTransform;
        private Transform _rakshasaTransform;
        private CameraController _cameraController;
        private Transform _cameraTransform;
        private PlayerController _playerController;
        private PlayerCombat _playerCombat;
        private InteractionController _interactionController;
        private RamaAnimationDriver _ramaAnimationDriver;
        private CharacterController _ramaCharacterController;
        private Animator _ramaAnimator;
        private RakshasaCombatAI _rakshasaAi;
        private EnemyAnimationDriver _rakshasaAnimationDriver;
        private Health _rakshasaHealth;
        private CanvasGroup _hudCanvasGroup;

        private GameObject _overlayCanvas;
        private RectTransform _topBar;
        private RectTransform _bottomBar;
        private CanvasGroup _captionGroup;
        private TMP_Text _speakerText;
        private TMP_Text _dialogueText;
        private CanvasGroup _skipGroup;

        private Vector3 _rakshasaHomePosition;
        private bool _wasPlayerControllerEnabled;
        private bool _wasPlayerCombatEnabled;
        private bool _wasInteractionControllerEnabled;
        private bool _wasAnimationDriverEnabled;
        private bool _wasCharacterControllerEnabled;
        private bool _wasCameraControllerEnabled;
        private bool _wasRakshasaAiEnabled;
        private bool _hasStarted;
        private bool _hasDefeatCutsceneStarted;
        private Projectile _finalArrow;
        private Vector3 _strikePoint;
        private float _previousScale;
        private bool _replaying;
        [SerializeField, Min(.2f)] private float _arrowFlightSeconds = 1.45f;
        private bool _skipRequested;
        private float _cutsceneElapsed;

        public bool IsPlaying { get; private set; }

        private void Awake()
        {
            ResolveReferences();
        }

        private void OnEnable()
        {
            ResolveReferences();
            QuestManager.OnObjectiveProgressChanged += OnObjectiveProgressChanged;
            Interactable.OnInteracted += OnInteractableInteracted;
            Health.OnDefeated += OnHealthDefeated;
            Projectile.OnLethalArrow += OnLethalArrow;
        }

        private void OnDisable()
        {
            QuestManager.OnObjectiveProgressChanged -= OnObjectiveProgressChanged;
            Interactable.OnInteracted -= OnInteractableInteracted;
            Health.OnDefeated -= OnHealthDefeated;
            Projectile.OnLethalArrow -= OnLethalArrow;
            if (_replaying) EndArrowReplay();
        }

        private void Start()
        {
            ResolveReferences();

            if (_rakshasaTransform != null)
            {
                _rakshasaHomePosition = _rakshasaTransform.position;
                if (_rakshasaTransform.gameObject.activeSelf)
                {
                    _rakshasaTransform.gameObject.SetActive(false);
                }
            }
        }

        private void Update()
        {
            if (!IsPlaying) return;

            _cutsceneElapsed += Time.unscaledDeltaTime;
            if (!_allowSkip || _cutsceneElapsed < 0.35f) return;

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.spaceKey.wasPressedThisFrame ||
                                     keyboard.escapeKey.wasPressedThisFrame ||
                                     keyboard.enterKey.wasPressedThisFrame))
            {
                _skipRequested = true;
            }

            if (AdventureTouchControls.Tapped || (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame))
            {
                _skipRequested = true;
            }
        }

        private void OnDestroy()
        {
            if (_overlayCanvas != null)
            {
                Destroy(_overlayCanvas);
            }
        }

        private void OnObjectiveProgressChanged(QuestManager questManager, int completedCount, int totalCount)
        {
            if (_hasStarted || questManager == null) return;
            if (!questManager.IsObjectiveCurrentlyActive(_encounterObjectiveId)) return;

            BeginEncounterCutscene();
        }

        private void OnInteractableInteracted(Interactable interactable)
        {
            if (interactable == null || interactable.ObjectiveId != QuestObjectiveId.ActivateAncientMechanism) return;
            BeginEncounterCutscene();
        }

        private void BeginEncounterCutscene()
        {
            if (_hasStarted) return;
            _hasStarted = true;
            StartCoroutine(PlayEncounterCutscene());
        }

        private void ResolveReferences()
        {
            if (_ramaTransform == null)
            {
                GameObject player = GameObject.FindWithTag("Player");
                if (player != null) _ramaTransform = player.transform;
            }

            if (_rakshasaTransform == null)
            {
                GameObject rakshasa = GameObject.Find("NPC_RakshasaGuardian");
                if (rakshasa != null) _rakshasaTransform = rakshasa.transform;
            }

            if (_cameraController == null) _cameraController = FindAnyObjectByType<CameraController>();
            if (_cameraTransform == null && Camera.main != null) _cameraTransform = Camera.main.transform;

            if (_ramaTransform != null)
            {
                if (_playerController == null) _playerController = _ramaTransform.GetComponent<PlayerController>();
                if (_playerCombat == null) _playerCombat = _ramaTransform.GetComponent<PlayerCombat>();
                if (_interactionController == null) _interactionController = _ramaTransform.GetComponent<InteractionController>();
                if (_ramaAnimationDriver == null) _ramaAnimationDriver = _ramaTransform.GetComponent<RamaAnimationDriver>();
                if (_ramaCharacterController == null) _ramaCharacterController = _ramaTransform.GetComponent<CharacterController>();
                if (_ramaAnimator == null) _ramaAnimator = _ramaTransform.GetComponent<Animator>();
            }

            if (_rakshasaTransform != null)
            {
                if (_rakshasaAi == null) _rakshasaAi = _rakshasaTransform.GetComponent<RakshasaCombatAI>();
                if (_rakshasaAnimationDriver == null) _rakshasaAnimationDriver = _rakshasaTransform.GetComponent<EnemyAnimationDriver>();
                if (_rakshasaHealth == null) _rakshasaHealth = _rakshasaTransform.GetComponent<Health>();
            }

            if (_hudCanvasGroup == null)
            {
                GameHudController hud = FindAnyObjectByType<GameHudController>();
                if (hud != null)
                {
                    Transform safeArea = hud.transform.Find("SafeArea");
                    Transform target = safeArea != null ? safeArea : hud.transform;
                    _hudCanvasGroup = target.GetComponent<CanvasGroup>();
                    if (_hudCanvasGroup == null) _hudCanvasGroup = target.gameObject.AddComponent<CanvasGroup>();
                }
            }
        }

        private IEnumerator PlayEncounterCutscene()
        {
            IsPlaying = true;
            _skipRequested = false;
            _cutsceneElapsed = 0f;
            ResolveReferences();

            if (_ramaTransform == null || _rakshasaTransform == null)
            {
                Debug.LogWarning("Forest Rakshasa cutscene could not resolve Rama or NPC_RakshasaGuardian; encounter continuing without the cutscene.");
                IsPlaying = false;
                yield break;
            }

            _wasPlayerControllerEnabled = _playerController != null && _playerController.enabled;
            _wasPlayerCombatEnabled = _playerCombat != null && _playerCombat.enabled;
            _wasInteractionControllerEnabled = _interactionController != null && _interactionController.enabled;
            _wasAnimationDriverEnabled = _ramaAnimationDriver != null && _ramaAnimationDriver.enabled;
            _wasCharacterControllerEnabled = _ramaCharacterController != null && _ramaCharacterController.enabled;
            _wasCameraControllerEnabled = _cameraController != null && _cameraController.enabled;
            _wasRakshasaAiEnabled = _rakshasaAi != null && _rakshasaAi.enabled;

            if (!_rakshasaTransform.gameObject.activeSelf) _rakshasaTransform.gameObject.SetActive(true);
            if (_rakshasaAi != null) _rakshasaAi.enabled = false;

            if (_playerController != null) _playerController.enabled = false;
            if (_playerCombat != null) _playerCombat.enabled = false;
            if (_interactionController != null) _interactionController.enabled = false;
            if (_ramaAnimationDriver != null) _ramaAnimationDriver.enabled = false;
            if (_ramaCharacterController != null) _ramaCharacterController.enabled = false;
            if (_cameraController != null) _cameraController.enabled = false;
            if (_ramaAnimator != null)
            {
                _ramaAnimator.SetFloat(MoveSpeedHash, 0f);
                _ramaAnimator.SetBool(IsAimingHash, false);
            }
            SetHudVisibility(0f, false);
            CreateOverlayUi();

            Vector3 playerPosition = _ramaTransform.position;
            Vector3 toRakshasa = _rakshasaHomePosition - playerPosition;
            toRakshasa.y = 0f;
            if (toRakshasa.sqrMagnitude < 0.01f) toRakshasa = _ramaTransform.forward;
            Vector3 encounterDirection = toRakshasa.normalized;
            Vector3 sideDirection = Vector3.Cross(encounterDirection, Vector3.up).normalized;
            Quaternion originalRamaRotation = _ramaTransform.rotation;
            Quaternion faceRakshasaRotation = Quaternion.LookRotation(encounterDirection, Vector3.up);

            Vector3 rakshasaStart = _rakshasaHomePosition + encounterDirection * _entryDistance;
            rakshasaStart.y = _rakshasaHomePosition.y;
            _rakshasaTransform.position = rakshasaStart;
            _rakshasaTransform.rotation = Quaternion.LookRotation(-encounterDirection, Vector3.up);

            Transform cameraTransform = _cameraTransform != null
                ? _cameraTransform
                : (_cameraController != null ? _cameraController.transform : null);
            Vector3 lookTargetStart = Vector3.Lerp(playerPosition + Vector3.up * 1.45f,
                rakshasaStart + Vector3.up * 1.6f, 0.54f);
            Vector3 lookTargetEnd = Vector3.Lerp(playerPosition + Vector3.up * 1.45f,
                _rakshasaHomePosition + Vector3.up * 1.6f, 0.54f);
            Vector3 cameraStart = playerPosition + Vector3.up * 3.1f - encounterDirection * 7.4f + sideDirection * 4.5f;
            Vector3 cameraEnd = playerPosition + Vector3.up * 2.35f - encounterDirection * 5.4f + sideDirection * 1.8f;
            if (cameraTransform != null)
            {
                cameraTransform.position = cameraStart;
                cameraTransform.LookAt(lookTargetStart);
            }

            SetCaption("CHAPTER II  •  THE SHADOW IN DANDARANYA",
                "The ancient seal flares. A roar breaks the forest silence.");
            yield return FadeCaption(0f, 1f, 0.35f);

            if (_rakshasaAnimationDriver != null) _rakshasaAnimationDriver.SetMoveSpeed(1f);
            float elapsed = 0f;
            while (elapsed < _entryDuration && !_skipRequested)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / Mathf.Max(0.01f, _entryDuration)));
                _rakshasaTransform.position = Vector3.Lerp(rakshasaStart, _rakshasaHomePosition, t);
                _ramaTransform.rotation = Quaternion.Slerp(originalRamaRotation, faceRakshasaRotation, Mathf.Clamp01(t * 1.4f));

                if (cameraTransform != null)
                {
                    cameraTransform.position = Vector3.Lerp(cameraStart, cameraEnd, t);
                    cameraTransform.LookAt(Vector3.Lerp(lookTargetStart, lookTargetEnd, t));
                }

                yield return null;
            }

            _rakshasaTransform.position = _rakshasaHomePosition;
            _rakshasaTransform.rotation = Quaternion.LookRotation(-encounterDirection, Vector3.up);
            if (_rakshasaAnimationDriver != null) _rakshasaAnimationDriver.SetMoveSpeed(0f);
            _ramaTransform.rotation = faceRakshasaRotation;
            if (cameraTransform != null) cameraTransform.LookAt(lookTargetEnd);

            if (!_skipRequested)
            {
                yield return ShowDialogueLine("RAKSHASA GUARDIAN",
                    "The sages' fires end today. This forest is mine!", _lineDuration);
                yield return ShowDialogueLine("LORD RAMA",
                    "Why have you come into my forest? Leave the sages in peace.", _lineDuration);
                yield return ShowDialogueLine("RAKSHASA GUARDIAN",
                    "Then face me, prince. No one defies me here!", _lineDuration);
                yield return new WaitForSeconds(0.35f);
            }

            if (_captionGroup != null) _captionGroup.alpha = 0f;
            yield return OpenLetterboxAndRestoreHud(0.55f);

            if (_cameraController != null)
            {
                _cameraController.SnapBehindTarget(faceRakshasaRotation.eulerAngles.y, _gameplayCameraPitch);
                _cameraController.enabled = _wasCameraControllerEnabled;
            }

            if (_ramaCharacterController != null) _ramaCharacterController.enabled = _wasCharacterControllerEnabled;
            if (_playerController != null) _playerController.enabled = _wasPlayerControllerEnabled;
            if (_playerCombat != null) _playerCombat.enabled = _wasPlayerCombatEnabled;
            if (_interactionController != null) _interactionController.enabled = _wasInteractionControllerEnabled;
            if (_ramaAnimationDriver != null) _ramaAnimationDriver.enabled = _wasAnimationDriverEnabled;
            if (_rakshasaAi != null) _rakshasaAi.enabled = _wasRakshasaAiEnabled;

            if (_overlayCanvas != null)
            {
                Destroy(_overlayCanvas);
                _overlayCanvas = null;
            }

            IsPlaying = false;
        }

        private void OnLethalArrow(Projectile arrow, Health target, Vector3 point)
        {
            if (_hasDefeatCutsceneStarted || IsPlaying || target != _rakshasaHealth ||
                _ramaTransform == null || arrow.Owner != _ramaTransform || _cameraTransform == null ||
                Time.timeScale <= 0f) return;

            _hasDefeatCutsceneStarted = true;
            _strikePoint = point;
            _finalArrow = arrow;
            arrow.HoldForFinisher(target, point);
            _previousScale = CombatHitVfxController.StableScale;
            _replaying = true;
            CombatHitVfxController.Instance.BeginArrowReplay();
            StartCoroutine(PlayDefeatCutscene());
        }

        private void EndArrowReplay()
        {
            if (!_replaying) return;
            _replaying = false;
            Time.timeScale = _previousScale;
            Projectile arrow = _finalArrow;
            _finalArrow = null;
            if (arrow != null) arrow.FinishArrow();
        }

        private IEnumerator FollowFinalArrow()
        {
            Vector3 flight = _strikePoint - _finalArrow.LaunchPosition;
            Vector3 forward = flight.sqrMagnitude > .001f ? flight.normalized : _finalArrow.transform.forward;
            Vector3 side = Vector3.Cross(Vector3.up, forward).normalized;
            if (side.sqrMagnitude < .01f) side = _ramaTransform.right;
            Vector3 start = _strikePoint - forward * Mathf.Min(12f, flight.magnitude);
            float duration = Mathf.Clamp(flight.magnitude / 5f, .45f, _arrowFlightSeconds);
            Vector3 chest = _rakshasaTransform.position + Vector3.up * 1.35f;
            // Track alongside the shaft, then arc behind it to reveal the guardian.
            for (float elapsed = 0; elapsed < duration && !_skipRequested; elapsed += Mathf.Min(Time.unscaledDeltaTime, .05f))
            {
                if (_finalArrow == null || _cameraTransform == null) break;
                float t = elapsed / duration;
                float pan = Mathf.SmoothStep(0f, 1f, t);
                Vector3 arrowPosition = Vector3.Lerp(start, _strikePoint, t);
                _finalArrow.transform.position = arrowPosition;
                Vector3 focus = Vector3.Lerp(arrowPosition, chest, pan * pan * .55f);
                Vector3 offset = side * Mathf.Lerp(1.3f, 1.85f, pan)
                    - forward * Mathf.Lerp(.35f, 2.65f, pan)
                    + Vector3.up * Mathf.Lerp(.18f, .68f, pan);
                if (Physics.SphereCast(focus, .09f, offset.normalized, out RaycastHit hit,
                    offset.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                    && !hit.transform.IsChildOf(_rakshasaTransform) && !hit.transform.IsChildOf(_ramaTransform))
                    offset = offset.normalized * Mathf.Max(.35f, hit.distance - .12f);
                _cameraTransform.SetPositionAndRotation(focus + offset, Quaternion.LookRotation(-offset));
                yield return null;
            }

            EndArrowReplay();
            if (_skipRequested || _cameraTransform == null) yield break;
            DivineCombatVfxRuntime.Instance.SpawnLightningBeamStrike(
                _strikePoint + Vector3.up * 12f + side * 1.6f, _strikePoint,
                new Color(.65f, .9f, 1f), new Color(1f, .78f, .32f), .22f, .48f, true, true);
            AudioClip thunder = Resources.Load<AudioClip>("VFX/GuardianThunder");
            if (thunder != null) AudioSource.PlayClipAtPoint(thunder, _cameraTransform.position, .85f);
            Vector3 impactView = _cameraTransform.position;
            for (float elapsed = 0; elapsed < .48f && !_skipRequested; elapsed += Mathf.Min(Time.unscaledDeltaTime, .05f))
            {
                float t = Mathf.SmoothStep(0f, 1f, elapsed / .48f);
                _cameraTransform.position = impactView + (side * .75f - forward * .8f + Vector3.up * .25f) * t;
                _cameraTransform.LookAt(Vector3.Lerp(_strikePoint, chest, .55f + .45f * t));
                yield return null;
            }
        }

        private void OnHealthDefeated(Health defeatedHealth)
        {
            if (_hasDefeatCutsceneStarted || defeatedHealth == null || defeatedHealth != _rakshasaHealth) return;

            _hasDefeatCutsceneStarted = true;
            StartCoroutine(PlayDefeatCutscene());
        }

        private IEnumerator PlayDefeatCutscene()
        {
            IsPlaying = true;
            _skipRequested = false;
            _cutsceneElapsed = 0f;
            ResolveReferences();

            if (_ramaTransform == null || _rakshasaTransform == null)
            {
                Debug.LogWarning("Forest Rakshasa defeat cutscene could not resolve Rama or NPC_RakshasaGuardian; continuing without the cutscene.");
                IsPlaying = false;
                yield break;
            }

            _wasPlayerControllerEnabled = _playerController != null && _playerController.enabled;
            _wasPlayerCombatEnabled = _playerCombat != null && _playerCombat.enabled;
            _wasInteractionControllerEnabled = _interactionController != null && _interactionController.enabled;
            _wasAnimationDriverEnabled = _ramaAnimationDriver != null && _ramaAnimationDriver.enabled;
            _wasCharacterControllerEnabled = _ramaCharacterController != null && _ramaCharacterController.enabled;
            _wasCameraControllerEnabled = _cameraController != null && _cameraController.enabled;
            _wasRakshasaAiEnabled = _rakshasaAi != null && _rakshasaAi.enabled;

            if (_rakshasaAi != null) _rakshasaAi.enabled = false;
            if (_playerController != null) _playerController.enabled = false;
            if (_playerCombat != null) _playerCombat.enabled = false;
            if (_interactionController != null) _interactionController.enabled = false;
            if (_ramaAnimationDriver != null) _ramaAnimationDriver.enabled = false;
            if (_ramaCharacterController != null) _ramaCharacterController.enabled = false;
            if (_cameraController != null) _cameraController.enabled = false;
            if (_ramaAnimator != null)
            {
                _ramaAnimator.SetFloat(MoveSpeedHash, 0f);
                _ramaAnimator.SetBool(IsAimingHash, false);
            }

            SetHudVisibility(0f, false);
            CreateOverlayUi();

            if (_replaying)
            {
                try { yield return FollowFinalArrow(); }
                finally { EndArrowReplay(); }
            }

            // Let all Health.OnDefeated listeners run so the Rakshasa's death animation starts first.
            yield return null;

            Vector3 playerPosition = _ramaTransform.position;
            Vector3 rakshasaPosition = _rakshasaTransform.position;
            Vector3 betweenActors = rakshasaPosition - playerPosition;
            betweenActors.y = 0f;
            if (betweenActors.sqrMagnitude < 0.01f) betweenActors = _ramaTransform.forward;
            Vector3 encounterDirection = betweenActors.normalized;

            Vector3 midpoint = (playerPosition + rakshasaPosition) * 0.5f;
            Vector3 cameraSide = _cameraTransform != null
                ? Vector3.ProjectOnPlane(_cameraTransform.position - midpoint, Vector3.up).normalized
                : Vector3.zero;
            if (cameraSide.sqrMagnitude < 0.01f)
            {
                cameraSide = Vector3.Cross(encounterDirection, Vector3.up).normalized;
            }

            Vector3 lookTarget = midpoint + Vector3.up * 1.35f;
            Transform cameraTransform = _cameraTransform != null
                ? _cameraTransform
                : (_cameraController != null ? _cameraController.transform : null);
            Vector3 cameraStartPosition = cameraTransform != null ? cameraTransform.position : Vector3.zero;
            Quaternion cameraStartRotation = cameraTransform != null ? cameraTransform.rotation : Quaternion.identity;
            Vector3 cameraEndPosition = midpoint + cameraSide * 5.8f - encounterDirection * 0.7f + Vector3.up * 2.8f;
            Quaternion cameraEndRotation = cameraTransform != null
                ? Quaternion.LookRotation((lookTarget - cameraEndPosition).normalized, Vector3.up)
                : Quaternion.identity;

            SetCaption("THE GUARDIAN FALLS", "The Rakshasa collapses, and the forest falls quiet.");
            yield return FadeCaption(0f, 1f, 0.25f);

            float elapsed = 0f;
            const float cameraMoveDuration = 0.9f;
            while (elapsed < cameraMoveDuration && !_skipRequested)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / cameraMoveDuration));
                if (cameraTransform != null)
                {
                    cameraTransform.position = Vector3.Lerp(cameraStartPosition, cameraEndPosition, t);
                    cameraTransform.rotation = Quaternion.Slerp(cameraStartRotation, cameraEndRotation, t);
                }

                yield return null;
            }

            if (cameraTransform != null)
            {
                cameraTransform.position = cameraEndPosition;
                cameraTransform.rotation = cameraEndRotation;
            }

            if (!_skipRequested)
            {
                yield return HoldCutscene(1.05f);
                yield return ShowDialogueLine("LORD RAMA",
                    "The sages may pray in peace. I must continue to the shrine.", _lineDuration);
            }

            if (!_skipRequested)
            {
                SetCaption("THE PATH AHEAD", "The ancient shrine waits beyond the clearing.");
                yield return FadeCaption(0f, 1f, 0.22f);
                yield return HoldCutscene(1.35f);
            }

            if (_captionGroup != null) _captionGroup.alpha = 0f;
            yield return OpenLetterboxAndRestoreHud(0.55f);

            if (_cameraController != null)
            {
                _cameraController.SnapBehindTarget(_ramaTransform.eulerAngles.y, _gameplayCameraPitch);
                _cameraController.enabled = _wasCameraControllerEnabled;
            }

            if (_ramaCharacterController != null) _ramaCharacterController.enabled = _wasCharacterControllerEnabled;
            if (_playerController != null) _playerController.enabled = _wasPlayerControllerEnabled;
            if (_playerCombat != null) _playerCombat.enabled = _wasPlayerCombatEnabled;
            if (_interactionController != null) _interactionController.enabled = _wasInteractionControllerEnabled;
            if (_ramaAnimationDriver != null) _ramaAnimationDriver.enabled = _wasAnimationDriverEnabled;
            if (_rakshasaAi != null) _rakshasaAi.enabled = _wasRakshasaAiEnabled;

            if (_overlayCanvas != null)
            {
                Destroy(_overlayCanvas);
                _overlayCanvas = null;
            }

            IsPlaying = false;
        }

        private IEnumerator HoldCutscene(float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration && !_skipRequested)
            {
                elapsed += Time.deltaTime;
                yield return null;
            }
        }

        private IEnumerator ShowDialogueLine(string speaker, string line, float duration)
        {
            if (_skipRequested) yield break;
            SetCaption(speaker, line);
            yield return FadeCaption(_captionGroup != null ? _captionGroup.alpha : 0f, 1f, 0.22f);

            float elapsed = 0f;
            while (elapsed < duration && !_skipRequested)
            {
                elapsed += Time.deltaTime;
                yield return null;
            }

            if (!_skipRequested) yield return FadeCaption(1f, 0f, 0.25f);
        }

        private IEnumerator FadeCaption(float from, float to, float duration)
        {
            if (_captionGroup == null) yield break;
            float elapsed = 0f;
            while (elapsed < duration && !_skipRequested)
            {
                elapsed += Time.deltaTime;
                _captionGroup.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration)));
                yield return null;
            }

            _captionGroup.alpha = _skipRequested ? 0f : to;
        }

        private IEnumerator OpenLetterboxAndRestoreHud(float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));
                float height = Mathf.Lerp(_letterboxHeight, 0f, t);
                if (_topBar != null) _topBar.sizeDelta = new Vector2(0f, height);
                if (_bottomBar != null) _bottomBar.sizeDelta = new Vector2(0f, height);
                SetHudVisibility(t, t >= 1f);
                if (_skipGroup != null) _skipGroup.alpha = 0f;
                yield return null;
            }

            SetHudVisibility(1f, true);
        }

        private void SetHudVisibility(float alpha, bool interactable)
        {
            if (_hudCanvasGroup == null) return;
            _hudCanvasGroup.alpha = alpha;
            _hudCanvasGroup.interactable = interactable;
            _hudCanvasGroup.blocksRaycasts = interactable;
        }

        private void SetCaption(string speaker, string line)
        {
            if (_speakerText != null) _speakerText.text = speaker;
            if (_dialogueText != null) _dialogueText.text = line;
        }

        private void CreateOverlayUi()
        {
            if (_overlayCanvas != null) return;

            _overlayCanvas = new GameObject("ForestRakshasaCutsceneOverlay");
            Canvas canvas = _overlayCanvas.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 150;

            CanvasScaler scaler = _overlayCanvas.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            GameObject top = new GameObject("TopLetterboxBar", typeof(RectTransform), typeof(Image));
            top.transform.SetParent(_overlayCanvas.transform, false);
            _topBar = top.GetComponent<RectTransform>();
            _topBar.anchorMin = new Vector2(0f, 1f);
            _topBar.anchorMax = new Vector2(1f, 1f);
            _topBar.pivot = new Vector2(0.5f, 1f);
            _topBar.sizeDelta = new Vector2(0f, _letterboxHeight);
            top.GetComponent<Image>().color = new Color(0.025f, 0.018f, 0.016f, 0.94f);

            GameObject bottom = new GameObject("BottomLetterboxBar", typeof(RectTransform), typeof(Image));
            bottom.transform.SetParent(_overlayCanvas.transform, false);
            _bottomBar = bottom.GetComponent<RectTransform>();
            _bottomBar.anchorMin = new Vector2(0f, 0f);
            _bottomBar.anchorMax = new Vector2(1f, 0f);
            _bottomBar.pivot = new Vector2(0.5f, 0f);
            _bottomBar.sizeDelta = new Vector2(0f, _letterboxHeight);
            bottom.GetComponent<Image>().color = new Color(0.025f, 0.018f, 0.016f, 0.94f);

            GameObject caption = new GameObject("EncounterCaption", typeof(RectTransform), typeof(CanvasGroup));
            caption.transform.SetParent(_overlayCanvas.transform, false);
            RectTransform captionRect = caption.GetComponent<RectTransform>();
            captionRect.anchorMin = new Vector2(0.5f, 0f);
            captionRect.anchorMax = new Vector2(0.5f, 0f);
            captionRect.pivot = new Vector2(0.5f, 0f);
            captionRect.anchoredPosition = new Vector2(0f, _letterboxHeight + 14f);
            captionRect.sizeDelta = new Vector2(1420f, 130f);
            _captionGroup = caption.GetComponent<CanvasGroup>();
            _captionGroup.alpha = 0f;

            GameObject speaker = new GameObject("SpeakerText", typeof(RectTransform), typeof(TextMeshProUGUI));
            speaker.transform.SetParent(caption.transform, false);
            RectTransform speakerRect = speaker.GetComponent<RectTransform>();
            speakerRect.anchorMin = new Vector2(0f, 0.66f);
            speakerRect.anchorMax = new Vector2(1f, 1f);
            speakerRect.offsetMin = Vector2.zero;
            speakerRect.offsetMax = Vector2.zero;
            _speakerText = speaker.GetComponent<TextMeshProUGUI>();
            _speakerText.fontSize = 22f;
            _speakerText.fontStyle = FontStyles.Bold;
            _speakerText.alignment = TextAlignmentOptions.Center;
            _speakerText.color = new Color(0.98f, 0.81f, 0.4f, 1f);

            GameObject dialogue = new GameObject("DialogueText", typeof(RectTransform), typeof(TextMeshProUGUI));
            dialogue.transform.SetParent(caption.transform, false);
            RectTransform dialogueRect = dialogue.GetComponent<RectTransform>();
            dialogueRect.anchorMin = new Vector2(0f, 0f);
            dialogueRect.anchorMax = new Vector2(1f, 0.66f);
            dialogueRect.offsetMin = Vector2.zero;
            dialogueRect.offsetMax = Vector2.zero;
            _dialogueText = dialogue.GetComponent<TextMeshProUGUI>();
            _dialogueText.fontSize = 28f;
            _dialogueText.alignment = TextAlignmentOptions.Center;
            _dialogueText.color = new Color(0.96f, 0.93f, 0.86f, 1f);

            if (_allowSkip)
            {
                GameObject skip = new GameObject("SkipHint", typeof(RectTransform), typeof(CanvasGroup), typeof(TextMeshProUGUI));
                skip.transform.SetParent(_overlayCanvas.transform, false);
                RectTransform skipRect = skip.GetComponent<RectTransform>();
                skipRect.anchorMin = new Vector2(1f, 0f);
                skipRect.anchorMax = new Vector2(1f, 0f);
                skipRect.pivot = new Vector2(1f, 0f);
                skipRect.anchoredPosition = new Vector2(-36f, 20f);
                skipRect.sizeDelta = new Vector2(360f, 38f);
                _skipGroup = skip.GetComponent<CanvasGroup>();
                _skipGroup.alpha = 0.78f;
                TMP_Text skipText = skip.GetComponent<TextMeshProUGUI>();
                skipText.text = Touchscreen.current != null ? "Tap to skip" : "Press Space or Click to Skip";
                skipText.fontSize = 18f;
                skipText.alignment = TextAlignmentOptions.Right;
                skipText.color = new Color(0.92f, 0.86f, 0.72f, 0.9f);
            }
        }
    }
}
