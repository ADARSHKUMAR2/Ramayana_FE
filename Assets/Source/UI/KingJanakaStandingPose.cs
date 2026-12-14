using UnityEngine;

namespace Source.UI
{
    /// <summary>
    /// Runtime safeguard ensuring NPC_KingJanaka uses an upright standing royal posture even
    /// if the scene has not yet been rebuilt with the dedicated Janaka_Controller asset.
    /// </summary>
    public class KingJanakaStandingPose : MonoBehaviour
    {
        private Transform _hips;
        private Transform _leftUpperLeg;
        private Transform _leftLowerLeg;
        private Transform _leftFoot;
        private Transform _rightUpperLeg;
        private Transform _rightLowerLeg;
        private Transform _rightFoot;
        private Transform _leftUpperArm;
        private Transform _leftLowerArm;
        private Transform _rightUpperArm;
        private Transform _rightLowerArm;
        private float _standingHipsY = 0.9696f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureStandingJanakaIfSeatedController()
        {
            GameObject janaka = GameObject.Find("NPC_KingJanaka");
            if (janaka == null) return;

            Animator anim = janaka.GetComponent<Animator>();
            if (anim != null && anim.runtimeAnimatorController != null &&
                anim.runtimeAnimatorController.name == "Janaka_Controller")
            {
                return;
            }

            if (janaka.GetComponent<KingJanakaStandingPose>() == null)
            {
                janaka.AddComponent<KingJanakaStandingPose>();
            }
        }

        private void Awake()
        {
            _hips = transform.Find("Hips");
            if (_hips == null) return;

            _standingHipsY = Mathf.Max(_hips.localPosition.y, 0.9696f);
            _leftUpperLeg = _hips.Find("LeftUpperLeg");
            _leftLowerLeg = _leftUpperLeg != null ? _leftUpperLeg.Find("LeftLowerLeg") : null;
            _leftFoot = _leftLowerLeg != null ? _leftLowerLeg.Find("LeftFoot") : null;
            _rightUpperLeg = _hips.Find("RightUpperLeg");
            _rightLowerLeg = _rightUpperLeg != null ? _rightUpperLeg.Find("RightLowerLeg") : null;
            _rightFoot = _rightLowerLeg != null ? _rightLowerLeg.Find("RightFoot") : null;

            Transform upperChest = transform.Find("Hips/Spine/Chest/UpperChest");
            if (upperChest != null)
            {
                _leftUpperArm = upperChest.Find("LeftShoulder/LeftUpperArm");
                _leftLowerArm = _leftUpperArm != null ? _leftUpperArm.Find("LeftLowerArm") : null;
                _rightUpperArm = upperChest.Find("RightShoulder/RightUpperArm");
                _rightLowerArm = _rightUpperArm != null ? _rightUpperArm.Find("RightLowerArm") : null;
            }
        }

        private void LateUpdate()
        {
            if (_hips == null) return;

            float br = Mathf.Sin(Time.time * 2.2f);
            _hips.localPosition = new Vector3(0f, _standingHipsY + 0.004f * br, 0f);
            _hips.localRotation = Quaternion.Euler(1f, 0f, 0f);

            if (_leftUpperLeg != null) _leftUpperLeg.localRotation = Quaternion.Euler(-1.5f, 2.5f, -1.5f);
            if (_leftLowerLeg != null) _leftLowerLeg.localRotation = Quaternion.Euler(3f, 0f, 0f);
            if (_leftFoot != null) _leftFoot.localRotation = Quaternion.Euler(-1.5f, 0f, 0f);

            if (_rightUpperLeg != null) _rightUpperLeg.localRotation = Quaternion.Euler(-1.5f, -2.5f, 1.5f);
            if (_rightLowerLeg != null) _rightLowerLeg.localRotation = Quaternion.Euler(3f, 0f, 0f);
            if (_rightFoot != null) _rightFoot.localRotation = Quaternion.Euler(-1.5f, 0f, 0f);

            if (_leftUpperArm != null) _leftUpperArm.localRotation = Quaternion.Euler(-8f, 10f, 62f + 1.2f * br);
            if (_leftLowerArm != null) _leftLowerArm.localRotation = Quaternion.Euler(0f, 32f, 6f);
            if (_rightUpperArm != null) _rightUpperArm.localRotation = Quaternion.Euler(-8f, -10f, -62f - 1.2f * br);
            if (_rightLowerArm != null) _rightLowerArm.localRotation = Quaternion.Euler(0f, -32f, -6f);
        }
    }
}
