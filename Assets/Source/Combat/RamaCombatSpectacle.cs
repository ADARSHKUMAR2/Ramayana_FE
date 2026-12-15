using UnityEngine;
using Source.Player;

namespace Source.Combat
{
    /// <summary>
    /// Adds reference-grade combat visuals and procedural animation polish for Lord Rama:
    /// rotating glowing Mandala spell circle under foot/air while aiming or channeling,
    /// Kodanda bow charge light, recoil follow-through on release, and heroic airborne Astra pose.
    /// </summary>
    public class RamaCombatSpectacle : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private PlayerCombat _playerCombat;
        private Health _health;

        private Transform _spineBone;
        private Transform _upperChestBone;
        private Transform _rightArmBone;
        private Transform _leftArmBone;

        private GameObject _mandalaObj;
        private Renderer _mandalaRenderer;
        private Light _bowGlowLight;

        private float _mandalaAlpha;
        private float _mandalaAngle;
        private float _recoilWeight;
        private float _astraPoseTimer;
        private float _hitFlinchWeight;

        private void Awake()
        {
            _playerCombat = GetComponent<PlayerCombat>();
            _health = GetComponent<Health>();
            ResolveRigBones();
            BuildCombatAuraRig();
        }

        private void OnEnable()
        {
            PlayerCombat.OnArrowFired += HandleArrowFired;
            PlayerCombat.OnDivineAstraTriggered += HandleDivineAstraTriggered;
            Health.OnDamageReceived += HandleDamageReceived;
        }

        private void OnDisable()
        {
            PlayerCombat.OnArrowFired -= HandleArrowFired;
            PlayerCombat.OnDivineAstraTriggered -= HandleDivineAstraTriggered;
            Health.OnDamageReceived -= HandleDamageReceived;
        }

        private void Update()
        {
            bool isDefeated = _health != null && _health.IsDefeated;
            bool isAiming = !isDefeated && _playerCombat != null && _playerCombat.IsAiming;
            bool isAstraActive = !isDefeated && _astraPoseTimer > 0f;

            if (_astraPoseTimer > 0f)
            {
                _astraPoseTimer = Mathf.Max(0f, _astraPoseTimer - Time.deltaTime);
            }
            if (_recoilWeight > 0f)
            {
                _recoilWeight = Mathf.Max(0f, _recoilWeight - Time.deltaTime * 5.2f);
            }
            if (_hitFlinchWeight > 0f)
            {
                _hitFlinchWeight = Mathf.Max(0f, _hitFlinchWeight - Time.deltaTime * 5.8f);
            }

            UpdateMandalaVisual(isAiming, isAstraActive);
            UpdateBowLight(isAiming, isAstraActive);
        }

        private void LateUpdate()
        {
            if (_health != null && _health.IsDefeated) return;

            if (_astraPoseTimer > 0f && _upperChestBone != null)
            {
                float u = Mathf.Clamp01(_astraPoseTimer / 0.50f);
                float liftCurve = Mathf.Sin(u * Mathf.PI);
                _upperChestBone.Rotate(transform.right, -16f * liftCurve, Space.World);
                if (_rightArmBone != null) _rightArmBone.Rotate(transform.right, -28f * liftCurve, Space.World);
                if (_leftArmBone != null) _leftArmBone.Rotate(transform.right, -24f * liftCurve, Space.World);
            }

            if (_recoilWeight > 0.001f && _spineBone != null)
            {
                float kick = Mathf.Sin(_recoilWeight * Mathf.PI) * 14f;
                _spineBone.Rotate(transform.right, -kick, Space.World);
                _spineBone.Rotate(Vector3.up, kick * 0.45f, Space.World);
            }

            if (_hitFlinchWeight > 0.001f && _spineBone != null)
            {
                float flinch = Mathf.Sin(_hitFlinchWeight * Mathf.PI) * 18f;
                _spineBone.Rotate(transform.right, -flinch, Space.World);
            }
        }

        public void TriggerAstraPoseVisuals(float duration = 0.52f)
        {
            _astraPoseTimer = Mathf.Max(_astraPoseTimer, duration);
            _recoilWeight = 1f;
            DivineCombatVfxRuntime.Instance.SpawnMandalaPulse(
                transform.position,
                new Color(0.38f, 0.90f, 1.0f, 1f),
                maxScale: 3.4f,
                duration: 0.58f);
        }

