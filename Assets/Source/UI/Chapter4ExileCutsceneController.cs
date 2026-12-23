using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Source.Combat;
using Source.Interaction;
using Source.Player;
using Source.Quests;

namespace Source.UI
{
    /// <summary>
    /// Handles Chapter 4 ("The Path of Exile") dusk opening camera transition and
    /// the Sarayu frontier departure finale cutscene with Rama, Sita, and Lakshmana.
    /// </summary>
    public class Chapter4ExileCutsceneController : MonoBehaviour
    {
        private static readonly int MoveSpeedHash = Animator.StringToHash("MoveSpeed");
        private static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
        private static readonly int IsAimingHash = Animator.StringToHash("IsAiming");
        private static readonly int IsNamasteHash = Animator.StringToHash("IsNamaste");
        private static readonly int PoseStateHash = Animator.StringToHash("PoseState");

        [Header("Actors")]
        [SerializeField] private Transform _ramaTransform;
        [SerializeField] private Transform _sitaTransform;
        [SerializeField] private Transform _lakshmanaTransform;

        [Header("Opening & Finale Anchors")]
        [SerializeField] private bool _playOpeningOnStart = true;
        [SerializeField] private float _openingDuration = 4.6f;
        [SerializeField] private float _finaleNamasteDuration = 2.4f;
        [SerializeField] private float _finaleTurnDuration = 0.65f;
        [SerializeField] private float _finaleWalkDuration = 3.0f;
        [SerializeField] private float _finaleWalkSpeed = 2.45f;
        [SerializeField] private Vector3 _sarayuAnchor = new Vector3(0f, 0.05f, -106f);

        public bool IsPlaying { get; private set; }

        private CanvasGroup _hudCanvasGroup;
        private GameObject _overlayCanvasGo;
        private RectTransform _topBarRect;
        private RectTransform _bottomBarRect;
        private CanvasGroup _captionGroup;
        private TMP_Text _captionTitleText;
        private TMP_Text _captionBodyText;
        private bool _skipRequested;

        private void Awake()
        {
            ResolveReferences();
        }

        private void Start()
        {
            if (_playOpeningOnStart)
            {
                StartCoroutine(OpeningCutsceneRoutine());
            }
        }

        private void Update()
        {
            if (!IsPlaying) return;
            Keyboard kb = Keyboard.current;
            if (AdventureTouchControls.Tapped || (kb != null && (kb.escapeKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)))
            {
                _skipRequested = true;
            }
        }

        private void OnDestroy()
        {
            if (_overlayCanvasGo != null) Destroy(_overlayCanvasGo);
        }

        private void ResolveReferences()
        {
            if (_ramaTransform == null)
            {
                GameObject p = GameObject.FindWithTag("Player");
                if (p != null) _ramaTransform = p.transform;
            }
            if (_sitaTransform == null)
            {
                GameObject s = GameObject.Find("NPC_GoddessSita");
                if (s != null) _sitaTransform = s.transform;
            }
            if (_lakshmanaTransform == null)
            {
                GameObject l = GameObject.Find("NPC_Lakshmana");
                if (l != null) _lakshmanaTransform = l.transform;
            }
            if (_hudCanvasGroup == null)
            {
                GameHudController hud = FindAnyObjectByType<GameHudController>();
                if (hud != null)
                {
                    Transform safe = hud.transform.Find("SafeArea");
                    Transform target = safe != null ? safe : hud.transform;
                    _hudCanvasGroup = target.GetComponent<CanvasGroup>();
                    if (_hudCanvasGroup == null) _hudCanvasGroup = target.gameObject.AddComponent<CanvasGroup>();
                }
            }
        }

