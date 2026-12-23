using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using Source.Combat;
using Source.Interaction;
using Source.Player;
using Source.Quests;

namespace Source.UI
{
    public class Chapter6DeceptionController : MonoBehaviour
    {
        public QuestManager quest;
        public Transform rama, sita, lakshmana, deer, ravana, ravanaSage, jatayu;
        public Transform pushpakVimana;
        public Transform[] route;
        public Transform[] legs;
        public Health deerHealth;
        public CanvasGroup captionPanel;
        public TMP_Text caption;
        public AnimationClip sageWalkClip;
        public float deerSpeed = 5.2f;
        public float pursuitDistance = 13f;
        public float shotDuration = 5f;
        public bool IsPlaying { get; private set; }
        private int waypoint;
        private Camera cam;
        private CameraController follow;
        private PlayerController movement;
        private PlayerCombat combat;
        private InteractionController interactionController;
        private bool interactionWasEnabled;
        private bool interactionSuppressed;
        private Vector3 cameraPosition;
        private Quaternion cameraRotation;
        private bool movementEnabled, combatEnabled, followEnabled;
        private bool started;
        private Health playerHealth;
        private bool wasInvulnerable;
        private Transform ravanaSeat, sitaSeat;
        private Quaternion vimanaFlightRotation;
        private Transform[] deerKnees;
        private Animator sageAnimator;
        private RuntimeAnimatorController sageIdleController;
        private AnimatorOverrideController sageWalkOverride;
        private bool sageApplyRootMotion;

        private void OnEnable()
        {
            QuestManager.OnObjectiveCompleted += OnObjective;
            Health.OnDefeated += OnDefeated;
        }
        private IEnumerator Start()
        {
            cam = Camera.main;
            follow = cam.GetComponent<CameraController>();
            movement = rama.GetComponent<PlayerController>();
            combat = rama.GetComponent<PlayerCombat>();
            playerHealth = rama.GetComponent<Health>();
            interactionController = rama.GetComponent<InteractionController>();
            SuppressInteractions();
            deerKnees = new Transform[legs.Length];
            for (int i = 0; i < legs.Length; i++)
            {
                foreach (var child in legs[i].GetComponentsInChildren<Transform>(true))
                {
                    if (!child.name.StartsWith("KneePivot_")) continue;
                    deerKnees[i] = child;
                    break;
                }
            }
            if (pushpakVimana != null)
            {
                ravanaSeat = FindSeat("PassengerSeatRavana");
                sitaSeat = FindSeat("PassengerSeatSita");
                pushpakVimana.gameObject.SetActive(false);
            }
            deerHealth.IsInvulnerable = true;
            ravana.gameObject.SetActive(false);
            if (ravanaSage != null) ravanaSage.gameObject.SetActive(false);
            captionPanel.gameObject.SetActive(false);
            yield return null;
            started = true;
            StartCoroutine(Opening());
        }
        private Transform FindSeat(string seatName)
        {
            foreach (var child in pushpakVimana.GetComponentsInChildren<Transform>(true))
                if (child.name.StartsWith(seatName)) return child;
            Debug.LogError($"Pushpaka Vimana is missing its {seatName} seating anchor.", pushpakVimana);
            return null;
        }
        private void OnDisable()
        {
            QuestManager.OnObjectiveCompleted -= OnObjective;
            Health.OnDefeated -= OnDefeated;
            StopAllCoroutines();
            StopSageWalkAnimation();
            if (IsPlaying) EndFilm();
            else RestoreInteractions();
        }

        private void OnDestroy()
        {
            if (sageWalkOverride != null) Destroy(sageWalkOverride);
        }

