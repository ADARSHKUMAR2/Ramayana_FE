using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Effekseer;
using Source.Player;

namespace Source.Combat
{
    /// <summary>
    /// Provides global combat visual feedback for both player and enemies:
    /// arrow/projectile impact sparks, damage spark bursts, expanding hit rings,
    /// renderer hit-flash via MaterialPropertyBlock, floating damage numbers,
    /// camera hit shake, and player screen-edge damage vignette.
    /// </summary>
    public partial class CombatHitVfxController : MonoBehaviour
    {
        private const string ArrowImpactEffectName = "ArrowImpact";
        private const string CombatHitSparkEffectName = "CombatHitSpark";
        private const string CombatDefeatBurstEffectName = "CombatDefeatBurst";

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private static CombatHitVfxController _instance;
        public static CombatHitVfxController Instance => EnsureInstance();

        private readonly Dictionary<Health, Coroutine> _activeFlashes = new Dictionary<Health, Coroutine>();

        private Material _particleMaterial;
        private Material _ringMaterial;
        private Sprite _vignetteSprite;
        private Image _vignetteImage;
        private CanvasGroup _vignetteGroup;
        private Coroutine _vignetteCoroutine;
        private CameraController _cachedCameraController;
        private bool stopping;
        private float stopEnd, stopScale;

        public int TriggeredDamageVfxCount { get; private set; }
        public int TriggeredProjectileVfxCount { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void BootstrapOnLoad()
        {
            EnsureInstance();
        }

        public static CombatHitVfxController EnsureInstance()
        {
            if (_instance != null) return _instance;

            _instance = FindAnyObjectByType<CombatHitVfxController>();
            if (_instance != null) return _instance;

            GameObject go = new GameObject("CombatHitVfxManager");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<CombatHitVfxController>();
            return _instance;
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }

            _instance = this;
            PrepareSharedMaterials();
            BuildVignetteOverlay();
        }

