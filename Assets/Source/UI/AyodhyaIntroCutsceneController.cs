using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Source.Combat;
using Source.Interaction;
using Source.Player;

namespace Source.UI
{
    /// <summary>
    /// Plays the opening Chapter 1 cutscene on scene start:
    /// 1. A slow round aerial orbit showcasing the Palace of Ayodhya.
    /// 2. A smooth glide down behind Lord Rama and a slow zoom-in toward his gameplay camera framing.
    /// </summary>
    public class AyodhyaIntroCutsceneController : MonoBehaviour
    {
        public static event Action OnIntroCutsceneStarted;
        public static event Action OnIntroCutsceneCompleted;

        [Header("Scene References")]
        [SerializeField] private Transform _ramaTransform;
        [SerializeField] private Transform _palaceRoot;
        [SerializeField] private CameraController _cameraController;

        [Header("Playback")]
        [SerializeField] private bool _playOnStart = true;
        [SerializeField] private bool _allowSkip = true;

        [Header("Phase 1: Palace Round Orbit")]
        [SerializeField, Min(1f)] private float _palaceOrbitDuration = 8.0f;
        [SerializeField] private float _orbitStartAngleOffset = 35f;
        [SerializeField] private float _orbitSweepDegrees = 325f;
        [SerializeField] private float _orbitStartRadius = 50f;
        [SerializeField] private float _orbitEndRadius = 45f;
        [SerializeField] private float _orbitStartHeight = 20f;
        [SerializeField] private float _orbitEndHeight = 14.5f;
        [SerializeField] private Vector3 _palaceLookCenterFallback = new Vector3(0f, 6.5f, -1.3f);
        [SerializeField] private float _palaceLookHeight = 6.5f;

        [Header("Phase 2 & 3: Glide Behind Rama & Zoom In")]
        [SerializeField, Min(0.3f)] private float _approachBehindDuration = 1.8f;
        [SerializeField, Min(0.5f)] private float _zoomInDuration = 3.4f;
        [SerializeField] private float _zoomStartDistance = 15.5f;
        [SerializeField] private float _zoomStartPitch = 14f;
        [SerializeField] private float _finalGameplayPitch = 15f;
        [SerializeField] private Vector3 _ramaLookOffset = new Vector3(0f, 1.55f, 0f);

        [Header("Caption")]
        [SerializeField] private string _chapterCaption = "CHAPTER I  •  THE PRINCE OF AYODHYA";
        [SerializeField] private string _palaceSubtitle = "Ayodhya — Capital of the Solar Dynasty";

        public bool IsPlaying { get; private set; }
        public int CurrentPhaseIndex { get; private set; } // 0 = idle, 1 = orbit, 2 = approach, 3 = zoom

        private PlayerController _playerController;
        private PlayerCombat _playerCombat;
        private InteractionController _interactionController;
        private RamaAnimationDriver _ramaAnimationDriver;
        private CanvasGroup _hudSafeAreaCanvasGroup;
        private Animator _ramaAnimator;

        private GameObject _overlayCanvasGo;
        private RectTransform _topBarRect;
        private RectTransform _bottomBarRect;
        private CanvasGroup _captionGroup;
        private CanvasGroup _skipGroup;

        private Coroutine _cutsceneCoroutine;
        private bool _skipRequested;
        private float _playElapsed;

        private void Awake()
        {
            ResolveReferences();
            if (_playOnStart)
            {
                LockGameplayForCutscene();
            }
        }

        private void Start()
        {
            if (_playOnStart)
            {
                PlayIntroCutscene();
            }
        }

        private void Update()
        {
            if (!IsPlaying) return;
            _playElapsed += Time.deltaTime;
            if (!_allowSkip || _playElapsed < 0.35f) return;

            if (WasSkipInputPressed())
            {
                _skipRequested = true;
            }
        }

        private void OnDestroy()
        {
            if (_overlayCanvasGo != null)
            {
                Destroy(_overlayCanvasGo);
            }
        }

        public void PlayIntroCutscene()
        {
            if (IsPlaying) return;
            ResolveReferences();
            _skipRequested = false;
            _playElapsed = 0f;
            _cutsceneCoroutine = StartCoroutine(IntroCutsceneRoutine());
        }