        private void Update()
        {
            if (!started || IsPlaying || !quest.IsObjectiveCurrentlyActive(QuestObjectiveId.PursueGoldenDeer)) return;
            if (waypoint >= route.Length)
            {
                foreach (var leg in legs) leg.localRotation = Quaternion.identity;
                if (deerKnees != null)
                    foreach (var knee in deerKnees)
                        if (knee != null) knee.localRotation = Quaternion.identity;
                deerHealth.IsInvulnerable = false;
                return;
            }
            if (Vector3.Distance(rama.position, deer.position) > pursuitDistance) return;
            Vector3 delta = route[waypoint].position - deer.position;
            if (delta.magnitude < .25f) { waypoint++; return; }
            deer.position = Vector3.MoveTowards(deer.position, route[waypoint].position, deerSpeed * Time.deltaTime);
            delta.y = 0;
            if (delta.sqrMagnitude > .01f) deer.rotation = Quaternion.Slerp(deer.rotation, Quaternion.LookRotation(delta), Time.deltaTime * 9f);
            for (int i = 0; i < legs.Length; i++)
            {
                // Diagonal pairs alternate; the lower leg folds on its backward swing.
                float phase = i == 0 || i == 3 ? 0f : Mathf.PI;
                float stride = Mathf.Sin(Time.time * 10f + phase);
                legs[i].localRotation = Quaternion.Euler(stride * (i >= 2 ? 28f : 24f), 0, 0);
                if (deerKnees != null && deerKnees[i] != null)
                {
                    float bend = Mathf.Max(0f, -stride) * 48f * (i >= 2 ? -1f : 1f);
                    deerKnees[i].localRotation = Quaternion.Euler(bend, 0, 0);
                }
            }
        }
        private void OnDefeated(Health target)
        {
            if (target != deerHealth || !quest.IsObjectiveCurrentlyActive(QuestObjectiveId.PursueGoldenDeer)) return;
            quest.CompleteObjective(QuestObjectiveId.PursueGoldenDeer);
        }
        private void OnObjective(QuestManager manager, QuestObjectiveId id)
        {
            if (manager != quest) return;
            if (id == QuestObjectiveId.PursueGoldenDeer) StartCoroutine(Abduction());
        }
        private bool skipFilm;
        private float FilmStep
        {
            get
            {
                skipFilm |= AdventureTouchControls.Tapped;
                return skipFilm ? 1000f : Time.unscaledDeltaTime;
            }
        }

        private void BeginFilm()
        {
            skipFilm = false;
            IsPlaying = true;
            SuppressInteractions();
            cameraPosition = cam.transform.position; cameraRotation = cam.transform.rotation;
            movementEnabled = movement.enabled; combatEnabled = combat.enabled; followEnabled = follow != null && follow.enabled;
            movement.enabled = false; combat.enabled = false;
            if (follow != null) follow.enabled = false;
            wasInvulnerable = playerHealth.IsInvulnerable; playerHealth.IsInvulnerable = true;
            captionPanel.gameObject.SetActive(true); captionPanel.alpha = 1f;
        }
        private void EndFilm()
        {
            if (movement != null) movement.enabled = movementEnabled;
            if (combat != null) combat.enabled = combatEnabled;
            if (follow != null) follow.enabled = followEnabled;
            if (playerHealth != null) playerHealth.IsInvulnerable = wasInvulnerable;
            if (cam != null) cam.transform.SetPositionAndRotation(cameraPosition, cameraRotation);
            if (captionPanel != null) captionPanel.gameObject.SetActive(false);
            RestoreInteractions();
            IsPlaying = false;
        }
        private IEnumerator Shot(Transform focus, string text, Vector3 offset)
        {
            caption.text = text;
            float elapsed = 0;
            while (elapsed < shotDuration)
            {
                elapsed += FilmStep;
                Vector3 target = focus.position + Vector3.up;
                cam.transform.position = target + Quaternion.Euler(0, Mathf.Lerp(-8, 8, elapsed / shotDuration), 0) * offset;
                cam.transform.LookAt(target);
                yield return null;
            }
        }
        private IEnumerator Opening()
        {
            BeginFilm();
            yield return Shot(sita, "CHAPTER VI • THE GOLDEN DECEPTION\nA jewel-bright deer appears at Panchavati. Beyond its beauty, a trap awaits.", new Vector3(4, 2, -5));
            yield return BlendToRamaFollowView(1.15f);
            EndFilm();
        }

