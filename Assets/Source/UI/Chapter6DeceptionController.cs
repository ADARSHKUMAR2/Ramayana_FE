using System.Collections;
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
        public Transform rama, sita, lakshmana, deer, ravana, jatayu;
        public Transform pushpakVimana;
        public Transform[] route;
        public Transform[] legs;
        public Health deerHealth;
        public CanvasGroup captionPanel;
        public TMP_Text caption;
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
            if (IsPlaying) EndFilm();
            else RestoreInteractions();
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
        private void BeginFilm()
        {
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
                elapsed += Time.unscaledDeltaTime;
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
            EndFilm();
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
                elapsed += Time.unscaledDeltaTime;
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
            yield return Shot(lakshmana, "A CRY IN THE FOREST\nAlarmed by the cry, Sita urges Lakshmana to find Rama. He reluctantly leaves the hermitage.", new Vector3(3, 2, -4));
            lakshmana.gameObject.SetActive(false);
            ravana.position = sita.position + Vector3.forward * 2.5f;
            ravana.LookAt(sita.position); ravana.gameObject.SetActive(true);
            yield return Shot(sita, "THE ABDUCTION\nRavana approaches in an ascetic's disguise, then reveals himself. Sita refuses him. He carries her away toward the south.", new Vector3(5, 2, -5));
            yield return Flight();
            sita.gameObject.SetActive(false); ravana.gameObject.SetActive(false);
            yield return Shot(jatayu, "JATAYU'S STAND\nThe aged king of birds intercepts Ravana and fights to protect Sita. Wounded, he falls beside the forest trail.", new Vector3(4, 2, -4));
            EndFilm();
            quest.CompleteObjective(QuestObjectiveId.WitnessSitaAbduction);
            lakshmana.position = rama.position + rama.right * 2;
            lakshmana.gameObject.SetActive(true);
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
