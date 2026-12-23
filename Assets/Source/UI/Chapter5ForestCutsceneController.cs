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
    /// Handles Chapter 5 ("Life in the Forest") sunlit Panchavati opening glide and
    /// the Surpanakha confrontation & escalation finale cutscene leading into Chapter 6.
    /// </summary>
    public class Chapter5ForestCutsceneController : MonoBehaviour
    {
        private static readonly int MoveSpeedHash = Animator.StringToHash("MoveSpeed");
        private static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
        private static readonly int IsAimingHash = Animator.StringToHash("IsAiming");
        private static readonly int IsNamasteHash = Animator.StringToHash("IsNamaste");
        private static readonly int PoseStateHash = Animator.StringToHash("PoseState");
        private static readonly int HitTriggerHash = Animator.StringToHash("Hit");

        [Header("Actors")]
        [SerializeField] private Transform _ramaTransform;
        [SerializeField] private Transform _sitaTransform;
        [SerializeField] private Transform _lakshmanaTransform;
        [SerializeField] private Transform _surpanakhaTransform;

        [Header("Timing")]
        [SerializeField] private bool _playOpeningOnStart = true;
        [SerializeField] private float _openingDuration = 4.6f;
        [SerializeField] private float _confrontDuration = 2.6f;
        [SerializeField] private float _escalationDuration = 2.2f;
        [SerializeField] private float _retreatDuration = 2.8f;
        [SerializeField] private float _surpanakhaFleeSpeed = 4.4f;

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
            if (_surpanakhaTransform == null)
            {
                GameObject surp = GameObject.Find("NPC_Surpanakha");
                if (surp != null) _surpanakhaTransform = surp.transform;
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

            Vector3 hermitageFocus = new Vector3(0f, 1.9f, 12.5f);
            Vector3 camStart = new Vector3(-9.5f, 5.2f, 2.5f);
            Vector3 camMid = new Vector3(7.5f, 3.6f, 5.5f);
            Vector3 ramaPos = _ramaTransform != null ? _ramaTransform.position : new Vector3(0f, 0.1f, 3.5f);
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

            SetCaption("CHAPTER V  •  LIFE IN THE FOREST",
                "Along the sunlit Godavari banks at Panchavati, Rama, Sita, and Lakshmana build a serene hermitage.");
            yield return AnimateBars(0f, 1f, 0.30f);

            float t = 0f;
            while (t < _openingDuration && !_skipRequested)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / Mathf.Max(0.01f, _openingDuration));
                if (camTr != null)
                {
                    if (u < 0.56f)
                    {
                        float p = Mathf.SmoothStep(0f, 1f, u / 0.56f);
                        camTr.position = Vector3.Lerp(camStart, camMid, p);
                        camTr.LookAt(hermitageFocus);
                    }
                    else
                    {
                        float p = Mathf.SmoothStep(0f, 1f, (u - 0.56f) / 0.44f);
                        camTr.position = Vector3.Lerp(camMid, camEnd, p);
                        camTr.LookAt(Vector3.Lerp(hermitageFocus, ramaPos + Vector3.up * 1.45f, p));
                    }
                }
                yield return null;
            }

            yield return AnimateBars(1f, 0f, 0.30f);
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

        public void PlaySurpanakhaFinaleCutscene(Action onCompleted)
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

            SitaAnimationDriver sitaDriver = _sitaTransform != null ? _sitaTransform.GetComponent<SitaAnimationDriver>() : null;
            if (sitaDriver != null) sitaDriver.enabled = false;

            DisableCc(_sitaTransform);
            DisableCc(_lakshmanaTransform);
            DisableCc(_surpanakhaTransform);

            // Ensure Surpanakha's renderers are visible for finale
            if (_surpanakhaTransform != null)
            {
                Renderer[] rs = _surpanakhaTransform.GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < rs.Length; i++) rs[i].enabled = true;
            }

            Animator ramaAnim = _ramaTransform != null ? _ramaTransform.GetComponent<Animator>() : null;
            Animator sitaAnim = _sitaTransform != null ? _sitaTransform.GetComponent<Animator>() : null;
            Animator lakshAnim = _lakshmanaTransform != null ? _lakshmanaTransform.GetComponent<Animator>() : null;
            Animator surpAnim = _surpanakhaTransform != null ? _surpanakhaTransform.GetComponent<Animator>() : null;

            Transform ramaNocked = FindChildRecursive(_ramaTransform, "NockedArrowVisual");
            if (ramaNocked != null) ramaNocked.gameObject.SetActive(false);

            float groundY = SampleGroundY(0f, 3.0f, 0f);
            Quaternion faceSouth = Quaternion.Euler(0f, 180f, 0f);
            Quaternion faceNorth = Quaternion.Euler(0f, 0f, 0f);

            SetActorPose(_ramaTransform, new Vector3(-0.35f, groundY, 4.6f), faceSouth);
            SetActorPose(_sitaTransform, new Vector3(-1.85f, groundY, 5.5f), faceSouth);
            SetActorPose(_lakshmanaTransform, new Vector3(1.15f, groundY, 4.3f), faceSouth);
            SetActorPose(_surpanakhaTransform, new Vector3(0.2f, groundY, 0.8f), faceNorth);

            SetCalmStand(ramaAnim, false);
            SetCalmStand(lakshAnim, false);
            if (sitaAnim != null)
            {
                sitaAnim.SetFloat(MoveSpeedHash, 0f);
                sitaAnim.SetBool(IsGroundedHash, true);
                sitaAnim.SetInteger(PoseStateHash, 0);
            }
            if (surpAnim != null)
            {
                surpAnim.SetFloat(MoveSpeedHash, 0f);
                surpAnim.SetBool(IsGroundedHash, true);
                surpAnim.SetInteger(PoseStateHash, 1);
            }

            SetHudVisibility(0f, false);
            CreateOverlayUi();

            Transform camTr = camCtrl != null
                ? camCtrl.transform
                : (Camera.main != null ? Camera.main.transform : null);

            // Beat 1: Tense confrontation at Panchavati clearing
            yield return AnimateBars(0f, 1f, 0.30f);
            SetCaption("THE SHADOW IN PANCHAVATI",
                "Surpanakha's honeyed words turn to wrath as Lord Rama stands steadfast beside Goddess Sita.");

            Vector3 camStart1 = new Vector3(-3.8f, groundY + 2.1f, 0.5f);
            Vector3 camEnd1 = new Vector3(3.6f, groundY + 2.0f, 2.2f);
            Vector3 lookGroup = new Vector3(0f, groundY + 1.35f, 3.0f);

            float t = 0f;
            while (t < _confrontDuration && !_skipRequested)
            {
                t += Time.deltaTime;
                float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / Mathf.Max(0.01f, _confrontDuration)));
                if (camTr != null)
                {
                    camTr.position = Vector3.Lerp(camStart1, camEnd1, u);
                    camTr.LookAt(lookGroup);
                }
                yield return null;
            }

            // Beat 2: Lakshmana steps forward in guard stance; Surpanakha recoils in shock
            SetCaption("A THREAT FROM JANASTHANA",
                "Lord Lakshmana steps forward to defend the hermitage—thwarting Surpanakha's fury.");

            if (surpAnim != null)
            {
                surpAnim.SetInteger(PoseStateHash, 0);
                surpAnim.SetTrigger(HitTriggerHash);
            }
            if (lakshAnim != null)
            {
                lakshAnim.SetBool(IsAimingHash, true);
            }

            if (_surpanakhaTransform != null)
            {
                EffekseerEffectHelper.Play(
                    "CombatHitSpark",
                    _surpanakhaTransform.position + Vector3.up * 1.25f,
                    uniformScale: 1.15f);
            }

            Vector3 lakshStart = _lakshmanaTransform != null ? _lakshmanaTransform.position : Vector3.zero;
            Vector3 lakshGuard = lakshStart + new Vector3(-0.35f, 0f, -1.1f);
            t = 0f;
            while (t < _escalationDuration && !_skipRequested)
            {
                t += Time.deltaTime;
                float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / Mathf.Max(0.01f, _escalationDuration)));
                if (_lakshmanaTransform != null)
                {
                    Vector3 pos = Vector3.Lerp(lakshStart, lakshGuard, Mathf.Clamp01(u * 2f));
                    pos.y = SampleGroundY(pos.x, pos.z, groundY);
                    _lakshmanaTransform.position = pos;
                }
                if (camTr != null)
                {
                    camTr.position = Vector3.Lerp(camEnd1, new Vector3(2.8f, groundY + 1.85f, 6.2f), u);
                    camTr.LookAt(new Vector3(0.1f, groundY + 1.30f, 1.5f));
                }
                yield return null;
            }

            if (lakshAnim != null) lakshAnim.SetBool(IsAimingHash, false);

            // Beat 3: Surpanakha turns and sprints southward vowing Lanka's wrath
            SetCaption("VOW OF VENGEANCE",
                "Humiliated and enraged, Surpanakha flees southward—setting Ravana's eyes upon Panchavati.");

            if (_surpanakhaTransform != null) _surpanakhaTransform.rotation = faceSouth;
            if (surpAnim != null)
            {
                surpAnim.SetBool(IsGroundedHash, true);
                surpAnim.SetInteger(PoseStateHash, 0);
                surpAnim.SetFloat(MoveSpeedHash, 1.0f);
            }

            t = 0f;
            while (t < _retreatDuration && !_skipRequested)
            {
                float dt = Time.deltaTime;
                t += dt;
                if (_surpanakhaTransform != null)
                {
                    Vector3 p = _surpanakhaTransform.position + Vector3.back * (_surpanakhaFleeSpeed * dt);
                    p.y = SampleGroundY(p.x, p.z, groundY);
                    _surpanakhaTransform.position = p;
                }
                if (camTr != null && _ramaTransform != null)
                {
                    camTr.position = Vector3.Lerp(camTr.position, _ramaTransform.position + new Vector3(1.6f, 2.9f, 5.2f), dt * 2.5f);
                    Vector3 lookPt = _surpanakhaTransform != null
                        ? Vector3.Lerp(_ramaTransform.position + Vector3.up * 1.3f, _surpanakhaTransform.position + Vector3.up * 1.1f, 0.55f)
                        : _ramaTransform.position + Vector3.up * 1.3f;
                    camTr.LookAt(lookPt);
                }
                yield return null;
            }

            if (surpAnim != null) surpAnim.SetFloat(MoveSpeedHash, 0f);
            yield return AnimateBars(1f, 0f, 0.32f);

            if (_overlayCanvasGo != null)
            {
                Destroy(_overlayCanvasGo);
                _overlayCanvasGo = null;
            }

            SetHudVisibility(1f, true);
            IsPlaying = false;
            onCompleted?.Invoke();
        }

        private static void DisableCc(Transform tr)
        {
            if (tr == null) return;
            CharacterController cc = tr.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
        }

        private static void SetCalmStand(Animator anim, bool aiming)
        {
            if (anim == null) return;
            anim.SetFloat(MoveSpeedHash, 0f);
            anim.SetBool(IsGroundedHash, true);
            anim.SetBool(IsAimingHash, aiming);
            anim.SetBool(IsNamasteHash, false);
        }

        private static void SetActorPose(Transform actor, Vector3 pos, Quaternion rot)
        {
            if (actor == null) return;
            actor.SetPositionAndRotation(pos, rot);
        }

        private float SampleGroundY(float x, float z, float referenceY)
        {
            RaycastHit[] hits = Physics.RaycastAll(
                new Vector3(x, referenceY + 3.0f, z),
                Vector3.down,
                8f,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);

            float highest = float.NegativeInfinity;
            for (int i = 0; i < hits.Length; i++)
            {
                Transform hitTr = hits[i].collider.transform;
                if (IsActorTransform(hitTr)) continue;
                if (hits[i].point.y > referenceY + 1.2f) continue;
                if (hits[i].point.y > highest) highest = hits[i].point.y;
            }

            return highest > float.NegativeInfinity ? highest : referenceY;
        }

        private bool IsActorTransform(Transform t)
        {
            if (t == null) return false;
            if (_ramaTransform != null && (t == _ramaTransform || t.IsChildOf(_ramaTransform))) return true;
            if (_sitaTransform != null && (t == _sitaTransform || t.IsChildOf(_sitaTransform))) return true;
            if (_lakshmanaTransform != null && (t == _lakshmanaTransform || t.IsChildOf(_lakshmanaTransform))) return true;
            if (_surpanakhaTransform != null && (t == _surpanakhaTransform || t.IsChildOf(_surpanakhaTransform))) return true;
            return t.name.StartsWith("NPC_", StringComparison.Ordinal);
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

            _overlayCanvasGo = new GameObject("Chapter5CutsceneOverlay");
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