        private IEnumerator BlendToRamaFollowView(float duration)
        {
            if (cam == null) yield break;

            Vector3 startPosition = cam.transform.position;
            Quaternion startRotation = cam.transform.rotation;
            float elapsed = 0f;
            duration = Mathf.Max(0.01f, duration);

            while (elapsed < duration)
            {
                elapsed += FilmStep;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
                cam.transform.SetPositionAndRotation(
                    Vector3.Lerp(startPosition, cameraPosition, t),
                    Quaternion.Slerp(startRotation, cameraRotation, t));
                if (captionPanel != null) captionPanel.alpha = 1f - t;
                yield return null;
            }

            cam.transform.SetPositionAndRotation(cameraPosition, cameraRotation);
            if (captionPanel != null) captionPanel.alpha = 0f;
        }

        private IEnumerator Flight()
        {
            caption.text = "THE SOUTHERN SKY\nJatayu rises to defend Sita. Ravana strikes him down and escapes southward.";
            Vector3 birdRest = jatayu.position;
            Vector3 departure = sita.position;
            var sitaController = sita.GetComponent<CharacterController>();
            if (sitaController != null) sitaController.enabled = false;

            // The imported FBX root carries Blender's Y-up conversion. Keep that correction,
            // then turn the lotus craft toward the southern trail before placing its passengers.
            bool boardVimana = pushpakVimana != null && ravanaSeat != null && sitaSeat != null;
            if (boardVimana)
            {
                vimanaFlightRotation = Quaternion.AngleAxis(180f, Vector3.up) * pushpakVimana.rotation;
                pushpakVimana.rotation = vimanaFlightRotation;
                pushpakVimana.gameObject.SetActive(true);
                Vector3 seatLocal = sitaSeat.localPosition;
                Vector3 seatOffset = vimanaFlightRotation * seatLocal;
                Vector3 seatAtDeck = departure + Vector3.up * seatOffset.y;
                pushpakVimana.position = seatAtDeck - seatOffset;
                sita.position = sitaSeat.position;
                ravana.position = ravanaSeat.position;
                sita.rotation = Quaternion.LookRotation(Vector3.back, Vector3.up);
                ravana.rotation = Quaternion.LookRotation(Vector3.back, Vector3.up);
            }

            float elapsed = 0;
            while (elapsed < shotDuration * 1.5f)
            {
                elapsed += FilmStep;
                float u = Mathf.Clamp01(elapsed / (shotDuration * 1.5f));
                float lift = Mathf.Sin(u * Mathf.PI * .5f) * 10f;
                Vector3 flight = departure + new Vector3(0, lift, -u * 32f);
                if (boardVimana)
                {
                    Vector3 seatLocal = sitaSeat.localPosition;
                    Vector3 seatOffset = vimanaFlightRotation * seatLocal;
                    Vector3 targetSeat = departure + Vector3.up * (seatOffset.y + lift) + Vector3.back * (u * 32f);
                    pushpakVimana.position = targetSeat - seatOffset;
                    sita.position = sitaSeat.position;
                    ravana.position = ravanaSeat.position;
                    sita.rotation = Quaternion.LookRotation(Vector3.back, Vector3.up);
                    ravana.rotation = Quaternion.LookRotation(Vector3.back, Vector3.up);
                    // Orbit from the craft's front quarter to a rear three-quarter view while
                    // keeping the whole petal silhouette in frame.
                    float pan = Mathf.SmoothStep(0f, 1f, u);
                    float orbitAngle = Mathf.Lerp(200f, 25f, pan) * Mathf.Deg2Rad;
                    Vector3 cameraOffset = new Vector3(Mathf.Sin(orbitAngle) * 20f, 8f, Mathf.Cos(orbitAngle) * 20f);
                    Vector3 focus = pushpakVimana.position + Vector3.up * 3.15f;
                    cam.transform.position = focus + cameraOffset;
                    cam.transform.LookAt(focus);
                    flight = pushpakVimana.position;
                }
                else
                {
                    ravana.position = flight; sita.position = flight + Vector3.right * 1.4f;
                    cam.transform.position = flight + new Vector3(8f, 4f, 9f);
                    cam.transform.LookAt(flight + Vector3.up);
                }
                Vector3 intercept = flight + new Vector3(-3f, 1f, -2f);
                jatayu.position = u < .5f ? Vector3.Lerp(birdRest, intercept, u * 2f) : Vector3.Lerp(intercept, birdRest, (u - .5f) * 2f);
                jatayu.rotation = Quaternion.Euler(u > .5f ? (1f-u)*65f : -12f, 180f, Mathf.Sin(u * 20f) * 8f);
                yield return null;
            }
            jatayu.SetPositionAndRotation(birdRest, Quaternion.identity);
        }
        private IEnumerator Abduction()
        {
            BeginFilm();
            yield return Shot(deer, "MARICHA'S DECEPTION\nThe golden illusion fades. Maricha cries out in Rama's voice, calling for Sita and Lakshmana.", new Vector3(3, 2, -4));
            deer.gameObject.SetActive(false);

            Vector3 sitaOrigin = sita.position;
            const float rekhaRadius = 2.65f;

            // 1. Lakshmana draws the sacred Lakshmana Rekha circle around Sita before departing
            LineRenderer rekhaLine = null;
            GameObject rekhaObj = null;
            yield return DrawLakshmanaRekhaSequence(sitaOrigin, rekhaRadius, (obj, line) =>
            {
                rekhaObj = obj;
                rekhaLine = line;
            });

            // 2. Ravana approaches disguised as a Sage from the southern clearing (away from the hut) and converses with Goddess Sita
            Vector3 sageStopPos = sitaOrigin + Vector3.back * (rekhaRadius + 0.85f);
            yield return SageRavanaConversationSequence(sitaOrigin, sageStopPos, rekhaRadius);

            // 3. Goddess Sita steps out of the Lakshmana Rekha, shattering the protective ward
            yield return SitaStepsOutOfRekhaSequence(sitaOrigin, sageStopPos, rekhaRadius, rekhaObj, rekhaLine);

            // 4. Sudden dark-lightning transformation from Sage disguise into the true 10-headed Ravana
            yield return RavanaRevealTransformationSequence(sageStopPos);

            // 5. Pushpaka Vimana flying sequence & Jatayu's stand
            yield return Flight();
            sita.gameObject.SetActive(false);
            ravana.gameObject.SetActive(false);
            yield return Shot(jatayu, "JATAYU'S STAND\nThe aged king of birds intercepts Ravana and fights to protect Sita. Wounded, he falls beside the forest trail.", new Vector3(4, 2, -4));
            EndFilm();
            quest.CompleteObjective(QuestObjectiveId.WitnessSitaAbduction);
            lakshmana.position = rama.position + rama.right * 2;
            lakshmana.gameObject.SetActive(true);
        }

