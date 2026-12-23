using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Source.Combat;
using Source.Interaction;
using Source.Player;

namespace Source.UI
{
    /// <summary>
    /// Dramatic Chapter 3 cutscene triggered immediately after completing the 2 Pinaka challenge stages:
    /// Lord Rama steps before the Swayamvara Dais, lifts Shiva's mighty bow Pinaka, strings and bends
    /// it until it thunderously snaps in two amidst golden sparks and celestial light, then stands in
    /// serene reverence while the Mithila court looks on before guiding the player to Goddess Sita.
    /// </summary>
    public class PinakaBreakCutsceneController : MonoBehaviour
    {
        private static readonly int MoveSpeedHash = Animator.StringToHash("MoveSpeed");
        private static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
        private static readonly int IsAimingHash = Animator.StringToHash("IsAiming");
        private static readonly int IsNamasteHash = Animator.StringToHash("IsNamaste");
        private static readonly int PoseStateHash = Animator.StringToHash("PoseState");

        [Header("Scene References (Auto-Resolved if Left Unassigned)")]
        [SerializeField] private Transform _ramaTransform;
        [SerializeField] private Transform _pinakaBowTransform;
        [SerializeField] private Transform _pinakaPedestalTransform;

        [Header("Cutscene Timing")]
        [SerializeField] private float _liftDuration = 1.65f;
        [SerializeField] private float _bendDuration = 1.75f;
        [SerializeField] private float _snapAirDuration = 1.45f;
        [SerializeField] private float _aftermathHoldDuration = 1.65f;

        public bool IsPlaying { get; private set; }

        private struct BrokenLimbFlight
        {
            public Transform Limb;
            public Vector3 StartPos;
            public Vector3 EndPos;
            public Quaternion StartRot;
            public Vector3 SpinAxis;
            public float SpinSpeed;
            public float PeakHeight;
        }

        private struct SparkParticle
        {
            public Transform Tr;
            public Renderer Rend;
            public Vector3 Velocity;
            public float Life;
            public float MaxLife;
            public float InitialScale;
        }

        // Cached player/NPC/camera state
        private Transform _upperChest;
        private Transform _head;
        private Transform _leftUpperArm;
        private Transform _leftLowerArm;
        private Transform _leftHand;
        private Transform _rightUpperArm;
        private Transform _rightLowerArm;
        private Transform _rightHand;
        private GameObject _ramaPersonalBow;
        private GameObject _ramaNockedArrow;

        private bool _driveArmIk;
        private float _ikWeight;
        private Vector3 _leftHandTarget;
        private Vector3 _rightHandTarget;
        private float _torsoBendPitch;
        private float _headPitch;

        private CanvasGroup _hudCanvasGroup;
        private GameObject _overlayCanvasGo;
        private RectTransform _topBarRect;
        private RectTransform _bottomBarRect;
        private CanvasGroup _captionGroup;
        private TMP_Text _captionTitleText;
        private TMP_Text _captionBodyText;

        private readonly List<SparkParticle> _activeSparks = new List<SparkParticle>(40);
        private Material _goldGlowMaterial;
        private Material _emberGlowMaterial;
        private AudioSource _audioSource;

        private static bool _sceneLoadHooked;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void RegisterSceneLoadAutoSpawn()
        {
            if (!_sceneLoadHooked)
            {
                _sceneLoadHooked = true;
                SceneManager.sceneLoaded += OnSceneLoaded;
            }

            EnsureInstanceInPinakaScene();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            EnsureInstanceInPinakaScene();
        }

        private static void EnsureInstanceInPinakaScene()
        {
            PinakaBowChallengeController challenge = FindAnyObjectByType<PinakaBowChallengeController>();
            if (challenge == null) return;
            if (FindAnyObjectByType<PinakaBreakCutsceneController>() != null) return;

            GameObject go = new GameObject("PinakaBreakCutscene");
            go.AddComponent<PinakaBreakCutsceneController>();
        }

        private void Awake()
        {
            _audioSource = GetComponent<AudioSource>();
            if (_audioSource == null) _audioSource = gameObject.AddComponent<AudioSource>();
            _audioSource.playOnAwake = false;
            _audioSource.spatialBlend = 0f;
        }

        private void OnEnable()
        {
            PinakaBowChallengeController.OnPinakaReadyForBreakCutscene += HandlePinakaReadyForBreakCutscene;
        }

        private void OnDisable()
        {
            PinakaBowChallengeController.OnPinakaReadyForBreakCutscene -= HandlePinakaReadyForBreakCutscene;
        }

        private void OnDestroy()
        {
            if (_overlayCanvasGo != null) Destroy(_overlayCanvasGo);
            if (_goldGlowMaterial != null) Destroy(_goldGlowMaterial);
            if (_emberGlowMaterial != null) Destroy(_emberGlowMaterial);
        }

        private void HandlePinakaReadyForBreakCutscene(PinakaBowChallengeController challenge, Action onCompleted)
        {
            if (IsPlaying)
            {
                onCompleted?.Invoke();
                return;
            }

            if (challenge != null)
            {
                if (_pinakaPedestalTransform == null) _pinakaPedestalTransform = challenge.transform;
                if (_pinakaBowTransform == null && challenge.PinakaBowVisual != null)
                {
                    _pinakaBowTransform = challenge.PinakaBowVisual;
                }
            }

            PlayPinakaBreakCutscene(onCompleted);
        }

