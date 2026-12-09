using System;
using System.Collections;
using UnityEngine;
using Source.Combat;
using Source.Interaction;
using Source.Player;

namespace Source.UI
{
    /// <summary>
    /// Plays the Chapter 1 finale cutscene when leaving Ayodhya:
    /// Lord Rama, Goddess Sita, and Lord Lakshmana join hands (Namaste) before King Dasharatha's throne,
    /// then turn and walk out through the Ayodhya Palace Grand Gate.
    /// </summary>
    public class AyodhyaDepartureCutsceneController : MonoBehaviour
    {
        private static readonly int MoveSpeedHash = Animator.StringToHash("MoveSpeed");
        private static readonly int IsAimingHash = Animator.StringToHash("IsAiming");
        private static readonly int IsNamasteHash = Animator.StringToHash("IsNamaste");
        private static readonly int PoseStateHash = Animator.StringToHash("PoseState");

        [Header("Characters")]
        [SerializeField] private Transform _ramaTransform;
        [SerializeField] private Transform _sitaTransform;
        [SerializeField] private Transform _lakshmanaTransform;
        [SerializeField] private Transform _kingDasharathaTransform;
        [SerializeField] private PalaceGateController _palaceGateController;

        [Header("Timing & Speed")]
        [SerializeField] private float _namasteDuration = 2.8f;
        [SerializeField] private float _turnDuration = 0.65f;
        [SerializeField] private float _hallWalkDuration = 2.8f;
        [SerializeField] private float _gateExitWalkDuration = 3.2f;
        [SerializeField] private float _walkSpeed = 2.5f;

        private bool _isPlaying;

        private void Awake()
        {
            ResolveReferences();

            // Keep Sita and Lakshmana hidden until the departure cutscene begins if they are cutscene-only actors
            if (_sitaTransform != null && _sitaTransform.gameObject.activeSelf)
            {
                _sitaTransform.gameObject.SetActive(false);
            }

            if (_lakshmanaTransform != null && _lakshmanaTransform.gameObject.activeSelf)
            {
                _lakshmanaTransform.gameObject.SetActive(false);
            }
        }

