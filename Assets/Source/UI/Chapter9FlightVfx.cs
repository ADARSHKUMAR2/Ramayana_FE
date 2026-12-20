using System.Collections.Generic;
using Source.Combat;
using UnityEngine;
using UnityEngine.Rendering;

namespace Source.UI
{
    /// <summary>
    /// Upgrades Chapter IX (The Great Leap) golden Ocean Wind passage rings,
    /// crimson spinning Storm vortex obstacles, violet Shadow Seals, the landing/cliff
    /// beacon, and Hanuman's Vayu flight/dash aura with rich daytime-readable particles,
    /// counter-rotating mandala portals, proximity warning flares, and burst impacts.
    /// </summary>
    public sealed class Chapter9FlightVfx : MonoBehaviour
    {
        private const string PuffPath = "VFX/Effekseer/Textures/fx_flame_puff";
        private const string DustRingPath = "VFX/Effekseer/Textures/fx_dust_ring";
        private const string ShockRingPath = "VFX/Effekseer/Textures/fx_shockwave_ring";
        private const string SparkNeedlePath = "VFX/Effekseer/Textures/fx_spark_needle";
        private const string SparkStreakPath = "VFX/Effekseer/Textures/fx_spark_streak";
        private const string EmberPetalPath = "VFX/Effekseer/Textures/fx_ember_petal";
        private const string BeamRayPath = "VFX/Effekseer/Textures/fx_beam_ray";
        private const string SolarPortalPath = "VFX/Effekseer/Textures/SuryaBowPortal";
        private const string DemonMandalaPath = "VFX/Effekseer/Textures/RakshasaDemonMandala";

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private Chapter9GreatLeap _chapter;
        private readonly List<Material> _ownedMaterials = new();
        private readonly List<RingVisual> _passageVisuals = new();
        private readonly List<StormVisual> _stormVisuals = new();
        private ParticleSystem _heroAura;
        private ParticleSystem _heroWindStreaks;
        private Transform _beaconPillar;
        private Renderer _beaconPillarRend;
        private Mesh _quadMesh;
        private float _time;
        private float _shakeTimer;
        private float _shakeStrength;

        private Material _goldAddMat, _goldAlphaMat, _goldPortalMat, _goldPulseMat, _sparkStreakMat;
        private Material _stormSmokeMat, _stormFireMat, _stormCoreMat, _stormSparkMat;
        private Material _sealSmokeMat, _sealGlowMat, _sealPortalMat, _sealSparkMat;
        private Material _beaconPillarMat, _dustBurstMat;

        private struct RingVisual
        {
            public Transform Root;
            public Transform Portal;
            public Transform PulseRing;
            public Renderer PulseRend;
            public Light GlowLight;
            public bool IsSeal;
            public float PhaseOffset;
            public float BaseRadius;
        }

        private struct StormVisual
        {
            public Transform Root;
            public Transform CoreQuad;
            public Transform OuterPulse;
            public Renderer OuterPulseRend;
            public Light ThreatLight;
            public float PhaseOffset;
            public float BaseRadius;
        }

        public static Chapter9FlightVfx Install(Chapter9GreatLeap chapter)
        {
            if (chapter == null) return null;
            if (!chapter.TryGetComponent<Chapter9FlightVfx>(out var vfx))
            {
                vfx = chapter.gameObject.AddComponent<Chapter9FlightVfx>();
            }
            vfx.Initialize(chapter);
            return vfx;
        }

        private void Initialize(Chapter9GreatLeap chapter)
        {
            if (_chapter != null) return;
            _chapter = chapter;
            BuildSharedAssets();
            DecoratePassages();
            DecorateStorms();
            DecorateBeacon();
            AttachHeroFlightAura();
        }

        private Material CreateParticleMat(string resourcePath, Color tint, bool additive)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null) shader = Shader.Find("Particles/Standard Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");

            var mat = new Material(shader) { hideFlags = HideFlags.DontSave };
            Texture2D tex = Resources.Load<Texture2D>(resourcePath);
            if (tex != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            }
            if (mat.HasProperty(BaseColorId)) mat.SetColor(BaseColorId, tint);
            if (mat.HasProperty(ColorId)) mat.SetColor(ColorId, tint);

            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", additive ? 2f : 0f);
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.renderQueue = (int)RenderQueue.Transparent + (additive ? 20 : 10);