        private void HandleArrowFired()
        {
            _recoilWeight = 1f;
        }

        private void HandleDivineAstraTriggered(Vector3 origin, Vector3 target)
        {
            TriggerAstraPoseVisuals(0.55f);
        }

        private void HandleDamageReceived(Health targetHealth, float damage)
        {
            if (_health != null && targetHealth == _health)
            {
                _hitFlinchWeight = 1f;
            }
        }

        private void ResolveRigBones()
        {
            Transform[] all = GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
            {
                string n = all[i].name;
                if (n == "Spine" && _spineBone == null) _spineBone = all[i];
                else if ((n == "UpperChest" || n == "Chest") && _upperChestBone == null) _upperChestBone = all[i];
                else if ((n == "RightUpperArm" || n == "RightArm") && _rightArmBone == null) _rightArmBone = all[i];
                else if ((n == "LeftUpperArm" || n == "LeftArm") && _leftArmBone == null) _leftArmBone = all[i];
            }
        }

        private void BuildCombatAuraRig()
        {
            Color sigilColor = new Color(0.42f, 0.88f, 1.0f, 0f);
            _mandalaObj = DivineCombatVfxRuntime.Instance.CreateMandalaRingObject(
                "RamaAstralMandala", transform, new Vector3(0f, 0.08f, 0f), sigilColor, 2.35f);
            _mandalaRenderer = _mandalaObj.GetComponent<Renderer>();
            Texture2D mandalaTexture = Resources.Load<Texture2D>("VFX/Effekseer/Textures/RamaAstralMandala");
            if (mandalaTexture != null && _mandalaRenderer != null)
            {
                Material material = _mandalaRenderer.sharedMaterial;
                if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", mandalaTexture);
                if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", mandalaTexture);
            }

            GameObject lightGo = new GameObject("KodandaBowLight");
            lightGo.transform.SetParent(transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 1.45f, 0.55f);
            _bowGlowLight = lightGo.AddComponent<Light>();
            _bowGlowLight.type = LightType.Point;
            _bowGlowLight.color = new Color(0.45f, 0.90f, 1.0f, 1f);
            _bowGlowLight.range = 4.5f;
            _bowGlowLight.intensity = 0f;
            _bowGlowLight.shadows = LightShadows.None;
        }

        private void UpdateMandalaVisual(bool isAiming, bool isAstraActive)
        {
            if (_mandalaObj == null) return;

            float targetAlpha = isAstraActive ? 0.95f : (isAiming ? 0.58f : (_recoilWeight > 0.05f ? 0.48f : 0f));
            _mandalaAlpha = Mathf.MoveTowards(_mandalaAlpha, targetAlpha, Time.deltaTime * (targetAlpha > _mandalaAlpha ? 6.5f : 3.2f));
            _mandalaObj.SetActive(_mandalaAlpha > 0.01f);
            if (!_mandalaObj.activeSelf) return;

            float spinRate = isAstraActive ? 240f : 72f;
            _mandalaAngle += Time.deltaTime * spinRate;
            float scale = (isAstraActive ? 3.15f : 2.35f) + Mathf.Sin(Time.time * 4.5f) * 0.08f;
            _mandalaObj.transform.localScale = new Vector3(scale, scale, scale);
            _mandalaObj.transform.localRotation = Quaternion.Euler(90f, _mandalaAngle, 0f);

            if (_mandalaRenderer != null && _mandalaRenderer.sharedMaterial != null)
            {
                Color c = new Color(1.0f, 1.0f, 1.0f, _mandalaAlpha);
                _mandalaRenderer.sharedMaterial.color = c;
                if (_mandalaRenderer.sharedMaterial.HasProperty(BaseColorId))
                {
                    _mandalaRenderer.sharedMaterial.SetColor(BaseColorId, c);
                }
            }
        }

        private void UpdateBowLight(bool isAiming, bool isAstraActive)
        {
            if (_bowGlowLight == null) return;
            float target = isAstraActive ? 5.5f : (isAiming ? 2.2f : (_recoilWeight * 3.4f));
            _bowGlowLight.intensity = Mathf.Lerp(_bowGlowLight.intensity, target, Time.deltaTime * 12f);
            _bowGlowLight.color = isAstraActive
                ? new Color(0.45f, 0.92f, 1.0f, 1f)
                : new Color(1.0f, 0.82f, 0.32f, 1f);
        }
    }
}
