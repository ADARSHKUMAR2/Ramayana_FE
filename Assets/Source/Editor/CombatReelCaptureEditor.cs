using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Source.Editor
{
    public static class CombatReelCaptureEditor
    {
        private const int Width = 1080;
        private const int Height = 1920;
        private const int Fps = 30;
        private const string BaseOutDir = "/Users/adarsh/Ramayana_FE/Trailer/CombatReel/Frames";

        private static Material _addGlowMat;
        private static Material _addRingMat;
        private static Material _addBeamMat;
        private static Material _addGuardMat;
        private static Material _addSparkMat;
        private static Material _debrisMat;
        private static Texture2D _glowTex;
        private static Texture2D _ringTex;
        private static Texture2D _beamTex;
        private static Texture2D _sparkTex;
        private static Mesh _quadMesh;
        private static Mesh _cubeMesh;
        private static Transform _fxRoot;
        private static Camera _activeCam;
        private static readonly List<GameObject> _frameTrash = new List<GameObject>();

        private static void EnsureResources()
        {
            if (_quadMesh == null) _quadMesh = GetBuiltinMesh(PrimitiveType.Quad);
            if (_cubeMesh == null) _cubeMesh = GetBuiltinMesh(PrimitiveType.Cube);

            if (_glowTex == null) _glowTex = MakeGlowTex(256);
            if (_ringTex == null) _ringTex = MakeRingTex(256);
            if (_beamTex == null) _beamTex = MakeBeamTex(128, 128);
            if (_sparkTex == null) _sparkTex = MakeSparkTex(128, 64);

            Shader unlit = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                ?? Shader.Find("Universal Render Pipeline/Unlit")
                ?? Shader.Find("Sprites/Default");

            if (_addGlowMat == null) _addGlowMat = MakeAdditiveMat(unlit, _glowTex);
            if (_addRingMat == null) _addRingMat = MakeAdditiveMat(unlit, _ringTex);
            if (_addBeamMat == null) _addBeamMat = MakeAdditiveMat(unlit, _beamTex);
            if (_addSparkMat == null) _addSparkMat = MakeAdditiveMat(unlit, _sparkTex);
            if (_addGuardMat == null)
            {
                var gt = Resources.Load<Texture2D>("VFX/Effekseer/Textures/RamaDivineGuard");
                _addGuardMat = MakeAdditiveMat(unlit, gt != null ? gt : _ringTex);
            }
            if (_debrisMat == null)
            {
                Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? unlit;
                _debrisMat = new Material(lit);
                if (_debrisMat.HasProperty("_BaseColor")) _debrisMat.SetColor("_BaseColor", new Color(0.28f, 0.21f, 0.16f, 1f));
                else _debrisMat.color = new Color(0.28f, 0.21f, 0.16f, 1f);
            }
        }

        private static Texture2D MakeGlowTex(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            float inv = 1f / (size - 1);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = x * inv * 2f - 1f, dy = y * inv * 2f - 1f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(1f - r);
                a = a * a * (0.4f + 0.6f * a);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D MakeRingTex(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            float inv = 1f / (size - 1);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = x * inv * 2f - 1f, dy = y * inv * 2f - 1f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float outer = Mathf.Exp(-Mathf.Pow((r - 0.80f) / 0.075f, 2f));
                float inner = Mathf.Exp(-Mathf.Pow((r - 0.54f) / 0.045f, 2f)) * 0.55f;
                float rim = Mathf.Clamp01(1f - Mathf.Abs(r - 0.92f) / 0.06f) * 0.25f;
                float a = Mathf.Clamp01(outer + inner + rim) * (r <= 1f ? 1f : 0f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D MakeBeamTex(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < h; y++)
            {
                float v = y / (float)(h - 1);
                float endFade = Mathf.Clamp01(Mathf.Min(v, 1f - v) * 14f);
                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Abs(x / (float)(w - 1) - 0.5f) * 2f;
                    float core = Mathf.Exp(-dx * dx * 18f);
                    float halo = Mathf.Exp(-dx * dx * 3.8f) * 0.65f;
                    float a = Mathf.Clamp01((core + halo) * endFade);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D MakeSparkTex(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < h; y++)
            {
                float dy = (y / (float)(h - 1) - 0.5f) * 2f;
                for (int x = 0; x < w; x++)
                {
                    float u = x / (float)(w - 1);
                    float taper = Mathf.Sin(u * Mathf.PI);
                    float a = Mathf.Exp(-dy * dy * 10f) * taper * taper;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(a)));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Material MakeAdditiveMat(Shader s, Texture2D tex)
        {
            var m = new Material(s);
            if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
            if (m.HasProperty("_Blend")) m.SetFloat("_Blend", 2f);
            if (m.HasProperty("_SrcBlend")) m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            if (m.HasProperty("_DstBlend")) m.SetFloat("_DstBlend", (float)BlendMode.One);
            if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 0f);
            if (m.HasProperty("_Cull")) m.SetFloat("_Cull", 0f);
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex);
            m.renderQueue = 3200;
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.EnableKeyword("_BLENDMODE_ADD");
            return m;
        }

        private static Mesh GetBuiltinMesh(PrimitiveType t)
        {
            var g = GameObject.CreatePrimitive(t);
            var m = g.GetComponent<MeshFilter>().sharedMesh;
            UnityEngine.Object.DestroyImmediate(g);
            return m;
        }

        private static void ClearFrameTrash()
        {
            for (int i = 0; i < _frameTrash.Count; i++)
            {
                if (_frameTrash[i] == null) continue;
                var r = _frameTrash[i].GetComponent<Renderer>();
                if (r != null && r.sharedMaterial != null && r.sharedMaterial != _debrisMat)
                    UnityEngine.Object.DestroyImmediate(r.sharedMaterial);
                UnityEngine.Object.DestroyImmediate(_frameTrash[i]);
            }
            _frameTrash.Clear();
        }

        private static GameObject SpawnQuad(string name, Vector3 pos, Quaternion rot, Vector2 size, Color c, Material baseMat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_fxRoot, false);
            go.transform.SetPositionAndRotation(pos, rot);
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            go.AddComponent<MeshFilter>().sharedMesh = _quadMesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            var m = new Material(baseMat);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
            mr.sharedMaterial = m;
            _frameTrash.Add(go);
            return go;
        }

        private static void SpawnBillboard(Vector3 pos, float size, Color c, float rotZ = 0f, Material matOverride = null)
        {
            Quaternion rot = _activeCam != null
                ? Quaternion.LookRotation(pos - _activeCam.transform.position) * Quaternion.Euler(0f, 0f, rotZ)
                : Quaternion.Euler(0f, 0f, rotZ);
            SpawnQuad("Glow", pos, rot, Vector2.one * size, c, matOverride ?? _addGlowMat);
        }

        // Camera-facing ribbon beam with soft halo + hot white core
        private static void SpawnRibbonBeam(Vector3 a, Vector3 b, float width, Color core, Color halo, int seed = 0, float jitter = 0f)
        {
            int segs = jitter > 0.001f ? 10 : 1;
            Vector3 prev = a;
            Vector3 camPos = _activeCam != null ? _activeCam.transform.position : a + Vector3.back * 10f;
            for (int i = 1; i <= segs; i++)
            {
                float u = i / (float)segs;
                Vector3 next = Vector3.Lerp(a, b, u);
                if (jitter > 0.001f && i < segs)
                {
                    Vector3 axis = (b - a).normalized;
                    Vector3 perp = Vector3.Cross(axis, Vector3.up);
                    if (perp.sqrMagnitude < 0.01f) perp = Vector3.right;
                    perp.Normalize();
                    Vector3 up = Vector3.Cross(perp, axis).normalized;
                    next += perp * (Mathf.Sin(seed * 17.3f + i * 9.7f) * jitter) + up * (Mathf.Cos(seed * 23.1f + i * 13.4f) * jitter * 0.55f);
                }
                Vector3 mid = (prev + next) * 0.5f;
                Vector3 dir = next - prev;
                float len = dir.magnitude;
                if (len > 0.01f)
                {
                    Vector3 up = dir / len;
                    Vector3 toCam = (camPos - mid).normalized;
                    Vector3 right = Vector3.Cross(up, toCam).normalized;
                    Vector3 fwd = Vector3.Cross(right, up).normalized;
                    Quaternion rot = Quaternion.LookRotation(fwd, up);
                    SpawnQuad("BeamHalo", mid, rot, new Vector2(width * 3.4f, len * 1.18f), halo, _addBeamMat);
                    SpawnQuad("BeamCore", mid, rot, new Vector2(width * 1.1f, len * 1.12f), core, _addBeamMat);
                }
                prev = next;
            }
        }

        private static void SpawnGroundRing(Vector3 pos, float u, float maxR, Color c, float yOff = 0.08f, bool useMandala = false)
        {
            if (u <= 0f || u >= 1f) return;
            float e = 1f - Mathf.Pow(1f - u, 2.6f);
            float r = Mathf.Lerp(0.8f, maxR, e);
            float a = (1f - u) * c.a;
            SpawnQuad("Ring", pos + Vector3.up * yOff, Quaternion.Euler(90f, u * 40f, 0f), Vector2.one * (r * 2f), new Color(c.r, c.g, c.b, a), useMandala ? _addGuardMat : _addRingMat);
        }

        private static void SpawnFlash(Vector3 pos, float u, float maxSize, Color core, Color halo)
        {
            if (u <= 0f || u >= 1f) return;
            float s = Mathf.Lerp(maxSize * 0.55f, maxSize, Mathf.Sqrt(u));
            float a = Mathf.Pow(1f - u, 1.8f);
            SpawnBillboard(pos, s * 1.4f, new Color(halo.r, halo.g, halo.b, a * halo.a * 0.65f));
            SpawnBillboard(pos, s * 0.65f, new Color(core.r, core.g, core.b, a * core.a * 0.90f));
        }

        private static void SpawnSparks(Vector3 origin, float u, int count, float speed, Color c1, Color c2, int seed = 1)
        {
            if (u <= 0f || u >= 1f) return;
            float fade = Mathf.Pow(1f - u, 1.3f);
            Vector3 camPos = _activeCam != null ? _activeCam.transform.position : origin + Vector3.back * 10f;
            for (int i = 0; i < count; i++)
            {
                float a1 = (i * 137.5f + seed * 31f) * Mathf.Deg2Rad;
                float elev = Mathf.Sin(i * 7.3f + seed) * 0.6f + 0.35f;
                Vector3 dir = new Vector3(Mathf.Cos(a1), elev, Mathf.Sin(a1)).normalized;
                Vector3 pos = origin + dir * (speed * u) + Vector3.down * (4.2f * u * u);
                Vector3 toCam = (camPos - pos).normalized;
                Vector3 up = Vector3.Cross(toCam, dir).normalized;
                Quaternion rot = Quaternion.LookRotation(toCam, up);
                Color col = Color.Lerp(c1, c2, (i % 3) * 0.5f);
                col.a *= fade;
                float len = Mathf.Lerp(1.6f, 0.55f, u) * (0.75f + (i % 3) * 0.25f);
                SpawnQuad("Spark", pos, rot, new Vector2(len, 0.16f + (i % 2) * 0.08f), col, _addSparkMat);
            }
        }

        private static void SpawnFireCloud(Vector3 center, float u, int count, float spread, Color cCore, Color cOuter, int seed = 3)
        {
            if (u <= 0f || u >= 1f) return;
            float fade = Mathf.Pow(1f - u, 1.4f);
            for (int i = 0; i < count; i++)
            {
                float ang = (i * 123.7f + seed * 17f) * Mathf.Deg2Rad;
                float rr = spread * (0.18f + (i % 4) * 0.22f) * Mathf.Sqrt(u);
                float h = (0.5f + (i % 5) * 0.72f) * u;
                Vector3 p = center + new Vector3(Mathf.Cos(ang) * rr, h, Mathf.Sin(ang) * rr);
                float s = Mathf.Lerp(1.8f, 4.6f, u) * (0.75f + (i % 3) * 0.22f);
                Color col = Color.Lerp(cCore, cOuter, u * 0.65f + (i % 2) * 0.28f);
                col.a *= fade * 0.42f;
                SpawnBillboard(p, s, col, i * 41f + u * 35f);
            }
        }

        private static void SpawnDebris(Vector3 origin, float u, int count, float speed, int seed = 7)
        {
            if (u <= 0f || u >= 1f) return;
            for (int i = 0; i < count; i++)
            {
                float ang = (i * 97f + seed * 19f) * Mathf.Deg2Rad;
                float horiz = speed * (0.45f + (i % 4) * 0.18f);
                float vy = speed * (0.6f + (i % 3) * 0.22f);
                Vector3 pos = origin + new Vector3(Mathf.Cos(ang) * horiz * u, Mathf.Max(0f, vy * u - 10.5f * u * u), Mathf.Sin(ang) * horiz * u);
                Quaternion rot = Quaternion.Euler(u * 400f + i * 33f, u * 290f + i * 51f, i * 19f);
                float s = (0.20f + (i % 3) * 0.12f) * (1f - u * 0.25f);
                var go = new GameObject("Rock");
                go.transform.SetParent(_fxRoot, false);
                go.transform.SetPositionAndRotation(pos, rot);
                go.transform.localScale = new Vector3(s * 1.25f, s * 0.85f, s);
                go.AddComponent<MeshFilter>().sharedMesh = _cubeMesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = _debrisMat;
                _frameTrash.Add(go);
            }
        }

        private static void SpawnSlashArc(Vector3 center, Quaternion rot, float radius, float arcDeg, Color c, float width = 0.72f)
        {
            int segs = 10;
            for (int i = 0; i < segs; i++)
            {
                float a0 = Mathf.Lerp(-arcDeg * 0.5f, arcDeg * 0.5f, i / (float)segs) * Mathf.Deg2Rad;
                float a1 = Mathf.Lerp(-arcDeg * 0.5f, arcDeg * 0.5f, (i + 1) / (float)segs) * Mathf.Deg2Rad;
                Vector3 p0 = center + rot * new Vector3(Mathf.Sin(a0) * radius, 0f, Mathf.Cos(a0) * radius);
                Vector3 p1 = center + rot * new Vector3(Mathf.Sin(a1) * radius, 0f, Mathf.Cos(a1) * radius);
                float w = width * Mathf.Sin((i + 0.5f) / segs * Mathf.PI);
                SpawnRibbonBeam(p0, p1, w, Color.white, c);
            }
        }

        private static void SpawnArrow(Vector3 pos, Vector3 dir, Color core, Color trailColor, float trailLen = 3.6f, float width = 0.26f)
        {
            Vector3 d = dir.normalized;
            SpawnRibbonBeam(pos - d * trailLen, pos + d * 0.5f, width, core, trailColor);
            SpawnBillboard(pos + d * 0.45f, width * 5.2f, new Color(core.r, core.g, core.b, 0.9f));
        }

        private static AnimationClip FindClip(GameObject go, string clipName)
        {
            var anim = go ? go.GetComponentInChildren<Animator>(true) : null;
            if (anim != null && anim.runtimeAnimatorController != null)
            {
                foreach (var c in anim.runtimeAnimatorController.animationClips)
                    if (c != null && c.name == clipName) return c;
            }
            return null;
        }

        private static void Sample(GameObject go, AnimationClip clip, float time, bool loop = true)
        {
            if (go == null || clip == null) return;
            float t = loop && clip.length > 0.01f ? Mathf.Repeat(time, clip.length) : Mathf.Clamp(time, 0f, clip.length);
            clip.SampleAnimation(go, t);
        }

        private static void CleanSceneForReel(Scene sc, HashSet<GameObject> keep)
        {
            foreach (var r in sc.GetRootGameObjects())
            {
                foreach (var c in r.GetComponentsInChildren<Canvas>(true)) c.gameObject.SetActive(false);
                foreach (var l in r.GetComponentsInChildren<AudioListener>(true)) l.enabled = false;
                // Hide ANY stray background guard/watch/statue-clutter Rakshasas that would T-pose!
                if (r.name.IndexOf("guard", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    r.name.IndexOf("watch", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    if (keep == null || !keep.Contains(r)) r.SetActive(false);
                }
                foreach (var a in r.GetComponentsInChildren<Animator>(true))
                {
                    if (keep != null && keep.Contains(a.gameObject)) continue;
                    if (a.name.IndexOf("Rakshasa", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        a.name.IndexOf("Guardian", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        a.name.IndexOf("Enemy", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        a.gameObject.SetActive(false);
                    }
                }
            }
        }

        private static void DisableMonoBehaviours(GameObject go)
        {
            if (go == null) return;
            foreach (var mb in go.GetComponentsInChildren<MonoBehaviour>(true)) mb.enabled = false;
            foreach (var cc in go.GetComponentsInChildren<CharacterController>(true)) cc.enabled = false;
        }

        private static Vector3 Shake(float t, float trigger, float amp, float dur)
        {
            float dt = t - trigger;
            if (dt < 0f || dt > dur) return Vector3.zero;
            float k = (1f - dt / dur) * (1f - dt / dur) * amp;
            return new Vector3(Mathf.Sin(dt * 85f) * k, Mathf.Cos(dt * 112f) * k * 0.8f, Mathf.Sin(dt * 63f) * k * 0.4f);
        }

        private static void AddKeyLight(Vector3 pos, Color c, float intensity, float range = 20f)
        {
            var go = new GameObject("ReelLight");
            go.transform.SetParent(_fxRoot, false);
            go.transform.position = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = c;
            l.intensity = intensity;
            l.range = range;
            _frameTrash.Add(go);
        }

        private static void RenderClip(string clipName, float duration, Camera cam, Action<float, int> setupFrame)
        {
            _activeCam = cam;
            string dir = Path.Combine(BaseOutDir, clipName);
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
            Directory.CreateDirectory(dir);

            var rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            var prevTarget = cam.targetTexture;
            var prevActive = RenderTexture.active;

            int total = Mathf.RoundToInt(duration * Fps);
            for (int f = 0; f < total; f++)
            {
                ClearFrameTrash();
                float t = f / (float)Fps;
                setupFrame(t, f);
                cam.targetTexture = rt;
                cam.aspect = Width / (float)Height;
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                tex.Apply();
                File.WriteAllBytes(Path.Combine(dir, $"f_{f:D4}.png"), tex.EncodeToPNG());
            }

            ClearFrameTrash();
            cam.targetTexture = prevTarget;
            RenderTexture.active = prevActive;
            UnityEngine.Object.DestroyImmediate(rt);
            UnityEngine.Object.DestroyImmediate(tex);
            Debug.Log($"[CombatReel] Captured {clipName}: {total} frames");
        }

        private static GameObject SpawnTemp(string prefabPath, Vector3 pos, Quaternion rot, Scene sc, float scale = 1f)
        {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (pf == null) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, sc);
            go.transform.SetPositionAndRotation(pos, rot);
            go.transform.localScale = Vector3.one * scale;
            DisableMonoBehaviours(go);
            return go;
        }

        private static float GroundY(Vector3 pos, float fallback)
        {
            if (Physics.Raycast(pos + Vector3.up * 20f, Vector3.down, out RaycastHit hit, 50f))
                return hit.point.y;
            return fallback;
        }

        private static Camera MakeCam(Scene sc)
        {
            var go = new GameObject("ReelCam");
            SceneManager.MoveGameObjectToScene(go, sc);
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = 58f;
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 800f;
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.allowHDR = true;
            return cam;
        }

        private static void EnsureFxRoot(Scene sc)
        {
            if (_fxRoot != null) UnityEngine.Object.DestroyImmediate(_fxRoot.gameObject);
            var go = new GameObject("ReelFxRoot");
            SceneManager.MoveGameObjectToScene(go, sc);
            _fxRoot = go.transform;
        }

        public static void CaptureCh14Clips()
        {
            EnsureResources();
            var sc = EditorSceneManager.OpenScene("Assets/Scenes/Chapter14_TheFinalBattleOfLanka.unity", OpenSceneMode.Additive);
            SceneManager.SetActiveScene(sc);
            EnsureFxRoot(sc);

            GameObject rama = null, ravana = null, hanuman = null, laksh = null;
            foreach (var r in sc.GetRootGameObjects())
            {
                if (r.name == "Rama") rama = r;
                if (r.name == "Ravana") ravana = r;
                if (r.name == "Hanuman") hanuman = r;
                if (r.name == "Lakshmana") laksh = r;
            }
            if (hanuman) hanuman.SetActive(false);
            if (laksh) laksh.SetActive(false);
            CleanSceneForReel(sc, new HashSet<GameObject> { rama, ravana });
            DisableMonoBehaviours(rama);
            DisableMonoBehaviours(ravana);

            var rAim = FindClip(rama, "Rama_Aim");
            var rShoot = FindClip(rama, "Rama_Shoot");
            var rIdle = FindClip(rama, "Rama_Idle");
            var rvTen = FindClip(ravana, "Ravana_Idle_TenHeads");
            var rvTransform = FindClip(ravana, "Ravana_SingleToTen");
            var rvMagic = FindClip(ravana, "Ravana_Attack_Magic");
            var rvHit = FindClip(ravana, "Ravana_Hit");

            Vector3 rPos = new Vector3(0f, 3.0f, -138f);
            Vector3 rvPos = new Vector3(0f, 3.0f, -124f);
            rama.transform.SetPositionAndRotation(rPos, Quaternion.LookRotation(rvPos - rPos));
            ravana.transform.SetPositionAndRotation(rvPos, Quaternion.LookRotation(rPos - rvPos));
            var cam = MakeCam(sc);

            // C01: HOOK — Diagonal over-Rama-shoulder facing ten-headed Ravana + golden Lanka temple!
            RenderClip("C01_Hook_RamaVsRavana", 2.4f, cam, (t, f) =>
            {
                float u = t / 2.4f;
                Sample(rama, t < 0.6f ? rIdle : rAim, t);
                Sample(ravana, t < 1.25f ? rvTransform : rvTen, t, false);
                if (t > 0.95f)
                {
                    float bu = (t - 0.95f) / 1.45f;
                    SpawnFireCloud(rvPos + Vector3.up * 1.1f, bu, 10, 4.4f, new Color(1f, 0.45f, 0.12f), new Color(0.85f, 0.08f, 0.04f), 2);
                    SpawnGroundRing(rvPos, bu, 7.2f, new Color(1f, 0.28f, 0.08f, 0.92f), 0.10f, true);
                    AddKeyLight(rvPos + Vector3.up * 3f, new Color(1f, 0.32f, 0.08f), 9f * (1f - bu * 0.4f), 22f);
                }
                Vector3 bow = rPos + Vector3.up * 1.48f + rama.transform.forward * 0.85f;
                SpawnBillboard(bow, 1.3f + 0.3f * Mathf.Sin(t * 14f), new Color(1f, 0.84f, 0.28f, 0.78f));

                cam.transform.position = Vector3.Lerp(new Vector3(1.65f, 4.35f, -142.8f), new Vector3(1.3f, 5.2f, -140.4f), Mathf.SmoothStep(0f, 1f, u)) + Shake(t, 1.2f, 0.22f, 0.45f);
                cam.transform.LookAt(Vector3.Lerp(new Vector3(0f, 4.8f, -131f), new Vector3(0f, 5.5f, -124f), u));
                cam.fieldOfView = Mathf.Lerp(60f, 54f, u);
            });

            // C05: DIVINE GUARD & PARRY — Clean 3/4 view showing BOTH Rama + rotating mandala + Ravana's bolts!
            RenderClip("C05_Rama_DivineGuardParry", 2.8f, cam, (t, f) =>
            {
                Sample(rama, rAim, t);
                Sample(ravana, rvMagic, Mathf.Repeat(t, 1.4f));
                Vector3 shieldPos = rPos + Vector3.up * 1.38f + rama.transform.forward * 1.15f;
                float spin = t * 75f;
                float pulse = 1f;
                if (t > 0.88f && t < 1.25f) pulse = 1f + 0.22f * Mathf.Sin((t - 0.88f) / 0.37f * Mathf.PI);
                if (t > 1.74f && t < 2.15f) pulse = 1f + 0.28f * Mathf.Sin((t - 1.74f) / 0.41f * Mathf.PI);

                SpawnQuad("GuardDisc", shieldPos, Quaternion.LookRotation(-rama.transform.forward) * Quaternion.Euler(0f, 0f, spin), Vector2.one * (3.15f * pulse), new Color(0.50f, 0.94f, 1f, 0.98f), _addGuardMat);
                AddKeyLight(shieldPos + rama.transform.forward * 0.6f, new Color(0.45f, 0.92f, 1f), 6.5f * pulse, 14f);

                if (t >= 0.38f && t <= 0.88f)
                {
                    float u = (t - 0.38f) / 0.50f;
                    SpawnArrow(Vector3.Lerp(rvPos + Vector3.up * 2.1f, shieldPos, u), (shieldPos - rvPos).normalized, new Color(1f, 0.55f, 0.95f), new Color(0.95f, 0.08f, 0.32f), 3.4f, 0.30f);
                }
                if (t >= 0.88f && t <= 1.55f)
                {
                    float u = (t - 0.88f) / 0.67f;
                    SpawnFlash(shieldPos, u, 4.4f, Color.white, new Color(0.42f, 0.92f, 1f));
                    SpawnSparks(shieldPos, u, 22, 7.2f, new Color(0.55f, 0.95f, 1f), new Color(1f, 0.86f, 0.38f), 11);
                    SpawnGroundRing(rPos, u, 5.0f, new Color(0.45f, 0.92f, 1f, 0.95f), 0.10f);
                }
                if (t >= 1.24f && t <= 1.74f)
                {
                    float u = (t - 1.24f) / 0.50f;
                    SpawnArrow(Vector3.Lerp(rvPos + Vector3.up * 2.1f, shieldPos, u), (shieldPos - rvPos).normalized, new Color(1f, 0.65f, 0.22f), new Color(1f, 0.12f, 0.06f), 3.6f, 0.34f);
                }
                if (t >= 1.74f && t <= 2.65f)
                {
                    float u = (t - 1.74f) / 0.91f;
                    SpawnFlash(shieldPos, u, 5.6f, Color.white, new Color(0.38f, 0.92f, 1f));
                    SpawnSparks(shieldPos, u, 28, 8.8f, Color.white, new Color(0.45f, 0.92f, 1f), 22);
                    SpawnGroundRing(rPos, u, 6.8f, new Color(0.55f, 0.96f, 1f, 0.95f), 0.12f, true);
                }

                cam.transform.position = new Vector3(-2.6f, 4.85f, -143.6f) + Shake(t, 0.88f, 0.18f, 0.25f) + Shake(t, 1.74f, 0.26f, 0.30f);
                cam.transform.LookAt(new Vector3(0.2f, 4.65f, -132.5f));
                cam.fieldOfView = 58f;
            });

            // C06: AGNEYASTRA & VARUNASTRA — Both Rama foreground & Ravana mid-ground inside 9:16!
            RenderClip("C06_Rama_AgniVaruna", 3.0f, cam, (t, f) =>
            {
                Vector3 bow = rPos + Vector3.up * 1.55f + rama.transform.forward * 1.0f;
                if (t < 1.5f)
                {
                    Sample(rama, t < 0.30f ? rAim : rShoot, t - 0.30f);
                    Sample(ravana, t < 0.65f ? rvTen : rvHit, Mathf.Max(0f, t - 0.65f));
                    if (t >= 0.30f && t <= 0.65f)
                    {
                        float u = (t - 0.30f) / 0.35f;
                        Vector3 ap = Vector3.Lerp(bow, rvPos + Vector3.up * 1.6f, u);
                        SpawnArrow(ap, rama.transform.forward, new Color(1f, 0.92f, 0.55f), new Color(1f, 0.28f, 0.05f), 4.2f, 0.32f);
                    }
                    if (t >= 0.65f)
                    {
                        float u = (t - 0.65f) / 0.85f;
                        SpawnFireCloud(rvPos + Vector3.up * 0.9f, u, 16, 4.6f, new Color(1f, 0.85f, 0.28f), new Color(1f, 0.16f, 0.02f), 4);
                        SpawnFlash(rvPos + Vector3.up * 1.6f, u, 6.2f, new Color(1f, 0.95f, 0.6f), new Color(1f, 0.35f, 0.06f));
                        SpawnGroundRing(rvPos, u, 8.6f, new Color(1f, 0.45f, 0.08f, 0.95f), 0.12f, true);
                        SpawnSparks(rvPos + Vector3.up * 1.5f, u, 24, 9.8f, new Color(1f, 0.96f, 0.52f), new Color(1f, 0.28f, 0.04f), 5);
                        AddKeyLight(rvPos + Vector3.up * 2.5f, new Color(1f, 0.42f, 0.06f), 14f * (1f - u * 0.45f), 26f);
                    }
                    cam.transform.position = new Vector3(2.5f, 5.15f, -143.5f) + Shake(t, 0.65f, 0.34f, 0.45f);
                    cam.transform.LookAt(new Vector3(0f, 4.9f, -128.5f));
                    cam.fieldOfView = 58f;
                }
                else
                {
                    float lt = t - 1.5f;
                    Sample(rama, lt < 0.28f ? rAim : rShoot, lt - 0.28f);
                    Sample(ravana, lt < 0.56f ? rvTen : rvHit, Mathf.Max(0f, lt - 0.56f));
                    if (lt >= 0.28f && lt <= 0.56f)
                    {
                        float u = (lt - 0.28f) / 0.28f;
                        SpawnArrow(Vector3.Lerp(bow, rvPos + Vector3.up * 1.6f, u), rama.transform.forward, new Color(0.75f, 1f, 0.98f), new Color(0.08f, 0.85f, 0.92f), 4.4f, 0.32f);
                    }
                    if (lt >= 0.56f)
                    {
                        float u = (lt - 0.56f) / 0.94f;
                        SpawnFireCloud(rvPos + Vector3.up * 0.9f, u, 14, 4.8f, new Color(0.70f, 1f, 1f), new Color(0.06f, 0.68f, 0.92f), 9);
                        SpawnFlash(rvPos + Vector3.up * 1.6f, u, 6.4f, Color.white, new Color(0.14f, 0.96f, 0.88f));
                        SpawnGroundRing(rvPos, u, 9.8f, new Color(0.20f, 0.96f, 1f, 0.95f), 0.14f, true);
                        SpawnSparks(rvPos + Vector3.up * 1.5f, u, 26, 9.5f, Color.white, new Color(0.16f, 0.92f, 0.98f), 13);
                        AddKeyLight(rvPos + Vector3.up * 2.5f, new Color(0.18f, 0.95f, 0.92f), 13f * (1f - u * 0.45f), 26f);
                    }
                    cam.transform.position = new Vector3(-2.5f, 5.1f, -143.5f) + Shake(lt, 0.56f, 0.32f, 0.45f);
                    cam.transform.LookAt(new Vector3(0f, 4.9f, -128.5f));
                    cam.fieldOfView = 58f;
                }
            });

            // C07: AINDRAASTRA — Sky mandala + razor-sharp jagged violet-gold lightning pillars!
            RenderClip("C07_Rama_IndraThunder", 3.0f, cam, (t, f) =>
            {
                Sample(rama, t < 0.85f ? rAim : rShoot, t);
                Sample(ravana, t < 0.95f ? rvTen : rvHit, Mathf.Max(0f, t - 0.95f));
                float mu = Mathf.Clamp01(t / 0.85f);
                SpawnQuad("SkyMandala", rvPos + Vector3.up * 11.2f, Quaternion.Euler(90f, t * 42f, 0f), Vector2.one * Mathf.Lerp(2.0f, 10.5f, mu), new Color(0.78f, 0.62f, 1f, 0.90f * Mathf.Clamp01(1.35f - (t - 1.85f) * 0.8f)), _addGuardMat);

                float[] strikes = { 0.95f, 1.55f, 2.05f };
                for (int s = 0; s < strikes.Length; s++)
                {
                    float st = strikes[s];
                    if (t >= st && t <= st + 0.58f)
                    {
                        float u = (t - st) / 0.58f;
                        Vector3 off = s == 0 ? Vector3.zero : new Vector3(s == 1 ? -1.8f : 1.8f, 0f, s == 1 ? 0.6f : -0.6f);
                        Vector3 hit = rvPos + off;
                        float w = (1f - u) * (s == 0 ? 0.95f : 0.62f);
                        SpawnRibbonBeam(hit + Vector3.up * 14f, hit + Vector3.up * 0.4f, w, Color.white, new Color(0.76f, 0.50f, 1f, 0.92f), s * 10 + f, 0.65f);
                        SpawnFlash(hit + Vector3.up * 1.4f, u, 6.2f, Color.white, new Color(0.82f, 0.62f, 1f));
                        SpawnGroundRing(hit, u, 8.2f, new Color(1f, 0.88f, 0.42f, 0.95f), 0.14f, true);
                        SpawnSparks(hit + Vector3.up * 1.4f, u, 22, 10.2f, Color.white, new Color(0.85f, 0.68f, 1f), 40 + s);
                        AddKeyLight(hit + Vector3.up * 3.5f, new Color(0.82f, 0.68f, 1f), 16f * (1f - u), 28f);
                    }
                }
                cam.transform.position = Vector3.Lerp(new Vector3(2.2f, 4.9f, -142.8f), new Vector3(-2.0f, 5.4f, -141.6f), t / 3.0f)
                    + Shake(t, 0.95f, 0.36f, 0.42f) + Shake(t, 1.55f, 0.25f, 0.3f) + Shake(t, 2.05f, 0.28f, 0.32f);
                cam.transform.LookAt(rvPos + Vector3.up * 4.4f);
                cam.fieldOfView = 62f;
            });

            EditorSceneManager.CloseScene(sc, true);
        }

        public static void CaptureCh5Clips()
        {
            EnsureResources();
            var sc = EditorSceneManager.OpenScene("Assets/Scenes/Chapter5_Forest.unity", OpenSceneMode.Additive);
            SceneManager.SetActiveScene(sc);
            EnsureFxRoot(sc);

            GameObject rama = null, laksh = null;
            foreach (var r in sc.GetRootGameObjects())
            {
                if (r.name == "Rama_Player") rama = r;
                if (r.name == "NPC_Lakshmana") laksh = r;
            }
            if (laksh) laksh.SetActive(false);
            CleanSceneForReel(sc, new HashSet<GameObject> { rama });
            DisableMonoBehaviours(rama);

            var rAim = FindClip(rama, "Rama_Aim");
            var rShoot = FindClip(rama, "Rama_Shoot");
            var rJump = FindClip(rama, "Rama_Jump");

            Vector3 rPos = new Vector3(0f, GroundY(new Vector3(0f, 0f, -10f), 0.05f), -10f);
            Vector3 eCenter = new Vector3(0f, GroundY(new Vector3(0f, 0f, -20.5f), 0.05f), -20.5f);
            Vector3 eLeft = new Vector3(-2.0f, GroundY(new Vector3(-2.0f, 0f, -19.2f), 0.05f), -19.2f);
            Vector3 eRight = new Vector3(2.0f, GroundY(new Vector3(2.0f, 0f, -19.2f), 0.05f), -19.2f);

            var e1 = SpawnTemp("Assets/Prefabs/Enemies/Rakshasa_Enemy.prefab", eCenter, Quaternion.LookRotation(rPos - eCenter), sc, 1.18f);
            var e2 = SpawnTemp("Assets/Prefabs/Enemies/Rakshasa_Enemy.prefab", eLeft, Quaternion.LookRotation(rPos - eLeft), sc, 1.08f);
            var e3 = SpawnTemp("Assets/Prefabs/Enemies/Rakshasa_Enemy.prefab", eRight, Quaternion.LookRotation(rPos - eRight), sc, 1.08f);
            var rkRun = FindClip(e1, "Rakshasa_Run");
            var rkAtk = FindClip(e1, "Rakshasa_Attack");
            var rkDie = FindClip(e1, "Rakshasa_Death");

            rama.transform.SetPositionAndRotation(rPos, Quaternion.LookRotation(eCenter - rPos));
            var cam = MakeCam(sc);

            // C02: KODANDA BOW VOLLEY — Hero lower-center, 3 Rakshasas upper-center!
            RenderClip("C02_Rama_KodandaVolley", 3.0f, cam, (t, f) =>
            {
                bool hit1 = t >= 0.72f, hit2 = t >= 1.42f, hit3 = t >= 2.12f;
                Sample(rama, (t > 0.35f && t < 0.75f) || (t > 1.05f && t < 1.45f) || (t > 1.75f && t < 2.25f) ? rShoot : rAim, t);
                e1.transform.position = eCenter + (hit3 ? Vector3.back * Mathf.Min(1.8f, (t - 2.12f) * 3.0f) : Vector3.zero);
                e2.transform.position = eLeft + (hit1 ? Vector3.back * Mathf.Min(1.4f, (t - 0.72f) * 2.5f) : Vector3.zero);
                e3.transform.position = eRight + (hit2 ? Vector3.back * Mathf.Min(1.4f, (t - 1.42f) * 2.5f) : Vector3.zero);
                Sample(e1, hit3 ? rkDie : rkRun, hit3 ? t - 2.12f : t, !hit3);
                Sample(e2, hit1 ? rkDie : rkAtk, hit1 ? t - 0.72f : t, !hit1);
                Sample(e3, hit2 ? rkDie : rkAtk, hit2 ? t - 1.42f : t, !hit2);

                Vector3 bow = rPos + Vector3.up * 1.48f + rama.transform.forward * 0.9f;
                float[] fireT = { 0.45f, 1.15f, 1.85f };
                Vector3[] tgts = { eLeft + Vector3.up * 1.25f, eRight + Vector3.up * 1.25f, eCenter + Vector3.up * 1.35f };
                for (int i = 0; i < 3; i++)
                {
                    bool emp = i == 2;
                    if (t >= fireT[i] && t <= fireT[i] + 0.27f)
                    {
                        float u = (t - fireT[i]) / 0.27f;
                        SpawnArrow(Vector3.Lerp(bow, tgts[i], u), (tgts[i] - bow).normalized,
                            emp ? new Color(0.75f, 0.98f, 1f) : new Color(1f, 0.94f, 0.55f),
                            emp ? new Color(0.20f, 0.76f, 1f) : new Color(1f, 0.58f, 0.12f),
                            emp ? 4.4f : 3.2f, emp ? 0.34f : 0.24f);
                    }
                    if (t >= fireT[i] + 0.27f && t <= fireT[i] + 0.88f)
                    {
                        float u = (t - (fireT[i] + 0.27f)) / 0.61f;
                        SpawnFlash(tgts[i], u, emp ? 4.8f : 3.0f, Color.white, emp ? new Color(0.32f, 0.90f, 1f) : new Color(1f, 0.72f, 0.18f));
                        SpawnSparks(tgts[i], u, emp ? 24 : 14, emp ? 8.8f : 6.5f, Color.white, emp ? new Color(0.30f, 0.90f, 1f) : new Color(1f, 0.72f, 0.20f), 30 + i);
                        if (emp)
                        {
                            SpawnRibbonBeam(bow, tgts[i], 0.45f * (1f - u), Color.white, new Color(0.32f, 0.88f, 1f, 0.88f), f, 0.28f);
                            SpawnGroundRing(eCenter, u, 5.2f, new Color(0.38f, 0.92f, 1f, 0.92f), 0.10f, true);
                        }
                    }
                }
                cam.transform.position = new Vector3(1.9f, rPos.y + 2.8f, -5.0f) + Shake(t, 0.72f, 0.14f, 0.18f) + Shake(t, 1.42f, 0.14f, 0.18f) + Shake(t, 2.12f, 0.28f, 0.36f);
                cam.transform.LookAt(new Vector3(0f, rPos.y + 1.4f, -16.8f));
                cam.fieldOfView = 60f;
            });

            // C03: DIVINE ASTRA STRIKE — Rama leaping high above Rakshasas with lightning cleave!
            RenderClip("C03_Rama_AstraStrike", 3.0f, cam, (t, f) =>
            {
                float leapH = (t >= 0.35f && t <= 1.55f) ? Mathf.Sin((t - 0.35f) / 1.20f * Mathf.PI) * 3.1f : 0f;
                rama.transform.position = rPos + Vector3.up * leapH;
                Sample(rama, leapH > 0.2f ? rJump : rAim, t);
                bool hit = t >= 1.20f;
                e1.transform.position = eCenter + (hit ? Vector3.back * Mathf.Min(2.4f, (t - 1.20f) * 3.6f) : Vector3.zero);
                e2.transform.position = eLeft + (hit ? new Vector3(-1.4f, 0f, -1.2f) * Mathf.Min(1f, (t - 1.20f) * 2.2f) : Vector3.zero);
                e3.transform.position = eRight + (hit ? new Vector3(1.4f, 0f, -1.2f) * Mathf.Min(1f, (t - 1.20f) * 2.2f) : Vector3.zero);
                Sample(e1, hit ? rkDie : rkAtk, hit ? t - 1.20f : t, !hit);
                Sample(e2, hit ? rkDie : rkRun, hit ? t - 1.20f : t, !hit);
                Sample(e3, hit ? rkDie : rkRun, hit ? t - 1.20f : t, !hit);

                if (t >= 1.15f && t <= 2.15f)
                {
                    float u = (t - 1.15f) / 1.0f;
                    Vector3 origin = rama.transform.position + Vector3.up * 1.4f;
                    Vector3 tgt = eCenter + Vector3.up * 1.2f;
                    SpawnRibbonBeam(origin, tgt, 0.72f * (1f - u * 0.65f), Color.white, new Color(0.28f, 0.88f, 1f, 0.92f), f, 0.40f);
                    SpawnRibbonBeam(tgt + Vector3.up * 12f, tgt, 0.78f * (1f - u * 0.65f), Color.white, new Color(0.35f, 0.90f, 1f, 0.88f), f + 5, 0.50f);
                    SpawnFlash(tgt, u, 6.2f, Color.white, new Color(0.35f, 0.92f, 1f));
                    SpawnGroundRing(eCenter, u, 8.2f, new Color(0.42f, 0.94f, 1f, 0.95f), 0.12f, true);
                    SpawnDebris(eCenter + Vector3.up * 0.4f, u, 16, 8.0f, 9);
                    SpawnSparks(tgt, u, 28, 9.8f, Color.white, new Color(0.32f, 0.88f, 1f), 44);
                    AddKeyLight(tgt + Vector3.up * 2f, new Color(0.35f, 0.90f, 1f), 14f * (1f - u), 24f);
                }
                cam.transform.position = new Vector3(-2.3f, rPos.y + 3.1f, -4.6f) + Shake(t, 1.20f, 0.36f, 0.48f);
                cam.transform.LookAt(new Vector3(0f, rPos.y + 1.8f, -16.8f));
                cam.fieldOfView = 62f;
            });

            // C04: AGASTYA SURYA ARROW — Emerald-gold charge & towering sunbeam blast!
            RenderClip("C04_Rama_SuryaArrow", 3.0f, cam, (t, f) =>
            {
                rama.transform.position = rPos;
                Sample(rama, t < 0.95f ? rAim : rShoot, t);
                bool hit = t >= 1.35f;
                e1.transform.position = eCenter + (hit ? Vector3.back * Mathf.Min(2.8f, (t - 1.35f) * 4f) : Vector3.zero);
                e2.transform.position = eLeft + (hit ? new Vector3(-1.8f, 0f, -1.5f) * Mathf.Min(1f, (t - 1.35f) * 2.5f) : Vector3.zero);
                e3.transform.position = eRight + (hit ? new Vector3(1.8f, 0f, -1.5f) * Mathf.Min(1f, (t - 1.35f) * 2.5f) : Vector3.zero);
                Sample(e1, hit ? rkDie : rkAtk, hit ? t - 1.35f : t, !hit);
                Sample(e2, hit ? rkDie : rkAtk, hit ? t - 1.35f : t, !hit);
                Sample(e3, hit ? rkDie : rkAtk, hit ? t - 1.35f : t, !hit);

                Vector3 bow = rPos + Vector3.up * 1.52f + rama.transform.forward * 1.0f;
                if (t < 0.98f)
                {
                    float cu = t / 0.98f;
                    SpawnQuad("ChargeRing", bow, Quaternion.LookRotation(rama.transform.forward) * Quaternion.Euler(0, 0, t * 140f), Vector2.one * Mathf.Lerp(0.6f, 2.8f, cu), new Color(0.55f, 1f, 0.55f, 0.95f), _addGuardMat);
                    SpawnBillboard(bow, Mathf.Lerp(0.5f, 2.0f, cu), new Color(1f, 0.92f, 0.35f, 0.85f));
                    AddKeyLight(bow, new Color(0.65f, 1f, 0.42f), 8f * cu, 14f);
                }
                if (t >= 0.95f && t <= 1.35f)
                {
                    float u = (t - 0.95f) / 0.40f;
                    SpawnArrow(Vector3.Lerp(bow, eCenter + Vector3.up * 1.3f, u), rama.transform.forward, new Color(0.75f, 1f, 0.65f), new Color(1f, 0.86f, 0.18f), 5.2f, 0.40f);
                }
                if (t >= 1.35f)
                {
                    float u = (t - 1.35f) / 1.65f;
                    Vector3 tgt = eCenter + Vector3.up * 0.9f;
                    SpawnFireCloud(tgt, u, 16, 5.2f, new Color(0.85f, 1f, 0.55f), new Color(1f, 0.72f, 0.12f), 17);
                    SpawnFlash(tgt, u, 7.2f, new Color(1f, 0.98f, 0.72f), new Color(0.55f, 1f, 0.42f));
                    SpawnGroundRing(eCenter, u, 9.6f, new Color(0.55f, 1f, 0.48f, 0.95f), 0.14f, true);
                    SpawnRibbonBeam(tgt + Vector3.up * 13f, tgt - Vector3.up * 0.4f, 1.35f * (1f - u), new Color(1f, 0.98f, 0.72f), new Color(0.45f, 1f, 0.42f, 0.75f));
                    SpawnSparks(tgt, u, 26, 10.5f, Color.white, new Color(1f, 0.88f, 0.25f), 55);
                    AddKeyLight(tgt + Vector3.up * 2.5f, new Color(0.85f, 1f, 0.35f), 15f * (1f - u * 0.55f), 28f);
                }
                cam.transform.position = new Vector3(2.1f, rPos.y + 2.95f, -4.8f) + Shake(t, 1.35f, 0.38f, 0.52f);
                cam.transform.LookAt(new Vector3(0f, rPos.y + 1.65f, -17.0f));
                cam.fieldOfView = 62f;
            });

            EditorSceneManager.CloseScene(sc, true);
        }

        public static void CaptureCh9Clips()
        {
            EnsureResources();
            var sc = EditorSceneManager.OpenScene("Assets/Scenes/Chapter9_TheGreatLeap.unity", OpenSceneMode.Additive);
            SceneManager.SetActiveScene(sc);
            EnsureFxRoot(sc);

            Vector3 arena = new Vector3(0f, 3.0f, -94f);
            // Place fighters squarely inside Lanka's upper golden terrace (no cliff drop-off in foreground).
            float gy = GroundY(new Vector3(0f, 0f, -92f), 16.42f);
            Vector3 hPos = new Vector3(0f, gy, -94.0f);
            var han = SpawnTemp("Assets/Prefabs/Characters/Hanuman_Character.prefab", hPos, Quaternion.identity, sc, 1.08f);

            Vector3[] eBase = {
                new Vector3(0f, GroundY(new Vector3(0f, 0f, -89.2f), gy), -89.2f),
                new Vector3(-1.9f, GroundY(new Vector3(-1.9f, 0f, -90.0f), gy), -90.0f),
                new Vector3(1.9f, GroundY(new Vector3(1.9f, 0f, -90.0f), gy), -90.0f)
            };
            var enemies = new GameObject[3];
            for (int i = 0; i < 3; i++)
                enemies[i] = SpawnTemp("Assets/Prefabs/Enemies/Rakshasa_Enemy.prefab", eBase[i], Quaternion.LookRotation(hPos - eBase[i]), sc, 1.12f);

            var keep = new HashSet<GameObject> { han, enemies[0], enemies[1], enemies[2] };
            CleanSceneForReel(sc, keep);

            var hRun = FindClip(han, "Hanuman_Run");
            var hAtk = FindClip(han, "Hanuman_Attack");
            var hJump = FindClip(han, "Hanuman_Jump");
            var rkAtk = FindClip(enemies[0], "Rakshasa_Attack");
            var rkDie = FindClip(enemies[0], "Rakshasa_Death");
            var cam = MakeCam(sc);

            // C08: HANUMAN GADA COMBO
            RenderClip("C08_Hanuman_GadaCombo", 3.2f, cam, (t, f) =>
            {
                float rush = Mathf.Clamp01(t / 0.45f);
                han.transform.position = Vector3.Lerp(hPos, new Vector3(0f, gy, -91.5f), rush);
                Sample(han, t < 0.40f ? hRun : hAtk, t < 0.40f ? t : Mathf.Repeat(t - 0.40f, 0.72f));

                float[] hits = { 0.65f, 1.38f, 2.12f };
                for (int i = 0; i < 3; i++)
                {
                    bool hit = t >= hits[i];
                    enemies[i].transform.position = eBase[i] + (hit ? (eBase[i] - hPos).normalized * Mathf.Min(2.4f, (t - hits[i]) * 4.0f) : Vector3.zero);
                    Sample(enemies[i], hit ? rkDie : rkAtk, hit ? t - hits[i] : t, !hit);
                    if (t >= hits[i] - 0.14f && t <= hits[i] + 0.16f)
                    {
                        float ang = i == 1 ? -24f : (i == 2 ? 24f : 0f);
                        SpawnSlashArc(han.transform.position + Vector3.up * 1.4f + han.transform.forward * 1.0f, Quaternion.Euler(ang, i * 22f - 12f, 0f), 2.75f, 155f, i == 2 ? new Color(1f, 0.48f, 0.10f, 0.95f) : new Color(1f, 0.86f, 0.25f, 0.95f), 0.72f);
                    }
                    if (t >= hits[i] && t <= hits[i] + 0.65f)
                    {
                        float u = (t - hits[i]) / 0.65f;
                        Vector3 ip = enemies[i].transform.position + Vector3.up * 1.3f;
                        SpawnFlash(ip, u, i == 2 ? 5.2f : 3.4f, Color.white, new Color(1f, 0.72f, 0.14f));
                        SpawnSparks(ip, u, 22, 9.2f, Color.white, new Color(1f, 0.72f, 0.16f), 60 + i);
                        SpawnGroundRing(enemies[i].transform.position, u, i == 2 ? 5.8f : 3.6f, new Color(1f, 0.78f, 0.22f, 0.92f), 0.10f, i == 2);
                        AddKeyLight(ip, new Color(1f, 0.75f, 0.20f), 10f * (1f - u), 16f);
                    }
                }
                cam.transform.position = new Vector3(1.8f, gy + 2.5f, -97.8f) + Shake(t, 0.65f, 0.22f, 0.24f) + Shake(t, 1.38f, 0.24f, 0.26f) + Shake(t, 2.12f, 0.34f, 0.38f);
                cam.transform.LookAt(new Vector3(0f, gy + 1.45f, -89.8f));
                cam.fieldOfView = 58f;
            });

            // C09: HANUMAN SEISMIC QUAKE SLAM
            RenderClip("C09_Hanuman_QuakeSlam", 3.0f, cam, (t, f) =>
            {
                Vector3 center = new Vector3(0f, GroundY(new Vector3(0f, 0f, -90.5f), gy), -90.5f);
                float h = t < 1.18f ? Mathf.Sin((t / 1.18f) * Mathf.PI) * 5.0f : 0f;
                han.transform.position = Vector3.Lerp(hPos, center, Mathf.Clamp01(t / 1.18f)) + Vector3.up * h;
                Sample(han, t < 1.18f ? hJump : hAtk, t);

                bool hit = t >= 1.20f;
                for (int i = 0; i < 3; i++)
                {
                    Vector3 outDir = (eBase[i] - center).normalized;
                    if (outDir.sqrMagnitude < 0.01f) outDir = Vector3.forward;
                    enemies[i].transform.position = eBase[i] + (hit ? outDir * Mathf.Min(3.5f, (t - 1.20f) * 5.0f) + Vector3.up * Mathf.Max(0f, (t - 1.20f) * 3.0f - 6.0f * (t - 1.20f) * (t - 1.20f)) : Vector3.zero);
                    Sample(enemies[i], hit ? rkDie : rkAtk, hit ? t - 1.20f : t, !hit);
                }
                if (t >= 1.20f)
                {
                    float u = (t - 1.20f) / 1.80f;
                    SpawnFireCloud(center + Vector3.up * 0.5f, u, 16, 5.4f, new Color(1f, 0.85f, 0.30f), new Color(1f, 0.30f, 0.06f), 21);
                    SpawnFlash(center + Vector3.up * 0.8f, u, 7.6f, Color.white, new Color(1f, 0.72f, 0.16f));
                    SpawnGroundRing(center, u, 10.8f, new Color(1f, 0.56f, 0.12f, 0.95f), 0.14f, true);
                    SpawnDebris(center + Vector3.up * 0.4f, u, 18, 9.2f, 33);
                    SpawnSparks(center + Vector3.up * 0.8f, u, 28, 10.5f, Color.white, new Color(1f, 0.68f, 0.16f), 71);
                    AddKeyLight(center + Vector3.up * 2.5f, new Color(1f, 0.68f, 0.18f), 16f * (1f - u * 0.55f), 28f);
                }
                cam.transform.position = new Vector3(-2.1f, gy + 2.8f, -98.8f) + Shake(t, 1.20f, 0.45f, 0.55f);
                cam.transform.LookAt(center + Vector3.up * (h * 0.35f + 1.35f));
                cam.fieldOfView = 60f;
            });

            EditorSceneManager.CloseScene(sc, true);
        }

        public static void CaptureCh10Clip()
        {
            EnsureResources();
            var sc = EditorSceneManager.OpenScene("Assets/Scenes/Chapter10_TheGardenOfAshoka.unity", OpenSceneMode.Additive);
            SceneManager.SetActiveScene(sc);
            EnsureFxRoot(sc);

            GameObject han = null;
            foreach (var r in sc.GetRootGameObjects())
                if (r.name == "Hanuman") han = r;
            DisableMonoBehaviours(han);

            Vector3 hp = han.transform.position;
            float gy = hp.y;
            Vector3 center = hp + Vector3.forward * 2.5f;
            var e1 = SpawnTemp("Assets/Prefabs/Enemies/Rakshasa_Enemy.prefab", center + new Vector3(-2.0f, 0f, 2.2f), Quaternion.Euler(0, 155f, 0), sc, 1.12f);
            var e2 = SpawnTemp("Assets/Prefabs/Enemies/Rakshasa_Enemy.prefab", center + new Vector3(2.0f, 0f, 2.2f), Quaternion.Euler(0, 205f, 0), sc, 1.12f);
            CleanSceneForReel(sc, new HashSet<GameObject> { han, e1, e2 });

            Vector3 e1b = e1.transform.position, e2b = e2.transform.position;
            var hAtk = FindClip(han, "Hanuman_Attack");
            var hJump = FindClip(han, "Hanuman_Jump");
            var rkAtk = FindClip(e1, "Rakshasa_Attack");
            var rkDie = FindClip(e1, "Rakshasa_Death");
            var cam = MakeCam(sc);

            RenderClip("C10_Hanuman_AgniAshoka", 3.0f, cam, (t, f) =>
            {
                float h = t < 0.92f ? Mathf.Sin(t / 0.92f * Mathf.PI) * 3.0f : 0f;
                han.transform.position = Vector3.Lerp(hp, center, Mathf.Clamp01(t / 0.92f)) + Vector3.up * h;
                Sample(han, t < 0.92f ? hJump : hAtk, t);

                bool hit = t >= 0.95f;
                e1.transform.position = e1b + (hit ? new Vector3(-2.2f, 0f, 2.0f) * Mathf.Min(1f, (t - 0.95f) * 2.5f) : Vector3.zero);
                e2.transform.position = e2b + (hit ? new Vector3(2.2f, 0f, 2.0f) * Mathf.Min(1f, (t - 0.95f) * 2.5f) : Vector3.zero);
                Sample(e1, hit ? rkDie : rkAtk, hit ? t - 0.95f : t, !hit);
                Sample(e2, hit ? rkDie : rkAtk, hit ? t - 0.95f : t, !hit);

                SpawnFireCloud(center + new Vector3(0f, 0.5f, 3.8f), Mathf.Repeat(t * 0.7f, 1f), 10, 5.5f, new Color(1f, 0.65f, 0.16f), new Color(1f, 0.16f, 0.02f), 8);

                if (t >= 0.95f)
                {
                    float u = (t - 0.95f) / 2.05f;
                    SpawnFireCloud(center, u, 22, 6.4f, new Color(1f, 0.45f, 0.05f), new Color(0.88f, 0.08f, 0.02f), 19);
                    SpawnFlash(center + Vector3.up * 0.9f, u, 6.0f, new Color(1f, 0.65f, 0.14f, 0.72f), new Color(0.95f, 0.18f, 0.02f, 0.85f));
                    SpawnGroundRing(center, u, 10.4f, new Color(1f, 0.16f, 0.02f, 1.0f), 0.16f, true);
                    SpawnSparks(center + Vector3.up * 0.9f, u, 28, 10.2f, new Color(1f, 0.80f, 0.20f), new Color(1f, 0.16f, 0.02f), 81);
                    AddKeyLight(center + Vector3.up * 2.6f, new Color(1f, 0.30f, 0.04f), 14f * (1f - u * 0.5f), 28f);
                }
                cam.transform.position = new Vector3(2.4f, gy + 2.9f, hp.z - 6.8f) + Shake(t, 0.95f, 0.42f, 0.52f);
                cam.transform.LookAt(center + Vector3.up * 1.4f);
                cam.fieldOfView = 60f;
            });

            EditorSceneManager.CloseScene(sc, true);
        }

        public static void CaptureCh12Clip()
        {
            EnsureResources();
            var sc = EditorSceneManager.OpenScene("Assets/Scenes/Chapter12_TheBattleForLanka.unity", OpenSceneMode.Additive);
            SceneManager.SetActiveScene(sc);
            EnsureFxRoot(sc);

            GameObject han = null, kumbh = null, rama = null, laksh = null, ravana = null;
            foreach (var r in sc.GetRootGameObjects())
            {
                if (r.name == "Hanuman") han = r;
                if (r.name == "Kumbhakarna") kumbh = r;
                if (r.name == "Rama") rama = r;
                if (r.name == "Lakshmana") laksh = r;
                if (r.name == "Ravana") ravana = r;
            }
            if (rama) rama.SetActive(false);
            if (laksh) laksh.SetActive(false);
            if (ravana) ravana.SetActive(false);
            if (kumbh) kumbh.SetActive(true);
            CleanSceneForReel(sc, new HashSet<GameObject> { han, kumbh });
            DisableMonoBehaviours(han);
            DisableMonoBehaviours(kumbh);

            Vector3 kPos = new Vector3(0f, 0f, -123f);
            Vector3 hStart = new Vector3(0f, 0f, -132f);
            han.transform.SetPositionAndRotation(hStart, Quaternion.LookRotation(kPos - hStart));
            kumbh.transform.SetPositionAndRotation(kPos, Quaternion.LookRotation(hStart - kPos));

            var hJump = FindClip(han, "Hanuman_Jump");
            var hAtk = FindClip(han, "Hanuman_Attack");
            var kAtk = FindClip(kumbh, "Rakshasa_Attack");
            var kDie = FindClip(kumbh, "Rakshasa_Die");
            var cam = MakeCam(sc);

            RenderClip("C11_Hanuman_TitanVsKumbh", 3.2f, cam, (t, f) =>
            {
                float grow = t < 1.1f ? Mathf.Lerp(1.0f, 1.95f, Mathf.SmoothStep(0f, 1f, t / 1.1f)) : 1.95f;
                han.transform.localScale = Vector3.one * grow;
                Vector3 hitSpot = new Vector3(0f, 0f, -126.2f);
                float h = (t >= 0.70f && t <= 1.54f) ? Mathf.Sin((t - 0.70f) / 0.84f * Mathf.PI) * 6.2f : 0f;
                han.transform.position = Vector3.Lerp(hStart, hitSpot, Mathf.Clamp01(t / 1.54f)) + Vector3.up * h;
                Sample(han, t >= 0.70f && t <= 1.54f ? hJump : hAtk, t);

                bool kHit = t >= 1.55f;
                kumbh.transform.position = kPos + (kHit ? Vector3.forward * Mathf.Min(2.5f, (t - 1.55f) * 3.0f) : Vector3.zero);
                Sample(kumbh, kHit ? kDie : kAtk, kHit ? t - 1.55f : t, !kHit);

                // Soft golden titan aura behind Hanuman (never washes out his face!)
                SpawnBillboard(han.transform.position + Vector3.up * (1.1f * grow), 3.6f * grow, new Color(1f, 0.82f, 0.22f, 0.28f));

                if (t >= 0.50f && t <= 1.05f)
                {
                    float u = (t - 0.50f) / 0.55f;
                    SpawnGroundRing(kPos + Vector3.back * 2.5f, u, 6.4f, new Color(1f, 0.28f, 0.08f, 0.92f), 0.14f, true);
                }
                if (t >= 1.55f)
                {
                    float u = (t - 1.55f) / 1.65f;
                    Vector3 blast = hitSpot + Vector3.up * 1.4f;
                    SpawnFlash(blast, u, 9.2f, Color.white, new Color(1f, 0.82f, 0.22f));
                    SpawnGroundRing(hitSpot, u, 13.0f, new Color(1f, 0.65f, 0.16f, 0.95f), 0.18f, true);
                    SpawnRibbonBeam(blast + Vector3.up * 16f, blast, 1.05f * (1f - u), Color.white, new Color(1f, 0.85f, 0.25f, 0.88f));
                    SpawnDebris(hitSpot + Vector3.up * 0.5f, u, 22, 11f, 99);
                    SpawnSparks(blast, u, 30, 12.2f, Color.white, new Color(1f, 0.85f, 0.22f), 95);
                    AddKeyLight(blast + Vector3.up * 3.0f, new Color(1f, 0.86f, 0.28f), 20f * (1f - u * 0.5f), 32f);
                }
                cam.transform.position = Vector3.Lerp(new Vector3(3.6f, 3.6f, -138.8f), new Vector3(-3.2f, 4.6f, -137.4f), t / 3.2f)
                    + Shake(t, 0.55f, 0.24f, 0.28f) + Shake(t, 1.55f, 0.50f, 0.60f);
                cam.transform.LookAt(new Vector3(0f, 3.4f, -125.0f));
                cam.fieldOfView = 62f;
            });

            EditorSceneManager.CloseScene(sc, true);
        }
    }
}
