using Effekseer;
using UnityEngine.SceneManagement;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Source.Player;

namespace Source.Combat
{
    /// <summary>
    /// Procedural 3D combat VFX runtime paired with Effekseer assets:
    /// renders crackling 3D lightning beams, sky-to-target Astra strikes,
    /// glowing rotating Mandala sigils, radial impact rays, slash arcs,
    /// and demonic fire waves.
    /// </summary>
    public class DivineCombatVfxRuntime : MonoBehaviour
    {
        private const string MandalaResourcePath = "VFX/Effekseer/Textures/SuryaGroundMandala";
        private const string BeamRayResourcePath = "VFX/Effekseer/Textures/fx_beam_ray";
        private const string DivineAstraEffectName = "DivineAstraImpact";
        private const string InfernoSlamEffectName = "RakshasaInfernoSlam";
        private const string BladeSlashEffectName = "BladeSlashArc";
        private const string AstralSigilEffectName = "AstralChargeSigil";
        private const string SuryaExplosionEffectName = "SuryaArrowExplosion";

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private static DivineCombatVfxRuntime _instance;
        public static DivineCombatVfxRuntime Instance => EnsureInstance();

        private Material _additiveLineMat;
        private Material _mandalaQuadMat;
        private Material _domeMat;
        private Texture2D _mandalaTexture;

        private readonly List<(EffekseerHandle handle, float expiry, Transform follow, Vector3 offset)> _bursts = new();
        private readonly List<GameObject> _pulses = new();
        private readonly Dictionary<GameObject, Coroutine> _animations = new();

        internal bool PlayBurst(float lifetime, string effectName, Vector3 position,
            Quaternion? rotation = null, float uniformScale = 1f, Color? tint = null, Transform follow = null)
        {
            if (!isActiveAndEnabled || !EffekseerEffectHelper.TryPlay(out var handle, effectName,
                    position, rotation, uniformScale, tint)) return false;

            _bursts.Add((handle, Time.unscaledTime + lifetime, follow,
                follow != null ? position - follow.position : Vector3.zero));
            return true;
        }

        private void LateUpdate()
        {
            for (int i = _bursts.Count - 1; i >= 0; --i)
            {
                var burst = _bursts[i];
                var handle = burst.handle;
                if (EffekseerSystem.IsValid && handle.exists)
                {
                    if (Time.unscaledTime < burst.expiry && CanDisplay(burst.follow))
                    {
                        if (burst.follow != null) handle.SetLocation(burst.follow.position + burst.offset);
                        continue;
                    }
                    handle.Stop();
                }
                _bursts.RemoveAt(i);
            }
        }

        // A missing optional target means a stationary impact. A destroyed target ends a charge.
        private static bool CanDisplay(Transform target) =>
            ReferenceEquals(target, null) || (target != null && target.gameObject.activeInHierarchy);

        private void OnEnable() => SceneManager.activeSceneChanged += ResetEffects;

        private void OnDisable()
        {
            SceneManager.activeSceneChanged -= ResetEffects;
            ResetEffects(default, default);
        }

        private void ResetEffects(Scene previous, Scene current)
        {
            foreach (var burst in _bursts)
                if (EffekseerSystem.IsValid && burst.handle.exists) burst.handle.Stop();
            _bursts.Clear();
            foreach (var routine in _animations.Values)
                if (routine != null) StopCoroutine(routine);
            _animations.Clear();
            foreach (var pulse in _pulses)
                if (pulse != null) pulse.SetActive(false);
        }

        public static DivineCombatVfxRuntime EnsureInstance()
        {
            if (_instance != null) return _instance;
            _instance = FindAnyObjectByType<DivineCombatVfxRuntime>();
            if (_instance != null) return _instance;

            GameObject go = new GameObject("DivineCombatVfxRuntime");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<DivineCombatVfxRuntime>();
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
            PrepareMaterials();
        }