        public void PlayPinakaBreakCutscene(Action onCompleted)
        {
            if (IsPlaying)
            {
                onCompleted?.Invoke();
                return;
            }
            StartCoroutine(CutsceneRoutine(onCompleted));
        }

        private void ResolveReferences()
        {
            if (_ramaTransform == null)
            {
                GameObject player = GameObject.FindWithTag("Player");
                if (player != null) _ramaTransform = player.transform;
            }

            if (_pinakaPedestalTransform == null)
            {
                GameObject ped = GameObject.Find("PinakaBowPedestal");
                if (ped != null) _pinakaPedestalTransform = ped.transform;
            }

            if (_pinakaBowTransform == null)
            {
                GameObject bow = GameObject.Find("SacredPinakaBow");
                if (bow != null) _pinakaBowTransform = bow.transform;
            }

            if (_ramaTransform != null)
            {
                _upperChest = FindChildRecursive(_ramaTransform, "UpperChest");
                _head = FindChildRecursive(_ramaTransform, "Head");
                _leftUpperArm = FindChildRecursive(_ramaTransform, "LeftUpperArm");
                _leftLowerArm = FindChildRecursive(_ramaTransform, "LeftLowerArm");
                _leftHand = FindChildRecursive(_ramaTransform, "LeftHand");
                _rightUpperArm = FindChildRecursive(_ramaTransform, "RightUpperArm");
                _rightLowerArm = FindChildRecursive(_ramaTransform, "RightLowerArm");
                _rightHand = FindChildRecursive(_ramaTransform, "RightHand");
                Transform bowTr = FindChildRecursive(_ramaTransform, "Kodanda_Bow");
                _ramaPersonalBow = bowTr != null ? bowTr.gameObject : null;
                Transform nockTr = FindChildRecursive(_ramaTransform, "NockedArrowVisual");
                _ramaNockedArrow = nockTr != null ? nockTr.gameObject : null;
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

        private void LateUpdate()
        {
            if (!_driveArmIk || _ikWeight <= 0.001f || _ramaTransform == null) return;

            if (_upperChest != null && Mathf.Abs(_torsoBendPitch) > 0.01f)
            {
                Quaternion bend = Quaternion.AngleAxis(_torsoBendPitch * _ikWeight, _ramaTransform.right);
                _upperChest.rotation = bend * _upperChest.rotation;
            }

            if (_head != null && Mathf.Abs(_headPitch) > 0.01f)
            {
                Quaternion nod = Quaternion.AngleAxis(_headPitch * _ikWeight, _ramaTransform.right);
                _head.rotation = nod * _head.rotation;
            }

            Vector3 forward = _ramaTransform.forward;
            Vector3 right = _ramaTransform.right;
            Vector3 down = -Vector3.up;

            // Aim left arm toward Pinaka center grip with natural elbow flare
            if (_leftUpperArm != null && _leftLowerArm != null && _leftHand != null)
            {
                Vector3 leftElbowTarget = Vector3.Lerp(_leftUpperArm.position, _leftHandTarget, 0.52f)
                                          - right * 0.14f + down * 0.12f - forward * 0.06f;
                AimBoneToward(_leftUpperArm, _leftLowerArm, leftElbowTarget, _ikWeight);
                AimBoneToward(_leftLowerArm, _leftHand, _leftHandTarget, _ikWeight);
            }

            // Aim right arm toward Pinaka string/upper limb draw point
            if (_rightUpperArm != null && _rightLowerArm != null && _rightHand != null)
            {
                Vector3 rightElbowTarget = Vector3.Lerp(_rightUpperArm.position, _rightHandTarget, 0.52f)
                                           + right * 0.22f + down * 0.10f - forward * 0.12f;
                AimBoneToward(_rightUpperArm, _rightLowerArm, rightElbowTarget, _ikWeight);
                AimBoneToward(_rightLowerArm, _rightHand, _rightHandTarget, _ikWeight);
            }
        }

        private static void AimBoneToward(Transform bone, Transform child, Vector3 worldTarget, float weight)
        {
            Vector3 currentDir = child.position - bone.position;
            Vector3 targetDir = worldTarget - bone.position;
            if (currentDir.sqrMagnitude < 1e-5f || targetDir.sqrMagnitude < 1e-5f) return;

            Quaternion delta = Quaternion.FromToRotation(currentDir.normalized, targetDir.normalized);
            Quaternion aimed = delta * bone.rotation;
            bone.rotation = Quaternion.Slerp(bone.rotation, aimed, Mathf.Clamp01(weight));
        }

        private bool skipFilm;
        private IEnumerator CutsceneRoutine(Action onCompleted)
        {
            skipFilm = false;
            IsPlaying = true;
            ResolveReferences();

            PlayerController pc = _ramaTransform != null ? _ramaTransform.GetComponent<PlayerController>() : null;
            PlayerCombat combat = _ramaTransform != null ? _ramaTransform.GetComponent<PlayerCombat>() : null;
            InteractionController interaction = _ramaTransform != null ? _ramaTransform.GetComponent<InteractionController>() : null;
            RamaAnimationDriver driver = _ramaTransform != null ? _ramaTransform.GetComponent<RamaAnimationDriver>() : null;
            CharacterController cc = _ramaTransform != null ? _ramaTransform.GetComponent<CharacterController>() : null;
            Animator ramaAnim = _ramaTransform != null ? _ramaTransform.GetComponent<Animator>() : null;
            CameraController camCtrl = FindAnyObjectByType<CameraController>();

            bool prevPc = pc == null || pc.enabled || FindAnyObjectByType<PinakaBowChallengeController>() != null;
            bool prevCombat = combat == null || combat.enabled || FindAnyObjectByType<PinakaBowChallengeController>() != null;
            bool prevInter = interaction == null || interaction.enabled || FindAnyObjectByType<PinakaBowChallengeController>() != null;
            bool prevDriver = driver == null || driver.enabled || FindAnyObjectByType<PinakaBowChallengeController>() != null;
            bool prevCc = cc == null || cc.enabled || FindAnyObjectByType<PinakaBowChallengeController>() != null;
            bool prevCam = camCtrl == null || camCtrl.enabled || FindAnyObjectByType<PinakaBowChallengeController>() != null;

            if (pc != null) pc.enabled = false;
            if (combat != null) combat.enabled = false;
            if (interaction != null) interaction.enabled = false;
            if (driver != null) driver.enabled = false;
            if (cc != null) cc.enabled = false;
            if (camCtrl != null) camCtrl.enabled = false;

            if (ramaAnim != null)
            {
                ramaAnim.SetFloat(MoveSpeedHash, 0f);
                ramaAnim.SetBool(IsGroundedHash, true);
                ramaAnim.SetBool(IsAimingHash, false);
                ramaAnim.SetBool(IsNamasteHash, false);
            }

            if (_ramaPersonalBow != null) _ramaPersonalBow.SetActive(false);
            if (_ramaNockedArrow != null) _ramaNockedArrow.SetActive(false);

            SetHudVisibility(0f, false);
            CreateOverlayUi();

            // Compute exact Dais / Pedestal coordinates
            Vector3 daisAnchor = _pinakaPedestalTransform != null
                ? new Vector3(_pinakaPedestalTransform.position.x, 1.40f, _pinakaPedestalTransform.position.z)
                : new Vector3(0f, 1.40f, 9.5f);

            // Place Lord Rama cleanly in front of the pedestal facing +Z toward Pinaka & Sita's pavilion
            Vector3 ramaCutscenePos = new Vector3(daisAnchor.x, daisAnchor.y, daisAnchor.z - 1.12f);
            Quaternion ramaFaceNorth = Quaternion.Euler(0f, 0f, 0f);
            if (_ramaTransform != null)
            {
                _ramaTransform.SetPositionAndRotation(ramaCutscenePos, ramaFaceNorth);
            }

            // Have King Janaka, Sage Vishvamitra, and Lakshmana turn to witness the feat
            OrientWitnessesToward(daisAnchor);

            // Detach SacredPinakaBow cleanly at world scale (1,1,1) so non-uniform pedestal scaling never shears it
            Vector3 bowRestWorldPos;
            Quaternion bowRestWorldRot;
            if (_pinakaBowTransform != null)
            {
                bowRestWorldPos = _pinakaBowTransform.position;
                bowRestWorldRot = _pinakaBowTransform.rotation;
                _pinakaBowTransform.SetParent(null, true);
                _pinakaBowTransform.position = bowRestWorldPos;
                _pinakaBowTransform.rotation = bowRestWorldRot;
                _pinakaBowTransform.localScale = Vector3.one * 1.08f;
            }
            else
            {
                bowRestWorldPos = daisAnchor + Vector3.up * 0.98f;
                bowRestWorldRot = Quaternion.identity;
            }

            // Locate splittable limb children if rebuilt, else prepare fallback break meshes
            Transform leftLimb = _pinakaBowTransform != null ? FindChildRecursive(_pinakaBowTransform, "Pinaka_LeftLimb") : null;
            Transform rightLimb = _pinakaBowTransform != null ? FindChildRecursive(_pinakaBowTransform, "Pinaka_RightLimb") : null;
            Transform bowstring = _pinakaBowTransform != null ? FindChildRecursive(_pinakaBowTransform, "Pinaka_Bowstring") : null;
            bool hasSplitMeshes = leftLimb != null && rightLimb != null;

            // Setup dramatic golden aura light hovering with Pinaka
            GameObject auraLightGo = new GameObject("PinakaAuraLight");
            Light auraLight = auraLightGo.AddComponent<Light>();
            auraLight.type = LightType.Point;
            auraLight.color = new Color(1.0f, 0.80f, 0.28f, 1f);
            auraLight.range = 12f;
            auraLight.intensity = 2.5f;
            auraLightGo.transform.position = bowRestWorldPos;

            Transform camTr = camCtrl != null
                ? camCtrl.transform
                : (Camera.main != null ? Camera.main.transform : null);

            // =========================================================================
            // BEAT 1: REVERENT GRASP & SACRED LIFTING OF PINAKA (0 -> _liftDuration)
            // =========================================================================
            yield return CloseLetterbox(0.32f);
            SetCaption("CHAPTER III  •  THE SWAYAMVARA OF MITHILA",
                "With effortless grace, Lord Rama lifts Lord Shiva's colossal bow, Pinaka.");

            Vector3 bowHeldPos = ramaCutscenePos + new Vector3(-0.04f, 1.38f, 0.62f);
            Quaternion bowHeldRot = Quaternion.Euler(6f, 0f, 70f); // Upper limb soaring high right, lower limb braced low left

            Vector3 cam1Start = daisAnchor + new Vector3(-3.35f, 1.95f, -3.35f);
            Vector3 cam1End = daisAnchor + new Vector3(2.95f, 1.75f, -2.55f);
            Vector3 cam1LookStart = bowRestWorldPos;
            Vector3 cam1LookEnd = ramaCutscenePos + Vector3.up * 1.38f + Vector3.forward * 0.25f;

            _driveArmIk = true;
            float elapsed = 0f;
            float sparkAccum = 0f;
            float skipAllowedAt = Time.unscaledTime + 0.35f;

            while (elapsed < _liftDuration)
            {
                float dt = Time.unscaledDeltaTime;
                if (Time.unscaledTime >= skipAllowedAt) skipFilm |= AdventureTouchControls.Tapped;
                elapsed += skipFilm ? 1000f : dt;
                float u = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, _liftDuration));
                float s = Mathf.SmoothStep(0f, 1f, u);

                _ikWeight = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u * 1.6f));
                _torsoBendPitch = Mathf.Sin(u * Mathf.PI) * 14f - u * 4f;
                _headPitch = Mathf.Sin(u * Mathf.PI) * 10f;