        private IEnumerator DrawLakshmanaRekhaSequence(
            Vector3 sitaOrigin,
            float radius,
            System.Action<GameObject, LineRenderer> onCreated)
        {
            caption.text = "A CRY IN THE FOREST & THE LAKSHMANA REKHA\nAlarmed by Maricha's cry, Sita urges Lakshmana to aid Rama. Before leaving, he draws a sacred ring of dharma fire around her.";

            Animator lakshAnim = lakshmana != null ? lakshmana.GetComponent<Animator>() : null;
            Animator sitaAnim = sita != null ? sita.GetComponent<Animator>() : null;

            GameObject rekhaObj = new GameObject("LakshmanaRekha_Ring");
            LineRenderer rekhaLine = DivineCombatVfxRuntime.Instance.CreateGlowingBeamLine(
                rekhaObj,
                0.22f,
                new Color(1.0f, 0.84f, 0.25f, 0.95f),
                new Color(1.0f, 0.48f, 0.10f, 0.95f));
            rekhaLine.positionCount = 2;
            onCreated?.Invoke(rekhaObj, rekhaLine);

            GameObject tipLightGo = new GameObject("RekhaDrawLight");
            tipLightGo.transform.SetParent(rekhaObj.transform, false);
            Light tipLight = tipLightGo.AddComponent<Light>();
            tipLight.type = LightType.Point;
            tipLight.color = new Color(1.0f, 0.72f, 0.18f, 1f);
            tipLight.range = 6.5f;
            tipLight.intensity = 4.5f;
            tipLight.shadows = LightShadows.None;

            Vector3 startEdge = sitaOrigin + Vector3.right * radius;
            if (lakshmana != null)
            {
                Vector3 approachStart = lakshmana.position;
                SetAnimBool(lakshAnim, "IsNamaste", false);
                SetAnimFloat(lakshAnim, "MoveSpeed", 0.55f);

                float approachDur = 0.75f;
                for (float e = 0f; e < approachDur; e += FilmStep)
                {
                    float u = Mathf.Clamp01(e / approachDur);
                    Vector3 nextPos = Vector3.Lerp(approachStart, startEdge, Mathf.SmoothStep(0f, 1f, u));
                    FaceHorizontal(lakshmana, nextPos - lakshmana.position);
                    lakshmana.position = nextPos;
                    FrameCamera(sitaOrigin + Vector3.up * 1.1f, new Vector3(4.5f, 3.2f, -4.8f));
                    yield return null;
                }
            }

            // Orbit 360 degrees around Sita while tracing the glowing Rekha circle
            const int totalSegments = 64;
            float drawDur = 3.2f;
            for (float e = 0f; e < drawDur; e += FilmStep)
            {
                float u = Mathf.Clamp01(e / drawDur);
                float currentAngle = u * Mathf.PI * 2f;

                int count = Mathf.Clamp(Mathf.CeilToInt(u * totalSegments) + 1, 2, totalSegments + 1);
                rekhaLine.positionCount = count;
                for (int i = 0; i < count; i++)
                {
                    float a = (i / (float)totalSegments) * Mathf.PI * 2f;
                    if (i == count - 1) a = currentAngle;
                    rekhaLine.SetPosition(i, sitaOrigin + new Vector3(Mathf.Cos(a) * radius, 0.08f, Mathf.Sin(a) * radius));
                }

                Vector3 ringPos = sitaOrigin + new Vector3(Mathf.Cos(currentAngle) * radius, 0f, Mathf.Sin(currentAngle) * radius);
                tipLightGo.transform.position = ringPos + Vector3.up * 0.45f;

                if (lakshmana != null)
                {
                    Vector3 tangent = new Vector3(-Mathf.Sin(currentAngle), 0f, Mathf.Cos(currentAngle));
                    lakshmana.position = ringPos;
                    FaceHorizontal(lakshmana, tangent);
                }
                if (sita != null && lakshmana != null)
                {
                    FaceHorizontal(sita, lakshmana.position - sita.position);
                }

                Vector3 camOffset = new Vector3(Mathf.Cos(currentAngle * 0.5f + 0.8f) * 5.2f, 3.8f, Mathf.Sin(currentAngle * 0.5f + 0.8f) * 5.2f);
                FrameCamera(sitaOrigin + Vector3.up * 0.9f, camOffset);
                yield return null;
            }

            rekhaLine.loop = true;
            tipLight.intensity = 2.2f;
            tipLightGo.transform.position = sitaOrigin + Vector3.up * 1.1f;

            // Lakshmana bows in Namaste and runs into the forest
            if (lakshmana != null)
            {
                SetAnimFloat(lakshAnim, "MoveSpeed", 0f);
                SetAnimBool(lakshAnim, "IsNamaste", true);
                FaceHorizontal(lakshmana, sitaOrigin - lakshmana.position);
                SetAnimFloat(sitaAnim, "MoveSpeed", 0f);

                for (float e = 0f; e < 0.75f; e += FilmStep)
                {
                    FrameCamera(Vector3.Lerp(sitaOrigin, lakshmana.position, 0.5f) + Vector3.up * 1.15f, new Vector3(3.6f, 1.9f, -3.8f));
                    yield return null;
                }

                SetAnimBool(lakshAnim, "IsNamaste", false);
                SetAnimFloat(lakshAnim, "MoveSpeed", 1.0f);
                Vector3 departFrom = lakshmana.position;
                Vector3 departTo = departFrom + new Vector3(4.5f, 0f, -9.5f);
                FaceHorizontal(lakshmana, departTo - departFrom);
                for (float e = 0f; e < 1.1f; e += FilmStep)
                {
                    lakshmana.position = Vector3.Lerp(departFrom, departTo, e / 1.1f);
                    FrameCamera(sitaOrigin + Vector3.up * 1.2f, new Vector3(4.2f, 2.2f, -4.8f));
                    yield return null;
                }
                SetAnimFloat(lakshAnim, "MoveSpeed", 0f);
                lakshmana.gameObject.SetActive(false);
            }
        }