        public void SkipIntroCutscene()
        {
            if (!IsPlaying) return;
            _skipRequested = true;
        }

        private void ResolveReferences()
        {
            if (_ramaTransform == null)
            {
                GameObject player = GameObject.FindWithTag("Player");
                if (player != null) _ramaTransform = player.transform;
            }

            if (_palaceRoot == null)
            {
                GameObject palace = GameObject.Find("Ayodhya_Palace");
                if (palace != null) _palaceRoot = palace.transform;
            }

            if (_cameraController == null)
            {
                _cameraController = FindAnyObjectByType<CameraController>();
            }

            if (_ramaTransform != null)
            {
                if (_playerController == null) _playerController = _ramaTransform.GetComponent<PlayerController>();
                if (_playerCombat == null) _playerCombat = _ramaTransform.GetComponent<PlayerCombat>();
                if (_interactionController == null) _interactionController = _ramaTransform.GetComponent<InteractionController>();
                if (_ramaAnimationDriver == null) _ramaAnimationDriver = _ramaTransform.GetComponent<RamaAnimationDriver>();
                if (_ramaAnimator == null) _ramaAnimator = _ramaTransform.GetComponent<Animator>();
            }

            if (_hudSafeAreaCanvasGroup == null)
            {
                GameHudController hud = FindAnyObjectByType<GameHudController>();
                if (hud != null)
                {
                    Transform safeArea = hud.transform.Find("SafeArea");
                    Transform targetUi = safeArea != null ? safeArea : hud.transform;
                    _hudSafeAreaCanvasGroup = targetUi.GetComponent<CanvasGroup>();
                    if (_hudSafeAreaCanvasGroup == null)
                    {
                        _hudSafeAreaCanvasGroup = targetUi.gameObject.AddComponent<CanvasGroup>();
                    }
                }
            }
        }

        private void LockGameplayForCutscene()
        {
            if (_playerController != null) _playerController.enabled = false;
            if (_playerCombat != null) _playerCombat.enabled = false;
            if (_interactionController != null) _interactionController.enabled = false;
            if (_ramaAnimationDriver != null) _ramaAnimationDriver.enabled = false;
            if (_cameraController != null) _cameraController.enabled = false;

            if (_ramaAnimator != null)
            {
                _ramaAnimator.SetFloat("MoveSpeed", 0f);
                _ramaAnimator.SetBool("IsAiming", false);
            }

            SetHudVisibility(0f, false);
        }

        private void RestoreGameplayAfterCutscene(float finalYaw)
        {
            if (_cameraController != null)
            {
                _cameraController.SnapBehindTarget(finalYaw, _finalGameplayPitch);
                _cameraController.enabled = true;
            }

            if (_playerController != null) _playerController.enabled = true;
            if (_playerCombat != null) _playerCombat.enabled = true;
            if (_interactionController != null) _interactionController.enabled = true;
            if (_ramaAnimationDriver != null) _ramaAnimationDriver.enabled = true;

            SetHudVisibility(1f, true);
        }

        private void SetHudVisibility(float alpha, bool interactable)
        {
            if (_hudSafeAreaCanvasGroup == null) return;
            _hudSafeAreaCanvasGroup.alpha = alpha;
            _hudSafeAreaCanvasGroup.interactable = interactable;
            _hudSafeAreaCanvasGroup.blocksRaycasts = interactable;
        }

        private Vector3 ComputePalaceCenter()
        {
            if (_palaceRoot == null) return _palaceLookCenterFallback;

            Renderer[] renderers = _palaceRoot.GetComponentsInChildren<Renderer>();
            if (renderers == null || renderers.Length == 0) return _palaceLookCenterFallback;

            Bounds combined = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                combined.Encapsulate(renderers[i].bounds);
            }

            return new Vector3(combined.center.x, _palaceLookHeight, combined.center.z);
        }