                // Arc lift slightly forward then upward into hero chest stance
                Vector3 arcPos = Vector3.Lerp(bowRestWorldPos, bowHeldPos, s) + Vector3.up * (Mathf.Sin(u * Mathf.PI) * 0.22f);
                Quaternion arcRot = Quaternion.Slerp(bowRestWorldRot, bowHeldRot, s);

                if (_pinakaBowTransform != null)
                {
                    _pinakaBowTransform.position = arcPos;
                    _pinakaBowTransform.rotation = arcRot;
                }

                // Left hand grips center handle, right hand steadies the bow limb
                _leftHandTarget = arcPos;
                _rightHandTarget = _pinakaBowTransform != null
                    ? _pinakaBowTransform.TransformPoint(new Vector3(0.42f, 0f, -0.06f))
                    : arcPos + Vector3.right * 0.35f;

                auraLightGo.transform.position = arcPos + Vector3.up * 0.15f;
                auraLight.intensity = Mathf.Lerp(2.5f, 6.0f, s);

                sparkAccum += dt;
                if (sparkAccum >= 0.09f)
                {
                    sparkAccum = 0f;
                    SpawnSpark(arcPos + UnityEngine.Random.insideUnitSphere * 0.45f,
                        Vector3.up * UnityEngine.Random.Range(0.7f, 1.5f) + UnityEngine.Random.insideUnitSphere * 0.35f,
                        0.055f, 0.75f, new Color(1f, 0.82f, 0.25f, 1f));
                }
                UpdateSparks(dt);