            _ownedMaterials.Add(mat);
            return mat;
        }

        private Material CreateUnlitQuadMat(string resourcePath, Color tint, bool additive)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            var mat = new Material(shader) { hideFlags = HideFlags.DontSave };
            Texture2D tex = Resources.Load<Texture2D>(resourcePath);
            if (tex != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            }
            if (mat.HasProperty(BaseColorId)) mat.SetColor(BaseColorId, tint);
            if (mat.HasProperty(ColorId)) mat.SetColor(ColorId, tint);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", additive ? 2f : 0f);
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.renderQueue = (int)RenderQueue.Transparent + (additive ? 30 : 15);
            _ownedMaterials.Add(mat);
            return mat;
        }

        private void BuildSharedAssets()
        {
            var tmp = GameObject.CreatePrimitive(PrimitiveType.Quad);
            _quadMesh = tmp.GetComponent<MeshFilter>().sharedMesh;
            Destroy(tmp);

            // Golden Ocean Wind passage materials (rich amber core reads vividly over pale sky!)
            _goldAddMat = CreateParticleMat(EmberPetalPath, new Color(1.0f, 0.84f, 0.28f, 1.0f), additive: true);
            _goldAlphaMat = CreateParticleMat(PuffPath, new Color(0.95f, 0.56f, 0.08f, 0.45f), additive: false);
            _goldPortalMat = CreateUnlitQuadMat(SolarPortalPath, new Color(1.0f, 0.80f, 0.26f, 0.44f), additive: true);
            _goldPulseMat = CreateUnlitQuadMat(ShockRingPath, new Color(1.0f, 0.68f, 0.14f, 0.82f), additive: false);
            _sparkStreakMat = CreateParticleMat(SparkStreakPath, new Color(1.0f, 0.90f, 0.46f, 0.95f), additive: true);

            // Crimson Storm Vortex materials (dark smoky core gives strong daylight contrast!)
            _stormSmokeMat = CreateParticleMat(PuffPath, new Color(0.24f, 0.03f, 0.04f, 0.78f), additive: false);
            _stormFireMat = CreateParticleMat(PuffPath, new Color(1.0f, 0.26f, 0.04f, 0.90f), additive: true);
            _stormCoreMat = CreateUnlitQuadMat(DemonMandalaPath, new Color(1.0f, 0.22f, 0.08f, 0.88f), additive: true);
            _stormSparkMat = CreateParticleMat(SparkNeedlePath, new Color(1.0f, 0.62f, 0.18f, 1.0f), additive: true);

            // Violet Shadow Seal materials
            _sealSmokeMat = CreateParticleMat(PuffPath, new Color(0.18f, 0.05f, 0.34f, 0.72f), additive: false);
            _sealGlowMat = CreateParticleMat(EmberPetalPath, new Color(0.84f, 0.38f, 1.0f, 0.95f), additive: true);
            _sealPortalMat = CreateUnlitQuadMat(DemonMandalaPath, new Color(0.76f, 0.26f, 1.0f, 0.84f), additive: true);
            _sealSparkMat = CreateParticleMat(SparkNeedlePath, new Color(0.95f, 0.52f, 1.0f, 1.0f), additive: true);

            // Beacon & Dash Burst
            _beaconPillarMat = CreateUnlitQuadMat(BeamRayPath, new Color(1.0f, 0.84f, 0.30f, 0.58f), additive: true);
            _dustBurstMat = CreateUnlitQuadMat(DustRingPath, new Color(1.0f, 0.86f, 0.42f, 0.88f), additive: false);
        }

        private GameObject MakeQuad(string name, Transform parent, Material mat, float scale, Vector3 localPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = Vector3.one * scale;
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = _quadMesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return go;
        }

        private void DecoratePassages()
        {
            if (_chapter.passages == null) return;
            for (int i = 0; i < _chapter.passages.Length; i++)
            {
                var ring = _chapter.passages[i];
                if (ring == null) continue;
                bool isSeal = i >= _chapter.firstSeal;
                float radius = 3.6f;

                var portal = MakeQuad(
                    isSeal ? "VfxSealPortal" : "VfxWindPortal",
                    ring,
                    isSeal ? _sealPortalMat : _goldPortalMat,
                    isSeal ? radius * 1.95f : radius * 2.05f,
                    Vector3.zero);

                var pulse = MakeQuad(
                    "VfxPulseRing",
                    ring,
                    isSeal ? _sealPortalMat : _goldPulseMat,
                    radius * 2.15f,
                    new Vector3(0f, 0f, -0.15f));

                CreateRimOrbitEmitter(
                    ring,
                    "VfxRimOrbits",
                    radius,
                    isSeal ? _sealGlowMat : _goldAddMat,
                    isSeal ? new Color(0.86f, 0.42f, 1.0f, 1f) : new Color(1.0f, 0.88f, 0.34f, 1f),
                    isSeal ? new Color(0.45f, 0.10f, 0.85f, 0f) : new Color(1.0f, 0.46f, 0.08f, 0f),
                    rate: isSeal ? 42f : 36f,
                    orbitalSpeed: isSeal ? -3.4f : 2.6f,
                    sizeMin: 0.35f,
                    sizeMax: 0.72f,
                    lifetime: 1.45f);

                CreateRimMistEmitter(
                    ring,
                    "VfxRimMist",
                    radius * 0.96f,
                    isSeal ? _sealSmokeMat : _goldAlphaMat,
                    rate: isSeal ? 24f : 16f,
                    orbitalSpeed: isSeal ? -2.2f : 1.5f,
                    sizeMin: 1.4f,
                    sizeMax: 2.4f,
                    lifetime: 1.8f);

                CreateWindTunnelEmitter(ring, isSeal, radius);

                var lightGo = new GameObject("VfxRingLight");
                lightGo.transform.SetParent(ring, false);
                var light = lightGo.AddComponent<Light>();
                light.type = LightType.Point;
                light.range = 14f;
                light.intensity = isSeal ? 3.2f : 2.4f;
                light.color = isSeal ? new Color(0.75f, 0.28f, 1f) : new Color(1f, 0.78f, 0.28f);

                _passageVisuals.Add(new RingVisual
                {
                    Root = ring,
                    Portal = portal.transform,
                    PulseRing = pulse.transform,
                    PulseRend = pulse.GetComponent<Renderer>(),
                    GlowLight = light,
                    IsSeal = isSeal,
                    PhaseOffset = i * 1.13f,
                    BaseRadius = radius
                });
            }
        }

        private void DecorateStorms()
        {
            if (_chapter.storms == null) return;
            for (int i = 0; i < _chapter.storms.Length; i++)
            {
                var storm = _chapter.storms[i];
                if (storm == null) continue;
                float radius = 4.6f;

                var core = MakeQuad("VfxStormCore", storm, _stormCoreMat, radius * 1.85f, new Vector3(0f, 0f, 0.1f));
                var outer = MakeQuad("VfxStormPulse", storm, _stormCoreMat, radius * 2.25f, new Vector3(0f, 0f, -0.2f));

                CreateRimMistEmitter(
                    storm,
                    "VfxStormDarkSmoke",
                    radius * 0.74f,
                    _stormSmokeMat,
                    rate: 36f,
                    orbitalSpeed: -4.2f,
                    sizeMin: 2.4f,
                    sizeMax: 4.2f,
                    lifetime: 1.55f);

                CreateRimMistEmitter(
                    storm,
                    "VfxStormEmbers",
                    radius * 0.56f,
                    _stormFireMat,
                    rate: 32f,
                    orbitalSpeed: -5.4f,
                    sizeMin: 1.6f,
                    sizeMax: 2.9f,
                    lifetime: 0.95f);

                CreateStormSparkDebris(storm, radius);

                var lightGo = new GameObject("VfxStormLight");
                lightGo.transform.SetParent(storm, false);
                var light = lightGo.AddComponent<Light>();
                light.type = LightType.Point;
                light.range = 16f;
                light.intensity = 3.5f;
                light.color = new Color(1f, 0.22f, 0.08f);

                _stormVisuals.Add(new StormVisual
                {
                    Root = storm,
                    CoreQuad = core.transform,
                    OuterPulse = outer.transform,
                    OuterPulseRend = outer.GetComponent<Renderer>(),
                    ThreatLight = light,
                    PhaseOffset = i * 0.91f,
                    BaseRadius = radius
                });
            }
        }

        private void DecorateBeacon()
        {
            if (_chapter.beacon == null) return;
            var beacon = _chapter.beacon;

            var pillar = new GameObject("VfxBeaconPillar");
            pillar.transform.SetParent(beacon, false);
            pillar.transform.localPosition = new Vector3(0f, 0f, -9f);
            pillar.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            pillar.transform.localScale = new Vector3(2.8f, 18f, 1f);
            var mf = pillar.AddComponent<MeshFilter>();
            mf.sharedMesh = _quadMesh;
            var mr = pillar.AddComponent<MeshRenderer>();
            mr.sharedMaterial = _beaconPillarMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            _beaconPillar = pillar.transform;
            _beaconPillarRend = mr;

            var psGo = new GameObject("VfxBeaconMotes");
            psGo.transform.SetParent(beacon, false);
            psGo.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            var ps = psGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 2.4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.2f, 4.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.28f, 0.56f);
            main.startColor = new Color(1f, 0.86f, 0.30f, 0.95f);
            main.maxParticles = 45;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = ps.emission;
            emission.rateOverTime = 20f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 1.9f;
            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = _goldAddMat;
        }

        private void AttachHeroFlightAura()
        {
            if (_chapter.hero == null) return;
            var t = _chapter.hero.transform;

            var auraGo = new GameObject("VfxVayuAura");
            auraGo.transform.SetParent(t, false);
            auraGo.transform.localPosition = new Vector3(0f, 1.0f, -0.3f);
            _heroAura = auraGo.AddComponent<ParticleSystem>();
            var main = _heroAura.main;
            main.loop = true;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.72f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 2.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.58f);
            main.startColor = new Color(1f, 0.82f, 0.28f, 0.92f);
            main.maxParticles = 60;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = _heroAura.emission;
            em.rateOverTime = 28f;
            var sh = _heroAura.shape;
            sh.shapeType = ParticleSystemShapeType.Sphere;
            sh.radius = 0.75f;
            var col = _heroAura.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(new Color(1f, 0.95f, 0.65f), 0f), new GradientColorKey(new Color(1f, 0.45f, 0.08f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;
            _heroAura.GetComponent<ParticleSystemRenderer>().sharedMaterial = _goldAddMat;

            var streakGo = new GameObject("VfxVayuStreaks");
            streakGo.transform.SetParent(t, false);
            streakGo.transform.localPosition = new Vector3(0f, 1.0f, 2.0f);
            _heroWindStreaks = streakGo.AddComponent<ParticleSystem>();
            var sm = _heroWindStreaks.main;
            sm.loop = true;
            sm.playOnAwake = false;
            sm.startLifetime = 0.36f;
            sm.startSpeed = 14f;
            sm.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.18f);
            sm.startColor = new Color(1f, 0.92f, 0.68f, 0.75f);
            sm.maxParticles = 40;
            sm.simulationSpace = ParticleSystemSimulationSpace.World;
            var sem = _heroWindStreaks.emission;
            sem.rateOverTime = 22f;
            var ssh = _heroWindStreaks.shape;
            ssh.shapeType = ParticleSystemShapeType.Donut;
            ssh.radius = 2.4f;
            ssh.donutRadius = 0.8f;
            ssh.rotation = new Vector3(0f, 180f, 0f);
            var srend = _heroWindStreaks.GetComponent<ParticleSystemRenderer>();
            srend.renderMode = ParticleSystemRenderMode.Stretch;
            srend.lengthScale = 4.2f;
            srend.velocityScale = 0.08f;
            srend.sharedMaterial = _sparkStreakMat;
        }

        private ParticleSystem CreateRimOrbitEmitter(
            Transform parent, string name, float radius, Material mat,
            Color startCol, Color endCol, float rate, float orbitalSpeed,
            float sizeMin, float sizeMax, float lifetime)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = lifetime;
            main.startSpeed = 0.15f;
            main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.maxParticles = 70;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;

            var em = ps.emission;
            em.rateOverTime = rate;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = radius;
            shape.radiusThickness = 0.08f;

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.orbitalZ = orbitalSpeed;
            vel.radial = -0.35f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(startCol, 0f), new GradientColorKey(endCol, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;

            var rend = ps.GetComponent<ParticleSystemRenderer>();
            rend.sharedMaterial = mat;
            rend.shadowCastingMode = ShadowCastingMode.Off;
            return ps;
        }

        private ParticleSystem CreateRimMistEmitter(
            Transform parent, string name, float radius, Material mat,
            float rate, float orbitalSpeed, float sizeMin, float sizeMax, float lifetime)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = lifetime;
            main.startSpeed = 0.25f;
            main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.maxParticles = 56;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;

            var em = ps.emission;
            em.rateOverTime = rate;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = radius;
            shape.radiusThickness = 0.35f;

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.orbitalZ = orbitalSpeed;
            vel.radial = -0.45f;

            var rot = ps.rotationOverLifetime;
            rot.enabled = true;
            rot.z = new ParticleSystem.MinMaxCurve(-1.8f, 1.8f);

            var sz = ps.sizeOverLifetime;
            sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.45f, 1f, 1.35f));

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.95f, 0.22f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;

            var rend = ps.GetComponent<ParticleSystemRenderer>();
            rend.sharedMaterial = mat;
            rend.shadowCastingMode = ShadowCastingMode.Off;
            return ps;
        }

        private void CreateWindTunnelEmitter(Transform parent, bool isSeal, float radius)
        {
            var go = new GameObject("VfxWindTunnel");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, 0f, 2.2f);
            go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = 0.65f;
            main.startSpeed = isSeal ? 9f : 12f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.10f, 0.24f);
            main.startColor = isSeal ? new Color(0.86f, 0.42f, 1f, 0.85f) : new Color(1f, 0.88f, 0.44f, 0.85f);
            main.maxParticles = 38;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;

            var em = ps.emission;
            em.rateOverTime = 26f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = radius * 0.92f;
            shape.radiusThickness = 0.12f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;

            var rend = ps.GetComponent<ParticleSystemRenderer>();
            rend.renderMode = ParticleSystemRenderMode.Stretch;
            rend.lengthScale = 3.6f;
            rend.velocityScale = 0.08f;
            rend.sharedMaterial = isSeal ? _sealSparkMat : _sparkStreakMat;
            rend.shadowCastingMode = ShadowCastingMode.Off;
        }

        private void CreateStormSparkDebris(Transform parent, float radius)
        {
            var go = new GameObject("VfxStormSparks");
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.85f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.4f, 3.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.34f);
            main.startColor = new Color(1f, 0.56f, 0.16f, 1f);
            main.maxParticles = 54;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;

            var em = ps.emission;
            em.rateOverTime = 42f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = radius * 0.88f;
            shape.radiusThickness = 0.25f;

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.orbitalZ = -7.5f;
            vel.radial = 1.6f;

            var rend = ps.GetComponent<ParticleSystemRenderer>();
            rend.renderMode = ParticleSystemRenderMode.Stretch;
            rend.lengthScale = 2.6f;
            rend.velocityScale = 0.10f;
            rend.sharedMaterial = _stormSparkMat;
            rend.shadowCastingMode = ShadowCastingMode.Off;
        }

        public void TickFlight(float dt, Vector3 heroPos, bool flying, bool dashing)
        {
            _time += dt;
            if (_heroAura != null)
            {
                if (flying && !_heroAura.isPlaying) _heroAura.Play();
                else if (!flying && _heroAura.isPlaying) _heroAura.Stop();
                var em = _heroAura.emission;
                em.rateOverTime = dashing ? 75f : 28f;
            }
            if (_heroWindStreaks != null)
            {
                if (flying && !_heroWindStreaks.isPlaying) _heroWindStreaks.Play();
                else if (!flying && _heroWindStreaks.isPlaying) _heroWindStreaks.Stop();
                var em = _heroWindStreaks.emission;
                em.rateOverTime = dashing ? 65f : 22f;
            }

            var mpb = new MaterialPropertyBlock();
            foreach (var v in _passageVisuals)
            {
                if (v.Root == null || !v.Root.gameObject.activeInHierarchy) continue;
                float t = _time + v.PhaseOffset;
                if (v.Portal != null)
                {
                    v.Portal.Rotate(0f, 0f, (v.IsSeal ? -68f : -36f) * dt, Space.Self);
                    float breath = 1f + 0.055f * Mathf.Sin(t * (v.IsSeal ? 4.4f : 2.6f));
                    v.Portal.localScale = Vector3.one * (v.BaseRadius * (v.IsSeal ? 1.95f : 2.05f) * breath);
                }
                if (v.PulseRing != null && v.PulseRend != null)
                {
                    float u = Mathf.Repeat(t * (v.IsSeal ? 0.92f : 0.72f), 1f);
                    float s = v.BaseRadius * Mathf.Lerp(1.65f, 3.05f, u);
                    v.PulseRing.localScale = Vector3.one * s;
                    Color baseCol = v.IsSeal ? new Color(0.76f, 0.24f, 1f) : new Color(1f, 0.70f, 0.16f);
                    Color c = new Color(baseCol.r, baseCol.g, baseCol.b, (1f - u) * (1f - u) * 0.78f);
                    mpb.SetColor(BaseColorId, c);
                    mpb.SetColor(ColorId, c);
                    v.PulseRend.SetPropertyBlock(mpb);
                }
                if (v.GlowLight != null)
                {
                    v.GlowLight.intensity = (v.IsSeal ? 3.2f : 2.4f) + 0.8f * Mathf.Sin(t * 3.8f);
                }
            }

            foreach (var s in _stormVisuals)
            {
                if (s.Root == null || !s.Root.gameObject.activeInHierarchy) continue;
                float t = _time + s.PhaseOffset;
                float dist = Vector3.Distance(s.Root.position, heroPos + Vector3.up);
                float danger = flying ? Mathf.InverseLerp(24f, 8f, dist) : 0f;

                if (s.CoreQuad != null)
                {
                    s.CoreQuad.Rotate(0f, 0f, -(95f + danger * 130f) * dt, Space.Self);
                    float sc = s.BaseRadius * (1.82f + 0.12f * Mathf.Sin(t * (5f + danger * 6f)) + danger * 0.18f);
                    s.CoreQuad.localScale = Vector3.one * sc;
                }
                if (s.OuterPulse != null && s.OuterPulseRend != null)
                {
                    float u = Mathf.Repeat(t * (0.85f + danger * 0.7f), 1f);
                    s.OuterPulse.localScale = Vector3.one * (s.BaseRadius * Mathf.Lerp(1.65f, 3.1f + danger * 0.35f, u));
                    Color c = new Color(1f, 0.14f + danger * 0.18f, 0.04f, (1f - u) * (0.68f + danger * 0.32f));
                    mpb.SetColor(BaseColorId, c);
                    mpb.SetColor(ColorId, c);
                    s.OuterPulseRend.SetPropertyBlock(mpb);
                }
                if (s.ThreatLight != null)
                {
                    s.ThreatLight.intensity = 3.2f + danger * 4.5f + Mathf.Sin(t * 14f) * 0.9f;
                }
            }

            if (_beaconPillar != null && _beaconPillarRend != null && _chapter.beacon != null && _chapter.beacon.gameObject.activeInHierarchy)
            {
                float alpha = 0.42f + 0.18f * Mathf.Sin(_time * 3.1f);
                Color bc = new Color(1f, 0.85f, 0.30f, alpha);
                mpb.SetColor(BaseColorId, bc);
                mpb.SetColor(ColorId, bc);
                _beaconPillarRend.SetPropertyBlock(mpb);
                _beaconPillar.Rotate(0f, 38f * dt, 0f, Space.Self);
            }

            if (_shakeTimer > 0f && _chapter.lens != null)
            {
                _shakeTimer -= dt;
                float k = Mathf.Clamp01(_shakeTimer / 0.25f) * _shakeStrength;
                _chapter.lens.transform.position += Random.insideUnitSphere * k;
            }
        }

        public void OnLaunch(Vector3 pos)
        {
            SpawnShockRingBurst(pos + Vector3.up, new Color(1f, 0.84f, 0.28f, 0.95f), 2f, 11f, 0.55f);
            DivineCombatVfxRuntime.Instance.SpawnDirectionalSparkShower(
                pos + Vector3.up, Vector3.up, Color.white, new Color(1f, 0.72f, 0.16f), 26, 12f, 0.45f);
            TriggerShake(0.28f, 0.32f);
        }

        public void OnDash(Vector3 pos, Vector3 forward)
        {
            var ring = MakeQuad("VfxDashRing", null, _dustBurstMat, 1.5f, pos + Vector3.up - forward * 0.6f);
            ring.transform.rotation = Quaternion.LookRotation(forward.sqrMagnitude > 0.01f ? forward : Vector3.forward);
            StartCoroutine(AnimateBurstQuad(ring, new Color(1f, 0.90f, 0.42f, 0.92f), 1.4f, 7.2f, 0.38f));
            DivineCombatVfxRuntime.Instance.SpawnDirectionalSparkShower(
                pos + Vector3.up, -forward, Color.white, new Color(1f, 0.76f, 0.22f), 16, 11f, 0.30f);
            TriggerShake(0.14f, 0.14f);
        }

        public void OnPassageCleared(Vector3 pos, bool isSeal)
        {
            if (isSeal)
            {
                SpawnShockRingBurst(pos, new Color(0.84f, 0.32f, 1f, 0.95f), 2.5f, 14f, 0.52f);
                SpawnShockRingBurst(pos, new Color(1f, 0.88f, 0.36f, 0.9f), 1.8f, 11f, 0.42f);
                DivineCombatVfxRuntime.Instance.SpawnDirectionalSparkShower(
                    pos, Vector3.back, Color.white, new Color(0.86f, 0.32f, 1f), 32, 16f, 0.52f);
                DivineCombatVfxRuntime.Instance.SpawnParryClash(pos, new Color(0.86f, 0.42f, 1f));
                TriggerShake(0.24f, 0.28f);
            }
            else
            {
                SpawnShockRingBurst(pos, new Color(1f, 0.82f, 0.26f, 0.95f), 2.2f, 12.5f, 0.48f);
                DivineCombatVfxRuntime.Instance.SpawnDirectionalSparkShower(
                    pos, Vector3.back, Color.white, new Color(1f, 0.74f, 0.16f), 24, 13f, 0.44f);
                TriggerShake(0.16f, 0.14f);
            }
        }

        public void OnStormHit(Vector3 pos)
        {
            SpawnShockRingBurst(pos, new Color(1f, 0.20f, 0.05f, 0.95f), 2.2f, 14f, 0.46f);
            DivineCombatVfxRuntime.Instance.SpawnHeavyGroundSlam(pos, 5.2f, new Color(1f, 0.22f, 0.06f), withDebris: false);
            DivineCombatVfxRuntime.Instance.SpawnDirectionalSparkShower(
                pos, Vector3.back, new Color(1f, 0.9f, 0.45f), new Color(1f, 0.14f, 0.04f), 34, 17f, 0.50f);
            TriggerShake(0.32f, 0.42f);
        }

        public void OnLanded(Vector3 pos)
        {
            SpawnShockRingBurst(pos + Vector3.up * 0.25f, new Color(1f, 0.86f, 0.32f, 0.95f), 1.6f, 13f, 0.65f, horizontal: true);
            DivineCombatVfxRuntime.Instance.SpawnDirectionalSparkShower(
                pos + Vector3.up * 0.4f, Vector3.up, Color.white, new Color(1f, 0.78f, 0.20f), 28, 10f, 0.55f);
            TriggerShake(0.24f, 0.22f);
        }

        private void TriggerShake(float duration, float strength)
        {
            _shakeTimer = Mathf.Max(_shakeTimer, duration);
            _shakeStrength = Mathf.Max(_shakeStrength, strength);
        }

        private void SpawnShockRingBurst(Vector3 pos, Color color, float startScale, float endScale, float duration, bool horizontal = false)
        {
            var go = MakeQuad("VfxBurstRing", null, _goldPulseMat, startScale, pos);
            if (horizontal) go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            else if (_chapter.lens != null) go.transform.rotation = Quaternion.LookRotation(_chapter.lens.transform.forward);
            StartCoroutine(AnimateBurstQuad(go, color, startScale, endScale, duration));
        }

        private System.Collections.IEnumerator AnimateBurstQuad(GameObject go, Color color, float startScale, float endScale, float duration)
        {
            var rend = go.GetComponent<Renderer>();
            var mpb = new MaterialPropertyBlock();
            float t = 0f;
            while (t < duration && go != null)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / Mathf.Max(0.01f, duration));
                float ease = 1f - Mathf.Pow(1f - u, 2.5f);
                go.transform.localScale = Vector3.one * Mathf.Lerp(startScale, endScale, ease);
                Color c = new Color(color.r, color.g, color.b, (1f - u) * color.a);
                mpb.SetColor(BaseColorId, c);
                mpb.SetColor(ColorId, c);
                if (rend != null) rend.SetPropertyBlock(mpb);
                yield return null;
            }
            if (go != null) Destroy(go);
        }

        private void OnDestroy()
        {
            foreach (var mat in _ownedMaterials)
            {
                if (mat != null) Destroy(mat);
            }
            _ownedMaterials.Clear();
        }
    }
}