        private IEnumerator SageRavanaConversationSequence(Vector3 sitaOrigin, Vector3 sageStopPos, float rekhaRadius)
        {
            if (ravanaSage == null)
            {
                yield break;
            }

            Vector3 sageStartPos = sitaOrigin + Vector3.back * (rekhaRadius + 5.2f);
            ravanaSage.position = sageStartPos;
            FaceHorizontal(ravanaSage, sitaOrigin - sageStartPos);
            ravanaSage.gameObject.SetActive(true);
            StartSageWalkAnimation();

            // Sage approaches up to just outside the Rekha boundary
            caption.text = "THE ASCETIC AT THE THRESHOLD\nDisguised as a wandering mendicant, Ravana approaches the hermitage—unable to cross the glowing Lakshmana Rekha.";
            float walkDur = 2.0f;
            for (float e = 0f; e < walkDur; e += FilmStep)
            {
                float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(e / walkDur));
                ravanaSage.position = Vector3.Lerp(sageStartPos, sageStopPos, u);
                FaceHorizontal(ravanaSage, sitaOrigin - ravanaSage.position);
                if (sita != null) FaceHorizontal(sita, ravanaSage.position - sita.position);
                FrameCamera(Vector3.Lerp(sitaOrigin, ravanaSage.position, 0.55f) + Vector3.up * 1.2f, new Vector3(4.4f, 1.9f, -2.2f));
                yield return null;
            }
            StopSageWalkAnimation();