        private void ResolveReferences()
        {
            if (_ramaTransform == null)
            {
                GameObject player = GameObject.FindWithTag("Player");
                if (player != null) _ramaTransform = player.transform;
            }

            if (_kingDasharathaTransform == null)
            {
                GameObject king = GameObject.Find("NPC_KingDasharatha");
                if (king != null) _kingDasharathaTransform = king.transform;
            }

            if (_palaceGateController == null)
            {
                _palaceGateController = FindAnyObjectByType<PalaceGateController>();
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

            // Lock player controls and camera
            PlayerController pc = _ramaTransform != null ? _ramaTransform.GetComponent<PlayerController>() : null;
            PlayerCombat combat = _ramaTransform != null ? _ramaTransform.GetComponent<PlayerCombat>() : null;
            RamaAnimationDriver ramaDriver = _ramaTransform != null ? _ramaTransform.GetComponent<RamaAnimationDriver>() : null;
            CharacterController ramaCc = _ramaTransform != null ? _ramaTransform.GetComponent<CharacterController>() : null;

            if (pc != null) pc.enabled = false;
            if (combat != null) combat.enabled = false;
            if (ramaDriver != null) ramaDriver.enabled = false;
            if (ramaCc != null) ramaCc.enabled = false;

            CameraController camCtrl = FindAnyObjectByType<CameraController>();
            if (camCtrl != null) camCtrl.enabled = false;

            Transform camTr = Camera.main != null ? Camera.main.transform : null;

            // Activate Sita and Lakshmana for the cutscene
            if (_sitaTransform != null) _sitaTransform.gameObject.SetActive(true);
            if (_lakshmanaTransform != null) _lakshmanaTransform.gameObject.SetActive(true);

            CharacterController sitaCc = _sitaTransform != null ? _sitaTransform.GetComponent<CharacterController>() : null;
            CharacterController lakshCc = _lakshmanaTransform != null ? _lakshmanaTransform.GetComponent<CharacterController>() : null;
            if (sitaCc != null) sitaCc.enabled = false;
            if (lakshCc != null) lakshCc.enabled = false;

            Animator ramaAnim = _ramaTransform != null ? _ramaTransform.GetComponent<Animator>() : null;
            Animator sitaAnim = _sitaTransform != null ? _sitaTransform.GetComponent<Animator>() : null;
            Animator lakshAnim = _lakshmanaTransform != null ? _lakshmanaTransform.GetComponent<Animator>() : null;

            GameObject ramaBow = FindChildRecursive(_ramaTransform, "Kodanda_Bow");
            GameObject lakshBow = FindChildRecursive(_lakshmanaTransform, "Lakshmana_Bow");
            GameObject ramaNocked = FindChildRecursive(_ramaTransform, "NockedArrowVisual");
            if (ramaNocked != null) ramaNocked.SetActive(false);

            // 1. Place Rama, Sita, and Lakshmana side-by-side in front of King Dasharatha's throne facing +Z
            float hallFloorY = SampleFloorY(0f, 18.4f, 1.20f);
            Quaternion faceThrone = Quaternion.Euler(0f, 0f, 0f);

            SetActorPose(_ramaTransform, new Vector3(0f, hallFloorY, 18.4f), faceThrone);
            SetActorPose(_sitaTransform, new Vector3(-1.05f, hallFloorY, 18.0f), faceThrone);
            SetActorPose(_lakshmanaTransform, new Vector3(1.05f, hallFloorY, 18.0f), faceThrone);

            // Hide hand-held bows briefly so joined hands (Anjali Mudra) are clean
            if (ramaBow != null) ramaBow.SetActive(false);
            if (lakshBow != null) lakshBow.SetActive(false);

            if (ramaAnim != null)
            {
                ramaAnim.SetFloat(MoveSpeedHash, 0f);
                ramaAnim.SetBool(IsAimingHash, false);
                ramaAnim.SetBool(IsNamasteHash, true);
            }

            if (sitaAnim != null)
            {
                sitaAnim.SetFloat(MoveSpeedHash, 0f);
                sitaAnim.SetInteger(PoseStateHash, 1);
            }

            if (lakshAnim != null)
            {
                lakshAnim.SetFloat(MoveSpeedHash, 0f);
                lakshAnim.SetBool(IsAimingHash, false);
                lakshAnim.SetBool(IsNamasteHash, true);
            }

            // Camera Shot 1: Royal Throne Room farewell framing King Dasharatha and the three joining hands
            Vector3 camStart1 = new Vector3(2.85f, hallFloorY + 2.35f, 21.8f);
            Vector3 camEnd1 = new Vector3(-2.35f, hallFloorY + 2.15f, 21.4f);
            Vector3 lookTarget1 = new Vector3(0f, hallFloorY + 1.25f, 18.2f);

            float t = 0f;
            while (t < _namasteDuration)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / Mathf.Max(0.01f, _namasteDuration));
                if (camTr != null)
                {
                    camTr.position = Vector3.Lerp(camStart1, camEnd1, Mathf.SmoothStep(0f, 1f, u));
                    camTr.LookAt(lookTarget1);
                }
                yield return null;
            }

            // 2. Lower hands, re-equip bows, and turn smoothly toward the palace exit (-Z)
            if (ramaAnim != null) ramaAnim.SetBool(IsNamasteHash, false);
            if (sitaAnim != null) sitaAnim.SetInteger(PoseStateHash, 0);
            if (lakshAnim != null) lakshAnim.SetBool(IsNamasteHash, false);

            if (ramaBow != null) ramaBow.SetActive(true);
            if (lakshBow != null) lakshBow.SetActive(true);

            yield return new WaitForSeconds(0.32f);