        private IEnumerator IntroCutsceneRoutine()
        {
            IsPlaying = true;
            CurrentPhaseIndex = 1;
            LockGameplayForCutscene();
            CreateOverlayUi();
            OnIntroCutsceneStarted?.Invoke();

            Transform camTr = _cameraController != null
                ? _cameraController.transform
                : (Camera.main != null ? Camera.main.transform : null);

            float ramaYaw = _ramaTransform != null ? _ramaTransform.eulerAngles.y : 0f;
            Vector3 ramaPos = _ramaTransform != null ? _ramaTransform.position : Vector3.zero;
            Vector3 ramaPivot = ramaPos + _ramaLookOffset;
            Vector3 ramaForward = Quaternion.Euler(0f, ramaYaw, 0f) * Vector3.forward;

            Vector3 palaceCenter = ComputePalaceCenter();

            // Compute exact behind-Rama zoom start and gameplay end pose
            Quaternion zoomStartRot = Quaternion.Euler(_zoomStartPitch, ramaYaw, 0f);
            Vector3 zoomStartPos = ramaPivot - (zoomStartRot * Vector3.forward * _zoomStartDistance);
            Vector3 zoomStartLookTarget = ramaPivot + ramaForward * 1.4f;
            Quaternion zoomStartLookRot = Quaternion.LookRotation((zoomStartLookTarget - zoomStartPos).normalized, Vector3.up);

            Vector3 zoomEndPos;
            Quaternion zoomEndRot;
            if (_cameraController != null)
            {
                _cameraController.GetFollowPose(ramaYaw, _finalGameplayPitch, out zoomEndPos, out zoomEndRot);
            }
            else
            {
                zoomEndRot = Quaternion.Euler(_finalGameplayPitch, ramaYaw, 0f);
                zoomEndPos = ramaPivot - (zoomEndRot * Vector3.forward * 5.2f);
            }

            float startAngle = ramaYaw + _orbitStartAngleOffset;
            float endAngle = ramaYaw + _orbitStartAngleOffset + _orbitSweepDegrees;

            // --- Phase 1: Slow Round Orbit Around Ayodhya Palace ---
            float elapsed = 0f;
            while (elapsed < _palaceOrbitDuration && !_skipRequested)
            {
                float dt = Time.deltaTime;
                elapsed += dt;

                float u = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, _palaceOrbitDuration));
                float eased = EaseInOutSine(u);

                float angleDeg = Mathf.Lerp(startAngle, endAngle, eased);
                float radius = Mathf.Lerp(_orbitStartRadius, _orbitEndRadius, eased);
                float height = Mathf.Lerp(_orbitStartHeight, _orbitEndHeight, eased);

                Vector3 camPos = EvaluateOrbitPosition(palaceCenter, angleDeg, radius, height);
                if (camTr != null)
                {
                    camTr.position = camPos;
                    camTr.LookAt(palaceCenter);
                }

                // Fade caption cleanly in during the first 1s and out near the end of the orbit
                if (_captionGroup != null)
                {
                    float fadeIn = Mathf.Clamp01(u / 0.14f);
                    float fadeOut = Mathf.Clamp01((1f - u) / 0.15f);
                    _captionGroup.alpha = Mathf.Min(fadeIn, fadeOut);
                }

                if (_skipGroup != null)
                {
                    _skipGroup.alpha = Mathf.Clamp01(_playElapsed / 0.6f) * 0.78f;
                }