        public void SpawnLightningBeamStrike(
            Vector3 origin,
            Vector3 target,
            Color coreColor,
            Color arcColor,
            float beamWidth = 0.26f,
            float duration = 0.36f,
            bool withSkyBolt = true,
            bool heavyExplosion = true)
        {
            EnsureMaterialsReady();

            // 1. Primary energy beam + outer glow beam from origin -> target
            SpawnAnimatedBolt(origin, target, beamWidth * 0.55f, Color.white, jitter: 0.03f, segments: 10, duration: duration * 0.78f);
            SpawnAnimatedBolt(origin, target, beamWidth * 1.45f, coreColor, jitter: 0.08f, segments: 12, duration: duration);

            // 2. Crackling spiral/jagged lightning arcs around the main beam
            int arcCount = heavyExplosion ? 4 : 2;
            for (int i = 0; i < arcCount; i++)
            {
                float jitter = Mathf.Lerp(0.32f, 0.72f, i / (float)Mathf.Max(1, arcCount));
                SpawnAnimatedBolt(origin, target, beamWidth * 0.32f, arcColor, jitter: jitter, segments: 16, duration: duration);
            }

            // 3. Celestial sky-to-target Indra lightning pillar
            if (withSkyBolt)
            {
                Vector3 skyOrigin = target + new Vector3(Random.Range(-1.2f, 1.2f), 17f, Random.Range(-1.2f, 1.2f));
                SpawnAnimatedBolt(skyOrigin, target, beamWidth * 0.95f, Color.Lerp(coreColor, Color.white, 0.55f), jitter: 0.85f, segments: 18, duration: duration * 1.05f);
                SpawnAnimatedBolt(skyOrigin, target, beamWidth * 0.42f, arcColor, jitter: 1.35f, segments: 18, duration: duration);
            }

            // 4. Radial starburst impact rays + shockwave dome + Effekseer burst
            SpawnRadialImpactRays(target, coreColor, arcColor, rayCount: heavyExplosion ? 10 : 6, rayLength: heavyExplosion ? 4.4f : 2.5f, duration: duration * 0.82f);
            SpawnShockwaveDome(target, coreColor, maxRadius: heavyExplosion ? 3.8f : 2.1f, duration: duration * 0.95f);

            PlayBurst(duration + 0.45f,
                DivineAstraEffectName,
                target,
                uniformScale: heavyExplosion ? 1.15f : 0.75f,
                tint: Color.Lerp(coreColor, Color.white, 0.35f));
        }

        public void SpawnRadialImpactRays(
            Vector3 center,
            Color coreColor,
            Color outerColor,
            int rayCount = 8,
            float rayLength = 3.2f,
            float duration = 0.24f)
        {
            EnsureMaterialsReady();

            GameObject holder = new GameObject("VfxRadialImpactRays");
            holder.transform.position = center;

            List<LineRenderer> rays = new List<LineRenderer>(rayCount);
            List<Vector3> dirs = new List<Vector3>(rayCount);

            for (int i = 0; i < rayCount; i++)
            {
                GameObject rayObj = new GameObject("Ray_" + i);
                rayObj.transform.SetParent(holder.transform, false);

                LineRenderer lr = ConfigureLineRenderer(rayObj, widthStart: 0.16f, widthEnd: 0.01f, Color.Lerp(coreColor, Color.white, 0.5f), outerColor);
                lr.positionCount = 2;

                float angle = (i / (float)rayCount) * Mathf.PI * 2f + Random.Range(-0.22f, 0.22f);
                float elev = Random.Range(-0.35f, 0.75f);
                Vector3 dir = new Vector3(Mathf.Cos(angle), elev, Mathf.Sin(angle)).normalized;
                dirs.Add(dir);
                lr.SetPosition(0, center);
                lr.SetPosition(1, center + dir * 0.4f);
                rays.Add(lr);
            }

            StartCoroutine(AnimateRadialRaysRoutine(holder, rays, dirs, center, rayLength, coreColor, outerColor, duration));
        }

        public void SpawnShockwaveDome(Vector3 center, Color color, float maxRadius = 3.2f, float duration = 0.30f)
        {
            EnsureMaterialsReady();

            GameObject dome = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            dome.name = "VfxShockwaveDome";
            dome.transform.position = center;
            dome.transform.localScale = Vector3.one * 0.35f;

            Collider col = dome.GetComponent<Collider>();
            if (col != null) Destroy(col);

            Renderer rend = dome.GetComponent<Renderer>();
            if (rend != null)
            {
                rend.sharedMaterial = _domeMat;
                rend.shadowCastingMode = ShadowCastingMode.Off;
                rend.receiveShadows = false;
            }

            StartCoroutine(AnimateDomeRoutine(dome, rend, color, maxRadius, duration));
        }