            // Beat 1: Sage Ravana speaks, convincing Sita to step outside for alms
            caption.text = "RAVANA IN DISGUISE\n'Noble lady, a sage's vow forbids crossing drawn lines. Step forth beyond the ring to bestow your alms.'";
            Quaternion sageBaseRot = ravanaSage.rotation;
            for (float e = 0f; e < 2.6f; e += FilmStep)
            {
                float talkNod = Mathf.Sin(e * 6.5f) * 4.5f;
                ravanaSage.rotation = sageBaseRot * Quaternion.Euler(talkNod, 0f, 0f);
                Vector3 focus = ravanaSage.position + Vector3.up * 1.42f;
                FrameCamera(focus, new Vector3(1.6f, 0.35f, -2.6f));
                yield return null;
            }
            ravanaSage.rotation = sageBaseRot;

            // Beat 2: Goddess Sita responds with compassion
            caption.text = "SITA'S COMPASSION\nMoved by dharma and hospitality, Sita resolves to offer alms to the revered ascetic.";
            Animator sitaAnim = sita != null ? sita.GetComponent<Animator>() : null;
            SetAnimInt(sitaAnim, "PoseState", 1); // Namaste
            for (float e = 0f; e < 2.1f; e += FilmStep)
            {
                FrameCamera(sita.position + Vector3.up * 1.35f, new Vector3(-1.8f, 0.45f, 2.5f));
                yield return null;
            }
            SetAnimInt(sitaAnim, "PoseState", 0);
        }

        private void StartSageWalkAnimation()
        {
            if (ravanaSage == null || sageWalkClip == null) return;

            if (sageAnimator == null)
                sageAnimator = ravanaSage.GetComponentInChildren<Animator>(true);
            if (sageAnimator == null) return;

            if (sageIdleController == null)
            {
                sageIdleController = sageAnimator.runtimeAnimatorController;
                if (sageIdleController == null) return;
                sageApplyRootMotion = sageAnimator.applyRootMotion;
            }

            if (sageWalkOverride == null)
            {
                sageWalkOverride = new AnimatorOverrideController(sageIdleController);
                var overrides = new List<KeyValuePair<AnimationClip, AnimationClip>>();
                sageWalkOverride.GetOverrides(overrides);

                bool replacedIdle = false;
                for (int i = 0; i < overrides.Count; i++)
                {
                    AnimationClip source = overrides[i].Key;
                    if (source == null || source.name != "Vishvamitra_Idle") continue;

                    overrides[i] = new KeyValuePair<AnimationClip, AnimationClip>(source, sageWalkClip);
                    replacedIdle = true;
                    break;
                }

                if (!replacedIdle)
                {
                    Destroy(sageWalkOverride);
                    sageWalkOverride = null;
                    Debug.LogWarning("Chapter 6 sage walk animation could not find the Vishvamitra_Idle controller clip.", ravanaSage);
                    return;
                }

                sageWalkOverride.ApplyOverrides(overrides);
            }

            sageAnimator.applyRootMotion = false;
            sageAnimator.runtimeAnimatorController = sageWalkOverride;
            sageAnimator.Play("Vishvamitra_Idle", 0, 0f);
        }

