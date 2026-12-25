using System.Collections.Generic;
using Source.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Source.Editor
{
    /// <summary>
    /// Imports the 3 Blender-sculpted Chapter 9 Lanka Shore Rakshasas (LankaSentinel, SagaraMayavi,
    /// SamudraAsura), creates HDR emissive URP Lit materials, imports custom Hanuman mobile icons,
    /// saves ready-to-spawn prefabs, and wires Chapter9ShoreBattle into Chapter9_TheGreatLeap.unity.
    /// </summary>
    public static class Chapter9LankaBattleSetupEditor
    {
        private const string ModelDir = "Assets/Art/Characters/Ch9Enemies/";
        private const string MatDir = "Assets/Art/Characters/Ch9Enemies/Materials/";
        private const string PrefabDir = "Assets/Prefabs/Enemies/";
        private const string ScenePath = "Assets/Scenes/Chapter9_TheGreatLeap.unity";

        [MenuItem("Ramayana/Chapter 9/Build & Install Lanka Shore Battle")]
        public static void BuildAndInstall()
        {
            EnsureFolder("Assets/Art/Characters/Ch9Enemies");
            EnsureFolder(MatDir.TrimEnd('/'));
            EnsureFolder("Assets/Prefabs/Enemies");
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            foreach (var n in new[] { "icon_gada", "icon_quake", "icon_titan" })
            {
                string p = "Assets/Resources/UI/Mobile/" + n + ".png";
                var ti = AssetImporter.GetAtPath(p) as TextureImporter;
                if (ti != null)
                {
                    ti.textureType = TextureImporterType.Sprite;
                    ti.spriteImportMode = SpriteImportMode.Single;
                    ti.mipmapEnabled = false;
                    ti.alphaIsTransparency = true;
                    ti.maxTextureSize = 512;
                    ti.SaveAndReimport();
                }
            }

            var sentinel = BuildEnemyPrefab("LankaSentinel.fbx", "Enemy_LankaSentinel.prefab", "LANKA SENTINEL", 2.48f, 1.0f, new Color(1f, 0.36f, 0.12f));
            var mayavi = BuildEnemyPrefab("SagaraMayavi.fbx", "Enemy_SagaraMayavi.prefab", "SAGARA MAYAVI", 3.15f, 1.0f, new Color(0.76f, 0.30f, 1f));
            var asura = BuildEnemyPrefab("SamudraAsura.fbx", "Enemy_SamudraAsura.prefab", "SAMUDRA ASURA", 3.65f, 1.08f, new Color(1f, 0.22f, 0.10f));

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var ch9 = Object.FindAnyObjectByType<Chapter9GreatLeap>();
            if (ch9 != null)
            {
                var battle = ch9.GetComponent<Chapter9ShoreBattle>();
                if (battle == null) battle = ch9.gameObject.AddComponent<Chapter9ShoreBattle>();
                var so = new SerializedObject(battle);
                so.FindProperty("_sentinelPrefab").objectReferenceValue = sentinel;
                so.FindProperty("_mayaviPrefab").objectReferenceValue = mayavi;
                so.FindProperty("_asuraPrefab").objectReferenceValue = asura;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[Chapter9LankaBattle] Built 3 new Lanka Rakshasas and wired Chapter9ShoreBattle!");
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = System.IO.Path.GetDirectoryName(path).Replace("\\", "/");
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
        }

        private static GameObject BuildEnemyPrefab(string fbxName, string prefabName, string title, float barHeight, float scale, Color accent)
        {
            string fbxPath = ModelDir + fbxName;
            var mi = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (mi != null)
            {
                mi.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
                mi.importNormals = ModelImporterNormals.Import;
                mi.SaveAndReimport();
            }
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (fbx == null) { Debug.LogError("[Ch9Battle] Missing FBX: " + fbxPath); return null; }

            var root = new GameObject(title.Replace(" ", "_"));
            var model = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
            model.name = "Model";
            model.transform.SetParent(root.transform, false);
            model.transform.localPosition = Vector3.zero;
            // Upright + facing forward (+Z) from Blender Z-up (+Y front)
            model.transform.localRotation = Quaternion.Euler(-90f, 180f, 0f);
            model.transform.localScale = Vector3.one * scale;
            ApplyMaterials(model);

            // Floating world health bar
            var barGo = new GameObject("WorldHealthBar", typeof(RectTransform), typeof(Canvas));
            barGo.transform.SetParent(root.transform, false);
            barGo.transform.localPosition = new Vector3(0f, barHeight, 0f);
            barGo.transform.localScale = Vector3.one * 0.01f;
            barGo.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            barGo.GetComponent<RectTransform>().sizeDelta = new Vector2(180f, 44f);
            var bg = new GameObject("Bg", typeof(RectTransform), typeof(Image));
            bg.transform.SetParent(barGo.transform, false);
            var bgr = bg.GetComponent<RectTransform>(); bgr.anchoredPosition = new Vector2(0f, -8f); bgr.sizeDelta = new Vector2(164f, 15f);
            bg.GetComponent<Image>().color = new Color(0.08f, 0.05f, 0.06f, 0.90f);
            var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fill.transform.SetParent(bg.transform, false);
            var fr = fill.GetComponent<RectTransform>(); fr.anchorMin = Vector2.zero; fr.anchorMax = Vector2.one; fr.offsetMin = new Vector2(2, 2); fr.offsetMax = new Vector2(-2, -2);
            var fimg = fill.GetComponent<Image>();
            fimg.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            fimg.type = Image.Type.Filled;
            fimg.fillMethod = Image.FillMethod.Horizontal;
            fimg.fillOrigin = (int)Image.OriginHorizontal.Left;
            fimg.color = accent;
            fimg.raycastTarget = false;
            var lbl = new GameObject("Title", typeof(RectTransform), typeof(TextMeshProUGUI));
            lbl.transform.SetParent(barGo.transform, false);
            var lr = lbl.GetComponent<RectTransform>(); lr.anchoredPosition = new Vector2(0f, 12f); lr.sizeDelta = new Vector2(210f, 24f);
            var tmp = lbl.GetComponent<TextMeshProUGUI>();
            tmp.text = title; tmp.fontSize = 15; tmp.fontStyle = FontStyles.Bold; tmp.alignment = TextAlignmentOptions.Center; tmp.color = Color.Lerp(accent, Color.white, 0.35f);

            var saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabDir + prefabName);
            Object.DestroyImmediate(root);
            return saved;
        }

        private static void ApplyMaterials(GameObject model)
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var cache = new Dictionary<string, Material>();
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            {
                var orig = r.sharedMaterials;
                var next = new Material[orig.Length];
                for (int i = 0; i < orig.Length; i++)
                {
                    string n = orig[i] != null ? orig[i].name : "Mat_" + i;
                    if (!cache.TryGetValue(n, out var m))
                    {
                        m = CreateMat(n, lit, orig[i]);
                        cache[n] = m;
                    }
                    next[i] = m;
                }
                r.sharedMaterials = next;
            }
        }

        private static Material CreateMat(string rawName, Shader lit, Material src)
        {
            string safe = rawName.Replace(" ", "_").Replace("(", "").Replace(")", "");
            string path = MatDir + safe + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(lit); AssetDatabase.CreateAsset(mat, path); }

            Color baseCol = src != null && src.HasProperty("_BaseColor") ? src.GetColor("_BaseColor") : Color.gray;
            float met = 0.25f, sm = 0.40f;
            Color em = Color.black;

            if (safe.Contains("CrimsonLacquer")) { baseCol = new Color(0.56f, 0.08f, 0.08f); met = 0.42f; sm = 0.65f; }
            else if (safe.Contains("LankaGold") || safe.Contains("SeaBronze") || safe.Contains("BarnacleBronze")) { baseCol = new Color(0.84f, 0.58f, 0.20f); met = 0.88f; sm = 0.72f; }
            else if (safe.Contains("IronBronze") || safe.Contains("AnchorIron")) { baseCol = new Color(0.20f, 0.22f, 0.25f); met = 0.80f; sm = 0.55f; }
            else if (safe.Contains("EmberCore")) { baseCol = new Color(1f, 0.36f, 0.08f); em = baseCol * 3.4f; }
            else if (safe.Contains("AbyssIndigo")) { baseCol = new Color(0.14f, 0.10f, 0.34f); met = 0.15f; sm = 0.35f; }
            else if (safe.Contains("CoralBone")) { baseCol = new Color(0.46f, 0.34f, 0.42f); met = 0.20f; sm = 0.45f; }
            else if (safe.Contains("VioletStorm")) { baseCol = new Color(0.76f, 0.28f, 1.0f); em = baseCol * 3.6f; }
            else if (safe.Contains("SeaObsidian")) { baseCol = new Color(0.10f, 0.12f, 0.17f); met = 0.55f; sm = 0.55f; }
            else if (safe.Contains("FurnaceRed")) { baseCol = new Color(1f, 0.22f, 0.10f); em = baseCol * 3.6f; }
            else if (safe.Contains("Cape")) { baseCol = new Color(0.36f, 0.06f, 0.08f); met = 0.05f; sm = 0.20f; }

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseCol);
            mat.color = baseCol;
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", met);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", sm);
            if (em != Color.black && mat.HasProperty("_EmissionColor")) { mat.EnableKeyword("_EMISSION"); mat.SetColor("_EmissionColor", em); }
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