        public void SpawnSlashArc(Vector3 center, Quaternion facing, Color slashColor, float radius = 2.15f, float duration = 0.22f)
        {
            EnsureMaterialsReady();

            PlayBurst(duration + 0.2f,
                BladeSlashEffectName,
                center + facing * Vector3.forward * 0.55f,
                facing,
                uniformScale: Mathf.Max(0.8f, radius * 0.48f),
                tint: slashColor);

            GameObject arcObj = new GameObject("VfxSlashArc");
            LineRenderer lr = ConfigureLineRenderer(arcObj, 0.36f, 0.04f, Color.Lerp(slashColor, Color.white, 0.45f), slashColor);
            const int pts = 18;
            lr.positionCount = pts;
            StartCoroutine(AnimateSlashArcRoutine(arcObj, lr, center, facing, radius, slashColor, duration));
        }

        public void SpawnInfernoBurst(Vector3 center, float radius = 3.6f, Color? tintOverride = null)
        {
            EnsureMaterialsReady();
            Color flame = tintOverride ?? new Color(1.0f, 0.36f, 0.08f, 1f);

            PlayBurst(0.85f,
                InfernoSlamEffectName,
                center + Vector3.up * 0.15f,
                uniformScale: Mathf.Max(0.85f, radius * 0.32f),
                tint: flame);

            SpawnShockwaveDome(center + Vector3.up * 0.2f, flame, maxRadius: radius * 0.85f, duration: 0.34f);
            SpawnRadialImpactRays(center + Vector3.up * 0.45f, flame, new Color(1f, 0.8f, 0.25f, 1f), rayCount: 8, rayLength: radius * 0.9f, duration: 0.26f);
        }

        public void SpawnSuryaArrowImpact(Vector3 origin, Vector3 impactCenter, float radius = 4.0f)
        {
            EnsureMaterialsReady();

            Color emeraldCore = new Color(0.42f, 1.0f, 0.62f, 1f);
            Color solarGold = new Color(1.0f, 0.88f, 0.28f, 1f);

            PlayBurst(1.2f,
                SuryaExplosionEffectName,
                impactCenter,
                uniformScale: 1.15f,
                tint: Color.white);

            // Twin golden-emerald beams & spiraling arcs from bow/sky into the Surya detonation
            SpawnAnimatedBolt(origin, impactCenter, 0.30f, solarGold, jitter: 0.06f, segments: 12, duration: 0.36f);
            SpawnAnimatedBolt(origin, impactCenter, 0.18f, emeraldCore, jitter: 0.55f, segments: 16, duration: 0.42f);
            SpawnAnimatedBolt(impactCenter + Vector3.up * 16f, impactCenter, 0.42f, solarGold, jitter: 0.45f, segments: 14, duration: 0.44f);

            SpawnMandalaPulse(impactCenter, solarGold, maxScale: radius * 1.15f, duration: 0.62f);
            SpawnShockwaveDome(impactCenter, emeraldCore, maxRadius: radius, duration: 0.38f);
            SpawnRadialImpactRays(impactCenter, solarGold, emeraldCore, rayCount: 14, rayLength: radius * 1.2f, duration: 0.34f);
        }

        public void SpawnMandalaPulse(Vector3 worldPos, Color tint, float maxScale = 3.1f, float duration = 0.65f, Transform follow = null)
        {
            EnsureMaterialsReady();

            PlayBurst(duration,
                AstralSigilEffectName,
                worldPos + Vector3.up * 0.08f,
                uniformScale: maxScale * 0.42f,
                tint: tint, follow: follow);

            GameObject sigil = null;
            foreach (var pulse in _pulses)
            {
                if (pulse == null || pulse.activeSelf) continue;
                sigil = pulse;
                break;
            }
            if (sigil == null)
            {
                sigil = CreateMandalaQuad("VfxMandalaPulse", transform, Vector3.zero, tint, maxScale * 0.4f);
                sigil.SetActive(false);
                _pulses.Add(sigil);
            }
            sigil.transform.SetPositionAndRotation(worldPos + Vector3.up * 0.06f, Quaternion.Euler(90f, 0f, 0f));
            sigil.transform.localScale = Vector3.one * (maxScale * 0.4f);
            sigil.SetActive(true);
            _animations[sigil] = StartCoroutine(AnimateMandalaPulseRoutine(sigil, tint, maxScale, duration, follow));
        }

