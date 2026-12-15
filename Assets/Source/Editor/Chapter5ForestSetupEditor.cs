using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using Source.Combat;
using Source.Enemies;
using Source.Interaction;
using Source.Player;
using Source.Quests;
using Source.UI;

namespace Source.Editor
{
    public static class Chapter5ForestSetupEditor
    {
        private const string Chapter5ScenePath = "Assets/Scenes/Chapter5_Forest.unity";
        private const string RamaPrefabPath = "Assets/Prefabs/Player/Rama_Character.prefab";
        private const string SitaPrefabPath = "Assets/Prefabs/Characters/Sita_Character.prefab";
        private const string LakshmanaPrefabPath = "Assets/Prefabs/Characters/Lakshmana_Character.prefab";
        private const string VashishthaPrefabPath = "Assets/Prefabs/Characters/GuruVashishtha_Character.prefab";
        private const string VishvamitraPrefabPath = "Assets/Prefabs/Characters/SageVishvamitra_Character.prefab";
        private const string SurpanakhaPrefabPath = "Assets/Prefabs/Characters/Surpanakha_Character.prefab";
        private const string RakshasaPrefabPath = "Assets/Prefabs/Enemies/Rakshasa_Enemy.prefab";
        private const string HudPrefabPath = "Assets/Prefabs/UI/Ayodhya_GameHUD.prefab";

        private const string CampaignAssetPath = "Assets/GameData/Story/Campaigns/RamayanaCampaign.asset";
        private const string Chapter5AssetPath = "Assets/GameData/Story/Chapters/ChapterDefinition_Chapter5.asset";
        private const string Chapter5QuestPath = "Assets/GameData/Story/Quests/QuestDefinition_Chapter5.asset";
        private const string Chapter5ArtPath = "Assets/Art/Props/Chapter5_ForestLife.png";
        private const string InputActionsPath = "Assets/InputSystem_Actions.inputactions";
        private const string Chapter5MatFolder = "Assets/Art/Materials/Chapter5Forest";
        private const string Chapter5MeshFolder = "Assets/Art/Environment/Chapter5Forest/Meshes";
        private const string ForestPrefabsFolder = "Assets/Prefabs/Environment/Forest";
        private const string ForestTexFolder = "Assets/Art/Environment/Forest/Textures";

        [MenuItem("Project Ayodhya/Build Chapter 5 Forest Scene")]
        public static void BuildChapter5ForestScene()
        {
            GameObject ramaPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(RamaPrefabPath);
            if (ramaPrefab == null)
            {
                Debug.LogError("[Project Ayodhya] Missing Rama_Character.prefab at " + RamaPrefabPath);
                return;
            }

            if (AssetDatabase.LoadAssetAtPath<GameObject>(SurpanakhaPrefabPath) == null)
            {
                SurpanakhaCharacterBuilderEditor.BuildSurpanakhaPrefab();
            }

            GameHudSetupEditor.CreateHudPrefab();
            EnsureFolders();

            Sprite ch5Sprite = LoadOrConfigureSprite(Chapter5ArtPath);
            QuestDefinition ch5Quest = CreateOrUpdateChapter5Quest();
            ChapterDefinition ch5Def = CreateOrUpdateChapter5Definition(ch5Quest, ch5Sprite);
            RegisterChapterInCampaign(ch5Def);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SetupForestLightingAndAtmosphere();

            Transform envRoot = new GameObject("Panchavati_Environment").transform;
            BuildSculptedValleyAndRiver(envRoot);
            BuildEarthenFootpathsAndLanterns(envRoot);
            BuildPanchavatiHermitage(envRoot);
            BuildSageAshramAlcoves(envRoot);
            BuildGodavariLogBridge(envRoot);
            BuildHiddenWaterfallGrove(envRoot);
            PopulateDenseForestValley(envRoot);

            GameObject player = InstantiatePlayer(ramaPrefab, new Vector3(0f, 0.1f, 3.5f));
            Camera mainCam = CreateFollowCamera(player.transform);
            WirePlayerCamera(player, mainCam);

            GameObject systemsRoot = new GameObject("StorySystems");
            QuestManager questManager = CreateStorySystems(systemsRoot, ch5Quest);

            Transform sitaTr;
            Transform lakshTr;
            BuildFamilyAndSageCharacters(envRoot, systemsRoot.transform, questManager, out sitaTr, out lakshTr);
            BuildHiddenGroveAltarAndLore(envRoot, systemsRoot.transform, questManager);
            BuildHermitageDefenseRaiders(envRoot, systemsRoot.transform, questManager);
            Transform surpanakhaTr = BuildSurpanakhaConfrontation(envRoot, questManager);

            CreateEventSystem();
            InstantiateAndWireHud(player, questManager);
            BuildCutsceneController(player.transform, sitaTr, lakshTr, surpanakhaTr);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, Chapter5ScenePath);
            RegisterSceneInBuildSettings(Chapter5ScenePath);
            AssetDatabase.SaveAssets();

            Debug.Log("[Project Ayodhya] Built dense Chapter 5 (Life in the Forest) at " + Chapter5ScenePath);
        }

