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
        private Texture2D _defaultMandalaTex;
        private Texture2D _suryaGroundMandalaTex;
        private GameObject _suryaPortalObj;
        private Renderer _suryaPortalRenderer;
        private Light _bowGlowLight;

        private float _mandalaAlpha;
        private float _mandalaAngle;
        private float _suryaDrawTimer;
        private float _suryaDrawDuration;
        private float _suryaPortalAngle;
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
            PlayerCombat.OnSpecialArrowCharging += HandleSpecialArrowCharging;
            PlayerCombat.OnSpecialArrowFired += HandleSpecialArrowFired;
            PlayerController.OnPlayerJumped += HandlePlayerJumped;
            PlayerController.OnPlayerLanded += HandlePlayerLanded;
            Health.OnDamageReceived += HandleDamageReceived;
        }

        private void OnDisable()
        {
            _suryaDrawTimer = _astraPoseTimer = _mandalaAlpha = _recoilWeight = 0f;
            if (_mandalaObj != null) _mandalaObj.SetActive(false);
            if (_suryaPortalObj != null) _suryaPortalObj.SetActive(false);
            if (_bowGlowLight != null) _bowGlowLight.intensity = 0f;
            PlayerCombat.OnArrowFired -= HandleArrowFired;
            PlayerCombat.OnDivineAstraTriggered -= HandleDivineAstraTriggered;
            PlayerCombat.OnSpecialArrowCharging -= HandleSpecialArrowCharging;
            PlayerCombat.OnSpecialArrowFired -= HandleSpecialArrowFired;
            PlayerController.OnPlayerJumped -= HandlePlayerJumped;
            PlayerController.OnPlayerLanded -= HandlePlayerLanded;
            Health.OnDamageReceived -= HandleDamageReceived;
        }

        private void Update()
        {
            bool isDefeated = _health != null && _health.IsDefeated;
            bool isAiming = !isDefeated && _playerCombat != null && _playerCombat.IsAiming;
            bool isAstraActive = !isDefeated && _astraPoseTimer > 0f;
            bool isSuryaDrawing = !isDefeated && _suryaDrawTimer > 0f;

            if (_astraPoseTimer > 0f)
            {
                _astraPoseTimer = Mathf.Max(0f, _astraPoseTimer - Time.deltaTime);
            }
            if (_suryaDrawTimer > 0f)
            {
                _suryaDrawTimer = Mathf.Max(0f, _suryaDrawTimer - Time.deltaTime);
            }
            if (_recoilWeight > 0f)
            {
                _recoilWeight = Mathf.Max(0f, _recoilWeight - Time.deltaTime * 5.2f);
            }
            if (_hitFlinchWeight > 0f)
            {
                _hitFlinchWeight = Mathf.Max(0f, _hitFlinchWeight - Time.deltaTime * 5.8f);
            }

            UpdateMandalaVisual(isAiming, isAstraActive, isSuryaDrawing);
            UpdateSuryaPortalVisual(isSuryaDrawing);
            UpdateBowLight(isAiming, isAstraActive, isSuryaDrawing);
        }

        private void LateUpdate()
        {
            if (_health != null && _health.IsDefeated) return;

            if (_playerCombat && (_playerCombat.Healing || _playerCombat.Praying) && !_playerCombat.IsAiming &&
                !_playerCombat.DrawingSky && !_playerCombat.IsExecutingAstra && !_playerCombat.IsDrawingSpecialArrow)
            {
                float breath = 1f + .12f * Mathf.Sin(Time.time * 6);
                if (_upperChestBone) _upperChestBone.Rotate(transform.right, (_playerCombat.Praying ? 19 : -8) * breath, Space.World);
                if (_rightArmBone) _rightArmBone.Rotate(transform.right, -41 * breath, Space.World);
                if (_leftArmBone) _leftArmBone.Rotate(transform.right, -32 * breath, Space.World);
            }

            if (_suryaDrawTimer > 0f && _suryaDrawDuration > 0.01f && _spineBone != null)
            {
                // Distinct deep heroic archery draw stance for Agastya's Surya Arrow
                float u = 1f - Mathf.Clamp01(_suryaDrawTimer / _suryaDrawDuration);
                float drawCurve = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u * 1.25f));
                _spineBone.Rotate(Vector3.up, 24f * drawCurve, Space.World);
                if (_upperChestBone != null) _upperChestBone.Rotate(transform.right, -14f * drawCurve, Space.World);
                if (_rightArmBone != null) _rightArmBone.Rotate(Vector3.up, 34f * drawCurve, Space.World);
                if (_leftArmBone != null) _leftArmBone.Rotate(transform.right, -18f * drawCurve, Space.World);
            }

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
                maxScale: 3.6f,
                duration: 0.62f, follow: transform);
            DivineCombatVfxRuntime.Instance.SpawnDivineWingSurge(
                transform,
                duration: 0.58f,
                wingTint: new Color(1.0f, 0.88f, 0.34f, 0.95f));
            DivineCombatVfxRuntime.Instance.SpawnGroundDustRing(
                transform.position,
                maxRadius: 3.2f,
                duration: 0.45f,
                tint: new Color(0.75f, 0.94f, 1.0f, 0.72f));
        }

        private void HandlePlayerJumped()
        {
            if (_health != null && _health.IsDefeated) return;
            DivineCombatVfxRuntime.Instance.SpawnGroundDustRing(
                transform.position,
                maxRadius: 1.85f,
                duration: 0.34f,
                tint: new Color(0.95f, 0.92f, 0.84f, 0.65f));
        }

        private void HandlePlayerLanded()
        {
            if (_health != null && _health.IsDefeated) return;
            DivineCombatVfxRuntime.Instance.SpawnGroundDustRing(
                transform.position,
                maxRadius: 2.35f,
                duration: 0.38f,
                tint: new Color(0.92f, 0.86f, 0.72f, 0.72f));
        }

        private void HandleArrowFired()
        {
            _recoilWeight = 1f;
        }

        private void HandleDivineAstraTriggered(Vector3 origin, Vector3 target)
        {
            TriggerAstraPoseVisuals(0.55f);
        }

        private void HandleSpecialArrowCharging(float duration)
        {
            _suryaDrawDuration = Mathf.Max(0.1f, duration);
            _suryaDrawTimer = _suryaDrawDuration;
            DivineCombatVfxRuntime.Instance.SpawnMandalaPulse(
                transform.position,
                new Color(0.45f, 1.0f, 0.60f, 1f),
                maxScale: 2.9f,
                duration: 0.45f, follow: transform);
        }

        private void HandleSpecialArrowFired()
        {
            _suryaDrawTimer = 0f;
            _recoilWeight = 1.4f;
            DivineCombatVfxRuntime.Instance.SpawnGroundDustRing(
                transform.position,
                maxRadius: 3.4f,
                duration: 0.46f,
                tint: new Color(1.0f, 0.90f, 0.42f, 0.75f));
            DivineCombatVfxRuntime.Instance.SpawnDivineWingSurge(
                transform,
                duration: 0.52f,
                wingTint: new Color(0.55f, 1.0f, 0.65f, 0.9f));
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
            _defaultMandalaTex = Resources.Load<Texture2D>("VFX/Effekseer/Textures/RamaAstralMandala");
            _suryaGroundMandalaTex = Resources.Load<Texture2D>("VFX/Effekseer/Textures/SuryaGroundMandala");
            if (_defaultMandalaTex != null && _mandalaRenderer != null)
            {
                AssignTexture(_mandalaRenderer.sharedMaterial, _defaultMandalaTex);
            }

            Color suryaColor = new Color(1.0f, 1.0f, 1.0f, 0f);
            _suryaPortalObj = DivineCombatVfxRuntime.Instance.CreateMandalaRingObject(
                "RamaSuryaBowPortal", transform, new Vector3(0f, 1.48f, 0.96f), suryaColor, 1.45f);
            _suryaPortalObj.transform.localRotation = Quaternion.identity;
            _suryaPortalRenderer = _suryaPortalObj.GetComponent<Renderer>();
            Texture2D bowPortalTex = Resources.Load<Texture2D>("VFX/Effekseer/Textures/SuryaBowPortal");
            if (bowPortalTex != null && _suryaPortalRenderer != null)
            {
                AssignTexture(_suryaPortalRenderer.sharedMaterial, bowPortalTex);
            }
            _suryaPortalObj.SetActive(false);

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

        private static void AssignTexture(Material material, Texture2D tex)
        {
            if (material == null || tex == null) return;
            if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", tex);
            if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", tex);
        }

        private void UpdateMandalaVisual(bool isAiming, bool isAstraActive, bool isSuryaDrawing)
        {
            if (_mandalaObj == null) return;

            float targetAlpha = (isAstraActive || isSuryaDrawing) ? 0.95f : (isAiming ? 0.58f : (_recoilWeight > 0.05f ? 0.48f : 0f));
            _mandalaAlpha = Mathf.MoveTowards(_mandalaAlpha, targetAlpha, Time.deltaTime * (targetAlpha > _mandalaAlpha ? 6.5f : 3.2f));
            _mandalaObj.SetActive(_mandalaAlpha > 0.01f);
            if (!_mandalaObj.activeSelf) return;

            float spinRate = isSuryaDrawing ? -290f : (isAstraActive ? 240f : 72f);
            _mandalaAngle += Time.deltaTime * spinRate;
            float scale = (isAstraActive || isSuryaDrawing ? 3.05f : 2.35f) + Mathf.Sin(Time.time * 4.5f) * 0.08f;
            _mandalaObj.transform.localScale = new Vector3(scale, scale, scale);
            _mandalaObj.transform.localRotation = Quaternion.Euler(90f, _mandalaAngle, 0f);

            if (_mandalaRenderer != null && _mandalaRenderer.sharedMaterial != null)
            {
                Texture2D targetTex = isSuryaDrawing && _suryaGroundMandalaTex != null
                    ? _suryaGroundMandalaTex
                    : _defaultMandalaTex;
                AssignTexture(_mandalaRenderer.sharedMaterial, targetTex);

                Color c = new Color(1.0f, 1.0f, 1.0f, _mandalaAlpha);
                _mandalaRenderer.sharedMaterial.color = c;
                if (_mandalaRenderer.sharedMaterial.HasProperty(BaseColorId))
                {
                    _mandalaRenderer.sharedMaterial.SetColor(BaseColorId, c);
                }
            }
        }

        private void UpdateSuryaPortalVisual(bool isSuryaDrawing)
        {
            if (_suryaPortalObj == null) return;

            _suryaPortalObj.SetActive(isSuryaDrawing);
            if (!isSuryaDrawing) return;

            _suryaPortalAngle += Time.deltaTime * 320f;
            float u = _suryaDrawDuration > 0.01f ? 1f - Mathf.Clamp01(_suryaDrawTimer / _suryaDrawDuration) : 1f;
            float scale = Mathf.Lerp(0.75f, 1.75f, u);
            _suryaPortalObj.transform.localScale = new Vector3(scale, scale, scale);
            _suryaPortalObj.transform.localRotation = Quaternion.Euler(0f, 0f, _suryaPortalAngle);

            if (_suryaPortalRenderer != null && _suryaPortalRenderer.sharedMaterial != null)
            {
                Color c = new Color(1.0f, 1.0f, 1.0f, 0.96f);
                _suryaPortalRenderer.sharedMaterial.color = c;
                if (_suryaPortalRenderer.sharedMaterial.HasProperty(BaseColorId))
                {
                    _suryaPortalRenderer.sharedMaterial.SetColor(BaseColorId, c);
                }
            }
        }

        private void UpdateBowLight(bool isAiming, bool isAstraActive, bool isSuryaDrawing)
        {
            if (_bowGlowLight == null) return;
            float target = isSuryaDrawing ? 6.5f : (isAstraActive ? 5.5f : (isAiming ? 2.2f : (_recoilWeight * 3.4f)));
            _bowGlowLight.intensity = Mathf.Lerp(_bowGlowLight.intensity, target, Time.deltaTime * 12f);
            _bowGlowLight.color = isSuryaDrawing
                ? new Color(0.45f, 1.0f, 0.55f, 1f)
                : (isAstraActive
                    ? new Color(0.45f, 0.92f, 1f, 1f)
                    : new Color(1.0f, 0.82f, 0.32f, 1f));
        }
    }
}
