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
    /// Plays the Chapter 3 finale cutscene at the Mithila Swayamvara Mandap:
    /// Lord Rama and Goddess Sita face each other in Namaste as King Janaka,
    /// Sage Vishvamitra, and Lord Lakshmana witness their sacred union.
    /// </summary>
    public class MithilaWeddingCutsceneController : MonoBehaviour
    {
        private static readonly int MoveSpeedHash = Animator.StringToHash("MoveSpeed");
        private static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
        private static readonly int IsAimingHash = Animator.StringToHash("IsAiming");
        private static readonly int IsNamasteHash = Animator.StringToHash("IsNamaste");
        private static readonly int PoseStateHash = Animator.StringToHash("PoseState");

        [SerializeField] private Transform _ramaTransform;
        [SerializeField] private Transform _sitaTransform;
        [SerializeField] private Transform _lakshmanaTransform;
        [SerializeField] private float _cutsceneDuration = 4.5f;

        private bool _isPlaying;
        private bool _skipRequested;

        private CanvasGroup _hudCanvasGroup;
        private GameObject _overlayCanvasGo;
        private RectTransform _topBarRect;
        private RectTransform _bottomBarRect;
        private CanvasGroup _captionGroup;
        private TMP_Text _captionTitleText;
        private TMP_Text _captionBodyText;

        private void Update()
        {
            if (!_isPlaying) return;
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

        public void PlayWeddingCutscene(Action onCompleted)
        {
            if (_isPlaying) return;
            StartCoroutine(WeddingRoutine(onCompleted));
        }

        private IEnumerator WeddingRoutine(Action onCompleted)
        {
            _isPlaying = true;
            _skipRequested = false;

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

            PlayerController pc = _ramaTransform != null ? _ramaTransform.GetComponent<PlayerController>() : null;
            PlayerCombat combat = _ramaTransform != null ? _ramaTransform.GetComponent<PlayerCombat>() : null;
            InteractionController interaction = _ramaTransform != null ? _ramaTransform.GetComponent<InteractionController>() : null;
            RamaAnimationDriver driver = _ramaTransform != null ? _ramaTransform.GetComponent<RamaAnimationDriver>() : null;
            CharacterController ramaCc = _ramaTransform != null ? _ramaTransform.GetComponent<CharacterController>() : null;
            SitaAnimationDriver sitaDriver = _sitaTransform != null ? _sitaTransform.GetComponent<SitaAnimationDriver>() : null;
            CharacterController sitaCc = _sitaTransform != null ? _sitaTransform.GetComponent<CharacterController>() : null;
            CameraController camCtrl = FindAnyObjectByType<CameraController>();

            if (pc != null) pc.enabled = false;
            if (combat != null) combat.enabled = false;
            if (interaction != null) interaction.enabled = false;
            if (driver != null) driver.enabled = false;
            if (ramaCc != null) ramaCc.enabled = false;
            if (sitaDriver != null) sitaDriver.enabled = false;
            if (sitaCc != null) sitaCc.enabled = false;
            if (camCtrl != null) camCtrl.enabled = false;

            Animator ramaAnim = _ramaTransform != null ? _ramaTransform.GetComponent<Animator>() : null;
            Animator sitaAnim = _sitaTransform != null ? _sitaTransform.GetComponent<Animator>() : null;
            Transform ramaBowTr = FindChildRecursive(_ramaTransform, "Kodanda_Bow");
            Transform ramaNockedTr = FindChildRecursive(_ramaTransform, "NockedArrowVisual");
            if (ramaBowTr != null) ramaBowTr.gameObject.SetActive(false);
            if (ramaNockedTr != null) ramaNockedTr.gameObject.SetActive(false);

            SetHudVisibility(0f, false);
            CreateOverlayUi();

            float mandapZ = _sitaTransform != null ? _sitaTransform.position.z - 1.1f : 18.7f;
            float mandapY = SampleFloorY(0f, mandapZ, 0.72f);
            Vector3 mandapCenter = new Vector3(0f, mandapY, mandapZ);

            if (_ramaTransform != null)
            {
                _ramaTransform.SetPositionAndRotation(mandapCenter + new Vector3(0f, 0f, -0.75f), Quaternion.Euler(0f, 0f, 0f));
            }
            if (_sitaTransform != null)
            {
                _sitaTransform.SetPositionAndRotation(mandapCenter + new Vector3(0f, 0f, 0.75f), Quaternion.Euler(0f, 180f, 0f));
            }

            OrientWitnessesTowardMandap(mandapCenter);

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

            yield return AnimateBars(0f, 1f, 0.30f);
            SetCaption("THE SACRED UNION OF MITHILA",
                "Lord Rama and Goddess Sita honor their sacred union before King Janaka, Sage Vishvamitra, and Lord Lakshmana.");

            Transform camTr = camCtrl != null
                ? camCtrl.transform
                : (Camera.main != null ? Camera.main.transform : null);
            Vector3 lookPos = mandapCenter + Vector3.up * 1.35f;

            float elapsed = 0f;
            while (elapsed < _cutsceneDuration && !_skipRequested)
            {
                elapsed += Time.deltaTime;
                float u = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, _cutsceneDuration));
                float angle = Mathf.Lerp(-35f, 35f, Mathf.SmoothStep(0f, 1f, u)) * Mathf.Deg2Rad;
                if (camTr != null)
                {
                    camTr.position = lookPos + new Vector3(Mathf.Sin(angle) * 4.4f, 1.05f, -Mathf.Cos(angle) * 4.4f);
                    camTr.LookAt(lookPos);
                }
                yield return null;
            }

            if (ramaAnim != null) ramaAnim.SetBool(IsNamasteHash, false);
            if (sitaAnim != null) sitaAnim.SetInteger(PoseStateHash, 0);
            if (ramaBowTr != null) ramaBowTr.gameObject.SetActive(true);

            yield return AnimateBars(1f, 0f, 0.30f);
            if (_overlayCanvasGo != null)
            {
                Destroy(_overlayCanvasGo);
                _overlayCanvasGo = null;
            }

            SetHudVisibility(1f, true);
            _isPlaying = false;
            onCompleted?.Invoke();
        }

        private float SampleFloorY(float x, float z, float referenceY)
        {
            RaycastHit[] hits = Physics.RaycastAll(
                new Vector3(x, referenceY + 2.5f, z),
                Vector3.down,
                6f,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);

            float highest = float.NegativeInfinity;
            for (int i = 0; i < hits.Length; i++)
            {
                Transform hitTr = hits[i].collider.transform;
                if (IsActorTransform(hitTr)) continue;
                if (hits[i].point.y > referenceY + 1.1f) continue;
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
            return t.name.StartsWith("NPC_", StringComparison.Ordinal);
        }

        private static void OrientWitnessesTowardMandap(Vector3 mandapCenter)
        {
            string[] names = { "NPC_KingJanaka", "NPC_SageVishvamitra", "NPC_Lakshmana" };
            for (int i = 0; i < names.Length; i++)
            {
                GameObject npc = GameObject.Find(names[i]);
                if (npc == null) continue;
                Vector3 dir = mandapCenter - npc.transform.position;
                dir.y = 0f;
                if (dir.sqrMagnitude > 0.05f)
                {
                    npc.transform.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
                }
            }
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

            _overlayCanvasGo = new GameObject("MithilaWeddingCutsceneOverlay");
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