            Quaternion faceExit = Quaternion.Euler(0f, 180f, 0f);
            t = 0f;
            while (t < _turnDuration)
            {
                t += Time.deltaTime;
                float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / Mathf.Max(0.01f, _turnDuration)));
                RotateActor(_ramaTransform, faceThrone, faceExit, u);
                RotateActor(_sitaTransform, faceThrone, faceExit, u);
                RotateActor(_lakshmanaTransform, faceThrone, faceExit, u);
                yield return null;
            }

            // Open the Grand Ayodhya Palace Gate as they begin walking out
            if (_palaceGateController != null)
            {
                _palaceGateController.OpenGate();
            }

            if (ramaAnim != null) ramaAnim.SetFloat(MoveSpeedHash, 0.5f);
            if (sitaAnim != null) sitaAnim.SetFloat(MoveSpeedHash, 0.5f);
            if (lakshAnim != null) lakshAnim.SetFloat(MoveSpeedHash, 0.5f);

            // 3. Walk Shot A: Walking together down the Throne Hall toward the Courtyard
            t = 0f;
            while (t < _hallWalkDuration)
            {
                float dt = Time.deltaTime;
                t += dt;
                MoveActorForwardZ(_ramaTransform, -_walkSpeed * dt);
                MoveActorForwardZ(_sitaTransform, -_walkSpeed * dt);
                MoveActorForwardZ(_lakshmanaTransform, -_walkSpeed * dt);

                if (camTr != null && _ramaTransform != null)
                {
                    Vector3 desiredCam = new Vector3(-2.4f, _ramaTransform.position.y + 1.85f, _ramaTransform.position.z - 5.2f);
                    camTr.position = Vector3.Lerp(camTr.position, desiredCam, dt * 4f);
                    camTr.LookAt(_ramaTransform.position + Vector3.up * 1.15f);
                }
                yield return null;
            }

            // 4. Walk Shot B: Stepping out through the open Ayodhya Grand Gate
            float gateStartY = SampleFloorY(0f, -18.0f, 1.20f);
            SetActorPose(_ramaTransform, new Vector3(0f, gateStartY, -18.0f), faceExit);
            SetActorPose(_sitaTransform, new Vector3(-1.05f, gateStartY, -17.6f), faceExit);
            SetActorPose(_lakshmanaTransform, new Vector3(1.05f, gateStartY, -17.6f), faceExit);

            Vector3 gateCamStart = new Vector3(2.6f, 2.9f, -29.2f);
            Vector3 gateCamEnd = new Vector3(1.6f, 2.7f, -31.0f);

            t = 0f;
            while (t < _gateExitWalkDuration)
            {
                float dt = Time.deltaTime;
                t += dt;
                float u = Mathf.Clamp01(t / Mathf.Max(0.01f, _gateExitWalkDuration));

                MoveActorForwardZ(_ramaTransform, -_walkSpeed * dt);
                MoveActorForwardZ(_sitaTransform, -_walkSpeed * dt);
                MoveActorForwardZ(_lakshmanaTransform, -_walkSpeed * dt);

                if (camTr != null && _ramaTransform != null)
                {
                    camTr.position = Vector3.Lerp(gateCamStart, gateCamEnd, u);
                    camTr.LookAt(_ramaTransform.position + Vector3.up * 1.15f);
                }
                yield return null;
            }

            if (ramaAnim != null) ramaAnim.SetFloat(MoveSpeedHash, 0f);
            if (sitaAnim != null) sitaAnim.SetFloat(MoveSpeedHash, 0f);
            if (lakshAnim != null) lakshAnim.SetFloat(MoveSpeedHash, 0f);

            _isPlaying = false;
            onCompleted?.Invoke();
        }

        private static void SetActorPose(Transform actor, Vector3 pos, Quaternion rot)
        {
            if (actor == null) return;
            actor.position = pos;
            actor.rotation = rot;
        }

        private static void RotateActor(Transform actor, Quaternion from, Quaternion to, float t)
        {
            if (actor == null) return;
            actor.rotation = Quaternion.Slerp(from, to, t);
        }

        private static void MoveActorForwardZ(Transform actor, float deltaZ)
        {
            if (actor == null) return;
            Vector3 pos = actor.position;
            pos.z += deltaZ;
            pos.y = SampleFloorY(pos.x, pos.z, pos.y);
            actor.position = pos;
        }

        private static float SampleFloorY(float x, float z, float fallbackY)
        {
            if (Physics.Raycast(new Vector3(x, fallbackY + 2.5f, z), Vector3.down, out RaycastHit hit, 8f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                return hit.point.y;
            }

            return fallbackY;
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