        private void StopSageWalkAnimation()
        {
            if (sageAnimator == null || sageIdleController == null) return;

            sageAnimator.runtimeAnimatorController = sageIdleController;
            sageAnimator.applyRootMotion = sageApplyRootMotion;
            sageAnimator.Play("Vishvamitra_Idle", 0, 0f);
        }

        private IEnumerator SitaStepsOutOfRekhaSequence(
            Vector3 sitaOrigin,
            Vector3 sageStopPos,
            float rekhaRadius,
            GameObject rekhaObj,
            LineRenderer rekhaLine)
        {
            caption.text = "THE FATAL STEP\nSita steps across the sacred Lakshmana Rekha—and the protective ward shatters!";

            Animator sitaAnim = sita != null ? sita.GetComponent<Animator>() : null;
            Vector3 startPos = sita != null ? sita.position : sitaOrigin;
            Vector3 dirToSage = (sageStopPos - startPos);
            dirToSage.y = 0f;
            if (dirToSage.sqrMagnitude < 0.001f) dirToSage = Vector3.forward;
            dirToSage.Normalize();

            Vector3 stepOutTarget = sitaOrigin + dirToSage * (rekhaRadius + 0.45f);
            bool shattered = false;

            SetAnimFloat(sitaAnim, "MoveSpeed", 0.45f);
            float walkDur = 2.0f;
            for (float e = 0f; e < walkDur; e += FilmStep)
            {
                float u = Mathf.Clamp01(e / walkDur);
                if (sita != null)
                {
                    sita.position = Vector3.Lerp(startPos, stepOutTarget, Mathf.SmoothStep(0f, 1f, u));
                    FaceHorizontal(sita, dirToSage);

                    if (!shattered && Vector3.Distance(sita.position, sitaOrigin) >= rekhaRadius - 0.05f)
                    {
                        shattered = true;
                        DivineCombatVfxRuntime.Instance.SpawnInfernoBurst(
                            sita.position,
                            3.2f,
                            new Color(1.0f, 0.35f, 0.12f, 1f));
                        if (rekhaLine != null)
                        {
                            rekhaLine.startColor = new Color(1.0f, 0.22f, 0.08f, 0.9f);
                            rekhaLine.endColor = new Color(1.0f, 0.15f, 0.05f, 0.2f);
                        }
                    }
                }

                if (shattered && rekhaObj != null)
                {
                    rekhaObj.transform.localScale = Vector3.Lerp(rekhaObj.transform.localScale, Vector3.one * 1.25f, Time.unscaledDeltaTime * 5f);
                }

                FrameCamera((sita != null ? sita.position : sitaOrigin) + Vector3.up * 0.75f, new Vector3(3.1f, 1.35f, -1.8f));
                yield return null;
            }

            SetAnimFloat(sitaAnim, "MoveSpeed", 0f);
            if (rekhaObj != null) Destroy(rekhaObj);
        }