        private void OnEnable()
        {
            Health.OnDamageReceived += HandleDamageReceived;
            Health.OnDefeated += HandleDefeated;
            Projectile.OnProjectileImpacted += HandleProjectileImpacted;
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void OnDisable()
        {
            Health.OnDamageReceived -= HandleDamageReceived;
            Health.OnDefeated -= HandleDefeated;
            Projectile.OnProjectileImpacted -= HandleProjectileImpacted;
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            RestoreTimeScaleImmediately();
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            _cachedCameraController = null;
            ResetChain();
            _activeFlashes.Clear();
            RestoreTimeScaleImmediately();
            if (_vignetteCoroutine != null)
            {
                StopCoroutine(_vignetteCoroutine);
                _vignetteCoroutine = null;
            }
            if (_vignetteGroup != null) _vignetteGroup.alpha = 0f;
        }

        // Pause and scripted cinematics must never save a transient hit-stop speed.
        public static float StableScale => _instance && _instance.OwnsClock ? 1f : Time.timeScale;
        bool OwnsClock => stopping && Mathf.Approximately(Time.timeScale, stopScale);

        public void BeginArrowReplay()
        {
            stopping = false;
            Time.timeScale = 0f;
        }

        public void TriggerHitStop(float duration = .045f, float slowScale = .08f)
        {
            if (ReducedImpacts || duration <= .005f || !isActiveAndEnabled) return;
            if (!OwnsClock && !Mathf.Approximately(Time.timeScale, 1f)) return;
            float until = Time.unscaledTime + Mathf.Clamp(duration, .01f, .28f);
            if (OwnsClock && until <= stopEnd) return;
            stopEnd = until;
            stopScale = Mathf.Clamp(slowScale, .03f, .5f);
            stopping = true;
            Time.timeScale = stopScale;
        }

        void LateUpdate()
        {
            if (!stopping) return;
            if (!OwnsClock || Time.unscaledTime >= stopEnd) RestoreTimeScaleImmediately();
        }

        public void TriggerCombatCameraPunch(float shakeAmplitude = .16f, float fovDelta = 3.2f, float duration = .24f)
        {
            if (ReducedImpacts) return;
            CameraController cam = GetCameraController();
            if (cam && cam.enabled) cam.AddCombatPunch(shakeAmplitude, fovDelta, duration);
        }

        private void RestoreTimeScaleImmediately()
        {
            if (OwnsClock) Time.timeScale = 1f;
            stopping = false;
        }

        private CameraController GetCameraController()
        {
            if (_cachedCameraController == null)
            {
                _cachedCameraController = FindAnyObjectByType<CameraController>();
            }
            return _cachedCameraController;
        }

        private void HandleProjectileImpacted(Vector3 impactPosition)
        {
            TriggeredProjectileVfxCount++;

            bool played = DivineCombatVfxRuntime.Instance.PlayBurst(0.65f,
                ArrowImpactEffectName,
                impactPosition,
                uniformScale: 0.9f);

            if (!played)
            {
                SpawnSparkBurst(
                    impactPosition,
                    new Color(1.0f, 0.82f, 0.30f, 1f),
                    particleCount: 18,
                    speed: 5.5f,
                    size: 0.14f,
                    lifetime: 0.42f,
                    radius: 0.12f);
            }

            SpawnLightFlash(impactPosition, new Color(1.0f, 0.78f, 0.25f, 1f), intensity: 4.5f, range: 5.5f, duration: 0.16f);
        }

        private void HandleDamageReceived(Health targetHealth, float damage)
        {
            if (targetHealth == null || damage <= 0f) return;

            TriggeredDamageVfxCount++;
            bool isPlayer = targetHealth.CompareTag("Player");
            Vector3 hitCenter = targetHealth.transform.position + Vector3.up * 1.15f;
            if (isPlayer) BreakChain();
            else if (targetHealth.IncomingStrike != StrikeKind.None && targetHealth.GetComponent<IRecoveryEnemy>() != null)
                ConfirmStrike(targetHealth.IncomingStrike, targetHealth.CurrentHealth <= 0, hitCenter);

            Color burstColor = isPlayer
                ? new Color(1.0f, 0.24f, 0.16f, 1f)
                : new Color(1.0f, 0.52f, 0.16f, 1f);
            Color popupColor = isPlayer
                ? new Color(1.0f, 0.30f, 0.24f, 1f)
                : new Color(1.0f, 0.86f, 0.32f, 1f);
            Color flashTint = isPlayer
                ? new Color(1.0f, 0.22f, 0.18f, 1f)
                : new Color(1.0f, 0.38f, 0.22f, 1f);

            bool played = DivineCombatVfxRuntime.Instance.PlayBurst(0.75f,
                CombatHitSparkEffectName,
                hitCenter,
                uniformScale: isPlayer ? 0.95f : (damage >= 35f ? 1.45f : 1.15f),
                tint: isPlayer ? burstColor : Color.white);

            if (!played)
            {
                SpawnSparkBurst(hitCenter, burstColor, particleCount: 28, speed: 5.2f, size: 0.19f, lifetime: 0.55f, radius: 0.28f);
                SpawnExpandingRing(hitCenter, burstColor, maxScale: isPlayer ? 1.85f : 2.15f, duration: 0.26f);
            }

            if (!isPlayer)
            {
                bool isHeavy = damage >= 35f;
                Vector3 sparkDir = Vector3.up;
                GameObject player = GameObject.FindWithTag("Player");
                if (player != null)
                {
                    Vector3 away = targetHealth.transform.position - player.transform.position;
                    away.y = 0.55f;
                    if (away.sqrMagnitude > 0.01f) sparkDir = away.normalized;
                }

                DivineCombatVfxRuntime.Instance.SpawnDirectionalSparkShower(
                    hitCenter,
                    sparkDir,
                    isHeavy ? new Color(1.0f, 0.98f, 0.82f, 1f) : new Color(1.0f, 0.92f, 0.48f, 1f),
                    isHeavy ? new Color(0.32f, 0.84f, 1.0f, 1f) : burstColor,
                    count: isHeavy ? 32 : 18,
                    speed: isHeavy ? 15f : 11f,
                    duration: isHeavy ? 0.48f : 0.34f);

                if (isHeavy)
                {
                    DivineCombatVfxRuntime.Instance.SpawnGroundDustRing(targetHealth.transform.position, maxRadius: 2.9f, duration: 0.42f);
                    if (damage >= 45f)
                    {
                        DivineCombatVfxRuntime.Instance.SpawnDebrisBurst(targetHealth.transform.position + Vector3.up * 0.2f, count: 9, radius: 1.4f, launchSpeed: 7.5f);
                    }
                }

                DivineCombatVfxRuntime.Instance.SpawnRadialImpactRays(
                    hitCenter,
                    isHeavy ? new Color(0.75f, 0.96f, 1.0f, 1f) : new Color(1.0f, 0.88f, 0.42f, 1f),
                    isHeavy ? new Color(0.28f, 0.72f, 1.0f, 1f) : burstColor,
                    rayCount: isHeavy ? 12 : 6,
                    rayLength: isHeavy ? 4.2f : 2.3f,
                    duration: isHeavy ? 0.28f : 0.18f);

                TriggerHitStop(isHeavy ? 0.075f : 0.032f, isHeavy ? 0.06f : 0.16f);
                TriggerCombatCameraPunch(isHeavy ? 0.28f : 0.12f, isHeavy ? 5.2f : 1.8f, isHeavy ? 0.32f : 0.18f);
            }
            else
            {
                DivineCombatVfxRuntime.Instance.SpawnDirectionalSparkShower(
                    hitCenter,
                    Vector3.up,
                    new Color(1.0f, 0.85f, 0.72f, 1f),
                    burstColor,
                    count: 16,
                    speed: 10.5f,
                    duration: 0.32f);
                TriggerHitStop(0.038f, 0.15f);
            }

            SpawnLightFlash(hitCenter, burstColor, intensity: damage >= 35f ? 9.5f : 6.5f, range: 7.5f, duration: 0.24f);
            SpawnFloatingDamageText(hitCenter + Vector3.up * 0.65f, Mathf.CeilToInt(damage), popupColor, damage >= 35f ? 1.35f : 1.0f);
            if (!ReducedImpacts) TriggerRendererHitFlash(targetHealth, flashTint);

            if (isPlayer)
            {
                TriggerPlayerScreenFeedback();
            }
        }

        private void HandleDefeated(Health defeatedHealth)
        {
            if (defeatedHealth == null) return;

            bool isPlayer = defeatedHealth.CompareTag("Player");
            Vector3 burstPos = defeatedHealth.transform.position + Vector3.up * 1.0f;
            Color color = isPlayer
                ? new Color(0.95f, 0.25f, 0.18f, 1f)
                : new Color(1.0f, 0.62f, 0.18f, 1f);

            bool played = DivineCombatVfxRuntime.Instance.PlayBurst(1.5f,
                CombatDefeatBurstEffectName,
                burstPos,
                uniformScale: 1.35f,
                tint: isPlayer ? color : Color.white);

            if (!played)
            {
                SpawnSparkBurst(burstPos, color, particleCount: 44, speed: 6.2f, size: 0.24f, lifetime: 0.90f, radius: 0.45f);
                SpawnExpandingRing(burstPos, color, maxScale: 3.1f, duration: 0.42f);
            }

            if (!isPlayer && !ReducedImpacts && (defeatedHealth.IncomingStrike == StrikeKind.None ||
                defeatedHealth.IncomingStrike == StrikeKind.Scripted))
            {
                DivineCombatVfxRuntime.Instance.SpawnHeavyGroundSlam(
                    defeatedHealth.transform.position,
                    radius: 4.2f,
                    flameTint: new Color(1.0f, 0.56f, 0.16f, 1f),
                    withDebris: true);
                DivineCombatVfxRuntime.Instance.SpawnSkyMoodShift(
                    new Color(0.32f, 0.14f, 0.08f, 1f), 0.012f, holdSeconds: 0.35f, blendOutSeconds: 0.75f);
                TriggerHitStop(0.095f, 0.05f);
                TriggerCombatCameraPunch(0.32f, 6.0f, 0.38f);
            }

            SpawnLightFlash(burstPos, color, intensity: 10.5f, range: 11f, duration: 0.48f);
        }

        public void SpawnClashBannerFeedback(Vector3 worldPos, string label = "PARRY!", Color? color = null)
        {
            GameObject go = new GameObject("VfxClashPopup");
            go.transform.position = worldPos + Vector3.up * 1.45f;

            TextMeshPro tmp = go.AddComponent<TextMeshPro>();
            tmp.text = label;
            tmp.fontSize = 7.2f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            Color c = color ?? new Color(1.0f, 0.90f, 0.34f, 1f);
            tmp.color = c;
            tmp.outlineWidth = 0.24f;
            tmp.outlineColor = new Color(0.18f, 0.08f, 0.01f, 1f);
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.sortingOrder = 65;

            StartCoroutine(AnimatePopupRoutine(go, tmp, c, 1.35f));
        }

        private void TriggerPlayerScreenFeedback()
        {
            CameraController cam = GetCameraController();
            if (cam != null && cam.enabled)
            {
                cam.AddCombatPunch(0.20f, -2.6f, 0.24f);
            }

            if (_vignetteGroup != null)
            {
                if (_vignetteCoroutine != null) StopCoroutine(_vignetteCoroutine);
                _vignetteCoroutine = StartCoroutine(AnimateVignetteRoutine());
            }
        }

        private IEnumerator AnimateVignetteRoutine()
        {
            const float fadeIn = 0.06f;
            const float fadeOut = 0.38f;

            float t = 0f;
            while (t < fadeIn)
            {
                t += Time.deltaTime;
                _vignetteGroup.alpha = Mathf.Lerp(0f, 0.72f, Mathf.Clamp01(t / fadeIn));
                yield return null;
            }

            t = 0f;
            while (t < fadeOut)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / fadeOut);
                _vignetteGroup.alpha = Mathf.Lerp(0.72f, 0f, u * u);
                yield return null;
            }