        private IEnumerator OpeningCutsceneRoutine()
        {
            IsPlaying = true;
            _skipRequested = false;
            ResolveReferences();

            PlayerController pc = _ramaTransform != null ? _ramaTransform.GetComponent<PlayerController>() : null;
            PlayerCombat combat = _ramaTransform != null ? _ramaTransform.GetComponent<PlayerCombat>() : null;
            InteractionController inter = _ramaTransform != null ? _ramaTransform.GetComponent<InteractionController>() : null;
            RamaAnimationDriver driver = _ramaTransform != null ? _ramaTransform.GetComponent<RamaAnimationDriver>() : null;
            CameraController camCtrl = FindAnyObjectByType<CameraController>();

            if (pc != null) pc.enabled = false;
            if (combat != null) combat.enabled = false;
            if (inter != null) inter.enabled = false;
            if (driver != null) driver.enabled = false;
            if (camCtrl != null) camCtrl.enabled = false;

            SetHudVisibility(0f, false);
            CreateOverlayUi();

            Transform camTr = camCtrl != null
                ? camCtrl.transform
                : (Camera.main != null ? Camera.main.transform : null);

            Vector3 throneFocus = new Vector3(0f, 3.0f, 21.5f);
            Vector3 camStart = new Vector3(4.8f, 3.6f, 8.5f);
            Vector3 camMid = new Vector3(-3.8f, 2.9f, 12.2f);
            Vector3 ramaPos = _ramaTransform != null ? _ramaTransform.position : new Vector3(0f, 1.2f, 4.0f);
            float ramaYaw = _ramaTransform != null ? _ramaTransform.eulerAngles.y : 0f;

            Vector3 camEnd;
            Quaternion camEndRot;
            if (camCtrl != null)
            {
                camCtrl.GetFollowPose(ramaYaw, 14f, out camEnd, out camEndRot);
            }
            else
            {
                camEnd = ramaPos + new Vector3(0f, 2.8f, -4.8f);
                camEndRot = Quaternion.LookRotation((ramaPos + Vector3.up * 1.4f - camEnd).normalized, Vector3.up);
            }

            SetCaption("CHAPTER IV  •  THE PATH OF EXILE",
                "Dusk falls over Ayodhya. Queen Kaikeyi demands the sacred boons sworn to her long ago.");
            yield return AnimateBars(0f, 1f, 0.30f);

            float t = 0f;
            while (t < _openingDuration && !_skipRequested)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / Mathf.Max(0.01f, _openingDuration));
                if (camTr != null)
                {
                    if (u < 0.55f)
                    {
                        float p = Mathf.SmoothStep(0f, 1f, u / 0.55f);
                        camTr.position = Vector3.Lerp(camStart, camMid, p);
                        camTr.LookAt(throneFocus);
                    }
                    else
                    {
                        float p = Mathf.SmoothStep(0f, 1f, (u - 0.55f) / 0.45f);
                        camTr.position = Vector3.Lerp(camMid, camEnd, p);
                        camTr.LookAt(Vector3.Lerp(throneFocus, ramaPos + Vector3.up * 1.45f, p));
                    }
                }
                yield return null;
            }

            yield return AnimateBars(1f, 0f, 0.35f);
            if (_overlayCanvasGo != null)
            {
                Destroy(_overlayCanvasGo);
                _overlayCanvasGo = null;
            }

            if (camCtrl != null)
            {
                camCtrl.SnapBehindTarget(ramaYaw, 14f);
                camCtrl.enabled = true;
            }
            if (pc != null) pc.enabled = true;
            if (combat != null) combat.enabled = true;
            if (inter != null) inter.enabled = true;
            if (driver != null) driver.enabled = true;