        private IEnumerator RavanaRevealTransformationSequence(Vector3 sagePos)
        {
            caption.text = "RAVANA REVEALED!\nThe ascetic's disguise shatters in dark lightning—standing before Sita is Ravana, King of Lanka!";

            Vector3 burstOrigin = sagePos + Vector3.up * 1.35f;
            Quaternion sageRot = ravanaSage != null ? ravanaSage.rotation : Quaternion.LookRotation(sita.position - sagePos);

            DivineCombatVfxRuntime.Instance.SpawnMandalaPulse(
                sagePos,
                new Color(0.95f, 0.18f, 0.72f, 1f),
                maxScale: 4.5f,
                duration: 0.80f);
            DivineCombatVfxRuntime.Instance.SpawnLightningBeamStrike(
                sagePos + Vector3.up * 16f,
                burstOrigin,
                new Color(0.95f, 0.20f, 0.78f, 1f),
                new Color(1.0f, 0.45f, 0.12f, 1f),
                beamWidth: 0.42f,
                duration: 0.62f,
                withSkyBolt: true,
                heavyExplosion: true);
            DivineCombatVfxRuntime.Instance.SpawnInfernoBurst(
                sagePos,
                4.2f,
                new Color(0.95f, 0.22f, 0.14f, 1f));

            // Brief flash build-up before swapping Sage -> Ravana_Boss
            for (float e = 0f; e < 0.24f; e += FilmStep)
            {
                FrameCamera(burstOrigin, new Vector3(3.6f, 1.5f, -3.4f));
                yield return null;
            }

            if (ravanaSage != null) ravanaSage.gameObject.SetActive(false);

            ravana.SetPositionAndRotation(sagePos, sageRot);
            FaceHorizontal(ravana, sita.position - ravana.position);
            ravana.gameObject.SetActive(true);

            Animator ravanaAnim = ravana.GetComponent<Animator>();
            SetAnimBool(ravanaAnim, "IsTenHeads", true);
            TriggerAnim(ravanaAnim, "AttackMagic");

            Animator sitaAnim = sita != null ? sita.GetComponent<Animator>() : null;
            TriggerAnim(sitaAnim, "Hit");

            Vector3 sitaBefore = sita.position;
            Vector3 recoilBack = (sita.position - ravana.position);
            recoilBack.y = 0f;
            recoilBack = recoilBack.sqrMagnitude > 0.001f ? recoilBack.normalized : Vector3.back;
            Vector3 sitaAfter = sitaBefore + recoilBack * 0.65f;

            for (float e = 0f; e < 2.2f; e += FilmStep)
            {
                float u = Mathf.Clamp01(e / 0.55f);
                if (sita != null) sita.position = Vector3.Lerp(sitaBefore, sitaAfter, u);
                Vector3 focus = Vector3.Lerp(ravana.position + Vector3.up * 1.55f, sita.position + Vector3.up * 1.25f, 0.28f);
                FrameCamera(focus, new Vector3(4.2f, 1.75f, -4.4f));
                yield return null;
            }
        }

        private void FrameCamera(Vector3 focus, Vector3 offset)
        {
            if (cam == null) return;
            cam.transform.position = focus + offset;
            cam.transform.LookAt(focus);
        }

        private static void FaceHorizontal(Transform actor, Vector3 dir)
        {
            if (actor == null) return;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.0001f)
            {
                actor.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
            }
        }

        private static void SetAnimFloat(Animator anim, string param, float val)
        {
            if (anim == null) return;
            foreach (var p in anim.parameters)
            {
                if (p.name == param && p.type == AnimatorControllerParameterType.Float)
                {
                    anim.SetFloat(param, val);
                    return;
                }
            }
        }

        private static void SetAnimBool(Animator anim, string param, bool val)
        {
            if (anim == null) return;
            foreach (var p in anim.parameters)
            {
                if (p.name == param && p.type == AnimatorControllerParameterType.Bool)
                {
                    anim.SetBool(param, val);
                    return;
                }
            }
        }

        private static void SetAnimInt(Animator anim, string param, int val)
        {
            if (anim == null) return;
            foreach (var p in anim.parameters)
            {
                if (p.name == param && p.type == AnimatorControllerParameterType.Int)
                {
                    anim.SetInteger(param, val);
                    return;
                }
            }
        }

        private static void TriggerAnim(Animator anim, string param)
        {
            if (anim == null) return;
            foreach (var p in anim.parameters)
            {
                if (p.name == param && p.type == AnimatorControllerParameterType.Trigger)
                {
                    anim.SetTrigger(param);
                    return;
                }
            }
        }


        private void SuppressInteractions()
        {
            if (interactionController == null) return;
            if (!interactionSuppressed)
            {
                interactionWasEnabled = interactionController.enabled;
                interactionSuppressed = true;
            }
            interactionController.enabled = false;
        }

        private void RestoreInteractions()
        {
            if (interactionController == null || !interactionSuppressed) return;
            interactionController.enabled = interactionWasEnabled;
            interactionSuppressed = false;
        }

    }
}