        public GameObject CreateMandalaRingObject(string objectName, Transform parent, Vector3 localPos, Color tint, float scale = 2.4f)
        {
            EnsureMaterialsReady();
            return CreateMandalaQuad(objectName, parent, localPos, tint, scale);
        }

        public LineRenderer CreateGlowingBeamLine(GameObject target, float width, Color startColor, Color endColor)
        {
            EnsureMaterialsReady();
            return ConfigureLineRenderer(target, width, width * 0.5f, startColor, endColor);
        }

        private GameObject CreateMandalaQuad(string objectName, Transform parent, Vector3 pos, Color tint, float scale)
        {
            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = objectName;
            if (parent != null)
            {
                quad.transform.SetParent(parent, false);
                quad.transform.localPosition = pos;
            }
            else
            {
                quad.transform.position = pos;
            }
            quad.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            quad.transform.localScale = new Vector3(scale, scale, scale);

            Collider col = quad.GetComponent<Collider>();
            if (col != null) Destroy(col);

            Renderer rend = quad.GetComponent<Renderer>();
            if (rend != null)
            {
                Material mat = new Material(_mandalaQuadMat);
                mat.color = tint;
                if (mat.HasProperty(BaseColorId)) mat.SetColor(BaseColorId, tint);
                rend.sharedMaterial = mat;
                rend.shadowCastingMode = ShadowCastingMode.Off;
                rend.receiveShadows = false;
            }

            return quad;
        }

        private void SpawnAnimatedBolt(Vector3 start, Vector3 end, float width, Color color, float jitter, int segments, float duration)
        {
            GameObject boltObj = new GameObject("VfxAstralBolt");
            LineRenderer lr = ConfigureLineRenderer(boltObj, width, width * 0.42f, Color.Lerp(color, Color.white, 0.55f), color);
            lr.positionCount = Mathf.Max(4, segments);
            StartCoroutine(AnimateBoltRoutine(boltObj, lr, start, end, color, width, jitter, segments, duration));
        }

        private LineRenderer ConfigureLineRenderer(GameObject go, float widthStart, float widthEnd, Color startColor, Color endColor)
        {
            LineRenderer lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.alignment = LineAlignment.View;
            lr.textureMode = LineTextureMode.Stretch;
            lr.numCapVertices = 3;
            lr.numCornerVertices = 2;
            lr.shadowCastingMode = ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.sharedMaterial = _additiveLineMat;
            lr.startWidth = widthStart;
            lr.endWidth = widthEnd;
            lr.startColor = startColor;
            lr.endColor = endColor;
            lr.sortingOrder = 25;
            return lr;
        }

        private static IEnumerator AnimateBoltRoutine(
            GameObject boltObj,
            LineRenderer lr,
            Vector3 start,
            Vector3 end,
            Color color,
            float baseWidth,
            float jitter,
            int segments,
            float duration)
        {
            float elapsed = 0f;
            float nextJitterTime = -1f;
            Vector3 dir = end - start;
            float dist = dir.magnitude;
            Vector3 forward = dist > 0.001f ? dir / dist : Vector3.forward;
            Vector3 orthoA = Vector3.Cross(forward, Vector3.up);
            if (orthoA.sqrMagnitude < 0.001f) orthoA = Vector3.Cross(forward, Vector3.right);
            orthoA.Normalize();
            Vector3 orthoB = Vector3.Cross(forward, orthoA).normalized;

            while (elapsed < duration && boltObj != null && lr != null)
            {
                float dt = Time.unscaledDeltaTime;
                elapsed += dt;
                float u = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));

                if (elapsed >= nextJitterTime)
                {
                    nextJitterTime = elapsed + 0.038f;
                    for (int i = 0; i < segments; i++)
                    {
                        float t = i / (float)(segments - 1);
                        Vector3 p = Vector3.Lerp(start, end, t);
                        float envelope = Mathf.Sin(t * Mathf.PI);
                        p += orthoA * Random.Range(-jitter, jitter) * envelope;
                        p += orthoB * Random.Range(-jitter, jitter) * envelope;
                        lr.SetPosition(i, p);
                    }
                }