                yield return null;
            }

            if (_captionGroup != null) _captionGroup.alpha = 0f;

            // --- Phase 2: Smooth Glide From Palace Orbit To Directly Behind Lord Rama ---
            CurrentPhaseIndex = 2;
            Vector3 orbitEndPos = EvaluateOrbitPosition(palaceCenter, endAngle, _orbitEndRadius, _orbitEndHeight);
            Quaternion orbitEndRot = Quaternion.LookRotation((palaceCenter - orbitEndPos).normalized, Vector3.up);

            elapsed = 0f;
            while (elapsed < _approachBehindDuration && !_skipRequested)
            {
                float dt = Time.deltaTime;
                elapsed += dt;
                float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / Mathf.Max(0.01f, _approachBehindDuration)));

                if (camTr != null)
                {
                    camTr.position = Vector3.Lerp(orbitEndPos, zoomStartPos, u);
                    camTr.rotation = Quaternion.Slerp(orbitEndRot, zoomStartLookRot, u);
                }

                yield return null;
            }

            // --- Phase 3: Slow Zoom-In From Behind Lord Rama Toward Gameplay Framing ---
            CurrentPhaseIndex = 3;
            elapsed = 0f;
            while (elapsed < _zoomInDuration && !_skipRequested)
            {
                float dt = Time.deltaTime;
                elapsed += dt;
                float rawU = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, _zoomInDuration));
                float u = Mathf.SmoothStep(0f, 1f, rawU);

                if (camTr != null)
                {
                    camTr.position = Vector3.Lerp(zoomStartPos, zoomEndPos, u);
                    camTr.rotation = Quaternion.Slerp(zoomStartLookRot, zoomEndRot, u);
                }

                // Smoothly retract letterbox bars & fade in gameplay HUD during the final 30% of the zoom
                float hudBlend = Mathf.Clamp01((rawU - 0.68f) / 0.32f);
                UpdateLetterboxOpenAmount(hudBlend);
                SetHudVisibility(hudBlend, false);
                if (_skipGroup != null)
                {
                    _skipGroup.alpha = (1f - hudBlend) * 0.78f;
                }

                yield return null;
            }

            // Guarantee final exact behind-Rama framing before enabling CameraController
            if (camTr != null)
            {
                camTr.SetPositionAndRotation(zoomEndPos, zoomEndRot);
            }

            if (_overlayCanvasGo != null)
            {
                Destroy(_overlayCanvasGo);
                _overlayCanvasGo = null;
            }

            CurrentPhaseIndex = 0;
            IsPlaying = false;
            RestoreGameplayAfterCutscene(ramaYaw);
            OnIntroCutsceneCompleted?.Invoke();
        }

        private static Vector3 EvaluateOrbitPosition(Vector3 center, float angleDeg, float radius, float height)
        {
            float rad = angleDeg * Mathf.Deg2Rad;
            Vector3 radial = new Vector3(-Mathf.Sin(rad), 0f, -Mathf.Cos(rad)) * radius;
            return new Vector3(center.x + radial.x, height, center.z + radial.z);
        }

        private static float EaseInOutSine(float t)
        {
            return -(Mathf.Cos(Mathf.PI * t) - 1f) * 0.5f;
        }

        private void UpdateLetterboxOpenAmount(float openAmount)
        {
            float barHeight = Mathf.Lerp(82f, 0f, openAmount);
            if (_topBarRect != null)
            {
                _topBarRect.sizeDelta = new Vector2(0f, barHeight);
            }
            if (_bottomBarRect != null)
            {
                _bottomBarRect.sizeDelta = new Vector2(0f, barHeight);
            }
        }

        private static bool WasSkipInputPressed()
        {
            if (AdventureTouchControls.Tapped) return true;
            if (Keyboard.current != null)
            {
                if (Keyboard.current.spaceKey.wasPressedThisFrame ||
                    Keyboard.current.escapeKey.wasPressedThisFrame ||
                    Keyboard.current.enterKey.wasPressedThisFrame)
                {
                    return true;
                }
            }

            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                return true;
            }

            return false;
        }

        private void CreateOverlayUi()
        {
            if (_overlayCanvasGo != null) return;

            _overlayCanvasGo = new GameObject("AyodhyaIntroCutsceneOverlay");
            Canvas canvas = _overlayCanvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 150;

            CanvasScaler scaler = _overlayCanvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            // Top letterbox bar
            GameObject topBar = new GameObject("TopLetterboxBar", typeof(RectTransform), typeof(Image));
            topBar.transform.SetParent(_overlayCanvasGo.transform, false);
            _topBarRect = topBar.GetComponent<RectTransform>();
            _topBarRect.anchorMin = new Vector2(0f, 1f);
            _topBarRect.anchorMax = new Vector2(1f, 1f);
            _topBarRect.pivot = new Vector2(0.5f, 1f);
            _topBarRect.sizeDelta = new Vector2(0f, 82f);
            topBar.GetComponent<Image>().color = new Color(0.03f, 0.02f, 0.02f, 0.92f);

            // Bottom letterbox bar
            GameObject bottomBar = new GameObject("BottomLetterboxBar", typeof(RectTransform), typeof(Image));
            bottomBar.transform.SetParent(_overlayCanvasGo.transform, false);
            _bottomBarRect = bottomBar.GetComponent<RectTransform>();
            _bottomBarRect.anchorMin = new Vector2(0f, 0f);
            _bottomBarRect.anchorMax = new Vector2(1f, 0f);
            _bottomBarRect.pivot = new Vector2(0.5f, 0f);
            _bottomBarRect.sizeDelta = new Vector2(0f, 82f);
            bottomBar.GetComponent<Image>().color = new Color(0.03f, 0.02f, 0.02f, 0.92f);

            // Title caption block
            GameObject captionGo = new GameObject("IntroCaption", typeof(RectTransform), typeof(CanvasGroup));
            captionGo.transform.SetParent(_overlayCanvasGo.transform, false);
            RectTransform capRect = captionGo.GetComponent<RectTransform>();
            capRect.anchorMin = new Vector2(0.5f, 0f);
            capRect.anchorMax = new Vector2(0.5f, 0f);
            capRect.pivot = new Vector2(0.5f, 0f);
            capRect.anchoredPosition = new Vector2(0f, 106f);
            capRect.sizeDelta = new Vector2(1100f, 110f);
            _captionGroup = captionGo.GetComponent<CanvasGroup>();
            _captionGroup.alpha = 0f;

            GameObject titleGo = new GameObject("TitleText", typeof(RectTransform), typeof(TextMeshProUGUI));
            titleGo.transform.SetParent(captionGo.transform, false);
            RectTransform titleRect = titleGo.GetComponent<RectTransform>();
            titleRect.anchorMin = new Vector2(0f, 0.45f);
            titleRect.anchorMax = new Vector2(1f, 1f);
            titleRect.offsetMin = Vector2.zero;
            titleRect.offsetMax = Vector2.zero;
            TextMeshProUGUI titleTmp = titleGo.GetComponent<TextMeshProUGUI>();
            titleTmp.text = _chapterCaption;
            titleTmp.fontSize = 36f;
            titleTmp.fontStyle = FontStyles.Bold;
            titleTmp.alignment = TextAlignmentOptions.Center;
            titleTmp.color = new Color(0.98f, 0.83f, 0.42f, 1f);

            GameObject subGo = new GameObject("SubtitleText", typeof(RectTransform), typeof(TextMeshProUGUI));
            subGo.transform.SetParent(captionGo.transform, false);
            RectTransform subRect = subGo.GetComponent<RectTransform>();
            subRect.anchorMin = new Vector2(0f, 0f);
            subRect.anchorMax = new Vector2(1f, 0.48f);
            subRect.offsetMin = Vector2.zero;
            subRect.offsetMax = Vector2.zero;
            TextMeshProUGUI subTmp = subGo.GetComponent<TextMeshProUGUI>();
            subTmp.text = _palaceSubtitle;
            subTmp.fontSize = 23f;
            subTmp.alignment = TextAlignmentOptions.Center;
            subTmp.color = new Color(0.95f, 0.90f, 0.78f, 0.92f);

            // Subtle skip hint
            if (_allowSkip)
            {
                GameObject skipGo = new GameObject("SkipHint", typeof(RectTransform), typeof(CanvasGroup), typeof(TextMeshProUGUI));
                skipGo.transform.SetParent(_overlayCanvasGo.transform, false);
                RectTransform skipRect = skipGo.GetComponent<RectTransform>();
                skipRect.anchorMin = new Vector2(1f, 0f);
                skipRect.anchorMax = new Vector2(1f, 0f);
                skipRect.pivot = new Vector2(1f, 0f);
                skipRect.anchoredPosition = new Vector2(-36f, 24f);
                skipRect.sizeDelta = new Vector2(360f, 36f);
                _skipGroup = skipGo.GetComponent<CanvasGroup>();
                _skipGroup.alpha = 0f;

                TextMeshProUGUI skipTmp = skipGo.GetComponent<TextMeshProUGUI>();
                skipTmp.text = Touchscreen.current != null ? "Tap to skip" : "Press Space or Click to Skip";
                skipTmp.fontSize = 18f;
                skipTmp.alignment = TextAlignmentOptions.Right;
                skipTmp.color = new Color(0.92f, 0.86f, 0.72f, 0.9f);
            }
        }
    }
}
