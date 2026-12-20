using UnityEngine;
using Source.Combat;

namespace Source.Enemies
{
    public enum RakshasaCombatPose
    {
        None = 0,
        Windup = 1,
        SlashFollowThrough = 2,
        LeapApex = 3,
        InfernoSlam = 4,
        CastBolt = 5
    }

    /// <summary>
    /// Procedural fight choreography and demonic combat visuals for evil characters:
    /// crimson ground warning mandala, glowing Trishul tip light, windup/cleave spine
    /// animation exaggeration, and physical stagger jolt when struck.
    /// </summary>
    public class RakshasaCombatSpectacle : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private Health _health;
        private Transform _spineBone;
        private Transform _chestBone;
        private Transform _weaponArmBone;
        private Transform _weaponSocket;

        private GameObject _demonMandalaObj;
        private Renderer _demonMandalaRenderer;
        private Light _weaponGlowLight;

        private RakshasaCombatPose _currentPose = RakshasaCombatPose.None;
        private float _poseTimer;
        private float _poseDuration;
        private float _hitStaggerWeight;
        private float _mandalaAlpha;
        private float _mandalaAngle;

        private void Awake()
        {
            _health = GetComponent<Health>();
            ResolveBones();
            BuildDemonAuraRig();
        }

        private void OnEnable()
        {
            Health.OnDamageReceived += HandleDamageReceived;
            Health.OnDefeated += HandleDefeated;
        }

        private void OnDisable()
        {
            Health.OnDamageReceived -= HandleDamageReceived;
            Health.OnDefeated -= HandleDefeated;
        }

        private void Update()
        {
            bool defeated = _health != null && _health.IsDefeated;
            if (defeated)
            {
                if (_demonMandalaObj != null && _demonMandalaObj.activeSelf) _demonMandalaObj.SetActive(false);
                if (_weaponGlowLight != null) _weaponGlowLight.intensity = 0f;
                return;
            }

            if (_poseTimer > 0f)
            {
                _poseTimer = Mathf.Max(0f, _poseTimer - Time.deltaTime);
                if (_poseTimer <= 0f) _currentPose = RakshasaCombatPose.None;
            }

            if (_hitStaggerWeight > 0f)
            {
                _hitStaggerWeight = Mathf.Max(0f, _hitStaggerWeight - Time.deltaTime * 5.2f);
            }

            UpdateDemonMandala();
            UpdateWeaponGlow();
        }

        private void LateUpdate()
        {
            if (_health != null && _health.IsDefeated) return;

            if (_currentPose != RakshasaCombatPose.None && _poseDuration > 0.01f && _chestBone != null)
            {
                float progress = 1f - Mathf.Clamp01(_poseTimer / _poseDuration);
                float envelope = Mathf.Sin(progress * Mathf.PI);

                switch (_currentPose)
                {
                    case RakshasaCombatPose.Windup:
                        _chestBone.Rotate(transform.right, -22f * envelope, Space.World);
                        _chestBone.Rotate(Vector3.up, 26f * envelope, Space.World);
                        if (_weaponArmBone != null) _weaponArmBone.Rotate(transform.right, -38f * envelope, Space.World);
                        break;

                    case RakshasaCombatPose.SlashFollowThrough:
                        _chestBone.Rotate(transform.right, 28f * envelope, Space.World);
                        _chestBone.Rotate(Vector3.up, -42f * envelope, Space.World);
                        if (_weaponArmBone != null) _weaponArmBone.Rotate(transform.right, 48f * envelope, Space.World);
                        break;

                    case RakshasaCombatPose.LeapApex:
                        _chestBone.Rotate(transform.right, -18f * envelope, Space.World);
                        if (_weaponArmBone != null) _weaponArmBone.Rotate(transform.right, -52f * envelope, Space.World);
                        break;

                    case RakshasaCombatPose.InfernoSlam:
                        _chestBone.Rotate(transform.right, 34f * envelope, Space.World);
                        if (_weaponArmBone != null) _weaponArmBone.Rotate(transform.right, 44f * envelope, Space.World);
                        break;

                    case RakshasaCombatPose.CastBolt:
                        _chestBone.Rotate(transform.right, 16f * envelope, Space.World);
                        if (_weaponArmBone != null) _weaponArmBone.Rotate(transform.right, -28f * envelope, Space.World);
                        break;
                }
            }

            if (_hitStaggerWeight > 0.001f && _spineBone != null)
            {
                float stagger = Mathf.Sin(_hitStaggerWeight * Mathf.PI) * 28f;
                _spineBone.Rotate(transform.right, -stagger, Space.World);
            }
        }

        public void PlayPose(RakshasaCombatPose pose, float duration)
        {
            _currentPose = pose;
            _poseDuration = Mathf.Max(0.05f, duration);
            _poseTimer = _poseDuration;
        }

