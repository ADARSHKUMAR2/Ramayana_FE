using System.Collections.Generic;
using Source.Combat;
using Source.Enemies;
using Source.Interaction;
using Source.Quests;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Source.Editor
{
    /// <summary>
    /// Imports the 3 Blender-sculpted Chapter 5 guardians (KhadgaPhantom, AgniYaksha, DandakaGolem),
    /// creates emissive URP PBR materials, builds ready-to-use prefabs with Health + DandakaGuardianAI +
    /// floating named health bars, and installs escalating Chapter 5 battles into Chapter5_Forest.unity.
    /// </summary>
    public static class Chapter5NewEnemiesSetupEditor
    {
        private const string ModelDir = "Assets/Art/Characters/Ch5Enemies/";
        private const string MatDir = "Assets/Art/Characters/Ch5Enemies/Materials/";
        private const string PrefabDir = "Assets/Prefabs/Enemies/";
        private const string ScenePath = "Assets/Scenes/Chapter5_Forest.unity";

        [MenuItem("Ramayana/Chapter 5/Build & Install New Guardian Enemies")]
        public static void BuildAndInstall()
        {
            EnsureFolder("Assets/Art/Characters/Ch5Enemies");
            EnsureFolder(MatDir.TrimEnd('/'));
            EnsureFolder("Assets/Prefabs/Enemies");

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            var kpPrefab = BuildGuardianPrefab(
                "KhadgaPhantom.fbx", "Enemy_KhadgaPhantom.prefab",
                DandakaGuardianType.KhadgaPhantom, "KHADGA PHANTOM",
                maxHp: 95f, radius: 0.48f, height: 2.05f, barHeight: 2.48f, scale: 1.02f);

            var ayPrefab = BuildGuardianPrefab(
                "AgniYaksha.fbx", "Enemy_AgniYaksha.prefab",
                DandakaGuardianType.AgniYaksha, "AGNI YAKSHA",
                maxHp: 82f, radius: 0.55f, height: 2.65f, barHeight: 3.18f, scale: 1.0f);

            var dgPrefab = BuildGuardianPrefab(
                "DandakaGolem.fbx", "Enemy_DandakaGolem.prefab",
                DandakaGuardianType.DandakaGolem, "DANDAKA GOLEM",
                maxHp: 235f, radius: 0.78f, height: 2.85f, barHeight: 3.65f, scale: 1.06f);

            InstallIntoChapter5Scene(kpPrefab, ayPrefab, dgPrefab);
            AssetDatabase.SaveAssets();
            Debug.Log("[Chapter5NewEnemies] Built 3 new Blender guardians and installed Chapter 5 battles!");
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = System.IO.Path.GetDirectoryName(path).Replace("\\", "/");
            string leaf = System.IO.Path.GetFileName(path);
            AssetDatabase.CreateFolder(parent, leaf);
        }

        private static GameObject BuildGuardianPrefab(
            string fbxName, string prefabName, DandakaGuardianType type, string displayName,
            float maxHp, float radius, float height, float barHeight, float scale)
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
            if (fbx == null)
            {
                Debug.LogError("[Chapter5NewEnemies] Missing FBX: " + fbxPath);
                return null;
            }

            var root = new GameObject(displayName.Replace(" ", "_"));
            root.layer = LayerMask.NameToLayer("Default");

            var cc = root.AddComponent<CharacterController>();
            cc.radius = radius;
            cc.height = height;
            cc.center = new Vector3(0f, height * 0.5f, 0f);

            var health = root.AddComponent<Health>();
            var hso = new SerializedObject(health);
            hso.FindProperty("_maximumHealth").floatValue = maxHp;
            hso.ApplyModifiedPropertiesWithoutUndo();

            var ai = root.AddComponent<DandakaGuardianAI>();
            ai.Configure(type, displayName, maxHp, aggroRadius: 19f, QuestObjectiveId.DefendPanchavatiHermitage, true);

            // Attach Blender model & upgrade all materials to crisp HDR emissive URP Lit materials
            var model = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
            model.name = "Model";
            model.transform.SetParent(root.transform, false);
            model.transform.localPosition = Vector3.zero;
            // Blender exported Z-up (+Y front) -> (-90 X, 180 Y) maps +Z to Unity +Y (Up) and +Y to Unity +Z (Forward)!
            model.transform.localRotation = Quaternion.Euler(-90f, 180f, 0f);
            model.transform.localScale = Vector3.one * scale;
            ApplyEmissiveMaterials(model, type);

            // Sleek floating named health bar
            CreateWorldHealthBar(root.transform, health, displayName, barHeight, AccentFor(type));

            string prefabPath = PrefabDir + prefabName;
            var saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            return saved;
        }

        private static Color AccentFor(DandakaGuardianType type) => type switch
        {
            DandakaGuardianType.KhadgaPhantom => new Color(0.14f, 1.0f, 0.82f, 1f),
            DandakaGuardianType.AgniYaksha => new Color(1.0f, 0.50f, 0.10f, 1f),
            _ => new Color(0.32f, 1.0f, 0.46f, 1f)
        };

        private static void ApplyEmissiveMaterials(GameObject model, DandakaGuardianType type)
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var map = new Dictionary<string, Material>();

            foreach (var rend in model.GetComponentsInChildren<Renderer>(true))
            {
                var orig = rend.sharedMaterials;
                var next = new Material[orig.Length];
                for (int i = 0; i < orig.Length; i++)
                {
                    string mname = orig[i] != null ? orig[i].name : $"Mat_{type}_{i}";
                    if (!map.TryGetValue(mname, out var custom))
                    {
                        custom = GetOrCreateMaterial(mname, lit, orig[i]);
                        map[mname] = custom;
                    }
                    next[i] = custom;
                }
                rend.sharedMaterials = next;
            }
        }

        private static Material GetOrCreateMaterial(string matName, Shader lit, Material src)
        {
            string safe = matName.Replace(" ", "_").Replace("(", "").Replace(")", "");
            string path = MatDir + safe + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(lit);
                AssetDatabase.CreateAsset(mat, path);
            }

            Color baseCol = src != null && src.HasProperty("_BaseColor") ? src.GetColor("_BaseColor")
                          : src != null ? src.color : Color.gray;
            float metallic = 0.2f;
            float smooth = 0.35f;
            Color emission = Color.black;

            if (safe.Contains("Obsidian")) { baseCol = new Color(0.08f, 0.08f, 0.14f); metallic = 0.65f; smooth = 0.62f; }
            else if (safe.Contains("ShadowCloth")) { baseCol = new Color(0.06f, 0.04f, 0.12f); metallic = 0.05f; smooth = 0.20f; }
            else if (safe.Contains("DarkBronze") || safe.Contains("TempleBronze")) { baseCol = new Color(0.72f, 0.48f, 0.20f); metallic = 0.88f; smooth = 0.70f; }
            else if (safe.Contains("BladeSteel")) { baseCol = new Color(0.24f, 0.30f, 0.38f); metallic = 0.92f; smooth = 0.78f; }
            else if (safe.Contains("CyanRune")) { baseCol = new Color(0.10f, 1.0f, 0.82f); metallic = 0.1f; smooth = 0.85f; emission = new Color(0.12f, 1.0f, 0.82f) * 3.2f; }
            else if (safe.Contains("Basalt")) { baseCol = new Color(0.22f, 0.23f, 0.23f); metallic = 0.15f; smooth = 0.32f; }
            else if (safe.Contains("CrimsonRobe")) { baseCol = new Color(0.58f, 0.12f, 0.08f); metallic = 0.08f; smooth = 0.30f; }
            else if (safe.Contains("SaffronTrim")) { baseCol = new Color(0.90f, 0.50f, 0.12f); metallic = 0.22f; smooth = 0.45f; }
            else if (safe.Contains("MoltenFire")) { baseCol = new Color(1.0f, 0.52f, 0.10f); metallic = 0.0f; smooth = 0.8f; emission = new Color(1.0f, 0.46f, 0.08f) * 3.6f; }
            else if (safe.Contains("IronwoodBark")) { baseCol = new Color(0.24f, 0.15f, 0.09f); metallic = 0.04f; smooth = 0.18f; }
            else if (safe.Contains("ForestMoss")) { baseCol = new Color(0.13f, 0.36f, 0.16f); metallic = 0.02f; smooth = 0.20f; }
            else if (safe.Contains("EmeraldRune")) { baseCol = new Color(0.22f, 1.0f, 0.44f); metallic = 0.05f; smooth = 0.8f; emission = new Color(0.22f, 1.0f, 0.46f) * 3.0f; }
            else if (safe.Contains("AmberCore")) { baseCol = new Color(1.0f, 0.74f, 0.18f); metallic = 0.1f; smooth = 0.8f; emission = new Color(1.0f, 0.72f, 0.18f) * 3.2f; }

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseCol);
            mat.color = baseCol;
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smooth);
            if (emission != Color.black && mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void CreateWorldHealthBar(Transform parent, Health health, string title, float yHeight, Color accent)
        {
            var barGo = new GameObject("WorldHealthBar", typeof(RectTransform), typeof(Canvas));
            barGo.transform.SetParent(parent, false);
            barGo.transform.localPosition = new Vector3(0f, yHeight, 0f);
            barGo.transform.localScale = Vector3.one * 0.01f;

            var canvas = barGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var rt = barGo.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(180f, 44f);

            var bg = new GameObject("Bg", typeof(RectTransform), typeof(Image));
            bg.transform.SetParent(barGo.transform, false);
            var bgr = bg.GetComponent<RectTransform>();
            bgr.anchoredPosition = new Vector2(0f, -8f);
            bgr.sizeDelta = new Vector2(164f, 16f);
            bg.GetComponent<Image>().color = new Color(0.08f, 0.05f, 0.06f, 0.88f);

            var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fill.transform.SetParent(bg.transform, false);
            var fr = fill.GetComponent<RectTransform>();
            fr.anchorMin = Vector2.zero; fr.anchorMax = Vector2.one;
            fr.offsetMin = new Vector2(2f, 2f); fr.offsetMax = new Vector2(-2f, -2f);
            var fimg = fill.GetComponent<Image>();
            fimg.type = Image.Type.Filled;
            fimg.fillMethod = Image.FillMethod.Horizontal;
            fimg.color = accent;

            var lblGo = new GameObject("Title", typeof(RectTransform), typeof(TextMeshProUGUI));
            lblGo.transform.SetParent(barGo.transform, false);
            var lr = lblGo.GetComponent<RectTransform>();
            lr.anchoredPosition = new Vector2(0f, 12f);
            lr.sizeDelta = new Vector2(210f, 24f);
            var tmp = lblGo.GetComponent<TextMeshProUGUI>();
            tmp.text = title;
            tmp.fontSize = 15;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.Lerp(accent, Color.white, 0.35f);

            var whb = barGo.AddComponent<EnemyWorldHealthBar>();
            var so = new SerializedObject(whb);
            so.FindProperty("_healthComponent").objectReferenceValue = health;
            so.FindProperty("_fillImage").objectReferenceValue = fimg;
            so.FindProperty("_visualRoot").objectReferenceValue = barGo;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void InstallIntoChapter5Scene(GameObject kp, GameObject ay, GameObject dg)
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            // Remove old reused Janasthana Rakshasas & any previous Ch5Guardians group
            var oldGroup = GameObject.Find("Ch5_DandakaGuardians");
            if (oldGroup != null) Object.DestroyImmediate(oldGroup);
            foreach (var oldName in new[] { "NPC_JanasthanaRaider_1", "NPC_JanasthanaRaider_3", "NPC_JanasthanaBoss" })
            {
                var o = GameObject.Find(oldName);
                if (o != null) Object.DestroyImmediate(o);
            }

            var group = new GameObject("Ch5_DandakaGuardians");

            // Encounter 1: Climax Southern Clearing (replaces the 3 old Rakshasas — counts toward DefendPanchavatiHermitage!)
            var southPhantom = Spawn(kp, group.transform, "Guardian_Phantom_South", new Vector3(-5.8f, 0.05f, -17.0f), 0f,
                DandakaGuardianType.KhadgaPhantom, "KHADGA PHANTOM", 95f, 19f, QuestObjectiveId.DefendPanchavatiHermitage, true);
            var southYaksha = Spawn(ay, group.transform, "Guardian_Yaksha_South", new Vector3(5.8f, 0.05f, -17.5f), 0f,
                DandakaGuardianType.AgniYaksha, "AGNI YAKSHA", 82f, 22f, QuestObjectiveId.DefendPanchavatiHermitage, true);
            var southGolem = Spawn(dg, group.transform, "Guardian_Golem_Boss", new Vector3(0.0f, 0.05f, -23.5f), 0f,
                DandakaGuardianType.DandakaGolem, "DANDAKA GOLEM", 235f, 22f, QuestObjectiveId.DefendPanchavatiHermitage, true);

            // Rebind MultiStepObjectiveTracker for DefendPanchavatiHermitage so objective progress & final-arrow cinematic track the 3 new guardians!
            foreach (var tracker in Object.FindObjectsByType<MultiStepObjectiveTracker>(FindObjectsInactive.Include))
            {
                var tso = new SerializedObject(tracker);
                var oid = tso.FindProperty("_objectiveId");
                if (oid != null && oid.enumValueIndex == (int)QuestObjectiveId.DefendPanchavatiHermitage)
                {
                    var arr = tso.FindProperty("_trackedTargets");
                    arr.arraySize = 3;
                    arr.GetArrayElementAtIndex(0).objectReferenceValue = southPhantom != null ? southPhantom.GetComponent<Health>() : null;
                    arr.GetArrayElementAtIndex(1).objectReferenceValue = southYaksha != null ? southYaksha.GetComponent<Health>() : null;
                    arr.GetArrayElementAtIndex(2).objectReferenceValue = southGolem != null ? southGolem.GetComponent<Health>() : null;
                    tso.FindProperty("_requiredCount").intValue = 3;
                    tso.ApplyModifiedPropertiesWithoutUndo();
                    Debug.Log("[Chapter5NewEnemies] Rebound MultiStepObjectiveTracker._trackedTargets to the 3 new guardians!");
                }
            }

            // Encounter 2: Godavari Bridge Crossing Patrol (guards approach to Agastya's Surya Arrow!)
            Spawn(kp, group.transform, "Guardian_Phantom_Bridge", new Vector3(30.5f, 0.05f, 11.5f), -110f,
                DandakaGuardianType.KhadgaPhantom, "SHADOW STALKER", 88f, 14f, QuestObjectiveId.ExploreHiddenForestPath, false);
            Spawn(ay, group.transform, "Guardian_Yaksha_Bridge", new Vector3(36.0f, 0.05f, 4.0f), -145f,
                DandakaGuardianType.AgniYaksha, "CINDER YAKSHA", 76f, 16f, QuestObjectiveId.ExploreHiddenForestPath, false);

            // Encounter 3: Western Hermitage Ambush (roams near Sage Sutikshna's path!)
            Spawn(kp, group.transform, "Guardian_Phantom_West", new Vector3(-16.5f, 0.05f, 19.0f), 130f,
                DandakaGuardianType.KhadgaPhantom, "VEIL KHADGA", 85f, 13f, QuestObjectiveId.VisitForestSages, false);
            Spawn(dg, group.transform, "Guardian_Golem_West", new Vector3(-13.5f, 0.05f, 24.5f), 150f,
                DandakaGuardianType.DandakaGolem, "BARK WARDEN", 175f, 13f, QuestObjectiveId.VisitForestSages, false);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static GameObject Spawn(
            GameObject prefab, Transform parent, string objName, Vector3 pos, float yaw,
            DandakaGuardianType type, string title, float hp, float aggro,
            QuestObjectiveId objectiveId, bool countsTowardObjective)
        {
            if (prefab == null) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.name = objName;
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            var ai = go.GetComponent<DandakaGuardianAI>();
            if (ai != null) ai.Configure(type, title, hp, aggro, objectiveId, countsTowardObjective);
            return go;
        }
    }
}