                float alpha = 1f - u * u;
                float widthFactor = Mathf.Lerp(1.15f, 0.15f, u);
                lr.startWidth = baseWidth * widthFactor;
                lr.endWidth = baseWidth * 0.42f * widthFactor;
                Color cCore = new Color(Mathf.Min(1f, color.r + 0.35f), Mathf.Min(1f, color.g + 0.35f), Mathf.Min(1f, color.b + 0.35f), alpha);
                Color cEdge = new Color(color.r, color.g, color.b, alpha * 0.85f);
                lr.startColor = cCore;
                lr.endColor = cEdge;

                yield return null;
            }

            if (boltObj != null) Destroy(boltObj);
        }

        private static IEnumerator AnimateRadialRaysRoutine(
            GameObject holder,
            List<LineRenderer> rays,
            List<Vector3> dirs,
            Vector3 center,
            float maxLength,
            Color coreColor,
            Color outerColor,
            float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration && holder != null)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));
                float reach = Mathf.Lerp(0.45f, maxLength, 1f - Mathf.Pow(1f - u, 2f));
                float inner = Mathf.Lerp(0f, maxLength * 0.35f, u * u);
                float alpha = 1f - u * u;

                for (int i = 0; i < rays.Count; i++)
                {
                    LineRenderer lr = rays[i];
                    if (lr == null) continue;
                    lr.SetPosition(0, center + dirs[i] * inner);
                    lr.SetPosition(1, center + dirs[i] * reach);
                    lr.startWidth = Mathf.Lerp(0.18f, 0.02f, u);
                    lr.startColor = new Color(1f, 1f, 1f, alpha);
                    lr.endColor = new Color(outerColor.r, outerColor.g, outerColor.b, alpha * 0.65f);
                }

                yield return null;
            }

            if (holder != null) Destroy(holder);
        }

        private static IEnumerator AnimateDomeRoutine(GameObject dome, Renderer rend, Color color, float maxRadius, float duration)
        {
            MaterialPropertyBlock mpb = new MaterialPropertyBlock();
            float elapsed = 0f;
            while (elapsed < duration && dome != null)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));
                float scale = Mathf.Lerp(0.35f, maxRadius * 2f, 1f - Mathf.Pow(1f - u, 2.2f));
                dome.transform.localScale = Vector3.one * scale;

                if (rend != null)
                {
                    Color c = new Color(color.r, color.g, color.b, (1f - u) * 0.36f);
                    mpb.SetColor(BaseColorId, c);
                    mpb.SetColor(ColorId, c);
                    rend.SetPropertyBlock(mpb);
                }
                yield return null;
            }
            if (dome != null) Destroy(dome);
        }

        private static IEnumerator AnimateSlashArcRoutine(
            GameObject arcObj,
            LineRenderer lr,
            Vector3 center,
            Quaternion facing,
            float radius,
            Color slashColor,
            float duration)
        {
            float elapsed = 0f;
            int pts = lr.positionCount;
            float roll = Random.Range(-22f, 22f);
            Quaternion tilted = facing * Quaternion.Euler(0f, 0f, roll);

            while (elapsed < duration && arcObj != null && lr != null)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));
                float sweepProgress = Mathf.Lerp(0.35f, 1.0f, 1f - Mathf.Pow(1f - u, 2f));
                float r = radius * Mathf.Lerp(0.75f, 1.15f, u);
                float alpha = 1f - u * u;

                for (int i = 0; i < pts; i++)
                {
                    float t = i / (float)(pts - 1);
                    float ang = Mathf.Lerp(-78f, Mathf.Lerp(-20f, 78f, sweepProgress), t) * Mathf.Deg2Rad;
                    Vector3 local = new Vector3(Mathf.Sin(ang) * r, Mathf.Cos(ang) * 0.14f, Mathf.Cos(ang) * r);
                    lr.SetPosition(i, center + tilted * local);
                }

                lr.startWidth = Mathf.Lerp(0.42f, 0.05f, u);
                lr.endWidth = Mathf.Lerp(0.12f, 0.01f, u);
                lr.startColor = new Color(1f, Mathf.Min(1f, slashColor.g + 0.3f), slashColor.b, alpha);
                lr.endColor = new Color(slashColor.r, slashColor.g, slashColor.b, alpha * 0.7f);
                yield return null;
            }

            if (arcObj != null) Destroy(arcObj);
        }

        private static IEnumerator AnimateMandalaPulseRoutine(GameObject sigil, Color tint, float maxScale, float duration, Transform follow)
        {
            Renderer rend = sigil.GetComponent<Renderer>();
            float elapsed = 0f;
            float angle = 0f;
            while (elapsed < duration && sigil != null && sigil.activeSelf && CanDisplay(follow))
            {
                if (follow != null) sigil.transform.position = follow.position + Vector3.up * 0.06f;
                float dt = Time.unscaledDeltaTime;
                elapsed += dt;
                angle += dt * 160f;
                float u = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));
                float scale = Mathf.Lerp(maxScale * 0.45f, maxScale, 1f - Mathf.Pow(1f - u, 2f));
                sigil.transform.localScale = new Vector3(scale, scale, scale);
                sigil.transform.localRotation = Quaternion.Euler(90f, angle, 0f);

                if (rend != null && rend.sharedMaterial != null)
                {
                    float alpha = Mathf.Sin(u * Mathf.PI);
                    Color c = new Color(tint.r, tint.g, tint.b, alpha * 0.9f);
                    rend.sharedMaterial.color = c;
                    if (rend.sharedMaterial.HasProperty(BaseColorId)) rend.sharedMaterial.SetColor(BaseColorId, c);
                }
                yield return null;
            }
            if (sigil != null) sigil.SetActive(false);
        }

        private void EnsureMaterialsReady()
        {
            if (_additiveLineMat == null || _mandalaQuadMat == null || _domeMat == null)
            {
                PrepareMaterials();
            }
        }

        private void PrepareMaterials()
        {
            Shader additiveShader = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                ?? Shader.Find("Particles/Standard Unlit")
                ?? Shader.Find("Universal Render Pipeline/Unlit")
                ?? Shader.Find("Sprites/Default");

            _additiveLineMat = CreateAdditiveMaterial(additiveShader, Color.white);
            Texture2D beamTex = Resources.Load<Texture2D>(BeamRayResourcePath);
            if (beamTex != null && _additiveLineMat.HasProperty("_BaseMap"))
            {
                _additiveLineMat.SetTexture("_BaseMap", beamTex);
            }

            _mandalaTexture = Resources.Load<Texture2D>(MandalaResourcePath);
            _mandalaQuadMat = CreateAdditiveMaterial(additiveShader, Color.white);
            if (_mandalaTexture != null)
            {
                if (_mandalaQuadMat.HasProperty("_BaseMap")) _mandalaQuadMat.SetTexture("_BaseMap", _mandalaTexture);
                if (_mandalaQuadMat.HasProperty("_MainTex")) _mandalaQuadMat.SetTexture("_MainTex", _mandalaTexture);
            }

            Shader transparentShader = Shader.Find("Universal Render Pipeline/Unlit") ?? additiveShader;
            _domeMat = new Material(transparentShader);
            if (_domeMat.HasProperty("_Surface")) _domeMat.SetFloat("_Surface", 1f);
            if (_domeMat.HasProperty("_SrcBlend")) _domeMat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            if (_domeMat.HasProperty("_DstBlend")) _domeMat.SetFloat("_DstBlend", (float)BlendMode.One);
            if (_domeMat.HasProperty("_ZWrite")) _domeMat.SetFloat("_ZWrite", 0f);
            _domeMat.renderQueue = 3150;
            _domeMat.color = new Color(0.55f, 0.88f, 1f, 0.35f);
        }

        private static Material CreateAdditiveMaterial(Shader shader, Color tint)
        {
            Material mat = new Material(shader);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 2f); // Additive on URP Particles/Unlit
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)BlendMode.One);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", (float)CullMode.Off);
            mat.renderQueue = 3150;
            mat.color = tint;
            if (mat.HasProperty(BaseColorId)) mat.SetColor(BaseColorId, tint);
            return mat;
        }
    }
}
