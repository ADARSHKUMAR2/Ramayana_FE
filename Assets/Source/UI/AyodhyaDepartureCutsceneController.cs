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
    /// Plays the Chapter 1 finale cutscene when leaving Ayodhya for Sage Vishvamitra's mission:
    /// Lord Rama and Lord Lakshmana join hands (Namaste) before King Dasharatha's throne,
    /// then walk out together through Ayodhya's Grand Gate to meet Sage Vishvamitra.
    /// </summary>
    public class AyodhyaDepartureCutsceneController : MonoBehaviour
    {
        private static readonly int MoveSpeedHash = Animator.StringToHash("MoveSpeed");
        private static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
        private static readonly int IsAimingHash = Animator.StringToHash("IsAiming");
        private static readonly int IsNamasteHash = Animator.StringToHash("IsNamaste");

        [Header("Characters")]
        [SerializeField] private Transform _ramaTransform;
        [SerializeField] private Transform _lakshmanaTransform;
        [SerializeField] private Transform _kingDasharathaTransform;
        [SerializeField] private Transform _vishvamitraTransform;
        [SerializeField] private PalaceGateController _palaceGateController;

        [Header("Timing & Speed")]
        [SerializeField] private float _namasteDuration = 2.8f;
        [SerializeField] private float _turnDuration = 0.65f;
        [SerializeField] private float _hallWalkDuration = 2.6f;
        [SerializeField] private float _gateExitWalkDuration = 4.2f;
        [SerializeField] private float _walkSpeed = 2.75f;

        private bool _isPlaying;
        private bool _skipRequested;

        private CanvasGroup _hudCanvasGroup;
        private GameObject _overlayCanvasGo;
        private RectTransform _topBarRect;
        private RectTransform _bottomBarRect;
        private CanvasGroup _captionGroup;
        private TMP_Text _captionTitleText;
        private TMP_Text _captionBodyText;

        private void Awake()
        {
            ResolveReferences();

            if (_lakshmanaTransform != null && _lakshmanaTransform.gameObject.activeSelf)
            {
                _lakshmanaTransform.gameObject.SetActive(false);
            }
        }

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

        private void ResolveReferences()
        {
            if (_ramaTransform == null)
            {
                GameObject player = GameObject.FindWithTag("Player");
                if (player != null) _ramaTransform = player.transform;
            }

            if (_lakshmanaTransform == null)
            {
                GameObject laksh = GameObject.Find("Cutscene_Lakshmana");
                if (laksh != null) _lakshmanaTransform = laksh.transform;
            }

            if (_kingDasharathaTransform == null)
            {
                GameObject king = GameObject.Find("NPC_KingDasharatha");
                if (king != null) _kingDasharathaTransform = king.transform;
            }

            if (_vishvamitraTransform == null)
            {
                GameObject sage = GameObject.Find("NPC_SageVishvamitra");
                if (sage != null) _vishvamitraTransform = sage.transform;
            }

            if (_palaceGateController == null)
            {
                _palaceGateController = FindAnyObjectByType<PalaceGateController>();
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

        public void PlayDepartureCutscene(Action onCompleted)
        {
            if (_isPlaying) return;
            ResolveReferences();
            StartCoroutine(DepartureCutsceneRoutine(onCompleted));
        }

        private IEnumerator DepartureCutsceneRoutine(Action onCompleted)
        {
            _isPlaying = true;
            _skipRequested = false;

            PlayerController pc = _ramaTransform != null ? _ramaTransform.GetComponent<PlayerController>() : null;
            PlayerCombat combat = _ramaTransform != null ? _ramaTransform.GetComponent<PlayerCombat>() : null;
            InteractionController interaction = _ramaTransform != null ? _ramaTransform.GetComponent<InteractionController>() : null;
            RamaAnimationDriver ramaDriver = _ramaTransform != null ? _ramaTransform.GetComponent<RamaAnimationDriver>() : null;
            CharacterController ramaCc = _ramaTransform != null ? _ramaTransform.GetComponent<CharacterController>() : null;
            CameraController camCtrl = FindAnyObjectByType<CameraController>();

            if (pc != null) pc.enabled = false;
            if (combat != null) combat.enabled = false;
            if (interaction != null) interaction.enabled = false;
            if (ramaDriver != null) ramaDriver.enabled = false;
            if (ramaCc != null) ramaCc.enabled = false;
            if (camCtrl != null) camCtrl.enabled = false;

            Transform camTr = camCtrl != null
                ? camCtrl.transform
                : (Camera.main != null ? Camera.main.transform : null);

            if (_lakshmanaTransform != null) _lakshmanaTransform.gameObject.SetActive(true);
            CharacterController lakshCc = _lakshmanaTransform != null ? _lakshmanaTransform.GetComponent<CharacterController>() : null;
            if (lakshCc != null) lakshCc.enabled = false;

            Animator ramaAnim = _ramaTransform != null ? _ramaTransform.GetComponent<Animator>() : null;
            Animator lakshAnim = _lakshmanaTransform != null ? _lakshmanaTransform.GetComponent<Animator>() : null;

            GameObject ramaBow = FindHeldBow(_ramaTransform, "Kodanda_Bow");
            GameObject lakshBow = FindHeldBow(_lakshmanaTransform, "Lakshmana_Bow");
            GameObject ramaNocked = FindChildRecursive(_ramaTransform, "NockedArrowVisual");
            GameObject lakshNocked = FindChildRecursive(_lakshmanaTransform, "NockedArrowVisual");
            if (ramaNocked != null) ramaNocked.SetActive(false);
            if (lakshNocked != null) lakshNocked.SetActive(false);

            SetHudVisibility(0f, false);
            CreateOverlayUi();

            // 1. Place Rama and Lakshmana side-by-side before King Dasharatha's throne facing +Z
            float hallFloorY = SampleFloorY(0f, 18.4f, 1.20f);
            Quaternion faceThrone = Quaternion.Euler(0f, 0f, 0f);
            Quaternion faceExit = Quaternion.Euler(0f, 180f, 0f);

            SetActorPose(_ramaTransform, new Vector3(-0.65f, hallFloorY, 18.4f), faceThrone);
            SetActorPose(_lakshmanaTransform, new Vector3(0.65f, hallFloorY, 18.4f), faceThrone);

            if (ramaBow != null) ramaBow.SetActive(false);
            if (lakshBow != null) lakshBow.SetActive(false);

            SetNamastePose(ramaAnim, true);
            SetNamastePose(lakshAnim, true);

            yield return AnimateBars(0f, 1f, 0.28f);
            SetCaption("BLESSINGS FOR THE MISSION",
                "Lord Rama and Lord Lakshmana seek King Dasharatha's blessing before departing to protect Siddhashrama.");

            Vector3 camStart1 = new Vector3(2.85f, hallFloorY + 2.35f, 21.8f);
            Vector3 camEnd1 = new Vector3(-2.35f, hallFloorY + 2.15f, 21.4f);
            Vector3 lookTarget1 = new Vector3(0f, hallFloorY + 1.25f, 18.4f);

            float t = 0f;
            while (t < _namasteDuration && !_skipRequested)
            {
                t += Time.deltaTime;
                float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / Mathf.Max(0.01f, _namasteDuration)));
                if (camTr != null)
                {
                    camTr.position = Vector3.Lerp(camStart1, camEnd1, u);
                    camTr.LookAt(lookTarget1);
                }
                yield return null;
            }

            // 2. Lower hands, re-equip bows, and turn smoothly toward the palace exit (-Z)
            SetNamastePose(ramaAnim, false);
            SetNamastePose(lakshAnim, false);

            if (ramaBow != null) ramaBow.SetActive(true);
            if (lakshBow != null) lakshBow.SetActive(true);

            if (!_skipRequested)
            {
                yield return new WaitForSeconds(0.28f);
            }

            t = 0f;
            while (t < _turnDuration && !_skipRequested)
            {
                t += Time.deltaTime;
                float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / Mathf.Max(0.01f, _turnDuration)));
                RotateActor(_ramaTransform, faceThrone, faceExit, u);
                RotateActor(_lakshmanaTransform, faceThrone, faceExit, u);
                yield return null;
            }

            SetActorRotation(_ramaTransform, faceExit);
            SetActorRotation(_lakshmanaTransform, faceExit);

            if (_palaceGateController != null)
            {
                _palaceGateController.OpenGate();
            }

            SetCaption("ONWARD TO SIDDHASHRAMA",
                "With bows in hand, the royal brothers walk beyond Ayodhya's gates to join Sage Vishvamitra.");

            // 3. Walk Shot A: Walking together down the Throne Hall toward the courtyard
            t = 0f;
            while (t < _hallWalkDuration && !_skipRequested)
            {
                float dt = Time.deltaTime;
                t += dt;
                SetWalkPose(ramaAnim);
                SetWalkPose(lakshAnim);

                MoveActorForwardZ(_ramaTransform, -_walkSpeed * dt);
                MoveActorForwardZ(_lakshmanaTransform, -_walkSpeed * dt);

                if (camTr != null && _ramaTransform != null)
                {
                    Vector3 desiredCam = new Vector3(-2.3f, _ramaTransform.position.y + 1.85f, _ramaTransform.position.z - 5.2f);
                    camTr.position = Vector3.Lerp(camTr.position, desiredCam, dt * 4f);
                    camTr.LookAt(_ramaTransform.position + Vector3.up * 1.15f);
                }
                yield return null;
            }

            // 4. Walk Shot B: Stepping out through the open Ayodhya Grand Gate to meet Sage Vishvamitra
            float gateStartY = SampleFloorY(-0.65f, -20.0f, 1.20f);
            SetActorPose(_ramaTransform, new Vector3(-0.65f, gateStartY, -20.0f), faceExit);
            SetActorPose(_lakshmanaTransform, new Vector3(0.65f, gateStartY, -20.0f), faceExit);

            if (_vishvamitraTransform != null)
            {
                float sageGroundY = SampleFloorY(1.85f, -32.2f, 1.20f);
                SetActorPose(_vishvamitraTransform, new Vector3(1.85f, sageGroundY, -32.2f), Quaternion.Euler(0f, 18f, 0f));
            }

            Vector3 gateCamStart = new Vector3(3.1f, 3.1f, -33.8f);
            Vector3 gateCamEnd = new Vector3(2.2f, 2.9f, -36.8f);

            t = 0f;
            while (t < _gateExitWalkDuration && !_skipRequested)
            {
                float dt = Time.deltaTime;
                t += dt;
                float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / Mathf.Max(0.01f, _gateExitWalkDuration)));

                SetWalkPose(ramaAnim);
                SetWalkPose(lakshAnim);

                MoveActorForwardZ(_ramaTransform, -_walkSpeed * dt);
                MoveActorForwardZ(_lakshmanaTransform, -_walkSpeed * dt);

                if (camTr != null && _ramaTransform != null)
                {
                    camTr.position = Vector3.Lerp(gateCamStart, gateCamEnd, u);
                    camTr.LookAt(_ramaTransform.position + Vector3.up * 1.15f);
                }
                yield return null;
            }

            SetIdlePose(ramaAnim);
            SetIdlePose(lakshAnim);

            yield return AnimateBars(1f, 0f, 0.28f);
            if (_overlayCanvasGo != null)
            {
                Destroy(_overlayCanvasGo);
                _overlayCanvasGo = null;
            }

            SetHudVisibility(1f, true);
            _isPlaying = false;
            onCompleted?.Invoke();
        }

        private static void SetNamastePose(Animator anim, bool isNamaste)
        {
            if (anim == null) return;
            anim.SetFloat(MoveSpeedHash, 0f);
            anim.SetBool(IsGroundedHash, true);
            anim.SetBool(IsAimingHash, false);
            anim.SetBool(IsNamasteHash, isNamaste);
        }

        private static void SetWalkPose(Animator anim)
        {
            if (anim == null) return;
            anim.SetBool(IsGroundedHash, true);
            anim.SetBool(IsAimingHash, false);
            anim.SetBool(IsNamasteHash, false);
            anim.SetFloat(MoveSpeedHash, 0.5f);
        }

        private static void SetIdlePose(Animator anim)
        {
            if (anim == null) return;
            anim.SetFloat(MoveSpeedHash, 0f);
            anim.SetBool(IsGroundedHash, true);
            anim.SetBool(IsAimingHash, false);
            anim.SetBool(IsNamasteHash, false);
        }

        private static void SetActorPose(Transform actor, Vector3 pos, Quaternion rot)
        {
            if (actor == null) return;
            actor.SetPositionAndRotation(pos, rot);
        }

        private static void SetActorRotation(Transform actor, Quaternion rot)
        {
            if (actor == null) return;
            actor.rotation = rot;
        }

        private static void RotateActor(Transform actor, Quaternion from, Quaternion to, float t)
        {
            if (actor == null) return;
            actor.rotation = Quaternion.Slerp(from, to, t);
        }

        private void MoveActorForwardZ(Transform actor, float deltaZ)
        {
            if (actor == null) return;
            Vector3 pos = actor.position;
            pos.z += deltaZ;
            pos.y = SampleFloorY(pos.x, pos.z, pos.y);
            actor.position = pos;
        }

        private float SampleFloorY(float x, float z, float referenceY)
        {
            RaycastHit[] hits = Physics.RaycastAll(
                new Vector3(x, referenceY + 1.35f, z),
                Vector3.down,
                6f,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);

            float highestFloorY = float.NegativeInfinity;
            for (int i = 0; i < hits.Length; i++)
            {
                if (IsActorTransform(hits[i].collider.transform)) continue;
                if (hits[i].point.y > referenceY + 0.9f) continue;
                if (hits[i].point.y > highestFloorY)
                {
                    highestFloorY = hits[i].point.y;
                }
            }

            return highestFloorY > float.NegativeInfinity ? highestFloorY : referenceY;
        }

        private bool IsActorTransform(Transform target)
        {
            if (target == null) return false;
            if (_ramaTransform != null && (target == _ramaTransform || target.IsChildOf(_ramaTransform))) return true;
            if (_lakshmanaTransform != null && (target == _lakshmanaTransform || target.IsChildOf(_lakshmanaTransform))) return true;
            if (_kingDasharathaTransform != null && (target == _kingDasharathaTransform || target.IsChildOf(_kingDasharathaTransform))) return true;
            if (_vishvamitraTransform != null && (target == _vishvamitraTransform || target.IsChildOf(_vishvamitraTransform))) return true;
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

            _overlayCanvasGo = new GameObject("Chapter1DepartureCutsceneOverlay");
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

        private static GameObject FindHeldBow(Transform root, string bowName)
        {
            GameObject named = FindChildRecursive(root, bowName);
            if (named != null) return named;

            GameObject socket = FindChildRecursive(root, "BowHandSocket");
            if (socket != null && socket.transform.childCount > 0)
            {
                return socket.transform.GetChild(0).gameObject;
            }

            return null;
        }

        private static GameObject FindChildRecursive(Transform root, string childName)
        {
            if (root == null) return null;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform c = root.GetChild(i);
                if (c.name == childName) return c.gameObject;
                GameObject nested = FindChildRecursive(c, childName);
                if (nested != null) return nested;
            }
            return null;
        }
    }
}