            SetHudVisibility(1f, true);
            IsPlaying = false;
        }

        public void PlayExileFinaleCutscene(Action onCompleted)
        {
            if (IsPlaying) return;
            StartCoroutine(FinaleCutsceneRoutine(onCompleted));
        }

        private IEnumerator FinaleCutsceneRoutine(Action onCompleted)
        {
            IsPlaying = true;
            _skipRequested = false;
            ResolveReferences();

            PlayerController pc = _ramaTransform != null ? _ramaTransform.GetComponent<PlayerController>() : null;
            PlayerCombat combat = _ramaTransform != null ? _ramaTransform.GetComponent<PlayerCombat>() : null;
            InteractionController inter = _ramaTransform != null ? _ramaTransform.GetComponent<InteractionController>() : null;
            RamaAnimationDriver driver = _ramaTransform != null ? _ramaTransform.GetComponent<RamaAnimationDriver>() : null;
            CharacterController ramaCc = _ramaTransform != null ? _ramaTransform.GetComponent<CharacterController>() : null;
            CameraController camCtrl = FindAnyObjectByType<CameraController>();

            if (pc != null) pc.enabled = false;
            if (combat != null) combat.enabled = false;
            if (inter != null) inter.enabled = false;
            if (driver != null) driver.enabled = false;
            if (ramaCc != null) ramaCc.enabled = false;
            if (camCtrl != null) camCtrl.enabled = false;

            ExileCompanionFollower[] followers = FindObjectsByType<ExileCompanionFollower>();
            for (int i = 0; i < followers.Length; i++)
            {
                followers[i].IsPaused = true;
                followers[i].enabled = false;
            }

            SitaAnimationDriver[] sitaDrivers = FindObjectsByType<SitaAnimationDriver>();
            for (int i = 0; i < sitaDrivers.Length; i++) sitaDrivers[i].enabled = false;

            CharacterController sitaCc = _sitaTransform != null ? _sitaTransform.GetComponent<CharacterController>() : null;
            CharacterController lakshCc = _lakshmanaTransform != null ? _lakshmanaTransform.GetComponent<CharacterController>() : null;
            if (sitaCc != null) sitaCc.enabled = false;
            if (lakshCc != null) lakshCc.enabled = false;

            Animator ramaAnim = _ramaTransform != null ? _ramaTransform.GetComponent<Animator>() : null;
            Animator sitaAnim = _sitaTransform != null ? _sitaTransform.GetComponent<Animator>() : null;
            Animator lakshAnim = _lakshmanaTransform != null ? _lakshmanaTransform.GetComponent<Animator>() : null;

            Transform ramaBowT = FindChildRecursive(_ramaTransform, "Kodanda_Bow");
            Transform lakshBowT = FindChildRecursive(_lakshmanaTransform, "Lakshmana_Bow");
            Transform ramaArrowT = FindChildRecursive(_ramaTransform, "NockedArrowVisual");
            GameObject ramaBow = ramaBowT != null ? ramaBowT.gameObject : null;
            GameObject lakshBow = lakshBowT != null ? lakshBowT.gameObject : null;
            GameObject ramaArrow = ramaArrowT != null ? ramaArrowT.gameObject : null;
            if (ramaBow != null) ramaBow.SetActive(false);
            if (lakshBow != null) lakshBow.SetActive(false);
            if (ramaArrow != null) ramaArrow.SetActive(false);

            SetHudVisibility(0f, false);
            CreateOverlayUi();

            float groundY = SampleGroundY(_sarayuAnchor.x, _sarayuAnchor.z, _sarayuAnchor.y);
            Quaternion faceAyodhya = Quaternion.Euler(0f, 0f, 0f);
            Quaternion faceWilderness = Quaternion.Euler(0f, 180f, 0f);

            SetActorPose(_ramaTransform, new Vector3(0f, groundY, _sarayuAnchor.z), faceAyodhya);
            SetActorPose(_sitaTransform, new Vector3(-1.15f, groundY, _sarayuAnchor.z + 0.25f), faceAyodhya);
            SetActorPose(_lakshmanaTransform, new Vector3(1.15f, groundY, _sarayuAnchor.z + 0.25f), faceAyodhya);

            if (ramaAnim != null)
            {
                ramaAnim.SetFloat(MoveSpeedHash, 0f);
                ramaAnim.SetBool(IsGroundedHash, true);
                ramaAnim.SetBool(IsAimingHash, false);
                ramaAnim.SetBool(IsNamasteHash, true);
            }
            if (sitaAnim != null)
            {
                sitaAnim.SetFloat(MoveSpeedHash, 0f);
                sitaAnim.SetBool(IsGroundedHash, true);
                sitaAnim.SetInteger(PoseStateHash, 1);
            }
            if (lakshAnim != null)
            {
                lakshAnim.SetFloat(MoveSpeedHash, 0f);
                lakshAnim.SetBool(IsGroundedHash, true);
                lakshAnim.SetBool(IsAimingHash, false);
                lakshAnim.SetBool(IsNamasteHash, true);
            }

            Transform camTr = camCtrl != null
                ? camCtrl.transform
                : (Camera.main != null ? Camera.main.transform : null);

            yield return AnimateBars(0f, 1f, 0.30f);
            SetCaption("FAREWELL TO AYODHYA",
                "Turning one last time toward Ayodhya's twilight spires, Rama bows in steadfast dharma.");

            Vector3 lookGroup = new Vector3(0f, groundY + 1.35f, _sarayuAnchor.z + 0.2f);
            Vector3 camStart1 = new Vector3(2.9f, groundY + 2.0f, _sarayuAnchor.z + 4.4f);
            Vector3 camEnd1 = new Vector3(-2.6f, groundY + 2.25f, _sarayuAnchor.z + 4.8f);

            float t = 0f;
            while (t < _finaleNamasteDuration && !_skipRequested)
            {
                t += Time.deltaTime;
                float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / Mathf.Max(0.01f, _finaleNamasteDuration)));
                if (camTr != null)
                {
                    camTr.position = Vector3.Lerp(camStart1, camEnd1, u);
                    camTr.LookAt(lookGroup);
                }
                yield return null;
            }

            if (ramaAnim != null) ramaAnim.SetBool(IsNamasteHash, false);
            if (sitaAnim != null) sitaAnim.SetInteger(PoseStateHash, 0);
            if (lakshAnim != null) lakshAnim.SetBool(IsNamasteHash, false);

            if (ramaBow != null) ramaBow.SetActive(true);
            if (lakshBow != null) lakshBow.SetActive(true);

            t = 0f;
            while (t < _finaleTurnDuration && !_skipRequested)
            {
                t += Time.deltaTime;
                float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / Mathf.Max(0.01f, _finaleTurnDuration)));
                if (_ramaTransform != null) _ramaTransform.rotation = Quaternion.Slerp(faceAyodhya, faceWilderness, u);
                if (_sitaTransform != null) _sitaTransform.rotation = Quaternion.Slerp(faceAyodhya, faceWilderness, u);
                if (_lakshmanaTransform != null) _lakshmanaTransform.rotation = Quaternion.Slerp(faceAyodhya, faceWilderness, u);
                yield return null;
            }

            SetCaption("INTO THE WILDERNESS",
                "Side by side, Lord Rama, Goddess Sita, and Lord Lakshmana cross the Sarayu river toward fourteen years of exile.");

            t = 0f;
            while (t < _finaleWalkDuration && !_skipRequested)
            {
                float dt = Time.deltaTime;
                t += dt;
                float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / Mathf.Max(0.01f, _finaleWalkDuration)));

                if (ramaAnim != null) { ramaAnim.SetBool(IsGroundedHash, true); ramaAnim.SetFloat(MoveSpeedHash, 0.5f); }
                if (sitaAnim != null) { sitaAnim.SetBool(IsGroundedHash, true); sitaAnim.SetInteger(PoseStateHash, 0); sitaAnim.SetFloat(MoveSpeedHash, 0.5f); }
                if (lakshAnim != null) { lakshAnim.SetBool(IsGroundedHash, true); lakshAnim.SetBool(IsNamasteHash, false); lakshAnim.SetFloat(MoveSpeedHash, 0.5f); }

                AdvanceActorWalk(_ramaTransform, _finaleWalkSpeed * dt, groundY);
                AdvanceActorWalk(_sitaTransform, _finaleWalkSpeed * dt, groundY);
                AdvanceActorWalk(_lakshmanaTransform, _finaleWalkSpeed * dt, groundY);

                if (camTr != null && _ramaTransform != null)
                {
                    Vector3 desiredCam = _ramaTransform.position + Vector3.Lerp(new Vector3(3.2f, 2.3f, 5.0f), new Vector3(1.8f, 3.9f, 8.8f), u);
                    camTr.position = Vector3.Lerp(camTr.position, desiredCam, dt * 4.5f);
                    camTr.LookAt(_ramaTransform.position + Vector3.up * 1.25f);
                }

                yield return null;
            }

            if (ramaAnim != null) ramaAnim.SetFloat(MoveSpeedHash, 0f);
            if (sitaAnim != null) sitaAnim.SetFloat(MoveSpeedHash, 0f);
            if (lakshAnim != null) lakshAnim.SetFloat(MoveSpeedHash, 0f);

            yield return AnimateBars(1f, 0f, 0.35f);
            if (_overlayCanvasGo != null)
            {
                Destroy(_overlayCanvasGo);
                _overlayCanvasGo = null;
            }

            SetHudVisibility(1f, true);
            IsPlaying = false;
            onCompleted?.Invoke();
        }

        private void AdvanceActorWalk(Transform actor, float stepDistance, float fallbackGroundY)
        {
            if (actor == null) return;
            Vector3 next = actor.position + Vector3.back * stepDistance;
            next.y = SampleGroundY(next.x, next.z, fallbackGroundY);
            actor.position = next;
        }

        private static void SetActorPose(Transform actor, Vector3 pos, Quaternion rot)
        {
            if (actor == null) return;
            actor.SetPositionAndRotation(pos, rot);
        }

        private float SampleGroundY(float x, float z, float fallbackY)
        {
            RaycastHit[] hits = Physics.RaycastAll(
                new Vector3(x, fallbackY + 4f, z),
                Vector3.down,
                12f,
                ~0,
                QueryTriggerInteraction.Ignore);

            float highestGroundY = float.NegativeInfinity;
            for (int i = 0; i < hits.Length; i++)
            {
                Transform hitTr = hits[i].collider.transform;
                if (IsActorTransform(hitTr)) continue;
                if (hits[i].point.y > highestGroundY)
                {
                    highestGroundY = hits[i].point.y;
                }
            }

            return highestGroundY > float.NegativeInfinity ? highestGroundY : fallbackY;
        }

        private bool IsActorTransform(Transform target)
        {
            if (target == null) return false;
            if (_ramaTransform != null && (target == _ramaTransform || target.IsChildOf(_ramaTransform))) return true;
            if (_sitaTransform != null && (target == _sitaTransform || target.IsChildOf(_sitaTransform))) return true;
            if (_lakshmanaTransform != null && (target == _lakshmanaTransform || target.IsChildOf(_lakshmanaTransform))) return true;
            return false;
        }

        private void SetHudVisibility(float alpha, bool interactable)
        {
            if (_hudCanvasGroup == null) return;
            _hudCanvasGroup.alpha = alpha;
            _hudCanvasGroup.interactable = interactable;
            _hudCanvasGroup.blocksRaycasts = interactable;
        }

        private void CreateOverlayUi()
        {
            if (_overlayCanvasGo != null) return;

            _overlayCanvasGo = new GameObject("Chapter4CutsceneOverlay");
            Canvas canvas = _overlayCanvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 160;

            CanvasScaler scaler = _overlayCanvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            _topBarRect = CreateBar("TopBar", _overlayCanvasGo.transform, true);
            _bottomBarRect = CreateBar("BottomBar", _overlayCanvasGo.transform, false);

            GameObject capGo = new GameObject("CaptionPanel", typeof(RectTransform), typeof(CanvasGroup));
            capGo.transform.SetParent(_overlayCanvasGo.transform, false);
            _captionGroup = capGo.GetComponent<CanvasGroup>();
            RectTransform cr = capGo.GetComponent<RectTransform>();
            cr.anchorMin = new Vector2(0.5f, 0f);
            cr.anchorMax = new Vector2(0.5f, 0f);
            cr.pivot = new Vector2(0.5f, 0f);
            cr.anchoredPosition = new Vector2(0f, 22f);
            cr.sizeDelta = new Vector2(1380f, 90f);

            _captionTitleText = CreateCaptionText("Title", capGo.transform, new Vector2(0f, 26f), 20, new Color(0.98f, 0.80f, 0.34f, 1f));
            _captionBodyText = CreateCaptionText("Body", capGo.transform, new Vector2(0f, -12f), 24, new Color(0.97f, 0.94f, 0.86f, 1f));
        }

        private static RectTransform CreateBar(string name, Transform parent, bool isTop)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = new Color(0.03f, 0.02f, 0.02f, 0.96f);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = isTop ? new Vector2(0f, 1f) : new Vector2(0f, 0f);
            rt.anchorMax = isTop ? new Vector2(1f, 1f) : new Vector2(1f, 0f);
            rt.pivot = isTop ? new Vector2(0.5f, 1f) : new Vector2(0.5f, 0f);
            rt.sizeDelta = Vector2.zero;
            return rt;
        }

        private static TMP_Text CreateCaptionText(string name, Transform parent, Vector2 pos, float size, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(1340f, 44f);
            TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.fontSize = size;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = color;
            return tmp;
        }

        private void SetCaption(string title, string body)
        {
            if (_captionTitleText != null) _captionTitleText.text = title;
            if (_captionBodyText != null) _captionBodyText.text = body;
            if (_captionGroup != null) _captionGroup.alpha = 1f;
        }

        private IEnumerator AnimateBars(float from, float to, float duration)
        {
            if (to < from && _captionGroup != null) _captionGroup.alpha = 0f;
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float u = Mathf.SmoothStep(from, to, Mathf.Clamp01(t / Mathf.Max(0.01f, duration)));
                if (_topBarRect != null) _topBarRect.sizeDelta = new Vector2(0f, 108f * u);
                if (_bottomBarRect != null) _bottomBarRect.sizeDelta = new Vector2(0f, 126f * u);
                yield return null;
            }
        }

        private static Transform FindChildRecursive(Transform root, string targetName)
        {
            if (root == null) return null;
            if (root.name == targetName) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform hit = FindChildRecursive(root.GetChild(i), targetName);
                if (hit != null) return hit;
            }
            return null;
        }
    }
}
