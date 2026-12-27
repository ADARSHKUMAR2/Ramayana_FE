using UnityEngine;
using UnityEngine.Rendering;

namespace Source.UI
{
    // Camera-facing combat cues drawn by URP alongside Effekseer's finer effects.
    // Three shared world-space systems serve the entire duel, including all five bolts.
    internal sealed class LankaDuelParticles
    {
        internal static readonly Color Fire = new Color(1f, .045f, .012f);
        internal static readonly Color Gold = new Color(1f, .54f, .025f);
        readonly ParticleSystem light, rings, sparks;
        readonly Material[] materials = new Material[3];
        readonly Camera lens;
        readonly Transform root;

        public LankaDuelParticles(Transform owner, Camera camera)
        {
            lens = camera;
            var shader = Resources.Load<Shader>("VFX/LankaDuel");
            root = new GameObject("Duel • particle layers").transform;
            root.SetParent(owner, false);
            root.gameObject.SetActive(false);
            light = Layer("Flare", 0, 256, shader);
            rings = Layer("Shockwave", 1, 24, shader);
            sparks = Layer("Sparks", 2, 240, shader);
            root.gameObject.SetActive(true);
            light.Play();
            rings.Play();
            sparks.Play();
        }

        ParticleSystem Layer(string label, int shape, int limit, Shader shader)
        {
            var obj = new GameObject(label);
            obj.transform.SetParent(root, false);
            var ps = obj.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            main.maxParticles = limit;
            main.gravityModifier = shape == 2 ? .48f : 0;
            var emission = ps.emission;
            emission.enabled = false;
            var origin = ps.shape;
            origin.enabled = false;

            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, shape == 1
                ? AnimationCurve.EaseInOut(0,.15f,1,1)
                : AnimationCurve.Linear(0,1,1,.1f));
            var fade = ps.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white,0), new GradientColorKey(Color.white,1) },
                new[] { new GradientAlphaKey(1,0), new GradientAlphaKey(.92f,.28f), new GradientAlphaKey(0,1) });
            fade.color = gradient;

            var mat = materials[shape] = new Material(shader) { name = "Lanka • " + label };
            mat.SetFloat("_Shape", shape);
            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.sortingOrder = shape == 2 ? 2 : 1;
            if (shape == 2)
            {
                renderer.renderMode = ParticleSystemRenderMode.Stretch;
                renderer.velocityScale = .075f;
                renderer.lengthScale = 1.6f;
            }
            return ps;
        }

        static void Emit(ParticleSystem layer, Vector3 p, Vector3 velocity, Color color, float size, float life)
        {
            var particle = new ParticleSystem.EmitParams
            {
                position = p, velocity = velocity, startColor = color,
                startSize = size, startLifetime = life
            };
            layer.Emit(particle, 1);
        }

        // Maintain a readable silhouette in the wide arena shot. In close-ups
        // avoid covering the subject with the same world-sized flash.
        float SizeAt(Vector3 point) =>
            Mathf.Clamp(Vector3.Distance(lens.transform.position, point) * .055f, .28f, 1.9f);

        public void Impact(Vector3 point, Color color, float strength = 1)
        {
            float scale = SizeAt(point) * strength;
            var eye = lens.transform;
            // The target is the centre of a body. Lift the flash clear of its mesh.
            var p = Vector3.MoveTowards(point, eye.position, Mathf.Min(.55f, scale * .5f));
            Emit(light, p, Vector3.zero, color, 2.2f * scale, .32f);
            Emit(rings, p, Vector3.zero, color, 3.1f * scale, .43f);
            int count = Mathf.CeilToInt(20 * strength);
            for (int i = 0; i < count; i++)
            {
                float angle = i * 2.399963f; // golden angle
                var direction = eye.right * Mathf.Cos(angle) + eye.up * Mathf.Sin(angle);
                float speed = (2.2f + (i * 7 % 11) * .38f) * scale;
                Emit(sparks, p, direction * speed - eye.forward * .8f,
                    i % 3 == 0 ? Color.Lerp(color, Color.white, .42f) : color,
                    scale * .112f, .32f + .045f * (i % 5));
            }
        }

        public void Charge(Vector3 point, float progress, Color color)
        {
            float scale = SizeAt(point);
            var eye = lens.transform;
            float a = progress * Mathf.PI * 3;
            var offset = (eye.right * Mathf.Cos(a) + eye.up * Mathf.Sin(a)) * scale * (1 - progress * .75f);
            Emit(light, point, Vector3.zero, color, (.4f + progress * .55f) * scale, .085f);
            Emit(sparks, point + offset, -offset * 4, color, .1f * scale, .22f);
            Emit(sparks, point - offset, offset * 4, color, .1f * scale, .22f);
        }

        public void Fly(Transform projectile, Vector3 next, Color color)
        {
            var previous = projectile.position;
            projectile.position = next;
            float scale = SizeAt(next);
            // Sample the path, so lower frame rates don't turn the trail into a dotted line.
            int steps = Mathf.Clamp(Mathf.CeilToInt(Vector3.Distance(next,previous) / (.27f * scale)), 1, 12);
            for (int i = 1; i <= steps; i++)
                Emit(light, Vector3.Lerp(previous,next,i/(float)steps), Vector3.zero, color, .6f * scale, .145f);
        }

        public void Clear()
        {
            light.Clear();
            rings.Clear();
            sparks.Clear();
        }

        public void Dispose()
        {
            foreach (var mat in materials) Object.Destroy(mat);
            if (root) Object.Destroy(root.gameObject);
        }
    }
}
