using System;
using System.Collections;
using UnityEngine;
using Source.Combat;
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
        private static readonly int IsNamasteHash = Animator.StringToHash("IsNamaste");
        private static readonly int PoseStateHash = Animator.StringToHash("PoseState");

        [SerializeField] private Transform _ramaTransform;
        [SerializeField] private Transform _sitaTransform;
        [SerializeField] private Transform _lakshmanaTransform;
        [SerializeField] private float _cutsceneDuration = 4.5f;

        private bool _isPlaying;

        public void PlayWeddingCutscene(Action onCompleted)
        {
            if (_isPlaying) return;
            StartCoroutine(WeddingRoutine(onCompleted));
        }

        private IEnumerator WeddingRoutine(Action onCompleted)
        {
            _isPlaying = true;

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

            PlayerController pc = _ramaTransform != null ? _ramaTransform.GetComponent<PlayerController>() : null;
            PlayerCombat combat = _ramaTransform != null ? _ramaTransform.GetComponent<PlayerCombat>() : null;
            RamaAnimationDriver driver = _ramaTransform != null ? _ramaTransform.GetComponent<RamaAnimationDriver>() : null;
            CharacterController ramaCc = _ramaTransform != null ? _ramaTransform.GetComponent<CharacterController>() : null;
            CharacterController sitaCc = _sitaTransform != null ? _sitaTransform.GetComponent<CharacterController>() : null;
            CameraController camCtrl = FindAnyObjectByType<CameraController>();

            if (pc != null) pc.enabled = false;
            if (combat != null) combat.enabled = false;
            if (driver != null) driver.enabled = false;
            if (ramaCc != null) ramaCc.enabled = false;
            if (sitaCc != null) sitaCc.enabled = false;
            if (camCtrl != null) camCtrl.enabled = false;

            Animator ramaAnim = _ramaTransform != null ? _ramaTransform.GetComponent<Animator>() : null;
            Animator sitaAnim = _sitaTransform != null ? _sitaTransform.GetComponent<Animator>() : null;
            Transform ramaBowTr = _ramaTransform != null ? _ramaTransform.Find("Hips/Spine/Chest/UpperChest/LeftShoulder/LeftUpperArm/LeftLowerArm/LeftHand/BowHandSocket/Kodanda_Bow") : null;
            if (ramaBowTr != null) ramaBowTr.gameObject.SetActive(false);

            if (_ramaTransform != null && _sitaTransform != null)
            {
                Vector3 mandapCenter = new Vector3(0f, _sitaTransform.position.y, _sitaTransform.position.z - 1.1f);
                _ramaTransform.position = mandapCenter + new Vector3(0f, 0f, -0.75f);
                _ramaTransform.rotation = Quaternion.Euler(0f, 0f, 0f);
                _sitaTransform.position = mandapCenter + new Vector3(0f, 0f, 0.75f);
                _sitaTransform.rotation = Quaternion.Euler(0f, 180f, 0f);
            }

            if (ramaAnim != null)
            {
                ramaAnim.SetFloat(MoveSpeedHash, 0f);
                ramaAnim.SetBool(IsNamasteHash, true);
            }
            if (sitaAnim != null)
            {
                sitaAnim.SetFloat(MoveSpeedHash, 0f);
                sitaAnim.SetInteger(PoseStateHash, 1);
            }

            Transform camTr = Camera.main != null ? Camera.main.transform : null;
            Vector3 lookPos = _sitaTransform != null
                ? _sitaTransform.position + new Vector3(0f, 1.35f, -0.75f)
                : new Vector3(0f, 1.8f, 10f);

            float elapsed = 0f;
            while (elapsed < _cutsceneDuration)
            {
                elapsed += Time.deltaTime;
                float u = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, _cutsceneDuration));
                float angle = Mathf.Lerp(-35f, 35f, Mathf.SmoothStep(0f, 1f, u)) * Mathf.Deg2Rad;
                if (camTr != null)
                {
                    camTr.position = lookPos + new Vector3(Mathf.Sin(angle) * 4.4f, 1.15f, -Mathf.Cos(angle) * 4.4f);
                    camTr.LookAt(lookPos);
                }
                yield return null;
            }

            if (ramaAnim != null) ramaAnim.SetBool(IsNamasteHash, false);
            if (sitaAnim != null) sitaAnim.SetInteger(PoseStateHash, 0);
            if (ramaBowTr != null) ramaBowTr.gameObject.SetActive(true);

            _isPlaying = false;
            onCompleted?.Invoke();
        }
    }
}