                if (camTr != null)
                {
                    camTr.position = Vector3.Lerp(cam1Start, cam1End, s);
                    camTr.LookAt(Vector3.Lerp(cam1LookStart, cam1LookEnd, s));
                }

                yield return null;
            }

            // =========================================================================
            // BEAT 2: STRINGING & BENDING PINAKA TO CRITICAL TENSION
            // =========================================================================
            SetCaption("DIVINE STRENGTH UNLEASHED",
                "He strings the celestial bow and draws it back under thunderous tension...");
            PlayTensionSound();

            Vector3 cam2Start = cam1End;
            Vector3 cam2End = daisAnchor + new Vector3(2.25f, 1.62f, -1.65f);
            Vector3 bowDrawBasePos = bowHeldPos + new Vector3(0f, 0.04f, -0.06f);
            Quaternion bowDrawBaseRot = Quaternion.Euler(10f, 0f, 74f);

            elapsed = 0f;
            while (elapsed < _bendDuration)
            {
                float dt = Time.unscaledDeltaTime;
                if (Time.unscaledTime >= skipAllowedAt) skipFilm |= AdventureTouchControls.Tapped;
                elapsed += skipFilm ? 1000f : dt;
                float u = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, _bendDuration));
                float bend = Mathf.Pow(u, 1.25f);
                float shudder = u > 0.45f ? Mathf.Sin(elapsed * 58f) * 0.016f * ((u - 0.45f) / 0.55f) : 0f;

                _ikWeight = 1f;
                _torsoBendPitch = Mathf.Lerp(-4f, -10f, bend);
                _headPitch = Mathf.Lerp(2f, -6f, bend);

                if (_pinakaBowTransform != null)
                {
                    _pinakaBowTransform.position = bowDrawBasePos + new Vector3(shudder, shudder * 0.6f, 0f);
                    _pinakaBowTransform.rotation = bowDrawBaseRot * Quaternion.Euler(0f, bend * 6f, 0f);
                }

                // Physically flex both Pinaka limbs backward toward Rama!
                if (hasSplitMeshes)
                {
                    float flexAngle = bend * 22f + shudder * 180f;
                    leftLimb.localRotation = Quaternion.Euler(0f, -flexAngle, flexAngle * 0.12f);
                    rightLimb.localRotation = Quaternion.Euler(0f, flexAngle, -flexAngle * 0.12f);
                    if (bowstring != null)
                    {
                        bowstring.localPosition = new Vector3(0f, 0f, -bend * 0.34f);
                    }
                }
                else if (_pinakaBowTransform != null)
                {
                    float flexScale = 1f - bend * 0.10f;
                    _pinakaBowTransform.localScale = new Vector3(1.08f * flexScale, 1.08f, 1.08f * (1f + bend * 0.18f));
                }

                _leftHandTarget = bowDrawBasePos;
                // Right hand draws string & upper limb steadily backward toward Rama's chest/shoulder
                Vector3 upperLimbPt = _pinakaBowTransform != null
                    ? _pinakaBowTransform.TransformPoint(new Vector3(0.45f, 0f, -0.08f))
                    : bowDrawBasePos + new Vector3(0.18f, 0.38f, -0.08f);
                _rightHandTarget = Vector3.Lerp(upperLimbPt, ramaCutscenePos + new Vector3(0.18f, 1.38f, 0.16f), bend * 0.68f);

                auraLightGo.transform.position = bowDrawBasePos;
                auraLight.intensity = Mathf.Lerp(6.0f, 15.0f, bend);
                auraLight.range = Mathf.Lerp(12f, 20f, bend);

                sparkAccum += dt;
                if (sparkAccum >= 0.055f)
                {
                    sparkAccum = 0f;
                    SpawnSpark(bowDrawBasePos + UnityEngine.Random.insideUnitSphere * 0.35f,
                        UnityEngine.Random.insideUnitSphere * 2.2f + Vector3.up * 1.2f,
                        0.065f, 0.65f, new Color(1f, 0.92f, 0.45f, 1f));
                }
                UpdateSparks(dt);

                if (camTr != null)
                {
                    Vector3 tremor = UnityEngine.Random.insideUnitSphere * (shudder * 1.6f);
                    camTr.position = Vector3.Lerp(cam2Start, cam2End, Mathf.SmoothStep(0f, 1f, u)) + tremor;
                    camTr.LookAt(bowDrawBasePos);
                }

                yield return null;
            }

            // =========================================================================
            // BEAT 3: THUNDEROUS SNAP! PINAKA BREAKS IN TWO AMIDST CELESTIAL SHOCKWAVE
            // =========================================================================
            SetCaption("CRACK!  PINAKA SHATTERS IN TWO!",
                "Thunder echoes across the heavens as Shiva's sacred bow snaps in Lord Rama's hands!");
            PlaySnapThunderSound();

            // Trigger explosive divine flash & Effekseer celestial shockwave (guarded so a VFX error can never freeze the cutscene!)
            auraLight.color = new Color(1f, 0.95f, 0.72f, 1f);
            auraLight.intensity = 28f;
            auraLight.range = 28f;

            bool playedEffekseerSnap = false;
            try
            {
                playedEffekseerSnap = EffekseerEffectHelper.Play(
                    "MechanismActivation",
                    bowDrawBasePos,
                    uniformScale: 1.35f).exists;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[PinakaBreakCutscene] Effekseer snap VFX skipped: {ex.Message}");
            }

            if (!playedEffekseerSnap)
            {
                StartCoroutine(AnimateShockwaveRing(bowDrawBasePos));

                for (int i = 0; i < 32; i++)
                {
                    Vector3 dir = UnityEngine.Random.onUnitSphere;
                    dir.y = Mathf.Abs(dir.y) * 0.7f + 0.15f;
                    SpawnSpark(bowDrawBasePos, dir * UnityEngine.Random.Range(3.2f, 7.8f),
                        UnityEngine.Random.Range(0.06f, 0.13f), UnityEngine.Random.Range(0.7f, 1.35f),
                        i % 2 == 0 ? new Color(1f, 0.88f, 0.30f, 1f) : new Color(1f, 0.48f, 0.12f, 1f));
                }
            }

            // Prepare left & right broken halves to launch outward onto the Swayamvara Dais!
            BrokenLimbFlight leftFlight;
            BrokenLimbFlight rightFlight;
            SetupBrokenLimbsForFlight(_pinakaBowTransform, leftLimb, rightLimb, bowstring,
                bowDrawBasePos, daisAnchor, out leftFlight, out rightFlight);

            // Recoil pose as bow snaps open, then lower arms to proud stance
            Vector3 recoilLeftHand = ramaCutscenePos + new Vector3(-0.32f, 1.44f, 0.48f);
            Vector3 recoilRightHand = ramaCutscenePos + new Vector3(0.42f, 1.46f, 0.22f);

            // Set Goddess Sita to joyful Namaste as the bow snaps!
            GameObject sitaObj = GameObject.Find("NPC_GoddessSita");
            Animator sitaAnim = sitaObj != null ? sitaObj.GetComponent<Animator>() : null;
            if (sitaAnim != null) sitaAnim.SetInteger(PoseStateHash, 1);

            elapsed = 0f;
            Vector3 cam3End = daisAnchor + new Vector3(-2.65f, 2.25f, -3.55f);
            while (elapsed < _snapAirDuration)
            {
                float dt = Time.unscaledDeltaTime;
                if (Time.unscaledTime >= skipAllowedAt) skipFilm |= AdventureTouchControls.Tapped;
                elapsed += skipFilm ? 1000f : dt;
                float u = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, _snapAirDuration));

                _leftHandTarget = recoilLeftHand;
                _rightHandTarget = recoilRightHand;
                _ikWeight = u < 0.45f ? 1f : Mathf.SmoothStep(1f, 0f, (u - 0.45f) / 0.55f);
                _torsoBendPitch = Mathf.Lerp(-8f, 0f, u);
                _headPitch = Mathf.Lerp(-6f, 0f, u);

                UpdateBrokenLimbFlight(leftFlight, u);
                UpdateBrokenLimbFlight(rightFlight, u);

                auraLight.intensity = Mathf.Lerp(28f, 1.5f, Mathf.Pow(u, 0.45f));
                UpdateSparks(dt);

                if (camTr != null)
                {
                    float shakeAmp = u < 0.40f ? (1f - u / 0.40f) * 0.22f : 0f;
                    Vector3 shake = UnityEngine.Random.insideUnitSphere * shakeAmp;
                    camTr.position = Vector3.Lerp(cam2End, cam3End, Mathf.SmoothStep(0f, 1f, u)) + shake;
                    camTr.LookAt(Vector3.Lerp(bowDrawBasePos, daisAnchor + Vector3.up * 0.95f, u));
                }

                yield return null;
            }

            _driveArmIk = false;
            _ikWeight = 0f;
            UpdateBrokenLimbFlight(leftFlight, 1f);
            UpdateBrokenLimbFlight(rightFlight, 1f);

            // =========================================================================
            // BEAT 4: HEROIC NAMASTE & COURT REVERENCE BEFORE GODDESS SITA'S CALL
            // =========================================================================
            if (ramaAnim != null) ramaAnim.SetBool(IsNamasteHash, true);
            SetCaption("THE SWAYAMVARA IS WON",
                "Broken Pinaka rests upon the dais. Approach Goddess Sita at the northern pavilion.");

            Vector3 cam4Start = cam3End;
            Vector3 cam4End = daisAnchor + new Vector3(0.45f, 2.35f, -3.20f);
            Vector3 lookNorthToSita = sitaObj != null
                ? Vector3.Lerp(ramaCutscenePos + Vector3.up * 1.45f, sitaObj.transform.position + Vector3.up * 1.35f, 0.35f)
                : daisAnchor + new Vector3(0f, 1.5f, 4.0f);

            elapsed = 0f;
            while (elapsed < _aftermathHoldDuration)
            {
                float dt = Time.unscaledDeltaTime;
                if (Time.unscaledTime >= skipAllowedAt) skipFilm |= AdventureTouchControls.Tapped;
                elapsed += skipFilm ? 1000f : dt;
                float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / Mathf.Max(0.01f, _aftermathHoldDuration)));
                UpdateSparks(dt);

                if (camTr != null)
                {
                    camTr.position = Vector3.Lerp(cam4Start, cam4End, u);
                    camTr.LookAt(Vector3.Lerp(daisAnchor + Vector3.up * 1.05f, lookNorthToSita, u));
                }

                yield return null;
            }

            if (ramaAnim != null) ramaAnim.SetBool(IsNamasteHash, false);
            if (sitaAnim != null) sitaAnim.SetInteger(PoseStateHash, 0);

            yield return OpenLetterbox(0.42f);

            Destroy(auraLightGo);
            ClearRemainingSparks();
            if (_overlayCanvasGo != null)
            {
                Destroy(_overlayCanvasGo);
                _overlayCanvasGo = null;
            }

            // Restore Kodanda bow & snap camera smoothly behind Rama facing Goddess Sita (+Z)
            if (_ramaPersonalBow != null) _ramaPersonalBow.SetActive(true);
            if (camCtrl != null)
            {
                camCtrl.SnapBehindTarget(0f, 14f);
                camCtrl.enabled = prevCam;
            }

            if (cc != null) cc.enabled = prevCc;
            if (pc != null) pc.enabled = prevPc;
            if (combat != null) combat.enabled = prevCombat;
            if (interaction != null) interaction.enabled = prevInter;
            if (driver != null) driver.enabled = prevDriver;

            SetHudVisibility(1f, true);
            IsPlaying = false;
            onCompleted?.Invoke();
        }

        private void SetupBrokenLimbsForFlight(
            Transform bowRoot, Transform leftLimb, Transform rightLimb, Transform bowstring,
            Vector3 snapOrigin, Vector3 daisCenter,
            out BrokenLimbFlight leftFlight, out BrokenLimbFlight rightFlight)
        {
            if (bowstring != null) bowstring.gameObject.SetActive(false);

            Transform leftTr;
            Transform rightTr;

            if (leftLimb != null && rightLimb != null)
            {
                leftLimb.SetParent(null, true);
                rightLimb.SetParent(null, true);
                if (bowRoot != null) bowRoot.gameObject.SetActive(false);
                leftTr = leftLimb;
                rightTr = rightLimb;
            }
            else
            {
                // Fallback if prefab hasn't been rebuilt yet: hide intact mesh and spawn two gold/crimson broken arcs
                if (bowRoot != null) bowRoot.gameObject.SetActive(false);
                leftTr = CreateFallbackBrokenHalf("PinakaBrokenHalf_Left", snapOrigin, -1f);
                rightTr = CreateFallbackBrokenHalf("PinakaBrokenHalf_Right", snapOrigin, 1f);
            }

            leftFlight = new BrokenLimbFlight
            {
                Limb = leftTr,
                StartPos = leftTr.position,
                EndPos = new Vector3(daisCenter.x - 1.95f, daisCenter.y + 0.10f, daisCenter.z + 0.35f),
                StartRot = leftTr.rotation,
                SpinAxis = new Vector3(0.45f, 0.85f, 0.65f).normalized,
                SpinSpeed = 380f,
                PeakHeight = 1.45f,
            };

            rightFlight = new BrokenLimbFlight
            {
                Limb = rightTr,
                StartPos = rightTr.position,
                EndPos = new Vector3(daisCenter.x + 1.95f, daisCenter.y + 0.10f, daisCenter.z - 0.15f),
                StartRot = rightTr.rotation,
                SpinAxis = new Vector3(-0.35f, -0.82f, -0.60f).normalized,
                SpinSpeed = 420f,
                PeakHeight = 1.65f,
            };
        }

        private static void UpdateBrokenLimbFlight(BrokenLimbFlight f, float u)
        {
            if (f.Limb == null) return;

            // Arc flight (0..0.72) followed by subtle bounce settle (0.72..1.0)
            if (u < 0.72f)
            {
                float t = u / 0.72f;
                Vector3 pos = Vector3.Lerp(f.StartPos, f.EndPos, t);
                pos.y += Mathf.Sin(t * Mathf.PI) * f.PeakHeight;
                f.Limb.position = pos;
                f.Limb.rotation = f.StartRot * Quaternion.AngleAxis(f.SpinSpeed * t, f.SpinAxis);
            }
            else
            {
                float bt = (u - 0.72f) / 0.28f;
                float bounce = Mathf.Sin(bt * Mathf.PI) * 0.16f * (1f - bt);
                f.Limb.position = f.EndPos + Vector3.up * bounce;
                Quaternion restRot = Quaternion.Euler(86f, f.EndPos.x < 0f ? 28f : -32f, f.EndPos.x < 0f ? -18f : 16f);
                Quaternion hitRot = f.StartRot * Quaternion.AngleAxis(f.SpinSpeed, f.SpinAxis);
                f.Limb.rotation = Quaternion.Slerp(hitRot, restRot, Mathf.SmoothStep(0f, 1f, bt));
            }
        }

        private static Transform CreateFallbackBrokenHalf(string name, Vector3 origin, float sideSign)
        {
            GameObject parent = new GameObject(name);
            parent.transform.position = origin;

            Shader shader = Shader.Find("Universal Render Pipeline/Lit")
                ?? Shader.Find("Universal Render Pipeline/Unlit")
                ?? Shader.Find("Standard")
                ?? Shader.Find("Sprites/Default");
            Material gold = shader != null ? new Material(shader) : null;
            if (gold != null && gold.HasProperty("_BaseColor")) gold.SetColor("_BaseColor", new Color(0.92f, 0.72f, 0.22f, 1f));
            if (gold != null && gold.HasProperty("_Metallic")) gold.SetFloat("_Metallic", 0.80f);
            if (gold != null && gold.HasProperty("_Smoothness")) gold.SetFloat("_Smoothness", 0.65f);

            GameObject limb = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            limb.transform.SetParent(parent.transform, false);
            limb.transform.localPosition = new Vector3(sideSign * 0.55f, 0f, -0.05f);
            limb.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            limb.transform.localScale = new Vector3(0.11f, 0.56f, 0.11f);
            if (gold != null) limb.GetComponent<Renderer>().sharedMaterial = gold;
            Collider c = limb.GetComponent<Collider>();
            if (c != null) Destroy(c);

            return parent.transform;
        }

        private void OrientWitnessesToward(Vector3 focusWorldPos)
        {
            string[] names = { "NPC_KingJanaka", "NPC_SageVishvamitra", "NPC_Lakshmana", "NPC_GoddessSita" };
            for (int i = 0; i < names.Length; i++)
            {
                GameObject npc = GameObject.Find(names[i]);
                if (npc == null) continue;
                Vector3 dir = focusWorldPos - npc.transform.position;
                dir.y = 0f;
                if (dir.sqrMagnitude > 0.05f)
                {
                    npc.transform.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
                }
            }
        }

        private IEnumerator AnimateShockwaveRing(Vector3 origin)
        {
            const int orbCount = 18;
            Transform[] orbs = new Transform[orbCount];
            Vector3 tiltRight = Vector3.right;
            Vector3 tiltForward = (Vector3.forward + Vector3.up * 0.35f).normalized;
            Material mat = GetOrCreateGlowMaterial(true);

            for (int i = 0; i < orbCount; i++)
            {
                GameObject orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                orb.name = "PinakaShockwaveOrb";
                Collider col = orb.GetComponent<Collider>();
                if (col != null) Destroy(col);
                orb.GetComponent<Renderer>().sharedMaterial = mat;
                orb.transform.position = origin;
                orb.transform.localScale = Vector3.one * 0.14f;
                orbs[i] = orb.transform;
            }

            float t = 0f;
            float dur = 0.62f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / dur);
                float radius = Mathf.Lerp(0.18f, 4.8f, Mathf.Pow(u, 0.55f));
                float scale = Mathf.Lerp(0.15f, 0.01f, u);

                for (int i = 0; i < orbCount; i++)
                {
                    if (orbs[i] == null) continue;
                    float ang = (i / (float)orbCount) * Mathf.PI * 2f;
                    Vector3 offset = (tiltRight * Mathf.Cos(ang) + tiltForward * Mathf.Sin(ang)) * radius;
                    orbs[i].position = origin + offset;
                    orbs[i].localScale = Vector3.one * scale;
                }
                yield return null;
            }

            for (int i = 0; i < orbCount; i++)
            {
                if (orbs[i] != null) Destroy(orbs[i].gameObject);
            }
        }

        private void SpawnSpark(Vector3 pos, Vector3 vel, float scale, float life, Color color)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "PinakaSpark";
            Collider c = go.GetComponent<Collider>();
            if (c != null) Destroy(c);

            Renderer r = go.GetComponent<Renderer>();
            bool isGold = color.g > 0.7f;
            Material sparkMat = GetOrCreateGlowMaterial(isGold);
            if (sparkMat != null) r.sharedMaterial = sparkMat;
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * scale;

            _activeSparks.Add(new SparkParticle
            {
                Tr = go.transform,
                Rend = r,
                Velocity = vel,
                Life = life,
                MaxLife = life,
                InitialScale = scale,
            });
        }

        private void UpdateSparks(float dt)
        {
            for (int i = _activeSparks.Count - 1; i >= 0; i--)
            {
                SparkParticle sp = _activeSparks[i];
                if (sp.Tr == null)
                {
                    _activeSparks.RemoveAt(i);
                    continue;
                }

                sp.Life -= dt;
                if (sp.Life <= 0f)
                {
                    Destroy(sp.Tr.gameObject);
                    _activeSparks.RemoveAt(i);
                    continue;
                }

                sp.Velocity += Vector3.down * (3.2f * dt);
                sp.Tr.position += sp.Velocity * dt;
                float u = Mathf.Clamp01(sp.Life / Mathf.Max(0.01f, sp.MaxLife));
                sp.Tr.localScale = Vector3.one * (sp.InitialScale * u);
                _activeSparks[i] = sp;
            }
        }

        private void ClearRemainingSparks()
        {
            for (int i = 0; i < _activeSparks.Count; i++)
            {
                if (_activeSparks[i].Tr != null) Destroy(_activeSparks[i].Tr.gameObject);
            }
            _activeSparks.Clear();
        }

        private Material GetOrCreateGlowMaterial(bool gold)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit")
                ?? Shader.Find("Unlit/Color")
                ?? Shader.Find("Standard")
                ?? Shader.Find("Sprites/Default");
            if (shader == null) return null;
            if (gold)
            {
                if (_goldGlowMaterial == null)
                {
                    _goldGlowMaterial = new Material(shader);
                    Color c = new Color(1f, 0.88f, 0.30f, 1f);
                    if (_goldGlowMaterial.HasProperty("_BaseColor")) _goldGlowMaterial.SetColor("_BaseColor", c);
                    _goldGlowMaterial.color = c;
                }
                return _goldGlowMaterial;
            }

            if (_emberGlowMaterial == null)
            {
                _emberGlowMaterial = new Material(shader);
                Color c = new Color(1f, 0.48f, 0.14f, 1f);
                if (_emberGlowMaterial.HasProperty("_BaseColor")) _emberGlowMaterial.SetColor("_BaseColor", c);
                _emberGlowMaterial.color = c;
            }
            return _emberGlowMaterial;
        }

        private void PlayTensionSound()
        {
            if (_audioSource == null) return;
            const int sr = 22050;
            float dur = 1.5f;
            int len = Mathf.RoundToInt(sr * dur);
            float[] samples = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)sr;
                float u = t / dur;
                float freq = Mathf.Lerp(58f, 118f, u);
                float env = Mathf.Sin(u * Mathf.PI) * 0.22f;
                samples[i] = (Mathf.Sin(2f * Mathf.PI * freq * t) * 0.65f +
                              Mathf.Sin(2f * Mathf.PI * freq * 1.5f * t) * 0.35f) * env;
            }
            AudioClip clip = AudioClip.Create("PinakaTension", len, 1, sr, false);
            clip.SetData(samples, 0);
            _audioSource.PlayOneShot(clip, 0.7f);
        }

        private void PlaySnapThunderSound()
        {
            if (_audioSource == null) return;
            const int sr = 22050;
            float dur = 1.85f;
            int len = Mathf.RoundToInt(sr * dur);
            float[] samples = new float[len];
            System.Random rng = new System.Random(108);
            float lp = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)sr;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = lp * 0.88f + noise * 0.12f;

                float crackEnv = Mathf.Exp(-t * 28f);
                float thunderEnv = Mathf.Exp(-t * 2.1f);
                float bellEnv = Mathf.Exp(-t * 1.8f);

                float sub = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(64f, 28f, Mathf.Clamp01(t / 0.8f)) * t);
                float bell = Mathf.Sin(2f * Mathf.PI * 528f * t) * 0.45f + Mathf.Sin(2f * Mathf.PI * 792f * t) * 0.25f;

                samples[i] = Mathf.Clamp(
                    noise * crackEnv * 0.85f +
                    lp * thunderEnv * 0.90f +
                    sub * thunderEnv * 0.65f +
                    bell * bellEnv * 0.22f, -0.95f, 0.95f);
            }
            AudioClip clip = AudioClip.Create("PinakaSnapThunder", len, 1, sr, false);
            clip.SetData(samples, 0);
            _audioSource.PlayOneShot(clip, 0.9f);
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

            _overlayCanvasGo = new GameObject("PinakaCutsceneOverlay");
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
            _captionBodyText = CreateCaptionText("Body", capGo.transform, new Vector2(0f, -12f), 26, new Color(0.97f, 0.94f, 0.86f, 1f));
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
            rt.sizeDelta = new Vector2(0f, 0f);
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

        private IEnumerator CloseLetterbox(float duration)
        {
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / Mathf.Max(0.01f, duration)));
                if (_topBarRect != null) _topBarRect.sizeDelta = new Vector2(0f, Mathf.Lerp(0f, 108f, u));
                if (_bottomBarRect != null) _bottomBarRect.sizeDelta = new Vector2(0f, Mathf.Lerp(0f, 126f, u));
                yield return null;
            }
        }

        private IEnumerator OpenLetterbox(float duration)
        {
            if (_captionGroup != null) _captionGroup.alpha = 0f;
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / Mathf.Max(0.01f, duration)));
                if (_topBarRect != null) _topBarRect.sizeDelta = new Vector2(0f, Mathf.Lerp(108f, 0f, u));
                if (_bottomBarRect != null) _bottomBarRect.sizeDelta = new Vector2(0f, Mathf.Lerp(126f, 0f, u));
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