            _vignetteGroup.alpha = 0f;
            _vignetteCoroutine = null;
        }

        private void TriggerRendererHitFlash(Health targetHealth, Color flashColor)
        {
            if (_activeFlashes.TryGetValue(targetHealth, out Coroutine running) && running != null)
            {
                StopCoroutine(running);
            }
            _activeFlashes[targetHealth] = StartCoroutine(RendererFlashRoutine(targetHealth, flashColor));
        }

        private IEnumerator RendererFlashRoutine(Health targetHealth, Color flashColor)
        {
            if (targetHealth == null) yield break;

            Renderer[] allRenderers = targetHealth.GetComponentsInChildren<Renderer>(false);
            List<Renderer> characterRenderers = new List<Renderer>(allRenderers.Length);
            List<Color> originalColors = new List<Color>(allRenderers.Length);
            List<bool> usesBaseColor = new List<bool>(allRenderers.Length);

            for (int i = 0; i < allRenderers.Length; i++)
            {
                Renderer r = allRenderers[i];
                if (r == null || r is ParticleSystemRenderer || r is TrailRenderer) continue;
                if (r.GetComponent<TMP_Text>() != null) continue;

                Material mat = r.sharedMaterial;
                Color orig = Color.white;
                bool hasBase = mat != null && mat.HasProperty(BaseColorId);
                if (hasBase) orig = mat.GetColor(BaseColorId);
                else if (mat != null && mat.HasProperty(ColorId)) orig = mat.GetColor(ColorId);

                characterRenderers.Add(r);
                originalColors.Add(orig);
                usesBaseColor.Add(hasBase);
            }

            MaterialPropertyBlock mpb = new MaterialPropertyBlock();
            const float flashDuration = 0.18f;
            float elapsed = 0f;

            while (elapsed < flashDuration && targetHealth != null)
            {
                elapsed += Time.deltaTime;
                float weight = Mathf.Clamp01(1f - (elapsed / flashDuration));

                for (int i = 0; i < characterRenderers.Count; i++)
                {
                    Renderer r = characterRenderers[i];
                    if (r == null) continue;

                    Color tinted = Color.Lerp(originalColors[i], flashColor, weight * 0.85f);
                    r.GetPropertyBlock(mpb);
                    mpb.SetColor(usesBaseColor[i] ? BaseColorId : ColorId, tinted);
                    r.SetPropertyBlock(mpb);
                }

                yield return null;
            }

            for (int i = 0; i < characterRenderers.Count; i++)
            {
                if (characterRenderers[i] != null)
                {
                    characterRenderers[i].SetPropertyBlock(null);
                }
            }

            if (targetHealth != null)
            {
                _activeFlashes.Remove(targetHealth);
            }
        }