        private void HandleDamageReceived(Health targetHealth, float damage)
        {
            if (_health != null && targetHealth == _health)
            {
                _hitStaggerWeight = 1f;
            }
        }

        private void HandleDefeated(Health targetHealth)
        {
            if (_health != null && targetHealth == _health)
            {
                _currentPose = RakshasaCombatPose.None;
                _poseTimer = 0f;
            }
        }

        private void ResolveBones()
        {
            Transform[] all = GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
            {
                string n = all[i].name;
                if (n == "Spine" && _spineBone == null) _spineBone = all[i];
                else if ((n == "UpperChest" || n == "Chest") && _chestBone == null) _chestBone = all[i];
                else if ((n == "RightUpperArm" || n == "RightArm") && _weaponArmBone == null) _weaponArmBone = all[i];
                else if (n == "WeaponHandSocket" && _weaponSocket == null) _weaponSocket = all[i];
            }
        }

        private void BuildDemonAuraRig()
        {
            Color demonRed = new Color(1.0f, 0.24f, 0.08f, 0f);
            _demonMandalaObj = DivineCombatVfxRuntime.Instance.CreateMandalaRingObject(
                "RakshasaDemonMandala", transform, new Vector3(0f, 0.07f, 0f), demonRed, 2.7f);
            _demonMandalaRenderer = _demonMandalaObj.GetComponent<Renderer>();
            Texture2D mandalaTexture = Resources.Load<Texture2D>("VFX/Effekseer/Textures/RakshasaDemonMandala");
            if (mandalaTexture != null && _demonMandalaRenderer != null)
            {
                Material material = _demonMandalaRenderer.sharedMaterial;
                if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", mandalaTexture);
                if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", mandalaTexture);
            }

            Transform lightHost = _weaponSocket != null ? _weaponSocket : transform;
            GameObject lightGo = new GameObject("DemonTrishulLight");
            lightGo.transform.SetParent(lightHost, false);
            lightGo.transform.localPosition = _weaponSocket != null ? Vector3.zero : new Vector3(0.45f, 1.45f, 0.5f);
            _weaponGlowLight = lightGo.AddComponent<Light>();
            _weaponGlowLight.type = LightType.Point;
            _weaponGlowLight.color = new Color(1.0f, 0.30f, 0.08f, 1f);
            _weaponGlowLight.range = 5.5f;
            _weaponGlowLight.intensity = 0f;
            _weaponGlowLight.shadows = LightShadows.None;
        }

        private void UpdateDemonMandala()
        {
            if (_demonMandalaObj == null) return;

            bool showTelegraph = _currentPose == RakshasaCombatPose.Windup
                || _currentPose == RakshasaCombatPose.LeapApex
                || _currentPose == RakshasaCombatPose.CastBolt
                || _currentPose == RakshasaCombatPose.InfernoSlam;

            float targetAlpha = showTelegraph ? 0.88f : 0f;
            _mandalaAlpha = Mathf.MoveTowards(_mandalaAlpha, targetAlpha, Time.deltaTime * (showTelegraph ? 7.5f : 3.5f));
            _demonMandalaObj.SetActive(_mandalaAlpha > 0.01f);
            if (!_demonMandalaObj.activeSelf) return;

            float scale = _currentPose == RakshasaCombatPose.LeapApex || _currentPose == RakshasaCombatPose.InfernoSlam ? 3.85f : 2.75f;
            _mandalaAngle -= Time.deltaTime * 150f;
            _demonMandalaObj.transform.localScale = new Vector3(scale, scale, scale);
            _demonMandalaObj.transform.localRotation = Quaternion.Euler(90f, _mandalaAngle, 0f);

            if (_demonMandalaRenderer != null && _demonMandalaRenderer.sharedMaterial != null)
            {
                Color c = new Color(1.0f, 1.0f, 1.0f, _mandalaAlpha);
                _demonMandalaRenderer.sharedMaterial.color = c;
                if (_demonMandalaRenderer.sharedMaterial.HasProperty(BaseColorId))
                {
                    _demonMandalaRenderer.sharedMaterial.SetColor(BaseColorId, c);
                }
            }
        }

        private void UpdateWeaponGlow()
        {
            if (_weaponGlowLight == null) return;
            float pulse = 1f + Mathf.Sin(Time.time * 18f) * 0.25f;
            float target = _currentPose == RakshasaCombatPose.LeapApex || _currentPose == RakshasaCombatPose.InfernoSlam
                ? 8.5f * pulse
                : (_currentPose != RakshasaCombatPose.None ? 5.8f * pulse : 0f);
            _weaponGlowLight.intensity = Mathf.Lerp(_weaponGlowLight.intensity, target, Time.deltaTime * 16f);
        }
    }
}
