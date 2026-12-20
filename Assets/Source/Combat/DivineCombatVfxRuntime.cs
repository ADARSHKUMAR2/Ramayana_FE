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
        private const string FlamePuffResourcePath = "VFX/Effekseer/Textures/fx_flame_puff";
        private const string DustRingResourcePath = "VFX/Effekseer/Textures/fx_dust_ring";
        private const string SparkNeedleResourcePath = "VFX/Effekseer/Textures/fx_spark_needle";
        private const string SlashArcResourcePath = "VFX/Effekseer/Textures/fx_slash_arc";
        private const string DivineAstraEffectName = "DivineAstraImpact";
        private const string InfernoSlamEffectName = "RakshasaInfernoSlam";
        private const string BladeSlashEffectName = "BladeSlashArc";
        private const string AstralSigilEffectName = "AstralChargeSigil";
        private const string SuryaExplosionEffectName = "SuryaArrowExplosion";
        private const string FlameStreamBlastEffectName = "FlameStreamBlast";
        private const string AstralWaveBlastEffectName = "AstralWaveBlast";
        private const string DirectionalSparkShowerEffectName = "DirectionalSparkShower";
        private const string HeavyGroundSlamEffectName = "HeavyGroundSlam";
        private const string ParryClashFlashEffectName = "ParryClashFlash";
        private const string PerilDangerFlashEffectName = "PerilDangerFlash";

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private static DivineCombatVfxRuntime _instance;
        public static DivineCombatVfxRuntime Instance => EnsureInstance();

        private Material _additiveLineMat;
        private Material _mandalaQuadMat;
        private Material _domeMat;
        private Material _flamePuffMat;
        private Material _smokePuffMat;
        private Material _dustRingMat;
        private Material _sparkNeedleMat;
        private Material _slashRibbonMat;
        private Material _debrisMat;
        private Texture2D _mandalaTexture;
        private Coroutine _skyMoodCoroutine;
        private bool _hasSavedFog;
        private bool _savedFogEnabled;
        private Color _savedFogColor;
        private float _savedFogDensity;

        private readonly List<(EffekseerHandle handle, float expiry, Transform follow, Vector3 offset)> _bursts = new();
        private readonly List<GameObject> _pulses = new();
        private readonly Dictionary<GameObject, Coroutine> _animations = new();

        public bool PlayBurst(float lifetime, string effectName, Vector3 position,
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
            RestoreSavedSkyMood();
        }

        private void RestoreSavedSkyMood()
        {
            if (_skyMoodCoroutine != null)
            {
                StopCoroutine(_skyMoodCoroutine);
                _skyMoodCoroutine = null;
            }
            if (_hasSavedFog)
            {
                RenderSettings.fog = _savedFogEnabled;
                RenderSettings.fogColor = _savedFogColor;
                RenderSettings.fogDensity = _savedFogDensity;
                _hasSavedFog = false;
            }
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
            SpawnVolumetricFlameArc(center, facing, Color.Lerp(slashColor, Color.white, 0.45f), slashColor, radius, duration);
        }

        public void SpawnVolumetricFlameArc(
            Vector3 center,
            Quaternion facing,
            Color coreColor,
            Color edgeColor,
            float radius = 2.55f,
            float duration = 0.28f,
            int puffCount = 7)
        {
            EnsureMaterialsReady();

            PlayBurst(duration + 0.25f,
                BladeSlashEffectName,
                center + facing * Vector3.forward * 0.55f,
                facing,
                uniformScale: Mathf.Max(0.85f, radius * 0.52f),
                tint: edgeColor);

            float roll = Random.Range(-24f, 24f);
            Quaternion tilted = facing * Quaternion.Euler(0f, 0f, roll);

            // Outer volumetric ribbon & hot white-gold inner core ribbon
            GameObject outerObj = new GameObject("VfxFlameArcOuter");
            LineRenderer outerLr = ConfigureLineRenderer(outerObj, 0.62f, 0.08f, coreColor, edgeColor);
            outerLr.positionCount = 20;
            StartCoroutine(AnimateSlashArcRoutine(outerObj, outerLr, center, tilted, radius, edgeColor, duration, 0.62f));

            GameObject innerObj = new GameObject("VfxFlameArcCore");
            LineRenderer innerLr = ConfigureLineRenderer(innerObj, 0.24f, 0.02f, Color.white, coreColor);
            innerLr.positionCount = 20;
            StartCoroutine(AnimateSlashArcRoutine(innerObj, innerLr, center, tilted, radius * 1.03f, coreColor, duration * 0.85f, 0.24f));

            // Crescent textured quad flash for crisp anime/martial-arts smear silhouette
            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "VfxSlashCrescentQuad";
            Destroy(quad.GetComponent<Collider>());
            quad.transform.SetPositionAndRotation(center + tilted * (Vector3.forward * 0.25f), tilted * Quaternion.Euler(90f, 0f, -35f));
            quad.transform.localScale = Vector3.one * (radius * 1.65f);
            Renderer quadRend = quad.GetComponent<Renderer>();
            if (quadRend != null)
            {
                quadRend.sharedMaterial = _slashRibbonMat;
                quadRend.shadowCastingMode = ShadowCastingMode.Off;
                quadRend.receiveShadows = false;
            }
            StartCoroutine(AnimateSlashQuadRoutine(quad, quadRend, edgeColor, tilted, radius, duration * 1.05f));

            // Trailing billowing fire/energy puffs along the slash path
            for (int i = 0; i < puffCount; i++)
            {
                float t = puffCount > 1 ? i / (float)(puffCount - 1) : 0.5f;
                float ang = Mathf.Lerp(-74f, 74f, t) * Mathf.Deg2Rad;
                Vector3 local = new Vector3(Mathf.Sin(ang) * radius * 0.92f, Mathf.Cos(ang) * 0.14f, Mathf.Cos(ang) * radius * 0.92f);
                Vector3 spawnPos = center + tilted * local;
                Vector3 outward = (tilted * local.normalized) * Random.Range(1.4f, 3.2f) + Vector3.up * Random.Range(0.4f, 1.8f);
                SpawnBillowingFirePuff(spawnPos, outward, Color.Lerp(coreColor, edgeColor, t),
                    startScale: 0.45f, endScale: 1.45f, duration: duration + Random.Range(0.14f, 0.28f), additive: true);
            }
        }

        public void SpawnInfernoBurst(Vector3 center, float radius = 3.6f, Color? tintOverride = null)
        {
            EnsureMaterialsReady();
            Color flame = tintOverride ?? new Color(1.0f, 0.36f, 0.08f, 1f);

            PlayBurst(0.95f,
                FlameStreamBlastEffectName,
                center + Vector3.up * 0.25f,
                uniformScale: Mathf.Max(0.85f, radius * 0.36f),
                tint: Color.white);

            PlayBurst(0.9f,
                InfernoSlamEffectName,
                center + Vector3.up * 0.15f,
                uniformScale: Mathf.Max(0.85f, radius * 0.32f),
                tint: flame);

            SpawnShockwaveDome(center + Vector3.up * 0.2f, flame, maxRadius: radius * 0.9f, duration: 0.36f);
            SpawnRadialImpactRays(center + Vector3.up * 0.45f, flame, new Color(1f, 0.8f, 0.25f, 1f), rayCount: 10, rayLength: radius * 0.95f, duration: 0.28f);
            SpawnDirectionalSparkShower(center + Vector3.up * 0.45f, Vector3.up, new Color(1f, 0.94f, 0.55f, 1f), flame, count: 16, speed: 10.5f, duration: 0.38f);
        }

        public void SpawnHeavyGroundSlam(Vector3 groundPos, float radius = 4.6f, Color? flameTint = null, bool withDebris = true)
        {
            EnsureMaterialsReady();
            Color flame = flameTint ?? new Color(1.0f, 0.52f, 0.12f, 1f);

            PlayBurst(1.25f,
                HeavyGroundSlamEffectName,
                groundPos + Vector3.up * 0.08f,
                uniformScale: Mathf.Max(0.9f, radius * 0.30f),
                tint: Color.white);

            PlayBurst(1.0f,
                FlameStreamBlastEffectName,
                groundPos + Vector3.up * 0.35f,
                uniformScale: Mathf.Max(0.85f, radius * 0.26f),
                tint: flame);

            SpawnGroundDustRing(groundPos, maxRadius: radius * 1.45f, duration: 0.56f, tint: new Color(0.92f, 0.80f, 0.62f, 0.85f));
            SpawnShockwaveDome(groundPos + Vector3.up * 0.15f, flame, maxRadius: radius * 0.95f, duration: 0.38f);
            SpawnRadialImpactRays(groundPos + Vector3.up * 0.35f, new Color(1f, 0.94f, 0.65f, 1f), flame, rayCount: 12, rayLength: radius * 1.15f, duration: 0.30f);
            SpawnDirectionalSparkShower(groundPos + Vector3.up * 0.3f, Vector3.up, new Color(1f, 0.95f, 0.65f, 1f), flame, count: 26, speed: 14f, duration: 0.48f);

            if (withDebris)
            {
                SpawnDebrisBurst(groundPos + Vector3.up * 0.15f, count: Mathf.Clamp(Mathf.RoundToInt(radius * 2.8f), 8, 18), radius: radius * 0.45f, launchSpeed: Mathf.Lerp(6.5f, 11.5f, Mathf.Clamp01(radius / 6f)));
            }
        }

        public void SpawnGroundDustRing(Vector3 groundPos, float maxRadius = 2.6f, float duration = 0.42f, Color? tint = null)
        {
            EnsureMaterialsReady();
            Color col = tint ?? new Color(0.95f, 0.90f, 0.80f, 0.72f);

            GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Quad);
            ring.name = "VfxGroundDustRing";
            Destroy(ring.GetComponent<Collider>());
            ring.transform.SetPositionAndRotation(groundPos + Vector3.up * 0.08f, Quaternion.Euler(90f, Random.Range(0f, 360f), 0f));
            ring.transform.localScale = Vector3.one * 0.55f;

            Renderer rend = ring.GetComponent<Renderer>();
            if (rend != null)
            {
                rend.sharedMaterial = _dustRingMat;
                rend.shadowCastingMode = ShadowCastingMode.Off;
                rend.receiveShadows = false;
            }
            StartCoroutine(AnimateDustRingRoutine(ring, rend, col, maxRadius * 2f, duration));

            // Light billowing puffs kicking out along ground rim
            int puffs = maxRadius >= 3.5f ? 10 : 5;
            for (int i = 0; i < puffs; i++)
            {
                float a = (i / (float)puffs) * Mathf.PI * 2f + Random.Range(-0.25f, 0.25f);
                Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                SpawnBillowingFirePuff(
                    groundPos + dir * (maxRadius * 0.28f) + Vector3.up * 0.22f,
                    dir * (maxRadius * 1.15f) + Vector3.up * Random.Range(0.9f, 2.2f),
                    col,
                    startScale: maxRadius * 0.22f,
                    endScale: maxRadius * 0.52f,
                    duration: duration * 1.08f,
                    additive: false);
            }
        }

        public void SpawnDirectionalSparkShower(
            Vector3 origin,
            Vector3 coneDirection,
            Color coreColor,
            Color edgeColor,
            int count = 24,
            float speed = 13f,
            float duration = 0.44f)
        {
            EnsureMaterialsReady();

            PlayBurst(duration + 0.35f,
                DirectionalSparkShowerEffectName,
                origin,
                coneDirection.sqrMagnitude > 0.001f ? Quaternion.LookRotation(coneDirection.normalized) : Quaternion.identity,
                uniformScale: Mathf.Clamp(speed / 12f, 0.7f, 1.55f),
                tint: Color.Lerp(coreColor, edgeColor, 0.35f));

            Vector3 forward = coneDirection.sqrMagnitude > 0.001f ? coneDirection.normalized : Vector3.up;
            GameObject holder = new GameObject("VfxDirectionalSparks");
            holder.transform.position = origin;

            ParticleSystem ps = holder.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = duration;
            main.startLifetime = new ParticleSystem.MinMaxCurve(duration * 0.48f, duration * 1.05f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.52f, speed * 1.25f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.11f, 0.24f);
            main.startColor = new ParticleSystem.MinMaxGradient(coreColor, edgeColor);
            main.gravityModifier = 1.85f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.stopAction = ParticleSystemStopAction.Destroy;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)Mathf.Clamp(count, 6, 80)) });

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 52f;
            shape.radius = 0.14f;
            holder.transform.rotation = Quaternion.LookRotation(forward);

            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(coreColor, 0.25f), new GradientColorKey(edgeColor, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.95f, 0.45f), new GradientAlphaKey(0f, 1f) });
            col.color = g;

            ParticleSystemRenderer renderer = holder.GetComponent<ParticleSystemRenderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = _sparkNeedleMat;
                renderer.renderMode = ParticleSystemRenderMode.Stretch;
                renderer.velocityScale = 0.18f;
                renderer.lengthScale = 3.6f;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.sortingOrder = 30;
            }

            ps.Play();
            Destroy(holder, duration + 0.65f);
        }

        public void SpawnParryClash(Vector3 clashPos, Color? tint = null, float scale = 1.0f)
        {
            EnsureMaterialsReady();
            Color gold = tint ?? new Color(1.0f, 0.88f, 0.36f, 1f);

            PlayBurst(0.85f,
                ParryClashFlashEffectName,
                clashPos,
                uniformScale: scale,
                tint: Color.white);

            SpawnShockwaveDome(clashPos, Color.Lerp(gold, Color.white, 0.4f), maxRadius: 2.8f * scale, duration: 0.24f);
            SpawnRadialImpactRays(clashPos, Color.white, gold, rayCount: 14, rayLength: 4.8f * scale, duration: 0.24f);
            SpawnDirectionalSparkShower(clashPos, Vector3.up, Color.white, gold, count: 38, speed: 15.5f * scale, duration: 0.48f);
        }

        public void SpawnBlueLightningCleave(Vector3 origin, Vector3 target, float radius = 3.5f, Color? coreOverride = null)
        {
            EnsureMaterialsReady();
            Color cyan = coreOverride ?? new Color(0.42f, 0.92f, 1.0f, 1f);
            Color deepBlue = new Color(Mathf.Clamp01(cyan.r * 0.4f), Mathf.Clamp01(cyan.g * 0.62f), Mathf.Clamp01(cyan.b), 1f);

            PlayBurst(1.1f,
                AstralWaveBlastEffectName,
                target,
                uniformScale: Mathf.Max(0.85f, radius * 0.34f),
                tint: coreOverride.HasValue ? cyan : Color.white);

            SpawnLightningBeamStrike(origin, target, cyan, Color.white, beamWidth: 0.34f, duration: 0.40f, withSkyBolt: true, heavyExplosion: true);
            SpawnVolumetricFlameArc(target, Quaternion.LookRotation((target - origin).sqrMagnitude > 0.01f ? target - origin : Vector3.forward),
                Color.white, cyan, radius: radius * 0.95f, duration: 0.30f, puffCount: 8);
            SpawnGroundDustRing(new Vector3(target.x, Mathf.Max(0.02f, target.y - 1.0f), target.z), maxRadius: radius * 1.15f, duration: 0.42f, tint: deepBlue);
            SpawnDirectionalSparkShower(target, Vector3.up, Color.white, cyan, count: 30, speed: 14.5f, duration: 0.46f);
        }

        public void SpawnDebrisBurst(Vector3 center, int count = 12, float radius = 2.0f, float launchSpeed = 8.0f, Color? tintOverride = null)
        {
            EnsureMaterialsReady();
            Color rockTint = tintOverride ?? new Color(0.38f, 0.30f, 0.24f, 1f);
            float floorY = Mathf.Max(0.02f, center.y - 0.12f);

            for (int i = 0; i < count; i++)
            {
                GameObject chunk = GameObject.CreatePrimitive(PrimitiveType.Cube);
                chunk.name = "VfxStoneDebris";
                Destroy(chunk.GetComponent<Collider>());

                float ang = Random.Range(0f, Mathf.PI * 2f);
                float dist = Random.Range(0.2f, radius * 0.65f);
                chunk.transform.position = center + new Vector3(Mathf.Cos(ang) * dist, Random.Range(0.05f, 0.45f), Mathf.Sin(ang) * dist);
                chunk.transform.rotation = Random.rotation;
                Vector3 baseScale = new Vector3(Random.Range(0.14f, 0.42f), Random.Range(0.12f, 0.34f), Random.Range(0.14f, 0.42f));
                chunk.transform.localScale = baseScale;

                Renderer rend = chunk.GetComponent<Renderer>();
                if (rend != null)
                {
                    rend.sharedMaterial = _debrisMat;
                    MaterialPropertyBlock mpb = new MaterialPropertyBlock();
                    Color shade = rockTint * Random.Range(0.75f, 1.25f);
                    shade.a = 1f;
                    mpb.SetColor(BaseColorId, shade);
                    mpb.SetColor(ColorId, shade);
                    rend.SetPropertyBlock(mpb);
                }

                Vector3 vel = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * Random.Range(launchSpeed * 0.35f, launchSpeed * 0.95f)
                    + Vector3.up * Random.Range(launchSpeed * 0.65f, launchSpeed * 1.2f);
                Vector3 spin = Random.insideUnitSphere * 520f;
                StartCoroutine(AnimateDebrisChunkRoutine(chunk, vel, spin, floorY, baseScale, Random.Range(0.95f, 1.65f)));
            }
        }

        public void SpawnBillowingFirePuff(
            Vector3 pos,
            Vector3 velocity,
            Color color,
            float startScale = 0.45f,
            float endScale = 1.6f,
            float duration = 0.38f,
            bool additive = true)
        {
            EnsureMaterialsReady();
            GameObject puff = GameObject.CreatePrimitive(PrimitiveType.Quad);
            puff.name = "VfxBillowingPuff";
            Destroy(puff.GetComponent<Collider>());
            puff.transform.position = pos;
            puff.transform.localScale = Vector3.one * startScale;

            Renderer rend = puff.GetComponent<Renderer>();
            if (rend != null)
            {
                rend.sharedMaterial = additive ? _flamePuffMat : _smokePuffMat;
                rend.shadowCastingMode = ShadowCastingMode.Off;
                rend.receiveShadows = false;
            }
            StartCoroutine(AnimateBillowingPuffRoutine(puff, rend, velocity, color, startScale, endScale, duration));
        }

        public void SpawnDivineWingSurge(Transform target, float duration = 0.56f, Color? wingTint = null)
        {
            if (target == null) return;
            EnsureMaterialsReady();
            Color gold = wingTint ?? new Color(1.0f, 0.86f, 0.28f, 0.92f);

            GameObject rig = new GameObject("VfxDivineWings");
            rig.transform.position = target.position + Vector3.up * 1.35f - target.forward * 0.32f;
            rig.transform.rotation = target.rotation;

            List<LineRenderer> feathers = new List<LineRenderer>(10);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int f = 0; f < 5; f++)
                {
                    GameObject feather = new GameObject($"Wing_{side}_{f}");
                    feather.transform.SetParent(rig.transform, false);
                    LineRenderer lr = ConfigureLineRenderer(feather, 0.34f - f * 0.04f, 0.03f, Color.white, gold);
                    lr.positionCount = 6;
                    feathers.Add(lr);
                }
            }

            StartCoroutine(AnimateDivineWingsRoutine(rig, target, feathers, gold, duration));
        }

        public void SpawnPerilDangerGlint(Vector3 glintPos, string glyphText = "संकट", float duration = 0.58f)
        {
            EnsureMaterialsReady();

            PlayBurst(duration + 0.25f,
                PerilDangerFlashEffectName,
                glintPos,
                uniformScale: 1.15f,
                tint: Color.white);

            // Crisp horizontal crimson glint bar + optional world-space warning glyph
            GameObject holder = new GameObject("VfxPerilWarning");
            holder.transform.position = glintPos;

            LineRenderer streak = ConfigureLineRenderer(holder, 0.20f, 0.02f, new Color(1f, 0.85f, 0.72f, 1f), new Color(1f, 0.12f, 0.08f, 0.95f));
            streak.positionCount = 3;

            TMPro.TextMeshPro label = null;
            if (!string.IsNullOrEmpty(glyphText))
            {
                GameObject textObj = new GameObject("VfxPerilGlyph");
                textObj.transform.SetParent(holder.transform, false);
                textObj.transform.localPosition = Vector3.up * 0.55f;
                label = textObj.AddComponent<TMPro.TextMeshPro>();
                label.text = glyphText;
                label.alignment = TMPro.TextAlignmentOptions.Center;
                label.fontSize = 9.5f;
                label.fontStyle = TMPro.FontStyles.Bold;
                label.color = new Color(1f, 0.22f, 0.12f, 1f);
                label.outlineWidth = 0.26f;
                label.outlineColor = new Color(0.18f, 0.01f, 0.01f, 1f);
                label.sortingOrder = 60;
            }

            StartCoroutine(AnimatePerilGlintRoutine(holder, streak, label, duration));
        }

        public void SpawnSkyMoodShift(Color targetFogColor, float targetFogDensity = 0.016f, float holdSeconds = 0.85f, float blendOutSeconds = 0.85f)
        {
            if (!_hasSavedFog)
            {
                _savedFogEnabled = RenderSettings.fog;
                _savedFogColor = RenderSettings.fogColor;
                _savedFogDensity = RenderSettings.fogDensity;
                _hasSavedFog = true;
            }
            if (_skyMoodCoroutine != null) StopCoroutine(_skyMoodCoroutine);
            _skyMoodCoroutine = StartCoroutine(AnimateSkyMoodRoutine(targetFogColor, targetFogDensity, holdSeconds, blendOutSeconds));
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
            float duration,
            float startWidth = 0.44f)
        {
            float elapsed = 0f;
            int pts = lr.positionCount;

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
                    lr.SetPosition(i, center + facing * local);
                }

                lr.startWidth = Mathf.Lerp(startWidth, 0.04f, u);
                lr.endWidth = Mathf.Lerp(startWidth * 0.28f, 0.01f, u);
                lr.startColor = new Color(1f, Mathf.Min(1f, slashColor.g + 0.3f), slashColor.b, alpha);
                lr.endColor = new Color(slashColor.r, slashColor.g, slashColor.b, alpha * 0.7f);
                yield return null;
            }

            if (arcObj != null) Destroy(arcObj);
        }

        private static IEnumerator AnimateSlashQuadRoutine(GameObject quad, Renderer rend, Color color, Quaternion baseRot, float radius, float duration)
        {
            MaterialPropertyBlock mpb = new MaterialPropertyBlock();
            float elapsed = 0f;
            while (elapsed < duration && quad != null)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));
                float scale = radius * Mathf.Lerp(1.3f, 2.05f, 1f - Mathf.Pow(1f - u, 2f));
                quad.transform.localScale = Vector3.one * scale;
                quad.transform.rotation = baseRot * Quaternion.Euler(90f, Mathf.Lerp(-45f, 65f, u), 0f);
                if (rend != null)
                {
                    Color c = new Color(color.r, color.g, color.b, (1f - u * u) * 0.92f);
                    mpb.SetColor(BaseColorId, c);
                    mpb.SetColor(ColorId, c);
                    rend.SetPropertyBlock(mpb);
                }
                yield return null;
            }
            if (quad != null) Destroy(quad);
        }

        private static IEnumerator AnimateDustRingRoutine(GameObject ring, Renderer rend, Color color, float maxScale, float duration)
        {
            MaterialPropertyBlock mpb = new MaterialPropertyBlock();
            float elapsed = 0f;
            while (elapsed < duration && ring != null)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));
                float scale = Mathf.Lerp(maxScale * 0.24f, maxScale, 1f - Mathf.Pow(1f - u, 2.4f));
                ring.transform.localScale = new Vector3(scale, scale, scale);
                if (rend != null)
                {
                    Color c = new Color(color.r, color.g, color.b, (1f - u) * (1f - u) * color.a);
                    mpb.SetColor(BaseColorId, c);
                    mpb.SetColor(ColorId, c);
                    rend.SetPropertyBlock(mpb);
                }
                yield return null;
            }
            if (ring != null) Destroy(ring);
        }

        private static IEnumerator AnimateBillowingPuffRoutine(GameObject puff, Renderer rend, Vector3 velocity, Color color, float startScale, float endScale, float duration)
        {
            MaterialPropertyBlock mpb = new MaterialPropertyBlock();
            float elapsed = 0f;
            float roll = Random.Range(0f, 360f);
            float spin = Random.Range(-140f, 140f);
            while (elapsed < duration && puff != null)
            {
                float dt = Time.unscaledDeltaTime;
                elapsed += dt;
                float u = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));
                puff.transform.position += velocity * (dt * (1f - u * 0.55f));
                roll += spin * dt;
                Camera cam = Camera.main;
                if (cam != null)
                {
                    puff.transform.rotation = cam.transform.rotation * Quaternion.Euler(0f, 0f, roll);
                }
                float s = Mathf.Lerp(startScale, endScale, 1f - Mathf.Pow(1f - u, 1.8f));
                puff.transform.localScale = Vector3.one * s;
                if (rend != null)
                {
                    float alpha = Mathf.Sin(Mathf.Clamp01(u * 1.15f) * Mathf.PI) * color.a;
                    if (u > 0.55f) alpha *= 1f - Mathf.InverseLerp(0.55f, 1f, u);
                    Color c = new Color(color.r, color.g, color.b, Mathf.Clamp01(alpha));
                    mpb.SetColor(BaseColorId, c);
                    mpb.SetColor(ColorId, c);
                    rend.SetPropertyBlock(mpb);
                }
                yield return null;
            }
            if (puff != null) Destroy(puff);
        }

        private static IEnumerator AnimateDebrisChunkRoutine(GameObject chunk, Vector3 velocity, Vector3 spin, float floorY, Vector3 baseScale, float lifetime)
        {
            float elapsed = 0f;
            int bounces = 0;
            while (elapsed < lifetime && chunk != null)
            {
                float dt = Time.unscaledDeltaTime;
                elapsed += dt;
                velocity.y -= 24f * dt;
                Vector3 pos = chunk.transform.position + velocity * dt;
                if (pos.y < floorY)
                {
                    pos.y = floorY;
                    if (bounces < 2 && Mathf.Abs(velocity.y) > 1.2f)
                    {
                        velocity.y = -velocity.y * 0.36f;
                        velocity.x *= 0.62f;
                        velocity.z *= 0.62f;
                        bounces++;
                    }
                    else
                    {
                        velocity = Vector3.zero;
                    }
                }
                chunk.transform.position = pos;
                chunk.transform.Rotate(spin * dt, Space.World);
                float u = Mathf.Clamp01(elapsed / lifetime);
                if (u > 0.65f)
                {
                    float shrink = 1f - Mathf.InverseLerp(0.65f, 1f, u);
                    chunk.transform.localScale = baseScale * shrink;
                }
                yield return null;
            }
            if (chunk != null) Destroy(chunk);
        }

        private static IEnumerator AnimateDivineWingsRoutine(GameObject rig, Transform target, List<LineRenderer> feathers, Color gold, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration && rig != null)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));
                if (target != null)
                {
                    rig.transform.position = target.position + Vector3.up * 1.42f - target.forward * 0.35f;
                    rig.transform.rotation = target.rotation;
                }

                float spread = Mathf.Lerp(0.25f, 1.25f, 1f - Mathf.Pow(1f - u, 2.5f));
                float alpha = Mathf.Sin(u * Mathf.PI);
                int idx = 0;
                for (int side = -1; side <= 1; side += 2)
                {
                    for (int f = 0; f < 5; f++)
                    {
                        LineRenderer lr = feathers[idx++];
                        if (lr == null) continue;
                        float len = (2.6f - f * 0.28f) * spread;
                        float elev = Mathf.Lerp(1.35f, -0.35f, f / 4f);
                        for (int p = 0; p < 6; p++)
                        {
                            float t = p / 5f;
                            Vector3 local = new Vector3(side * (0.28f + t * len), elev * t + Mathf.Sin(t * Mathf.PI) * 0.55f, -t * 0.38f);
                            lr.SetPosition(p, rig.transform.TransformPoint(local));
                        }
                        lr.startColor = new Color(1f, 0.98f, 0.85f, alpha);
                        lr.endColor = new Color(gold.r, gold.g, gold.b, alpha * 0.35f);
                    }
                }
                yield return null;
            }
            if (rig != null) Destroy(rig);
        }

        private static IEnumerator AnimatePerilGlintRoutine(GameObject holder, LineRenderer streak, TMPro.TextMeshPro label, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration && holder != null)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));
                Camera cam = Camera.main;
                Vector3 right = cam != null ? cam.transform.right : Vector3.right;
                float halfLen = Mathf.Lerp(0.6f, 4.4f, 1f - Mathf.Pow(1f - u, 2.6f));
                float alpha = u < 0.2f ? u / 0.2f : Mathf.Pow(1f - (u - 0.2f) / 0.8f, 1.5f);

                if (streak != null)
                {
                    Vector3 center = holder.transform.position;
                    streak.SetPosition(0, center - right * halfLen);
                    streak.SetPosition(1, center);
                    streak.SetPosition(2, center + right * halfLen);
                    streak.startWidth = Mathf.Lerp(0.28f, 0.02f, u);
                    streak.endWidth = Mathf.Lerp(0.28f, 0.02f, u);
                    streak.startColor = new Color(1f, 0.14f, 0.08f, alpha * 0.85f);
                    streak.endColor = new Color(1f, 0.85f, 0.65f, alpha);
                }

                if (label != null)
                {
                    if (cam != null) label.transform.rotation = cam.transform.rotation;
                    float pop = u < 0.18f ? Mathf.Lerp(0.55f, 1.28f, u / 0.18f) : Mathf.Lerp(1.28f, 1.0f, (u - 0.18f) / 0.82f);
                    label.transform.localScale = Vector3.one * pop;
                    label.color = new Color(1f, 0.22f, 0.12f, alpha);
                }
                yield return null;
            }
            if (holder != null) Destroy(holder);
        }

        private IEnumerator AnimateSkyMoodRoutine(Color targetColor, float targetDensity, float holdSeconds, float blendOutSeconds)
        {
            RenderSettings.fog = true;
            float blendIn = 0.22f;
            Color startCol = RenderSettings.fogColor;
            float startDens = RenderSettings.fogDensity;

            for (float t = 0f; t < blendIn; t += Time.unscaledDeltaTime)
            {
                float u = Mathf.Clamp01(t / blendIn);
                RenderSettings.fogColor = Color.Lerp(startCol, targetColor, u);
                RenderSettings.fogDensity = Mathf.Lerp(startDens, targetDensity, u);
                yield return null;
            }
            RenderSettings.fogColor = targetColor;
            RenderSettings.fogDensity = targetDensity;

            yield return new WaitForSecondsRealtime(holdSeconds);

            for (float t = 0f; t < blendOutSeconds; t += Time.unscaledDeltaTime)
            {
                float u = Mathf.Clamp01(t / blendOutSeconds);
                RenderSettings.fogColor = Color.Lerp(targetColor, _savedFogColor, u);
                RenderSettings.fogDensity = Mathf.Lerp(targetDensity, _savedFogDensity, u);
                yield return null;
            }
            RestoreSavedSkyMood();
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
            if (_additiveLineMat == null || _mandalaQuadMat == null || _domeMat == null || _flamePuffMat == null || _dustRingMat == null || _sparkNeedleMat == null)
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
            AssignMap(_additiveLineMat, Resources.Load<Texture2D>(BeamRayResourcePath));

            _mandalaTexture = Resources.Load<Texture2D>(MandalaResourcePath);
            _mandalaQuadMat = CreateAdditiveMaterial(additiveShader, Color.white);
            AssignMap(_mandalaQuadMat, _mandalaTexture);

            _flamePuffMat = CreateAdditiveMaterial(additiveShader, Color.white);
            AssignMap(_flamePuffMat, Resources.Load<Texture2D>(FlamePuffResourcePath));

            _smokePuffMat = CreateAlphaBlendMaterial(additiveShader, Color.white);
            AssignMap(_smokePuffMat, Resources.Load<Texture2D>(FlamePuffResourcePath));

            _dustRingMat = CreateAlphaBlendMaterial(additiveShader, Color.white);
            AssignMap(_dustRingMat, Resources.Load<Texture2D>(DustRingResourcePath));

            _sparkNeedleMat = CreateAdditiveMaterial(additiveShader, Color.white);
            AssignMap(_sparkNeedleMat, Resources.Load<Texture2D>(SparkNeedleResourcePath));

            _slashRibbonMat = CreateAdditiveMaterial(additiveShader, Color.white);
            AssignMap(_slashRibbonMat, Resources.Load<Texture2D>(SlashArcResourcePath));

            Shader litShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Universal Render Pipeline/Unlit") ?? additiveShader;
            _debrisMat = new Material(litShader);
            _debrisMat.color = new Color(0.42f, 0.34f, 0.27f, 1f);
            if (_debrisMat.HasProperty(BaseColorId)) _debrisMat.SetColor(BaseColorId, new Color(0.42f, 0.34f, 0.27f, 1f));
            if (_debrisMat.HasProperty("_Smoothness")) _debrisMat.SetFloat("_Smoothness", 0.12f);

            Shader transparentShader = Shader.Find("Universal Render Pipeline/Unlit") ?? additiveShader;
            _domeMat = CreateAdditiveMaterial(transparentShader, new Color(0.55f, 0.88f, 1f, 0.35f));
        }

        private static void AssignMap(Material mat, Texture2D tex)
        {
            if (mat == null || tex == null) return;
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
        }

        private static Material CreateAlphaBlendMaterial(Shader shader, Color tint)
        {
            Material mat = new Material(shader);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f); // Alpha blend
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", (float)CullMode.Off);
            mat.renderQueue = 3140;
            mat.color = tint;
            if (mat.HasProperty(BaseColorId)) mat.SetColor(BaseColorId, tint);
            return mat;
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