        private void SpawnSparkBurst(
            Vector3 worldPos,
            Color color,
            short particleCount,
            float speed,
            float size,
            float lifetime,
            float radius)
        {
            GameObject go = new GameObject("VfxCombatBurst");
            go.transform.position = worldPos;

            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = lifetime;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.55f, lifetime);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.55f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size * 1.25f);
            main.startColor = new ParticleSystem.MinMaxGradient(color, Color.Lerp(color, Color.white, 0.55f));
            main.gravityModifier = 1.15f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.stopAction = ParticleSystemStopAction.Destroy;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, particleCount) });

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = radius;

            ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
            if (renderer != null && _particleMaterial != null)
            {
                renderer.sharedMaterial = _particleMaterial;
            }

            ps.Play();
            Destroy(go, lifetime + 0.5f);
        }

        private void SpawnExpandingRing(Vector3 worldPos, Color color, float maxScale, float duration)
        {
            GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ring.name = "VfxCombatHitRing";
            ring.transform.position = worldPos;
            ring.transform.localScale = Vector3.one * 0.25f;

            Collider col = ring.GetComponent<Collider>();
            if (col != null) Destroy(col);

            Renderer rend = ring.GetComponent<Renderer>();
            if (rend != null && _ringMaterial != null)
            {
                rend.sharedMaterial = _ringMaterial;
                rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                rend.receiveShadows = false;
            }

            StartCoroutine(AnimateRingRoutine(ring, rend, color, maxScale, duration));
        }

        private static IEnumerator AnimateRingRoutine(GameObject ring, Renderer rend, Color color, float maxScale, float duration)
        {
            MaterialPropertyBlock mpb = new MaterialPropertyBlock();
            float elapsed = 0f;

            while (elapsed < duration && ring != null)
            {
                elapsed += Time.deltaTime;
                float u = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));
                float scale = Mathf.Lerp(0.25f, maxScale, 1f - Mathf.Pow(1f - u, 2f));
                ring.transform.localScale = new Vector3(scale, scale * 0.45f, scale);

                if (rend != null)
                {
                    Color c = new Color(color.r, color.g, color.b, (1f - u) * 0.55f);
                    mpb.SetColor(BaseColorId, c);
                    mpb.SetColor(ColorId, c);
                    rend.SetPropertyBlock(mpb);
                }
                yield return null;
            }

            if (ring != null) Destroy(ring);
        }

        private void SpawnLightFlash(Vector3 worldPos, Color color, float intensity, float range, float duration)
        {
            if (ReducedImpacts) return;
            GameObject go = new GameObject("VfxCombatLightFlash");
            go.transform.position = worldPos;
            Light l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.range = range;
            l.intensity = intensity;
            l.shadows = LightShadows.None;
            StartCoroutine(AnimateLightFlashRoutine(go, l, intensity, duration));
        }

        private static IEnumerator AnimateLightFlashRoutine(GameObject go, Light l, float startIntensity, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration && l != null)
            {
                elapsed += Time.deltaTime;
                float u = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));
                l.intensity = Mathf.Lerp(startIntensity, 0f, u);
                yield return null;
            }
            if (go != null) Destroy(go);
        }

        private void SpawnFloatingDamageText(Vector3 worldPos, int damageAmount, Color color, float scaleMultiplier = 1f)
        {
            GameObject go = new GameObject("VfxDamagePopup");
            go.transform.position = worldPos + new Vector3(Random.Range(-0.22f, 0.22f), 0f, Random.Range(-0.15f, 0.15f));

            TextMeshPro tmp = go.AddComponent<TextMeshPro>();
            tmp.text = scaleMultiplier > 1.15f ? "-" + damageAmount + "!" : "-" + damageAmount;
            tmp.fontSize = 5.5f * scaleMultiplier;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = color;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.sortingOrder = 60;

            StartCoroutine(AnimatePopupRoutine(go, tmp, color, scaleMultiplier));
        }

        private static IEnumerator AnimatePopupRoutine(GameObject go, TextMeshPro tmp, Color baseColor, float scaleMultiplier)
        {
            Vector3 startPos = go.transform.position;
            const float duration = 0.72f;
            float elapsed = 0f;

            while (elapsed < duration && go != null)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / duration);

                float lift = Mathf.Lerp(0f, 1.25f * scaleMultiplier, 1f - Mathf.Pow(1f - u, 2f));
                go.transform.position = startPos + Vector3.up * lift;

                float popScale = u < 0.18f
                    ? Mathf.Lerp(0.6f, 1.35f, u / 0.18f)
                    : Mathf.Lerp(1.35f, 0.9f, (u - 0.18f) / 0.82f);
                go.transform.localScale = Vector3.one * (popScale * scaleMultiplier);

                Camera cam = Camera.main;
                if (cam != null)
                {
                    go.transform.rotation = Quaternion.LookRotation(go.transform.position - cam.transform.position, Vector3.up);
                }

                float alpha = u < 0.55f ? 1f : Mathf.Lerp(1f, 0f, (u - 0.55f) / 0.45f);
                tmp.color = new Color(baseColor.r, baseColor.g, baseColor.b, alpha);

                yield return null;
            }

            if (go != null) Destroy(go);
        }

        private void PrepareSharedMaterials()
        {
            Shader particleShader = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                ?? Shader.Find("Particles/Standard Unlit")
                ?? Shader.Find("Universal Render Pipeline/Unlit")
                ?? Shader.Find("Standard")
                ?? Shader.Find("Sprites/Default");

            if (particleShader != null)
            {
                _particleMaterial = new Material(particleShader);
                if (_particleMaterial.HasProperty(BaseColorId)) _particleMaterial.SetColor(BaseColorId, Color.white);
                _particleMaterial.color = Color.white;
            }

            Shader ringShader = Shader.Find("Universal Render Pipeline/Unlit")
                ?? Shader.Find("Standard")
                ?? Shader.Find("Sprites/Default");
            if (ringShader != null)
            {
                _ringMaterial = new Material(ringShader);
                _ringMaterial.SetOverrideTag("RenderType", "Transparent");
                _ringMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                if (_ringMaterial.HasProperty("_Surface")) _ringMaterial.SetFloat("_Surface", 1f);
                if (_ringMaterial.HasProperty("_SrcBlend")) _ringMaterial.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                if (_ringMaterial.HasProperty("_DstBlend")) _ringMaterial.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                if (_ringMaterial.HasProperty("_ZWrite")) _ringMaterial.SetFloat("_ZWrite", 0f);
                _ringMaterial.renderQueue = 3000;
                _ringMaterial.color = new Color(1f, 0.6f, 0.2f, 0.5f);
            }
        }

        private void BuildVignetteOverlay()
        {
            GameObject canvasGo = new GameObject("CombatDamageVignetteCanvas");
            canvasGo.transform.SetParent(transform, false);

            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 140;

            GameObject imgGo = new GameObject("DamageVignette", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
            imgGo.transform.SetParent(canvasGo.transform, false);

            RectTransform rt = imgGo.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            _vignetteGroup = imgGo.GetComponent<CanvasGroup>();
            _vignetteGroup.alpha = 0f;
            _vignetteGroup.blocksRaycasts = false;
            _vignetteGroup.interactable = false;

            _vignetteSprite = CreateVignetteSprite();
            _vignetteImage = imgGo.GetComponent<Image>();
            _vignetteImage.sprite = _vignetteSprite;
            _vignetteImage.color = new Color(0.78f, 0.06f, 0.05f, 0.90f);
            _vignetteImage.raycastTarget = false;
        }

        private static Sprite CreateVignetteSprite()
        {
            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;

            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - half) / half;
                    float ny = (y - half) / half;
                    float edgeDist = Mathf.Max(Mathf.Abs(nx), Mathf.Abs(ny));
                    float radialDist = Mathf.Sqrt(nx * nx + ny * ny) * 0.78f;
                    float factor = Mathf.Clamp01((Mathf.Max(edgeDist, radialDist) - 0.42f) / 0.58f);
                    float alpha = factor * factor;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f));
        }
    }
}