        private static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");
            if (!AssetDatabase.IsValidFolder("Assets/Art")) AssetDatabase.CreateFolder("Assets", "Art");
            if (!AssetDatabase.IsValidFolder("Assets/Art/Materials")) AssetDatabase.CreateFolder("Assets", "Art");
            if (!AssetDatabase.IsValidFolder(Chapter5MatFolder)) AssetDatabase.CreateFolder("Assets/Art/Materials", "Chapter5Forest");
            if (!AssetDatabase.IsValidFolder("Assets/Art/Environment")) AssetDatabase.CreateFolder("Assets/Art", "Environment");
            if (!AssetDatabase.IsValidFolder("Assets/Art/Environment/Chapter5Forest")) AssetDatabase.CreateFolder("Assets/Art/Environment", "Chapter5Forest");
            if (!AssetDatabase.IsValidFolder(Chapter5MeshFolder)) AssetDatabase.CreateFolder("Assets/Art/Environment/Chapter5Forest", "Meshes");
            if (!AssetDatabase.IsValidFolder("Assets/GameData")) AssetDatabase.CreateFolder("Assets", "GameData");
            if (!AssetDatabase.IsValidFolder("Assets/GameData/Story")) AssetDatabase.CreateFolder("Assets", "GameData");
            if (!AssetDatabase.IsValidFolder("Assets/GameData/Story/Chapters")) AssetDatabase.CreateFolder("Assets/GameData/Story", "Chapters");
            if (!AssetDatabase.IsValidFolder("Assets/GameData/Story/Quests")) AssetDatabase.CreateFolder("Assets/GameData/Story", "Quests");
        }

        private static Sprite LoadOrConfigureSprite(string assetPath)
        {
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null && importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        private static Material CreateLitMat(string matName, Color color, float smoothness = 0.20f)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            string path = Chapter5MatFolder + "/" + matName + ".mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader) { name = matName };
                AssetDatabase.CreateAsset(mat, path);
            }

            mat.shader = shader;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            mat.color = color;
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateTexturedForestMat(
            string matName, string texPath, Color tint, float smoothness, bool transparentWater = false)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            string path = Chapter5MatFolder + "/" + matName + ".mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader) { name = matName };
                AssetDatabase.CreateAsset(mat, path);
            }

            mat.shader = shader;
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (tex != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
                mat.mainTexture = tex;
            }

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
            mat.color = tint;
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);

            if (transparentWater)
            {
                if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
                if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
                if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f);
                if (mat.HasProperty("_SrcBlend")) mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                if (mat.HasProperty("_DstBlend")) mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                if (mat.HasProperty("_ZWrite")) mat.SetInt("_ZWrite", 0);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            }
            else
            {
                if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 0f);
                mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Geometry;
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static QuestDefinition CreateOrUpdateChapter5Quest()
        {
            QuestDefinition quest = AssetDatabase.LoadAssetAtPath<QuestDefinition>(Chapter5QuestPath);
            if (quest == null)
            {
                quest = ScriptableObject.CreateInstance<QuestDefinition>();
                AssetDatabase.CreateAsset(quest, Chapter5QuestPath);
            }

            SerializedObject so = new SerializedObject(quest);
            so.FindProperty("_questId").stringValue = "q5-life-in-the-forest";
            so.FindProperty("_title").stringValue = "Life in the Forest";
            so.FindProperty("_summary").stringValue =
                "Settle at the Panchavati hermitage beside the Godavari, seek counsel from the forest sages, discover Agastya's hidden waterfall grove, defend the hermitage from Rakshasa raiders, and confront Surpanakha.";
            so.FindProperty("_sceneName").stringValue = "Chapter5_Forest";

            SerializedProperty objs = so.FindProperty("_objectives");
            objs.arraySize = 5;

            SetObjective(objs.GetArrayElementAtIndex(0), QuestObjectiveId.SettleInPanchavati,
                "Converse with Goddess Sita and Lord Lakshmana in Panchavati (2)", ObjectiveCompletionType.Interact);
            SetObjective(objs.GetArrayElementAtIndex(1), QuestObjectiveId.VisitForestSages,
                "Visit Sage Sutikshna and Agastya's hermitages in the forest (2)", ObjectiveCompletionType.Interact);
            SetObjective(objs.GetArrayElementAtIndex(2), QuestObjectiveId.ExploreHiddenForestPath,
                "Cross the Godavari log bridge, collect Agastya's Surya Arrow, and activate the grove altar (2)", ObjectiveCompletionType.Interact);
            SetObjective(objs.GetArrayElementAtIndex(3), QuestObjectiveId.DefendPanchavatiHermitage,
                "Defend Panchavati against the Janasthana Rakshasas (3)", ObjectiveCompletionType.DefeatTarget);
            SetObjective(objs.GetArrayElementAtIndex(4), QuestObjectiveId.ConfrontSurpanakha,
                "Confront Surpanakha at the Panchavati clearing", ObjectiveCompletionType.Interact);

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(quest);
            return quest;
        }

        private static void SetObjective(SerializedProperty prop, QuestObjectiveId id, string desc, ObjectiveCompletionType type)
        {
            prop.FindPropertyRelative("_objectiveId").enumValueIndex = (int)id;
            prop.FindPropertyRelative("_description").stringValue = desc;
            prop.FindPropertyRelative("_completionType").enumValueIndex = (int)type;
        }

        private static ChapterDefinition CreateOrUpdateChapter5Definition(QuestDefinition ch5Quest, Sprite previewSprite)
        {
            ChapterDefinition def = AssetDatabase.LoadAssetAtPath<ChapterDefinition>(Chapter5AssetPath);
            if (def == null)
            {
                def = ScriptableObject.CreateInstance<ChapterDefinition>();
                AssetDatabase.CreateAsset(def, Chapter5AssetPath);
            }

            SerializedObject so = new SerializedObject(def);
            so.FindProperty("_chapterNumber").intValue = 5;
            so.FindProperty("_chapterId").stringValue = "ch5-life-in-the-forest";
            so.FindProperty("_title").stringValue = "Life in the Forest";
            so.FindProperty("_synopsis").stringValue =
                "Beside the sunlit waters of the Godavari in Panchavati, Lord Rama, Goddess Sita, and Lord Lakshmana weave a serene forest life inside a humble thatched parnakuti.\n\nDeepen your bond in the clearing, seek blessings from the sages of Dandakaranya, uncover a hidden waterfall sanctuary across the river, repel encroaching Rakshasas, and face the sudden arrival of Surpanakha.";
            so.FindProperty("_completionSummary").stringValue =
                "Thwarted at Panchavati, Surpanakha flees into the shadows vowing Ravana's wrath—shattering the forest peace and heralding the deception ahead.";

            if (previewSprite != null)
            {
                so.FindProperty("_chapterImage").objectReferenceValue = previewSprite;
            }

            SerializedProperty mainQuests = so.FindProperty("_mainQuests");
            mainQuests.arraySize = 1;
            mainQuests.GetArrayElementAtIndex(0).objectReferenceValue = ch5Quest;

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(def);
            return def;
        }

        private static void RegisterChapterInCampaign(ChapterDefinition ch5Def)
        {
            CampaignDefinition campaign = AssetDatabase.LoadAssetAtPath<CampaignDefinition>(CampaignAssetPath);
            if (campaign == null || ch5Def == null) return;

            SerializedObject so = new SerializedObject(campaign);
            SerializedProperty chapters = so.FindProperty("_chapters");
            for (int i = 0; i < chapters.arraySize; i++)
            {
                if (chapters.GetArrayElementAtIndex(i).objectReferenceValue == ch5Def) return;
            }

            int idx = chapters.arraySize;
            chapters.InsertArrayElementAtIndex(idx);
            chapters.GetArrayElementAtIndex(idx).objectReferenceValue = ch5Def;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(campaign);
        }

        private static void SetupForestLightingAndAtmosphere()
        {
            // Match Forest.unity's golden morning light and atmospheric valley mist
            GameObject sunObj = new GameObject("Forest Sun Light");
            Light sun = sunObj.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(34f, 38f, 0f);
            sun.color = new Color(1.0f, 0.90f, 0.72f);
            sun.intensity = 2.0f;
            sun.shadows = LightShadows.Soft;

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.54f, 0.72f, 0.76f);
            RenderSettings.ambientEquatorColor = new Color(0.38f, 0.50f, 0.34f);
            RenderSettings.ambientGroundColor = new Color(0.16f, 0.22f, 0.14f);

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.76f, 0.84f, 0.74f);
            RenderSettings.fogDensity = 0.0085f;
        }

        // =====================================================================
        // TERRAIN HEIGHT FUNCTION (flat clearings/trails + carved river + hills)
        // =====================================================================
        private static float GetRiverCenterX(float z)
        {
            // Gentle winding curve keeping x == 22.0f near the log bridge (z == 6.0f)
            return 22.0f + Mathf.Sin((z - 6.0f) * 0.045f) * 3.2f;
        }

        private static float SampleValleyHeight(float x, float z)
        {
            // 1. Riverbed channel carving along Godavari stream
            float riverX = GetRiverCenterX(z);
            float distRiver = Mathf.Abs(x - riverX);
            float riverCarve = 0f;
            if (distRiver < 6.2f)
            {
                float t = Mathf.Clamp01((6.2f - distRiver) / 2.6f);
                riverCarve = -1.15f * Mathf.SmoothStep(0f, 1f, t);
            }

            // 2. Compute smooth flatness mask (0 = completely flat playable zone, 1 = hilly forest perimeter)
            float clearDist = DistanceOutsidePlayableZones(x, z);
            float hillFactor = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(clearDist / 18f));

            // Multi-octave gentle ridges + outer valley amphitheater walls so horizon feels enclosed & deep
            float undulation =
                (Mathf.Sin(x * 0.085f) * Mathf.Cos(z * 0.075f) * 2.4f +
                 Mathf.Sin((x + z) * 0.14f) * 1.1f + 1.8f);

            float radialDist = Mathf.Sqrt(x * x * 0.65f + (z - 6f) * (z - 6f) * 0.75f);
            float rimLift = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((radialDist - 42f) / 34f)) * 12.5f;

            // Extra cliff backdrop directly east of the hidden waterfall pool
            float waterfallRidge = 0f;
            if (x > 46f && z > -4f && z < 24f)
            {
                float wx = Mathf.Clamp01((x - 46f) / 14f);
                float wz = 1f - Mathf.Clamp01(Mathf.Abs(z - 10f) / 14f);
                waterfallRidge = wx * wz * 8.5f;
            }

            float rawHill = Mathf.Max(0f, undulation) * hillFactor + rimLift + waterfallRidge;
            return rawHill + riverCarve;
        }

        private static float DistanceOutsidePlayableZones(float x, float z)
        {
            float d = 999f;
            d = Mathf.Min(d, DistRect(x, z, -14f, 15f, -34f, 22f));  // Panchavati + South raiders clearing
            d = Mathf.Min(d, DistRect(x, z, -28f, -15f, 17f, 30f)); // West Sage Sutikshna alcove
            d = Mathf.Min(d, DistRect(x, z, 0f, 13f, 28f, 42f));    // North Sage Agastya alcove
            d = Mathf.Min(d, DistRect(x, z, 28f, 46f, 0f, 20f));    // East Waterfall Grove clearing
            d = Mathf.Min(d, DistSegment(x, z, new Vector2(0f, 12f), new Vector2(-22f, 24f)) - 4.0f);
            d = Mathf.Min(d, DistSegment(x, z, new Vector2(0f, 12f), new Vector2(6f, 36f)) - 4.0f);
            d = Mathf.Min(d, DistSegment(x, z, new Vector2(6f, 6f), new Vector2(39f, 8f)) - 4.2f);
            return Mathf.Max(0f, d);
        }

        private static float DistRect(float x, float z, float minX, float maxX, float minZ, float maxZ)
        {
            float dx = Mathf.Max(0f, Mathf.Max(minX - x, x - maxX));
            float dz = Mathf.Max(0f, Mathf.Max(minZ - z, z - maxZ));
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        private static float DistSegment(float px, float pz, Vector2 a, Vector2 b)
        {
            Vector2 p = new Vector2(px, pz);
            Vector2 ab = b - a;
            float lenSq = ab.sqrMagnitude;
            if (lenSq < 1e-4f) return Vector2.Distance(p, a);
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
            return Vector2.Distance(p, a + ab * t);
        }

        private static void BuildSculptedValleyAndRiver(Transform parent)
        {
            Material terrainMat = CreateTexturedForestMat(
                "Ch5_ForestTerrain", ForestTexFolder + "/Forest_TerrainAlbedo.png",
                new Color(0.95f, 0.98f, 0.92f), 0.14f, transparentWater: false);
            Material waterMat = CreateTexturedForestMat(
                "Ch5_GodavariWater", ForestTexFolder + "/Forest_WaterfallWater.png",
                new Color(0.76f, 0.94f, 0.98f, 0.84f), 0.85f, transparentWater: true);

            const int segX = 110;
            const int segZ = 100;
            const float sizeX = 180f;
            const float sizeZ = 160f;
            float startX = -82f;
            float startZ = -74f;

            Mesh terrainMesh = BuildTerrainGridMesh(
                "Panchavati_Terrain", startX, startZ, sizeX, sizeZ, segX, segZ, 0.12f,
                (vx, vz) => SampleValleyHeight(vx, vz));
            terrainMesh = SaveMeshAsset(terrainMesh, Chapter5MeshFolder + "/Panchavati_Terrain.asset");

            GameObject terrainObj = new GameObject("PanchavatiValleyTerrain");
            terrainObj.transform.SetParent(parent, false);
            terrainObj.AddComponent<MeshFilter>().sharedMesh = terrainMesh;
            terrainObj.AddComponent<MeshRenderer>().sharedMaterial = terrainMat;
            terrainObj.AddComponent<MeshCollider>().sharedMesh = terrainMesh;

            // Curved Godavari river surface ribbon sitting flush in the carved channel (y = -0.18f)
            Mesh riverMesh = BuildRiverRibbonMesh("Godavari_RiverSurface", -74f, 86f, 64, 11.2f, -0.18f);
            riverMesh = SaveMeshAsset(riverMesh, Chapter5MeshFolder + "/Godavari_River.asset");

            GameObject riverObj = new GameObject("GodavariWaterStream");
            riverObj.transform.SetParent(parent, false);
            riverObj.AddComponent<MeshFilter>().sharedMesh = riverMesh;
            riverObj.AddComponent<MeshRenderer>().sharedMaterial = waterMat;
        }

        private static Mesh BuildTerrainGridMesh(
            string meshName, float startX, float startZ, float sizeX, float sizeZ,
            int segX, int segZ, float uvScale, System.Func<float, float, float> heightFn)
        {
            int cols = segX + 1;
            int rows = segZ + 1;
            Vector3[] verts = new Vector3[cols * rows];
            Vector2[] uvs = new Vector2[cols * rows];
            int[] tris = new int[segX * segZ * 6];

            for (int iz = 0; iz < rows; iz++)
            {
                float vz = startZ + (iz / (float)segZ) * sizeZ;
                for (int ix = 0; ix < cols; ix++)
                {
                    float vx = startX + (ix / (float)segX) * sizeX;
                    int idx = iz * cols + ix;
                    float vy = heightFn(vx, vz);
                    verts[idx] = new Vector3(vx, vy, vz);
                    uvs[idx] = new Vector2(vx * uvScale, vz * uvScale);
                }
            }

            int ti = 0;
            for (int iz = 0; iz < segZ; iz++)
            {
                for (int ix = 0; ix < segX; ix++)
                {
                    int bl = iz * cols + ix;
                    int br = bl + 1;
                    int tl = bl + cols;
                    int tr = tl + 1;
                    tris[ti++] = bl; tris[ti++] = tl; tris[ti++] = tr;
                    tris[ti++] = bl; tris[ti++] = tr; tris[ti++] = br;
                }
            }

            Mesh mesh = new Mesh { name = meshName };
            mesh.indexFormat = verts.Length > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildRiverRibbonMesh(string meshName, float minZ, float maxZ, int steps, float width, float y)
        {
            Vector3[] verts = new Vector3[(steps + 1) * 2];
            Vector2[] uvs = new Vector2[(steps + 1) * 2];
            int[] tris = new int[steps * 6];
            float halfW = width * 0.5f;

            for (int i = 0; i <= steps; i++)
            {
                float u = i / (float)steps;
                float z = Mathf.Lerp(minZ, maxZ, u);
                float cx = GetRiverCenterX(z);
                verts[i * 2] = new Vector3(cx - halfW, y, z);
                verts[i * 2 + 1] = new Vector3(cx + halfW, y, z);
                uvs[i * 2] = new Vector2(0f, u * 12f);
                uvs[i * 2 + 1] = new Vector2(1.4f, u * 12f);
            }

            int ti = 0;
            for (int i = 0; i < steps; i++)
            {
                int a = i * 2;
                int b = a + 1;
                int c = a + 2;
                int d = a + 3;
                tris[ti++] = a; tris[ti++] = c; tris[ti++] = d;
                tris[ti++] = a; tris[ti++] = d; tris[ti++] = b;
            }

            Mesh m = new Mesh { name = meshName };
            m.vertices = verts;
            m.uv = uvs;
            m.triangles = tris;
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        private static Mesh SaveMeshAsset(Mesh mesh, string assetPath)
        {
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            if (existing != null)
            {
                EditorUtility.CopySerialized(mesh, existing);
                EditorUtility.SetDirty(existing);
                Object.DestroyImmediate(mesh);
                return existing;
            }

            AssetDatabase.CreateAsset(mesh, assetPath);
            return mesh;
        }

        private static void BuildEarthenFootpathsAndLanterns(Transform parent)
        {
            Material warmEarth = CreateTexturedForestMat(
                "Ch5_TrailEarth", ForestTexFolder + "/Forest_SandstoneRuins.png",
                new Color(0.62f, 0.50f, 0.36f), 0.10f);
            Material clearingEarth = CreateTexturedForestMat(
                "Ch5_ClearingEarth", ForestTexFolder + "/Forest_SandstoneRuins.png",
                new Color(0.74f, 0.62f, 0.45f), 0.14f);

            // Subtle Panchavati earth apron around the hermitage hut & Havan Kund
            CreateBox("PanchavatiClearingEarth", parent, new Vector3(0f, 0.008f, 8.2f), new Vector3(13.5f, 0.02f, 13.5f), clearingEarth, removeCollider: true);

            // Organic earth trail segments connecting Panchavati to sages, bridge, waterfall, and raiders
            CreateFootpath("Trail_ToWestSage", parent, new Vector3(-2f, 0.012f, 11f), new Vector3(-22f, 0.012f, 24f), 2.8f, warmEarth);
            CreateFootpath("Trail_ToNorthSage", parent, new Vector3(1f, 0.012f, 12f), new Vector3(6f, 0.012f, 36f), 2.8f, warmEarth);
            CreateFootpath("Trail_ToLogBridge", parent, new Vector3(5f, 0.012f, 6f), new Vector3(17.5f, 0.012f, 6f), 2.8f, warmEarth);
            CreateFootpath("Trail_ToWaterfallAltar", parent, new Vector3(26.5f, 0.012f, 6f), new Vector3(39f, 0.012f, 8f), 2.8f, warmEarth);
            CreateFootpath("Trail_ToSouthClearing", parent, new Vector3(0f, 0.012f, 2f), new Vector3(0f, 0.012f, -26f), 3.4f, warmEarth);

            PlacePathLantern("Lantern_WestPath", parent, new Vector3(-11f, 0f, 19.5f));
            PlacePathLantern("Lantern_NorthPath", parent, new Vector3(4.5f, 0f, 25.5f));
            PlacePathLantern("Lantern_BridgeWest", parent, new Vector3(16.6f, 0f, 3.8f));
            PlacePathLantern("Lantern_BridgeEast", parent, new Vector3(27.4f, 0f, 3.8f));
        }

        private static void BuildPanchavatiHermitage(Transform envRoot)
        {
            Material woodMat = CreateTexturedForestMat("Ch5_SalTimber", ForestTexFolder + "/Forest_BarkMoss.png", new Color(0.76f, 0.54f, 0.36f), 0.18f);
            Material bambooMat = CreateLitMat("Ch5_BambooWall", new Color(0.68f, 0.56f, 0.34f), 0.14f);
            Material thatchMat = CreateLitMat("Ch5_ThatchRoof", new Color(0.58f, 0.45f, 0.22f), 0.08f);
            Material clayMat = CreateLitMat("Ch5_Terracotta", new Color(0.68f, 0.34f, 0.20f), 0.22f);
            Material stoneMat = CreateTexturedForestMat("Ch5_AltarStone", ForestTexFolder + "/Forest_SandstoneRuins.png", new Color(0.84f, 0.78f, 0.68f), 0.16f);
            Material emberMat = CreateLitMat("Ch5_HavanEmbers", new Color(1.0f, 0.46f, 0.10f), 0.40f);
            Material garlandMat = CreateLitMat("Ch5_FlowerGarland", new Color(0.95f, 0.52f, 0.18f), 0.22f);

            Transform hut = new GameObject("Panchavati_Parnakuti").transform;
            hut.SetParent(envRoot, false);
            hut.position = new Vector3(0f, 0f, 14.5f);

            CreateBox("Hut_Plinth", hut, new Vector3(0f, 0.11f, 0f), new Vector3(7.2f, 0.22f, 5.8f), clayMat);
            CreateBox("Hut_Step", hut, new Vector3(0f, 0.055f, -3.2f), new Vector3(2.8f, 0.11f, 0.75f), stoneMat);

            Vector3[] posts =
            {
                new Vector3(-3.2f, 1.55f, -2.5f), new Vector3(3.2f, 1.55f, -2.5f),
                new Vector3(-3.2f, 1.55f, 2.5f),  new Vector3(3.2f, 1.55f, 2.5f),
                new Vector3(-1.3f, 1.55f, -2.5f), new Vector3(1.3f, 1.55f, -2.5f)
            };
            for (int i = 0; i < posts.Length; i++)
            {
                CreateCylinder("Hut_Post_" + i, hut, posts[i], new Vector3(0.24f, 1.45f, 0.24f), woodMat);
            }

            CreateBox("Hut_BackWall", hut, new Vector3(0f, 1.45f, 2.5f), new Vector3(6.4f, 2.5f, 0.20f), bambooMat);
            CreateBox("Hut_LeftWall", hut, new Vector3(-3.2f, 1.45f, 0f), new Vector3(0.20f, 2.5f, 5.0f), bambooMat);
            CreateBox("Hut_RightWall", hut, new Vector3(3.2f, 1.45f, 0f), new Vector3(0.20f, 2.5f, 5.0f), bambooMat);

            CreateBox("Hut_RoofSlope_L", hut, new Vector3(-1.95f, 3.25f, 0f), new Vector3(4.5f, 0.26f, 6.4f), thatchMat, Quaternion.Euler(0f, 0f, 24f));
            CreateBox("Hut_RoofSlope_R", hut, new Vector3(1.95f, 3.25f, 0f), new Vector3(4.5f, 0.26f, 6.4f), thatchMat, Quaternion.Euler(0f, 0f, -24f));
            CreateBox("Hut_RoofRidge", hut, new Vector3(0f, 4.10f, 0f), new Vector3(0.32f, 0.28f, 6.6f), woodMat);
            CreateBox("Hut_PorchGarland", hut, new Vector3(0f, 2.55f, -2.55f), new Vector3(2.8f, 0.14f, 0.14f), garlandMat);

            CreateCylinder("PorchJar_L", hut, new Vector3(-2.15f, 0.48f, -2.85f), new Vector3(0.36f, 0.28f, 0.36f), clayMat);
            CreateCylinder("PorchJar_R", hut, new Vector3(2.15f, 0.48f, -2.85f), new Vector3(0.32f, 0.24f, 0.32f), clayMat);

            Transform kund = new GameObject("Panchavati_HavanKund").transform;
            kund.SetParent(envRoot, false);
            kund.position = new Vector3(0f, 0f, 6.8f);
            CreateBox("Havan_Base", kund, new Vector3(0f, 0.16f, 0f), new Vector3(1.55f, 0.32f, 1.55f), stoneMat);
            CreateBox("Havan_Rim", kund, new Vector3(0f, 0.36f, 0f), new Vector3(1.15f, 0.16f, 1.15f), clayMat);
            CreateBox("Havan_Embers", kund, new Vector3(0f, 0.44f, 0f), new Vector3(0.68f, 0.08f, 0.68f), emberMat);

            GameObject fireLightGo = new GameObject("HavanFireLight");
            fireLightGo.transform.SetParent(kund, false);
            fireLightGo.transform.localPosition = new Vector3(0f, 1.1f, 0f);
            Light fl = fireLightGo.AddComponent<Light>();
            fl.type = LightType.Point;
            fl.color = new Color(1.0f, 0.64f, 0.24f);
            fl.range = 14f;
            fl.intensity = 3.2f;

            GameObject hutLightGo = new GameObject("HutInteriorLight");
            hutLightGo.transform.SetParent(hut, false);
            hutLightGo.transform.localPosition = new Vector3(0f, 2.2f, -0.5f);
            Light hl = hutLightGo.AddComponent<Light>();
            hl.type = LightType.Point;
            hl.color = new Color(1.0f, 0.78f, 0.44f);
            hl.range = 12f;
            hl.intensity = 2.6f;
        }

        private static void BuildSageAshramAlcoves(Transform envRoot)
        {
            Material stoneMat = CreateTexturedForestMat("Ch5_AshramStone", ForestTexFolder + "/Forest_SandstoneRuins.png", new Color(0.84f, 0.78f, 0.68f), 0.16f);
            Material woodMat = CreateTexturedForestMat("Ch5_SalTimber", ForestTexFolder + "/Forest_BarkMoss.png", new Color(0.76f, 0.54f, 0.36f), 0.18f);
            Material emberMat = CreateLitMat("Ch5_HavanEmbers", new Color(1.0f, 0.46f, 0.10f), 0.40f);

            BuildSingleAshram("WestSageAshram", envRoot, new Vector3(-23.5f, 0f, 25.5f), stoneMat, woodMat, emberMat);
            BuildSingleAshram("NorthSageAshram", envRoot, new Vector3(6.8f, 0f, 38.2f), stoneMat, woodMat, emberMat);
        }

        private static void BuildSingleAshram(string name, Transform parent, Vector3 pos, Material stone, Material wood, Material ember)
        {
            Transform ashram = new GameObject(name).transform;
            ashram.SetParent(parent, false);
            ashram.position = pos;

            CreateCylinder("StonePlatform", ashram, new Vector3(0f, 0.05f, 0f), new Vector3(5.6f, 0.10f, 5.6f), stone, removeCollider: true);
            CreateBox("PrayerAltar", ashram, new Vector3(0f, 0.25f, 1.4f), new Vector3(1.2f, 0.5f, 1.2f), stone);
            CreateBox("AltarFlame", ashram, new Vector3(0f, 0.52f, 1.4f), new Vector3(0.45f, 0.08f, 0.45f), ember, removeCollider: true);
            CreateCylinder("SacredStaffPillar_L", ashram, new Vector3(-2.1f, 0.9f, 1.8f), new Vector3(0.22f, 0.9f, 0.22f), wood);
            CreateCylinder("SacredStaffPillar_R", ashram, new Vector3(2.1f, 0.9f, 1.8f), new Vector3(0.22f, 0.9f, 0.22f), wood);

            GameObject lightGo = new GameObject("AshramLight");
            lightGo.transform.SetParent(ashram, false);
            lightGo.transform.localPosition = new Vector3(0f, 1.6f, 1.4f);
            Light l = lightGo.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1.0f, 0.72f, 0.34f);
            l.range = 12f;
            l.intensity = 2.4f;
        }

        private static void BuildGodavariLogBridge(Transform envRoot)
        {
            Material timberMat = CreateTexturedForestMat("Ch5_BridgeBark", ForestTexFolder + "/Forest_BarkMoss.png", new Color(0.86f, 0.72f, 0.58f), 0.14f);
            Material mossMat = CreateLitMat("Ch5_BridgeMoss", new Color(0.24f, 0.39f, 0.18f), 0.10f);

            Transform bridge = new GameObject("Godavari_LogBridge").transform;
            bridge.SetParent(envRoot, false);
            bridge.position = new Vector3(22f, 0f, 6f);

            // Continuous walkable slab (x = 16.5..27.5, y top = +0.11) ensuring smooth bridge crossing
            GameObject deckCollider = new GameObject("WalkableBridgeCollider");
            deckCollider.transform.SetParent(bridge, false);
            deckCollider.transform.localPosition = new Vector3(0f, -0.02f, 0f);
            BoxCollider bc = deckCollider.AddComponent<BoxCollider>();
            bc.size = new Vector3(11.4f, 0.26f, 3.2f);

            CreateCylinder("LogTrunk_N", bridge, new Vector3(0f, 0.01f, 0.72f), new Vector3(0.95f, 5.6f, 0.95f), timberMat, Quaternion.Euler(0f, 0f, 90f), removeCollider: true);
            CreateCylinder("LogTrunk_S", bridge, new Vector3(0f, 0.01f, -0.72f), new Vector3(0.95f, 5.6f, 0.95f), timberMat, Quaternion.Euler(0f, 0f, 90f), removeCollider: true);

            for (int i = -5; i <= 5; i++)
            {
                CreateBox("BridgePlank_" + i, bridge, new Vector3(i * 0.94f, 0.10f, 0f), new Vector3(0.76f, 0.10f, 2.7f), i % 3 == 0 ? mossMat : timberMat, null, removeCollider: true);
            }

            for (int side = -1; side <= 1; side += 2)
            {
                for (float px = -4.2f; px <= 4.3f; px += 4.2f)
                {
                    CreateCylinder("BridgePost", bridge, new Vector3(px, 0.55f, side * 1.38f), new Vector3(0.16f, 0.55f, 0.16f), timberMat, removeCollider: true);
                }
                CreateBox("BridgeRail", bridge, new Vector3(0f, 0.98f, side * 1.38f), new Vector3(9.8f, 0.10f, 0.12f), timberMat);
            }
        }

        private static void BuildHiddenWaterfallGrove(Transform envRoot)
        {
            Material waterMat = CreateTexturedForestMat(
                "Ch5_CascadeWater", ForestTexFolder + "/Forest_WaterfallWater.png",
                new Color(0.84f, 0.96f, 1.0f, 0.88f), 0.86f, transparentWater: true);
            Material rockMat = CreateTexturedForestMat(
                "Ch5_CliffSandstone", ForestTexFolder + "/Forest_SandstoneRuins.png",
                new Color(0.56f, 0.54f, 0.48f), 0.16f);

            GameObject boulderPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ForestPrefabsFolder + "/Forest_MossyBoulder.prefab");
            GameObject fernPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ForestPrefabsFolder + "/Forest_FernCluster.prefab");

            Transform grove = new GameObject("HiddenWaterfallGrove").transform;
            grove.SetParent(envRoot, false);
            grove.position = new Vector3(45f, 0f, 10f);

            // Organic sculpted cliff cluster built from tiered MossyBoulders + textured sandstone shelves (replacing blocky gray cubes)
            if (boulderPrefab != null)
            {
                Vector4[] cliffBoulders =
                {
                    new Vector4(3.8f, 0.6f, -5.2f, 2.4f),
                    new Vector4(4.4f, 2.2f, -4.4f, 2.2f),
                    new Vector4(3.8f, 0.6f,  5.2f, 2.4f),
                    new Vector4(4.4f, 2.2f,  4.4f, 2.2f),
                    new Vector4(5.2f, 1.2f,  0.0f, 3.0f),
                    new Vector4(5.4f, 3.8f, -2.5f, 2.8f),
                    new Vector4(5.4f, 3.8f,  2.5f, 2.8f),
                    new Vector4(5.8f, 6.0f,  0.0f, 3.2f),
                    new Vector4(4.8f, 6.8f, -1.8f, 2.2f),
                    new Vector4(4.8f, 6.8f,  1.8f, 2.2f),
                    new Vector4(1.4f, 0.1f, -4.8f, 1.3f),
                    new Vector4(1.2f, 0.1f,  4.8f, 1.4f),
                    new Vector4(-1.8f, 0.0f, -4.2f, 1.1f),
                    new Vector4(-1.6f, 0.0f,  4.4f, 1.1f),
                };
                for (int i = 0; i < cliffBoulders.Length; i++)
                {
                    GameObject b = (GameObject)PrefabUtility.InstantiatePrefab(boulderPrefab, grove);
                    b.name = "CliffBoulder_" + i;
                    b.transform.localPosition = new Vector3(cliffBoulders[i].x, cliffBoulders[i].y, cliffBoulders[i].z);
                    b.transform.localRotation = Quaternion.Euler((i * 17) % 35, (i * 71) % 360, (i * 13) % 25);
                    b.transform.localScale = Vector3.one * cliffBoulders[i].w;
                }
            }
            else
            {
                CreateBox("CliffBacking", grove, new Vector3(5.4f, 3.8f, 0f), new Vector3(4.2f, 7.6f, 9.6f), rockMat);
            }

            // Textured sandstone ruin pillar beside the sanctuary
            CreateBox("RuinArchBase", grove, new Vector3(-5.2f, 1.2f, 4.6f), new Vector3(1.1f, 2.4f, 1.1f), rockMat);
            CreateBox("RuinArchStep", grove, new Vector3(-5.2f, 0.25f, 4.6f), new Vector3(1.9f, 0.5f, 1.9f), rockMat);

            // Textured flowing waterfall ribbons + organic plunge pool
            CreateBox("CascadeWater_Main", grove, new Vector3(3.15f, 3.4f, 0f), new Vector3(0.28f, 6.8f, 3.4f), waterMat, Quaternion.Euler(0f, 0f, 6f), removeCollider: true);
            CreateBox("CascadeWater_Foam", grove, new Vector3(2.85f, 2.2f, 0.1f), new Vector3(0.22f, 4.4f, 2.1f), waterMat, Quaternion.Euler(0f, 0f, 10f), removeCollider: true);
            CreateCylinder("CascadePool", grove, new Vector3(0.4f, 0.02f, 0f), new Vector3(7.4f, 0.08f, 8.2f), waterMat, removeCollider: true);

            if (fernPrefab != null)
            {
                Vector3[] groveFerns =
                {
                    new Vector3(-1.5f, 0f, -3.5f), new Vector3(1.8f, 0f, -3.9f),
                    new Vector3(-1.2f, 0f,  3.8f), new Vector3(2.0f, 0f,  3.7f),
                    new Vector3(-3.8f, 0f,  4.2f), new Vector3(-4.2f, 0f, -3.2f)
                };
                for (int i = 0; i < groveFerns.Length; i++)
                {
                    GameObject f = (GameObject)PrefabUtility.InstantiatePrefab(fernPrefab, grove);
                    f.transform.localPosition = groveFerns[i];
                    f.transform.localRotation = Quaternion.Euler(0f, i * 64f, 0f);
                }
            }

            GameObject poolLightGo = new GameObject("WaterfallGlowLight");
            poolLightGo.transform.SetParent(grove, false);
            poolLightGo.transform.localPosition = new Vector3(0f, 3.2f, 0f);
            Light pl = poolLightGo.AddComponent<Light>();
            pl.type = LightType.Point;
            pl.color = new Color(0.72f, 0.94f, 1.0f);
            pl.range = 18f;
            pl.intensity = 3.2f;
        }

        // =====================================================================
        // DENSE MULTI-LAYER FOREST VALLEY CANOPY (~340 TREES + ~180 UNDERGROWTH)
        // =====================================================================
        private static void PopulateDenseForestValley(Transform envRoot)
        {
            GameObject banyan = AssetDatabase.LoadAssetAtPath<GameObject>(ForestPrefabsFolder + "/Forest_Tree_BanyanGiant.prefab");
            GameObject sal = AssetDatabase.LoadAssetAtPath<GameObject>(ForestPrefabsFolder + "/Forest_Tree_SalCanopy.prefab");
            GameObject mossy = AssetDatabase.LoadAssetAtPath<GameObject>(ForestPrefabsFolder + "/Forest_Tree_MossyJungle.prefab");
            GameObject treeFern = AssetDatabase.LoadAssetAtPath<GameObject>(ForestPrefabsFolder + "/Forest_Tree_TreeFern.prefab");
            GameObject fern = AssetDatabase.LoadAssetAtPath<GameObject>(ForestPrefabsFolder + "/Forest_FernCluster.prefab");
            GameObject boulder = AssetDatabase.LoadAssetAtPath<GameObject>(ForestPrefabsFolder + "/Forest_MossyBoulder.prefab");

            GameObject[] canopyPool = { banyan, sal, mossy ?? sal, sal, banyan, treeFern ?? sal };
            Transform forest = new GameObject("Panchavati_DenseForestCanopy").transform;
            forest.SetParent(envRoot, false);

            System.Random rng = new System.Random(505);
            List<Vector2> placedTreeCoords = new List<Vector2>(360);

            // 1. Hero trees framing Panchavati clearing, bridge & trails cleanly
            Vector3[] heroFramingTrees =
            {
                new Vector3(-11.2f, 0f, 15.5f),
                new Vector3( 11.4f, 0f, 15.8f),
                new Vector3(-11.8f, 0f,  2.5f),
                new Vector3( 11.6f, 0f,  1.2f),
                new Vector3( 15.5f, 0f, 11.2f),
                new Vector3( 28.5f, 0f, 11.5f),
                new Vector3( 29.2f, 0f,  1.0f),
                new Vector3(-26.5f, 0f, 29.5f),
                new Vector3( 11.2f, 0f, 40.5f),
            };
            for (int i = 0; i < heroFramingTrees.Length; i++)
            {
                Vector3 p = heroFramingTrees[i];
                GameObject src = i % 2 == 0 ? banyan : sal;
                if (src != null)
                {
                    float y = SampleValleyHeight(p.x, p.z);
                    GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(src, forest);
                    go.name = src.name + "_Hero_" + i;
                    go.transform.SetPositionAndRotation(new Vector3(p.x, y, p.z), Quaternion.Euler(0f, (float)(rng.NextDouble() * 360.0), 0f));
                    go.transform.localScale = Vector3.one * (0.95f + (float)rng.NextDouble() * 0.25f);
                    placedTreeCoords.Add(new Vector2(p.x, p.z));
                }
            }

            // 2. Dense procedural valley scatter (~330 trees filling mid-forest & hillside perimeter)
            int targetTrees = 330;
            int attempts = 0;
            int spawnedTrees = 0;
            while (spawnedTrees < targetTrees && attempts < 4500)
            {
                attempts++;
                float x = Mathf.Lerp(-76f, 76f, (float)rng.NextDouble());
                float z = Mathf.Lerp(-66f, 66f, (float)rng.NextDouble());

                if (IsInsideRestrictedTreeZone(x, z)) continue;

                // Ensure trunks don't stack on top of each other
                bool tooClose = false;
                float minSpacing = (Mathf.Abs(x) > 40f || Mathf.Abs(z) > 38f) ? 4.4f : 5.2f;
                float minSq = minSpacing * minSpacing;
                for (int j = 0; j < placedTreeCoords.Count; j++)
                {
                    float dx = placedTreeCoords[j].x - x;
                    float dz = placedTreeCoords[j].y - z;
                    if (dx * dx + dz * dz < minSq)
                    {
                        tooClose = true;
                        break;
                    }
                }
                if (tooClose) continue;

                GameObject prefab = canopyPool[rng.Next(canopyPool.Length)];
                if (prefab == null) continue;

                float groundY = SampleValleyHeight(x, z);
                float scale = 0.88f + (float)rng.NextDouble() * 0.56f;
                GameObject tree = (GameObject)PrefabUtility.InstantiatePrefab(prefab, forest);
                tree.name = prefab.name + "_" + spawnedTrees;
                tree.transform.SetPositionAndRotation(
                    new Vector3(x, groundY, z),
                    Quaternion.Euler(0f, (float)(rng.NextDouble() * 360.0), 0f));
                tree.transform.localScale = Vector3.one * scale;

                placedTreeCoords.Add(new Vector2(x, z));
                spawnedTrees++;
            }

            // 3. Undergrowth ferns & mossy boulders lining paths, riverbanks, and tree bases
            Transform detailRoot = new GameObject("Panchavati_ForestUndergrowth").transform;
            detailRoot.SetParent(envRoot, false);

            int propAttempts = 0;
            int spawnedProps = 0;
            while (spawnedProps < 185 && propAttempts < 2400)
            {
                propAttempts++;
                float x = Mathf.Lerp(-58f, 60f, (float)rng.NextDouble());
                float z = Mathf.Lerp(-52f, 52f, (float)rng.NextDouble());

                if (IsOnTrailOrInsideHutOrAltar(x, z)) continue;

                float riverDist = Mathf.Abs(x - GetRiverCenterX(z));
                if (riverDist < 4.4f) continue;

                bool isBoulder = rng.NextDouble() < 0.28;
                GameObject src = isBoulder ? boulder : (rng.NextDouble() < 0.18 && treeFern != null ? treeFern : fern);
                if (src == null) continue;

                float y = SampleValleyHeight(x, z) - (isBoulder ? 0.12f : 0f);
                float scale = isBoulder ? (0.75f + (float)rng.NextDouble() * 0.70f) : (0.85f + (float)rng.NextDouble() * 0.55f);

                GameObject prop = (GameObject)PrefabUtility.InstantiatePrefab(src, detailRoot);
                prop.name = src.name + "_" + spawnedProps;
                prop.transform.SetPositionAndRotation(
                    new Vector3(x, y, z),
                    Quaternion.Euler(0f, (float)(rng.NextDouble() * 360.0), 0f));
                prop.transform.localScale = Vector3.one * scale;
                spawnedProps++;
            }
        }

        private static bool IsInsideRestrictedTreeZone(float x, float z)
        {
            // Keep Panchavati clearing, Havan Kund, hut, Sita/Lakshmana, Surpanakha, and player spawn clear
            if (x > -10.5f && x < 10.5f && z > -2f && z < 20f) return true;
            // Keep southern raiders clearing & approach clear
            if (x > -10.0f && x < 10.0f && z > -30f && z < 2f) return true;
            // Keep Sage ashram alcoves clear
            if (DistRect(x, z, -26.5f, -18.5f, 20f, 29f) < 1.5f) return true;
            if (DistRect(x, z, 2f, 10.5f, 32f, 41f) < 1.5f) return true;
            // Keep hidden waterfall pool, cliff & Agastya altar clear
            if (x > 33f && x < 54f && z > 2f && z < 19f) return true;
            // Keep Godavari riverbed & bridge entry clear
            if (Mathf.Abs(x - GetRiverCenterX(z)) < 6.4f) return true;
            // Keep walkable earthen paths unobstructed
            if (DistSegment(x, z, new Vector2(0f, 12f), new Vector2(-22f, 24f)) < 3.6f) return true;
            if (DistSegment(x, z, new Vector2(0f, 12f), new Vector2(6f, 36f)) < 3.6f) return true;
            if (DistSegment(x, z, new Vector2(4f, 6f), new Vector2(39f, 8f)) < 3.8f) return true;
            return false;
        }

        private static bool IsOnTrailOrInsideHutOrAltar(float x, float z)
        {
            if (x > -5.5f && x < 5.5f && z > 4.5f && z < 18.5f) return true;
            if (DistSegment(x, z, new Vector2(0f, 12f), new Vector2(-22f, 24f)) < 2.2f) return true;
            if (DistSegment(x, z, new Vector2(0f, 12f), new Vector2(6f, 36f)) < 2.2f) return true;
            if (DistSegment(x, z, new Vector2(4f, 6f), new Vector2(39f, 8f)) < 2.4f) return true;
            if (DistSegment(x, z, new Vector2(0f, 2f), new Vector2(0f, -26f)) < 2.8f) return true;
            if (Vector2.Distance(new Vector2(x, z), new Vector2(39f, 8f)) < 3.5f) return true;
            if (Vector2.Distance(new Vector2(x, z), new Vector2(-22f, 24f)) < 4.5f) return true;
            if (Vector2.Distance(new Vector2(x, z), new Vector2(6f, 36f)) < 4.5f) return true;
            return false;
        }

        private static GameObject InstantiatePlayer(GameObject ramaPrefab, Vector3 spawnPos)
        {
            GameObject player = (GameObject)PrefabUtility.InstantiatePrefab(ramaPrefab);
            player.name = "Rama_Player";
            player.tag = "Player";
            player.transform.SetPositionAndRotation(spawnPos, Quaternion.identity);

            InputActionAsset inputActions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);
            InteractionController interaction = player.GetComponent<InteractionController>() ?? player.AddComponent<InteractionController>();
            SerializedObject icSo = new SerializedObject(interaction);
            icSo.FindProperty("_inputActions").objectReferenceValue = inputActions;
            icSo.FindProperty("_interactionDistance").floatValue = 3.8f;
            icSo.ApplyModifiedPropertiesWithoutUndo();

            return player;
        }

        private static Camera CreateFollowCamera(Transform target)
        {
            GameObject camObj = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener), typeof(CameraController));
            camObj.tag = "MainCamera";
            Camera cam = camObj.GetComponent<Camera>();
            CameraController controller = camObj.GetComponent<CameraController>();

            SerializedObject camSo = new SerializedObject(controller);
            camSo.FindProperty("_target").objectReferenceValue = target;
            camSo.FindProperty("_targetOffset").vector3Value = new Vector3(0f, 1.55f, 0f);
            camSo.FindProperty("_defaultDistance").floatValue = 5.2f;
            camSo.FindProperty("_aimDistance").floatValue = 2.8f;
            camSo.FindProperty("_inputActions").objectReferenceValue = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);
            camSo.ApplyModifiedPropertiesWithoutUndo();

            return cam;
        }

        private static void WirePlayerCamera(GameObject player, Camera mainCam)
        {
            PlayerCombat combat = player.GetComponent<PlayerCombat>();
            if (combat == null) return;
            SerializedObject so = new SerializedObject(combat);
            so.FindProperty("_mainCameraComponent").objectReferenceValue = mainCam;
            so.FindProperty("_cameraControllerComponent").objectReferenceValue = mainCam.GetComponent<CameraController>();
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static QuestManager CreateStorySystems(GameObject root, QuestDefinition ch5Quest)
        {
            QuestManager questManager = root.AddComponent<QuestManager>();
            CampaignProgressionManager campaignManager = root.AddComponent<CampaignProgressionManager>();

            if (ch5Quest != null)
            {
                SerializedObject qmSo = new SerializedObject(questManager);
                qmSo.FindProperty("_questDefinition").objectReferenceValue = ch5Quest;
                qmSo.FindProperty("_questTitle").stringValue = ch5Quest.Title;
                qmSo.ApplyModifiedPropertiesWithoutUndo();
            }

            CampaignDefinition campaign = AssetDatabase.LoadAssetAtPath<CampaignDefinition>(CampaignAssetPath);
            if (campaign != null)
            {
                SerializedObject cmSo = new SerializedObject(campaignManager);
                cmSo.FindProperty("_campaignDefinition").objectReferenceValue = campaign;
                cmSo.FindProperty("_questManagerComponent").objectReferenceValue = questManager;
                cmSo.FindProperty("_startCampaignOnEnable").boolValue = true;
                cmSo.ApplyModifiedPropertiesWithoutUndo();
            }

            return questManager;
        }

        private static void BuildFamilyAndSageCharacters(
            Transform envRoot, Transform systemsParent, QuestManager questManager,
            out Transform sitaTr, out Transform lakshTr)
        {
            CreateDialogueTracker("Tracker_SettlePanchavati", systemsParent, questManager,
                QuestObjectiveId.SettleInPanchavati, 2, "Panchavati Counsel: {0} / {1}");

            GameObject sita = SpawnChoiceDialogueNpc(
                "NPC_GoddessSita", envRoot, new Vector3(-2.3f, 0f, 8.2f), new Vector3(0f, 150f, 0f),
                SitaPrefabPath, new Vector3(0f, 1.0f, 0f), 3.4f,
                QuestObjectiveId.SettleInPanchavati, InteractionAvailability.WhenObjectiveIsActive,
                "Speak with Goddess Sita", "Panchavati Hermitage", "Goddess Sita", "Sita", false,
                new[]
                {
                    "Even without palace walls, this bamboo parnakuti feels blessed beside the gentle Godavari.",
                    "Where the heart walks in dharma, every forest glade becomes a home."
                },
                "Promise to protect this peaceful refuge together",
                new[]
                {
                    "Sita smiles softly: 'With you and Lakshmana beside me, Panchavati holds no fear.'"
                },
                "Ask her to stay near the hermitage as twilight gathers",
                new[]
                {
                    "Sita nods serenely: 'I shall tend the sacred fire and blossoms while you visit the sages.'"
                },
                "Reassured Sita of peaceful devotion at Panchavati",
                "Asked Sita to watch over the sacred fire altar");

            SitaAnimationDriver sitaDrv = sita.GetComponent<SitaAnimationDriver>();
            if (sitaDrv != null)
            {
                SerializedObject sdSo = new SerializedObject(sitaDrv);
                sdSo.FindProperty("_initialPose").enumValueIndex = (int)SitaPoseState.HoldLotus;
                sdSo.ApplyModifiedPropertiesWithoutUndo();
            }

            GameObject laksh = SpawnChoiceDialogueNpc(
                "NPC_Lakshmana", envRoot, new Vector3(2.4f, 0f, 7.6f), new Vector3(0f, -155f, 0f),
                LakshmanaPrefabPath, new Vector3(0f, 1.0f, 0f), 3.4f,
                QuestObjectiveId.SettleInPanchavati, InteractionAvailability.WhenObjectiveIsActive,
                "Speak with Lord Lakshmana", "Vigilant Brother", "Lord Lakshmana", "Lakshmana", false,
                new[]
                {
                    "The roof thatch holds fast, brother, and the river runs clear past the western rocks.",
                    "Yet forest hermits spoke of scouts stirring near Janasthana. Shall I keep bow in hand around the glade?"
                },
                "Praise his vigilance along the Godavari banks",
                new[]
                {
                    "Lakshmana clasps his bow: 'Not a shadow crosses Panchavati without answering my arrows first.'"
                },
                "Ask him to guard Sita while we visit the rishis",
                new[]
                {
                    "Lakshmana bows briskly: 'Seek the sages' blessings, brother—nothing will pass this threshold.'"
                },
                "Entrusted Lakshmana with Panchavati's river watch",
                "Asked Lakshmana to guard Goddess Sita at the hermitage");

            sitaTr = sita.transform;
            lakshTr = laksh.transform;

            CreateDialogueTracker("Tracker_VisitForestSages", systemsParent, questManager,
                QuestObjectiveId.VisitForestSages, 2, "Forest Sages Visited: {0} / {1}");

            SpawnDialogueNpc(
                "NPC_SageSutikshna", envRoot, new Vector3(-22f, 0f, 24f), new Vector3(0f, 138f, 0f),
                VashishthaPrefabPath, new Vector3(0f, 1.0f, 0f), 3.4f,
                QuestObjectiveId.VisitForestSages, InteractionAvailability.WhenObjectiveIsActive,
                "Speak with Sage Sutikshna", "West Ashram Hermit", "Sage Sutikshna", "SageSutikshna", false,
                new[]
                {
                    "Peace be upon you, Prince Rama. Even the forest birds sing calmer since you chose Panchavati.",
                    "Take care near the southern woods—Janasthana's rakshasas grow bold whenever darkness falls."
                });

            SpawnDialogueNpc(
                "NPC_SageAgastyaDisciple", envRoot, new Vector3(6f, 0f, 36f), new Vector3(0f, -165f, 0f),
                VishvamitraPrefabPath, new Vector3(0f, 1.0f, 0f), 3.4f,
                QuestObjectiveId.VisitForestSages, InteractionAvailability.WhenObjectiveIsActive,
                "Speak with Agastya's Disciple", "Sage of Dandakaranya", "Rishi Disciple", "SageAgastya", false,
                new[]
                {
                    "Sage Agastya's blessing endures throughout these groves, Raghava.",
                    "Cross the mossy log bridge across the Godavari stream—there lies a sacred waterfall shrine whose offerings ward the hermitage."
                });
        }

        private static void BuildHiddenGroveAltarAndLore(Transform envRoot, Transform systemsParent, QuestManager questManager)
        {
            Material pedestalMat = CreateTexturedForestMat("Ch5_AltarStonePedestal", ForestTexFolder + "/Forest_SandstoneRuins.png", new Color(0.84f, 0.78f, 0.68f), 0.24f);
            Material runeMat = CreateLitMat("Ch5_AltarGoldSeal", new Color(0.96f, 0.78f, 0.25f), 0.78f);
            Material suryaArrowMat = CreateLitMat("Ch5_SuryaArrowRelic", new Color(0.45f, 1.0f, 0.60f), 0.85f);

            // Multi-step tracker requiring BOTH collecting Agastya's Surya Arrow AND activating Agastya's Grove Altar
            GameObject groveTrackerObj = new GameObject("Tracker_ExploreHiddenGrove");
            groveTrackerObj.transform.SetParent(systemsParent, false);
            MultiStepObjectiveTracker groveTracker = groveTrackerObj.AddComponent<MultiStepObjectiveTracker>();
            SerializedObject gtSo = new SerializedObject(groveTracker);
            gtSo.FindProperty("_questManagerComponent").objectReferenceValue = questManager;
            gtSo.FindProperty("_objectiveId").enumValueIndex = (int)QuestObjectiveId.ExploreHiddenForestPath;
            gtSo.FindProperty("_sourceMode").enumValueIndex = (int)MultiStepSourceMode.InteractablePickups;
            gtSo.FindProperty("_requiredCount").intValue = 2;
            gtSo.FindProperty("_progressLabelFormat").stringValue = "Agastya Grove Relic & Altar: {0} / {1}";
            gtSo.ApplyModifiedPropertiesWithoutUndo();

            BuildSpecialArrowPickupShrine(envRoot, pedestalMat, runeMat, suryaArrowMat);

            GameObject altar = new GameObject("SacredAgastyaGroveAltar");
            altar.transform.SetParent(envRoot, false);
            altar.transform.position = new Vector3(39f, 0f, 8f);

            CreateBox("AltarBaseStep", altar.transform, new Vector3(0f, 0.20f, 0f), new Vector3(2.4f, 0.40f, 2.4f), pedestalMat);
            CreateCylinder("AltarPedestal", altar.transform, new Vector3(0f, 0.72f, 0f), new Vector3(0.95f, 0.50f, 0.95f), pedestalMat);
            CreateCylinder("AltarCapstone", altar.transform, new Vector3(0f, 1.18f, 0f), new Vector3(1.15f, 0.14f, 1.15f), pedestalMat);

            // Centered sacred golden relic seal on top of the altar (kept static so nothing orbits the forest)
            GameObject orb = CreateBox("AgastyaSanctuarySeal", altar.transform, new Vector3(0f, 1.62f, 0f), new Vector3(0.42f, 0.42f, 0.42f), runeMat, Quaternion.Euler(45f, 45f, 0f), true);
            Transform orbVisual = orb.transform;

            SphereCollider trigger = altar.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 0.9f, 0f);
            trigger.radius = 3.2f;

            Interactable inter = altar.AddComponent<Interactable>();
            SerializedObject iSo = new SerializedObject(inter);
            iSo.FindProperty("_interactionType").enumValueIndex = (int)InteractionType.Activate;
            iSo.FindProperty("_availability").enumValueIndex = (int)InteractionAvailability.WhenObjectiveIsActive;
            iSo.FindProperty("_objectiveId").enumValueIndex = (int)QuestObjectiveId.ExploreHiddenForestPath;
            iSo.FindProperty("_interactionPrompt").stringValue = "Awaken Agastya's Grove Altar";
            iSo.FindProperty("_interactionDescription").stringValue = "Gather Panchavati Offerings & Blessing";
            iSo.FindProperty("_canInteractMultipleTimes").boolValue = false;
            iSo.FindProperty("_autoCompleteObjectiveOnInteract").boolValue = false;
            iSo.ApplyModifiedPropertiesWithoutUndo();

            InteractableVfxFeedback vfx = altar.AddComponent<InteractableVfxFeedback>();
            SerializedObject vSo = new SerializedObject(vfx);
            vSo.FindProperty("_interactable").objectReferenceValue = inter;
            vSo.FindProperty("_visualTransform").objectReferenceValue = orbVisual;
            vSo.FindProperty("_style").enumValueIndex = (int)InteractableVfxStyle.MechanismActivate;
            vSo.FindProperty("_accentColor").colorValue = new Color(0.98f, 0.78f, 0.25f, 1f);
            vSo.FindProperty("_idleSpinSpeed").floatValue = 0f;
            vSo.FindProperty("_activatedSpinSpeed").floatValue = 0f;
            vSo.FindProperty("_feedbackMessage").stringValue = "Agastya's blessing awakens! Return to Panchavati—raiders approach from the south!";
            vSo.ApplyModifiedPropertiesWithoutUndo();

            GameObject lorePillar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            lorePillar.name = "OptionalLore_GodavariRishiEdict";
            lorePillar.transform.SetParent(envRoot, false);
            lorePillar.transform.position = new Vector3(35f, 1.0f, 16.5f);
            lorePillar.transform.localScale = new Vector3(0.85f, 2.0f, 0.85f);
            lorePillar.GetComponent<Renderer>().sharedMaterial = pedestalMat;

            GameObject seal = CreateBox("OptionalLore_Seal", lorePillar.transform, new Vector3(0f, 0.65f, 0f),
                new Vector3(0.40f / 0.85f, 0.40f / 2.0f, 0.40f / 0.85f), runeMat, Quaternion.Euler(0f, 45f, 0f), true);

            SphereCollider lTrig = lorePillar.AddComponent<SphereCollider>();
            lTrig.isTrigger = true;
            lTrig.radius = 3.0f;

            DialogueSequenceInteractable lore = lorePillar.AddComponent<DialogueSequenceInteractable>();
            SerializedObject lSo = new SerializedObject(lore);
            lSo.FindProperty("_interactionType").enumValueIndex = (int)InteractionType.Inspect;
            lSo.FindProperty("_availability").enumValueIndex = (int)InteractionAvailability.AlwaysAvailable;
            lSo.FindProperty("_objectiveId").enumValueIndex = (int)QuestObjectiveId.None;
            lSo.FindProperty("_interactionPrompt").stringValue = "Inspect Godavari Rishi Inscription";
            lSo.FindProperty("_interactionDescription").stringValue = "Optional Lore  ·  Agastya Sanctuary";
            lSo.FindProperty("_canInteractMultipleTimes").boolValue = false;
            lSo.FindProperty("_autoCompleteObjectiveOnInteract").boolValue = false;
            lSo.FindProperty("_speakerName").stringValue = "Godavari Rishi Edict";
            lSo.FindProperty("_isOptionalLoreCard").boolValue = true;
            WriteStringArray(lSo.FindProperty("_dialogueLines"), new[]
            {
                "Carved beside the cascade: 'Where the five banyans shade the Godavari bend lies Panchavati, sanctuary of serene dharma.'",
                "'Yet where light gathers deeply, Janasthana's rakshasas watch from the southern thickets.'"
            });
            lSo.ApplyModifiedPropertiesWithoutUndo();

            InteractableVfxFeedback lvfx = lorePillar.AddComponent<InteractableVfxFeedback>();
            SerializedObject lvSo = new SerializedObject(lvfx);
            lvSo.FindProperty("_interactable").objectReferenceValue = lore;
            lvSo.FindProperty("_visualTransform").objectReferenceValue = seal.transform;
            lvSo.FindProperty("_style").enumValueIndex = (int)InteractableVfxStyle.ClueInspect;
            lvSo.FindProperty("_accentColor").colorValue = new Color(0.55f, 0.92f, 1.0f, 1f);
            lvSo.FindProperty("_feedbackMessage").stringValue = "Optional Lore Discovered: Godavari Rishi Inscription";
            lvSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildSpecialArrowPickupShrine(Transform envRoot, Material pedestalMat, Material goldMat, Material arrowGlowMat)
        {
            GameObject pickup = new GameObject("Pickup_AgastyaSpecialArrow");
            pickup.transform.SetParent(envRoot, false);
            pickup.transform.position = new Vector3(34.2f, 0f, 9.8f);

            CreateBox("PickupPlinthBase", pickup.transform, new Vector3(0f, 0.16f, 0f), new Vector3(1.5f, 0.32f, 1.5f), pedestalMat);
            CreateCylinder("PickupPedestal", pickup.transform, new Vector3(0f, 0.56f, 0f), new Vector3(0.68f, 0.38f, 0.68f), pedestalMat);

            GameObject visualRoot = new GameObject("AgastyaSuryaArrowVisual");
            visualRoot.transform.SetParent(pickup.transform, false);
            visualRoot.transform.localPosition = new Vector3(0f, 1.38f, 0f);
            visualRoot.transform.localRotation = Quaternion.Euler(0f, 0f, -22f);

            // Stylized glowing arrow relic (shaft + emerald solar arrowhead + gold fletching fins)
            CreateCylinder("SuryaArrowShaft", visualRoot.transform, Vector3.zero, new Vector3(0.055f, 0.52f, 0.055f), goldMat, Quaternion.identity, true);
            CreateBox("SuryaArrowTip", visualRoot.transform, new Vector3(0f, 0.54f, 0f), new Vector3(0.18f, 0.24f, 0.18f), arrowGlowMat, Quaternion.Euler(45f, 45f, 0f), true);
            CreateBox("SuryaArrowFletchA", visualRoot.transform, new Vector3(0f, -0.44f, 0f), new Vector3(0.24f, 0.22f, 0.03f), arrowGlowMat, Quaternion.identity, true);
            CreateBox("SuryaArrowFletchB", visualRoot.transform, new Vector3(0f, -0.44f, 0f), new Vector3(0.03f, 0.22f, 0.24f), arrowGlowMat, Quaternion.identity, true);

            GameObject lightObj = new GameObject("SuryaRelicLight");
            lightObj.transform.SetParent(pickup.transform, false);
            lightObj.transform.localPosition = new Vector3(0f, 1.55f, 0f);
            Light relicLight = lightObj.AddComponent<Light>();
            relicLight.type = LightType.Point;
            relicLight.color = new Color(0.45f, 1.0f, 0.60f, 1f);
            relicLight.range = 6.0f;
            relicLight.intensity = 2.6f;
            relicLight.shadows = LightShadows.None;

            SphereCollider trig = pickup.AddComponent<SphereCollider>();
            trig.isTrigger = true;
            trig.center = new Vector3(0f, 0.9f, 0f);
            trig.radius = 3.0f;

            Interactable inter = pickup.AddComponent<Interactable>();
            SerializedObject iSo = new SerializedObject(inter);
            iSo.FindProperty("_interactionType").enumValueIndex = (int)InteractionType.Collect;
            iSo.FindProperty("_availability").enumValueIndex = (int)InteractionAvailability.WhenObjectiveIsActive;
            iSo.FindProperty("_objectiveId").enumValueIndex = (int)QuestObjectiveId.ExploreHiddenForestPath;
            iSo.FindProperty("_interactionPrompt").stringValue = "Collect Agastya's Surya Arrow";
            iSo.FindProperty("_interactionDescription").stringValue = "High-Damage Special Arrow [R]  ·  7.5s Cooldown";
            iSo.FindProperty("_canInteractMultipleTimes").boolValue = false;
            iSo.FindProperty("_autoCompleteObjectiveOnInteract").boolValue = false;
            iSo.ApplyModifiedPropertiesWithoutUndo();

            SpecialArrowPickup sap = pickup.AddComponent<SpecialArrowPickup>();
            SerializedObject sSo = new SerializedObject(sap);
            sSo.FindProperty("_interactable").objectReferenceValue = inter;
            sSo.FindProperty("_pickupVisualRoot").objectReferenceValue = visualRoot;
            sSo.FindProperty("_pickupGlowLight").objectReferenceValue = relicLight;
            sSo.ApplyModifiedPropertiesWithoutUndo();

            InteractableVfxFeedback vfx = pickup.AddComponent<InteractableVfxFeedback>();
            SerializedObject vSo = new SerializedObject(vfx);
            vSo.FindProperty("_interactable").objectReferenceValue = inter;
            vSo.FindProperty("_visualTransform").objectReferenceValue = visualRoot.transform;
            vSo.FindProperty("_style").enumValueIndex = (int)InteractableVfxStyle.ClueInspect;
            vSo.FindProperty("_accentColor").colorValue = new Color(0.45f, 1.0f, 0.60f, 1f);
            vSo.FindProperty("_idleSpinSpeed").floatValue = 55f;
            vSo.FindProperty("_feedbackMessage").stringValue = "Collected Agastya's Surya Arrow! Press [R] to fire — high solar damage (7.5s cooldown).";
            vSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildHermitageDefenseRaiders(Transform envRoot, Transform systemsParent, QuestManager questManager)
        {
            Vector3[] spawnPositions =
            {
                new Vector3(-5.5f, 0.02f, -17.5f),
                new Vector3(0.0f, 0.02f, -23.5f),
                new Vector3(5.5f, 0.02f, -17.5f)
            };

            List<Health> tracked = new List<Health>(spawnPositions.Length);
            for (int i = 0; i < spawnPositions.Length; i++)
            {
                bool boss = i == 1;
                Health h = SpawnRakshasaRaider(boss ? "NPC_JanasthanaBoss" : "NPC_JanasthanaRaider_" + (i + 1),
                    envRoot, spawnPositions[i], Quaternion.identity, boss);
                if (h != null) tracked.Add(h);
            }

            GameObject trackerObj = new GameObject("Tracker_DefendHermitage");
            trackerObj.transform.SetParent(systemsParent, false);
            MultiStepObjectiveTracker tracker = trackerObj.AddComponent<MultiStepObjectiveTracker>();
            SerializedObject so = new SerializedObject(tracker);
            so.FindProperty("_questManagerComponent").objectReferenceValue = questManager;
            so.FindProperty("_objectiveId").enumValueIndex = (int)QuestObjectiveId.DefendPanchavatiHermitage;
            so.FindProperty("_sourceMode").enumValueIndex = (int)MultiStepSourceMode.EnemyDefeat;
            so.FindProperty("_requiredCount").intValue = tracked.Count;
            so.FindProperty("_progressLabelFormat").stringValue = "Raiders Defeated: {0} / {1}";

            SerializedProperty prop = so.FindProperty("_trackedTargets");
            prop.arraySize = tracked.Count;
            for (int i = 0; i < tracked.Count; i++)
            {
                prop.GetArrayElementAtIndex(i).objectReferenceValue = tracked[i];
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Health SpawnRakshasaRaider(string name, Transform parent, Vector3 pos, Quaternion rot, bool boss)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(boss ? JanasthanaBossBuilder.PrefabPath : RakshasaPrefabPath);
            if (prefab == null) return null;

            GameObject enemy = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            enemy.name = name;
            enemy.transform.SetPositionAndRotation(pos, rot);

            Health health = enemy.GetComponent<Health>();
            if (health != null && !boss)
            {
                SerializedObject hSo = new SerializedObject(health);
                hSo.FindProperty("_maximumHealth").floatValue = 135f;
                hSo.ApplyModifiedPropertiesWithoutUndo();
            }

            RakshasaCombatAI ai = enemy.GetComponent<RakshasaCombatAI>();
            if (ai != null)
            {
                SerializedObject aiSo = new SerializedObject(ai);
                aiSo.FindProperty("_waitForObjectiveActivation").boolValue = true;
                aiSo.FindProperty("_requiredObjectiveId").enumValueIndex = (int)QuestObjectiveId.DefendPanchavatiHermitage;
                aiSo.ApplyModifiedPropertiesWithoutUndo();
            }

            return health;
        }

        private static Transform BuildSurpanakhaConfrontation(Transform envRoot, QuestManager questManager)
        {
            GameObject surpanakha = SpawnChoiceDialogueNpc(
                "NPC_Surpanakha", envRoot, new Vector3(0.2f, 0f, 1.2f), new Vector3(0f, 0f, 0f),
                SurpanakhaPrefabPath, new Vector3(0f, 1.0f, 0f), 3.8f,
                QuestObjectiveId.ConfrontSurpanakha, InteractionAvailability.WhenObjectiveIsActive,
                "Confront Surpanakha", "Visitor from Janasthana", "Surpanakha", "SurpanakhaConfront", true,
                new[]
                {
                    "Such radiant strength in a lonely forest... Why bind yourself to bark robes and exile, noble prince?",
                    "Leave this frail hermit life—and Sita beside it—and rule the splendors of the southern woods with me!"
                },
                "Refuse firmly in steadfast devotion to Sita",
                new[]
                {
                    "Rama speaks with calm authority: 'My heart and vow belong solely to Sita. Turn back from Panchavati at once.'"
                },
                "Warn her that dharma guards this hermitage",
                new[]
                {
                    "Rama raises his bow: 'Harm not a soul in this ashram, or face the swift justice of Panchavati's guardians.'"
                },
                "Upheld dharma and devotion to Goddess Sita",
                "Stood firm against Surpanakha's threat");

            ObjectiveVisibilityGate gate = surpanakha.AddComponent<ObjectiveVisibilityGate>();
            SerializedObject gSo = new SerializedObject(gate);
            gSo.FindProperty("_questManager").objectReferenceValue = questManager;
            gSo.FindProperty("_requiredObjectiveId").enumValueIndex = (int)QuestObjectiveId.ConfrontSurpanakha;
            gSo.FindProperty("_stayVisibleAfterCompletion").boolValue = true;
            gSo.ApplyModifiedPropertiesWithoutUndo();

            return surpanakha.transform;
        }

        private static void CreateDialogueTracker(
            string name, Transform systemsParent, QuestManager questManager,
            QuestObjectiveId objId, int count, string format)
        {
            GameObject trackerObj = new GameObject(name);
            trackerObj.transform.SetParent(systemsParent, false);
            MultiStepObjectiveTracker tracker = trackerObj.AddComponent<MultiStepObjectiveTracker>();
            SerializedObject trSo = new SerializedObject(tracker);
            trSo.FindProperty("_questManagerComponent").objectReferenceValue = questManager;
            trSo.FindProperty("_objectiveId").enumValueIndex = (int)objId;
            trSo.FindProperty("_sourceMode").enumValueIndex = (int)MultiStepSourceMode.DialogueSequence;
            trSo.FindProperty("_requiredCount").intValue = count;
            trSo.FindProperty("_progressLabelFormat").stringValue = format;
            trSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static GameObject SpawnDialogueNpc(
            string objName, Transform parent, Vector3 pos, Vector3 rot, string prefabPath,
            Vector3 triggerCenter, float triggerRadius,
            QuestObjectiveId objId, InteractionAvailability avail, string prompt, string desc,
            string speaker, string stepId, bool completeObj, string[] lines)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            GameObject npc = prefab != null
                ? (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent)
                : GameObject.CreatePrimitive(PrimitiveType.Capsule);
            npc.name = objName;
            npc.transform.SetPositionAndRotation(pos, Quaternion.Euler(rot));

            SphereCollider trigger = npc.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.center = triggerCenter;
            trigger.radius = triggerRadius;

            DialogueSequenceInteractable dlg = npc.AddComponent<DialogueSequenceInteractable>();
            ConfigureDialogueBase(new SerializedObject(dlg), objId, avail, prompt, desc, speaker, stepId, completeObj, lines);
            return npc;
        }

        private static GameObject SpawnChoiceDialogueNpc(
            string objName, Transform parent, Vector3 pos, Vector3 rot, string prefabPath,
            Vector3 triggerCenter, float triggerRadius,
            QuestObjectiveId objId, InteractionAvailability avail, string prompt, string desc,
            string speaker, string stepId, bool completeObj, string[] introLines,
            string choiceA, string[] respA, string choiceB, string[] respB, string toastA, string toastB)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            GameObject npc = prefab != null
                ? (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent)
                : GameObject.CreatePrimitive(PrimitiveType.Capsule);
            npc.name = objName;
            npc.transform.SetPositionAndRotation(pos, Quaternion.Euler(rot));

            SphereCollider trigger = npc.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.center = triggerCenter;
            trigger.radius = triggerRadius;

            DialogueChoiceInteractable dlg = npc.AddComponent<DialogueChoiceInteractable>();
            SerializedObject so = new SerializedObject(dlg);
            ConfigureDialogueBase(so, objId, avail, prompt, desc, speaker, stepId, completeObj, introLines);

            so.FindProperty("_choiceALabel").stringValue = choiceA;
            so.FindProperty("_choiceBLabel").stringValue = choiceB;
            so.FindProperty("_choiceAToast").stringValue = toastA;
            so.FindProperty("_choiceBToast").stringValue = toastB;

            WriteStringArray(so.FindProperty("_choiceAResponseLines"), respA);
            WriteStringArray(so.FindProperty("_choiceBResponseLines"), respB);
            so.ApplyModifiedPropertiesWithoutUndo();
            return npc;
        }

        private static void ConfigureDialogueBase(
            SerializedObject so, QuestObjectiveId objId, InteractionAvailability avail,
            string prompt, string desc, string speaker, string stepId, bool completeObj, string[] lines)
        {
            so.FindProperty("_interactionType").enumValueIndex = (int)InteractionType.Inspect;
            so.FindProperty("_availability").enumValueIndex = (int)avail;
            so.FindProperty("_objectiveId").enumValueIndex = (int)objId;
            so.FindProperty("_interactionPrompt").stringValue = prompt;
            so.FindProperty("_interactionDescription").stringValue = desc;
            so.FindProperty("_canInteractMultipleTimes").boolValue = false;
            so.FindProperty("_autoCompleteObjectiveOnInteract").boolValue = false;
            so.FindProperty("_speakerName").stringValue = speaker;
            so.FindProperty("_stepId").stringValue = stepId;
            so.FindProperty("_completeObjectiveWhenFinished").boolValue = completeObj;
            WriteStringArray(so.FindProperty("_dialogueLines"), lines);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void WriteStringArray(SerializedProperty prop, string[] lines)
        {
            if (lines == null)
            {
                prop.arraySize = 0;
                return;
            }
            prop.arraySize = lines.Length;
            for (int i = 0; i < lines.Length; i++)
            {
                prop.GetArrayElementAtIndex(i).stringValue = lines[i];
            }
        }

        private static void BuildCutsceneController(
            Transform ramaTransform, Transform sitaTransform, Transform lakshmanaTransform, Transform surpanakhaTransform)
        {
            GameObject go = new GameObject("Chapter5ForestCutscene");
            Chapter5ForestCutsceneController ctrl = go.AddComponent<Chapter5ForestCutsceneController>();
            SerializedObject so = new SerializedObject(ctrl);
            so.FindProperty("_ramaTransform").objectReferenceValue = ramaTransform;
            so.FindProperty("_sitaTransform").objectReferenceValue = sitaTransform;
            so.FindProperty("_lakshmanaTransform").objectReferenceValue = lakshmanaTransform;
            so.FindProperty("_surpanakhaTransform").objectReferenceValue = surpanakhaTransform;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CreateEventSystem()
        {
            if (Object.FindAnyObjectByType<EventSystem>() != null) return;
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            InputSystemUIInputModule uiModule = es.AddComponent<InputSystemUIInputModule>();
            uiModule.AssignDefaultActions();
        }

        private static void InstantiateAndWireHud(GameObject player, QuestManager questManager)
        {
            GameObject hudPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(HudPrefabPath);
            if (hudPrefab == null) return;

            GameObject hud = (GameObject)PrefabUtility.InstantiatePrefab(hudPrefab);
            hud.name = "Ayodhya_GameHUD";
            GameHudController hudController = hud.GetComponent<GameHudController>();
            if (hudController == null) return;

            SerializedObject hudSo = new SerializedObject(hudController);
            hudSo.FindProperty("_playerHealthComponent").objectReferenceValue = player.GetComponent<Health>();
            hudSo.FindProperty("_playerCombatComponent").objectReferenceValue = player.GetComponent<PlayerCombat>();
            hudSo.FindProperty("_interactionControllerComponent").objectReferenceValue = player.GetComponent<InteractionController>();
            hudSo.FindProperty("_questManagerComponent").objectReferenceValue = questManager;
            hudSo.FindProperty("_campaignProgressionManagerComponent").objectReferenceValue = questManager.GetComponent<CampaignProgressionManager>();
            hudSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void RegisterSceneInBuildSettings(string scenePath)
        {
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            for (int i = 0; i < scenes.Count; i++)
            {
                if (scenes[i].path == scenePath)
                {
                    if (!scenes[i].enabled)
                    {
                        scenes[i] = new EditorBuildSettingsScene(scenePath, true);
                        EditorBuildSettings.scenes = scenes.ToArray();
                    }
                    return;
                }
            }

            scenes.Add(new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static GameObject CreateBox(
            string name, Transform parent, Vector3 pos, Vector3 scale, Material mat,
            Quaternion? rot = null, bool removeCollider = false)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot ?? Quaternion.identity;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            if (removeCollider)
            {
                Collider col = go.GetComponent<Collider>();
                if (col != null) Object.DestroyImmediate(col);
            }
            return go;
        }

        private static GameObject CreateCylinder(
            string name, Transform parent, Vector3 pos, Vector3 scale, Material mat,
            Quaternion? rot = null, bool removeCollider = false)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot ?? Quaternion.identity;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            if (removeCollider)
            {
                Collider col = go.GetComponent<Collider>();
                if (col != null) Object.DestroyImmediate(col);
            }
            return go;
        }

        private static void CreateFootpath(string name, Transform parent, Vector3 start, Vector3 end, float width, Material mat)
        {
            Vector3 diff = end - start;
            float dist = diff.magnitude;
            if (dist < 0.1f) return;

            Vector3 mid = (start + end) * 0.5f;
            Quaternion rot = Quaternion.LookRotation(new Vector3(diff.x, 0f, diff.z).normalized, Vector3.up);
            CreateBox(name, parent, mid, new Vector3(width, 0.02f, dist), mat, rot, removeCollider: true);
        }

        private static void PlacePathLantern(string name, Transform parent, Vector3 pos)
        {
            Material postMat = CreateLitMat("Ch5_LanternWood", new Color(0.30f, 0.18f, 0.10f), 0.15f);
            Material capMat = CreateLitMat("Ch5_LanternFlame", new Color(1.0f, 0.78f, 0.30f), 0.75f);

            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;

            CreateCylinder("Post", root.transform, new Vector3(0f, 0.85f, 0f), new Vector3(0.18f, 0.85f, 0.18f), postMat);
            CreateBox("FlameCap", root.transform, new Vector3(0f, 1.82f, 0f), new Vector3(0.28f, 0.24f, 0.28f), capMat, removeCollider: true);

            GameObject lightGo = new GameObject("Light");
            lightGo.transform.SetParent(root.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 2.0f, 0f);
            Light l = lightGo.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1.0f, 0.72f, 0.34f);
            l.range = 10f;
            l.intensity = 2.0f;
        }
    }
}
