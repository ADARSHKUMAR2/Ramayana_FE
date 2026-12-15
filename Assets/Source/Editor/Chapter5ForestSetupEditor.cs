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
        private const string LandmarkPrefabPath = "Assets/Prefabs/Environment/AncientLandmark.prefab";
        private const string HudPrefabPath = "Assets/Prefabs/UI/Ayodhya_GameHUD.prefab";

        private const string CampaignAssetPath = "Assets/GameData/Story/Campaigns/RamayanaCampaign.asset";
        private const string Chapter5AssetPath = "Assets/GameData/Story/Chapters/ChapterDefinition_Chapter5.asset";
        private const string Chapter5QuestPath = "Assets/GameData/Story/Quests/QuestDefinition_Chapter5.asset";
        private const string Chapter5ArtPath = "Assets/Art/Props/Chapter5_ForestLife.png";
        private const string InputActionsPath = "Assets/InputSystem_Actions.inputactions";
        private const string Chapter5MatFolder = "Assets/Art/Materials/Chapter5Forest";
        private const string ForestPrefabsFolder = "Assets/Prefabs/Environment/Forest";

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
            BuildPanchavatiTerrainAndWater(envRoot);
            BuildPanchavatiHermitage(envRoot);
            BuildGodavariLogBridge(envRoot);
            BuildHiddenWaterfallGrove(envRoot);
            PlaceCenteredForestCanopy(envRoot);

            GameObject player = InstantiatePlayer(ramaPrefab, new Vector3(0f, 0.1f, 3.5f));
            Camera mainCam = CreateFollowCamera(player.transform);
            WirePlayerCamera(player, mainCam);

            GameObject systemsRoot = new GameObject("StorySystems");
            QuestManager questManager = CreateStorySystems(systemsRoot, ch5Quest);

            Transform sitaTr;
            Transform lakshTr;
            Transform surpanakhaTr;
            BuildFamilyAndSageCharacters(envRoot, systemsRoot.transform, questManager, out sitaTr, out lakshTr);
            BuildHiddenGroveAltarAndLore(envRoot);
            BuildHermitageDefenseRaiders(envRoot, systemsRoot.transform, questManager);
            surpanakhaTr = BuildSurpanakhaConfrontation(envRoot, questManager);

            CreateEventSystem();
            InstantiateAndWireHud(player, questManager);
            BuildCutsceneController(player.transform, sitaTr, lakshTr, surpanakhaTr);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, Chapter5ScenePath);
            RegisterSceneInBuildSettings(Chapter5ScenePath);
            AssetDatabase.SaveAssets();

            Debug.Log("[Project Ayodhya] Built Chapter 5 (Life in the Forest) at " + Chapter5ScenePath);
        }

        private static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");
            if (!AssetDatabase.IsValidFolder("Assets/Art")) AssetDatabase.CreateFolder("Assets", "Art");
            if (!AssetDatabase.IsValidFolder("Assets/Art/Materials")) AssetDatabase.CreateFolder("Assets/Art", "Materials");
            if (!AssetDatabase.IsValidFolder(Chapter5MatFolder)) AssetDatabase.CreateFolder("Assets/Art/Materials", "Chapter5Forest");
            if (!AssetDatabase.IsValidFolder("Assets/GameData")) AssetDatabase.CreateFolder("Assets", "GameData");
            if (!AssetDatabase.IsValidFolder("Assets/GameData/Story")) AssetDatabase.CreateFolder("Assets/GameData", "Story");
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
                "Cross the Godavari log bridge and activate Agastya's grove altar", ObjectiveCompletionType.Interact);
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
            GameObject sunObj = new GameObject("Panchavati Morning Sun");
            Light sun = sunObj.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(34f, -38f, 0f);
            sun.color = new Color(1.0f, 0.91f, 0.72f);
            sun.intensity = 1.85f;
            sun.shadows = LightShadows.Soft;

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.56f, 0.76f, 0.68f);
            RenderSettings.ambientEquatorColor = new Color(0.64f, 0.66f, 0.44f);
            RenderSettings.ambientGroundColor = new Color(0.24f, 0.25f, 0.17f);

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.76f, 0.85f, 0.76f);
            RenderSettings.fogDensity = 0.0036f;
        }

        private static void BuildPanchavatiTerrainAndWater(Transform parent)
        {
            Material lushGrass = CreateLitMat("Ch5_LushGrass", new Color(0.21f, 0.40f, 0.17f), 0.10f);
            Material warmEarth = CreateLitMat("Ch5_ForestEarth", new Color(0.42f, 0.32f, 0.21f), 0.08f);
            Material clearingSand = CreateLitMat("Ch5_ClearingSand", new Color(0.58f, 0.48f, 0.32f), 0.12f);
            Material waterMat = CreateLitMat("Ch5_GodavariWater", new Color(0.16f, 0.48f, 0.54f), 0.78f);
            Material riverBedMat = CreateLitMat("Ch5_RiverBed", new Color(0.28f, 0.25f, 0.21f), 0.12f);

            // West main Panchavati & Sages ground (x = -80 .. +18, z = -70 .. +70)
            CreateBox("WestPanchavatiGround", parent, new Vector3(-31f, -0.50f, 0f), new Vector3(98f, 1.0f, 140f), lushGrass);

            // East Hidden Grove bank across the Godavari stream (x = +26 .. +80, z = -70 .. +70)
            CreateBox("EastGroveGround", parent, new Vector3(53f, -0.50f, 0f), new Vector3(54f, 1.0f, 140f), lushGrass);

            // Riverbed + Godavari stream along x = +22 (x = 18 .. +26) -> zero Z-fighting against split ground
            CreateBox("GodavariRiverBed", parent, new Vector3(22f, -0.85f, 0f), new Vector3(9.5f, 0.50f, 140f), riverBedMat);
            CreateBox("GodavariWaterStream", parent, new Vector3(22f, -0.10f, 0f), new Vector3(8.4f, 0.08f, 140f), waterMat);

            // Panchavati Clearing Stone & Packed Earth Court (around (0, 0, 7.5))
            CreateBox("PanchavatiClearingEarth", parent, new Vector3(0f, 0.005f, 7.5f), new Vector3(16f, 0.02f, 16f), clearingSand);

            // Earthen Footpaths connecting Panchavati cleanly to every destination
            CreateFootpath("Trail_ToWestSage", parent, new Vector3(0f, 0.01f, 12f), new Vector3(-22f, 0.01f, 24f), 3.4f, warmEarth);
            CreateFootpath("Trail_ToNorthSage", parent, new Vector3(0f, 0.01f, 12f), new Vector3(6f, 0.01f, 36f), 3.4f, warmEarth);
            CreateFootpath("Trail_ToLogBridge", parent, new Vector3(4f, 0.01f, 6f), new Vector3(18f, 0.01f, 6f), 3.2f, warmEarth);
            CreateFootpath("Trail_ToWaterfallAltar", parent, new Vector3(26f, 0.01f, 6f), new Vector3(39f, 0.01f, 8f), 3.4f, warmEarth);
            CreateFootpath("Trail_ToSouthClearing", parent, new Vector3(0f, 0.01f, 2f), new Vector3(0f, 0.01f, -26f), 4.4f, warmEarth);

            // Subtle lantern posts along the West & North sage paths
            PlacePathLantern("Lantern_WestPath", parent, new Vector3(-11f, 0f, 19.5f));
            PlacePathLantern("Lantern_NorthPath", parent, new Vector3(4.5f, 0f, 25.5f));
            PlacePathLantern("Lantern_BridgeWest", parent, new Vector3(16.8f, 0f, 3.8f));
            PlacePathLantern("Lantern_BridgeEast", parent, new Vector3(27.2f, 0f, 3.8f));
        }

        private static void BuildPanchavatiHermitage(Transform envRoot)
        {
            Material woodMat = CreateLitMat("Ch5_SalTimber", new Color(0.36f, 0.22f, 0.12f), 0.18f);
            Material bambooMat = CreateLitMat("Ch5_BambooWall", new Color(0.68f, 0.56f, 0.34f), 0.14f);
            Material thatchMat = CreateLitMat("Ch5_ThatchRoof", new Color(0.58f, 0.45f, 0.22f), 0.08f);
            Material clayMat = CreateLitMat("Ch5_Terracotta", new Color(0.68f, 0.34f, 0.20f), 0.22f);
            Material stoneMat = CreateLitMat("Ch5_AltarStone", new Color(0.50f, 0.46f, 0.40f), 0.16f);
            Material emberMat = CreateLitMat("Ch5_HavanEmbers", new Color(1.0f, 0.46f, 0.10f), 0.40f);
            Material garlandMat = CreateLitMat("Ch5_FlowerGarland", new Color(0.95f, 0.52f, 0.18f), 0.22f);

            Transform hut = new GameObject("Panchavati_Parnakuti").transform;
            hut.SetParent(envRoot, false);
            hut.position = new Vector3(0f, 0f, 14.5f);

            // Earthen floor plinth & front entry step
            CreateBox("Hut_Plinth", hut, new Vector3(0f, 0.11f, 0f), new Vector3(7.2f, 0.22f, 5.8f), clayMat);
            CreateBox("Hut_Step", hut, new Vector3(0f, 0.055f, -3.2f), new Vector3(2.8f, 0.11f, 0.75f), stoneMat);

            // Six corner & porch sal-wood columns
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

            // Woven bamboo rear and side walls (front remains welcoming & open)
            CreateBox("Hut_BackWall", hut, new Vector3(0f, 1.45f, 2.5f), new Vector3(6.4f, 2.5f, 0.20f), bambooMat);
            CreateBox("Hut_LeftWall", hut, new Vector3(-3.2f, 1.45f, 0f), new Vector3(0.20f, 2.5f, 5.0f), bambooMat);
            CreateBox("Hut_RightWall", hut, new Vector3(3.2f, 1.45f, 0f), new Vector3(0.20f, 2.5f, 5.0f), bambooMat);

            // Pitched thatched roof slopes + ridge beam + floral lintel garland
            CreateBox("Hut_RoofSlope_L", hut, new Vector3(-1.95f, 3.25f, 0f), new Vector3(4.5f, 0.26f, 6.4f), thatchMat, Quaternion.Euler(0f, 0f, 24f));
            CreateBox("Hut_RoofSlope_R", hut, new Vector3(1.95f, 3.25f, 0f), new Vector3(4.5f, 0.26f, 6.4f), thatchMat, Quaternion.Euler(0f, 0f, -24f));
            CreateBox("Hut_RoofRidge", hut, new Vector3(0f, 4.10f, 0f), new Vector3(0.32f, 0.28f, 6.6f), woodMat);
            CreateBox("Hut_PorchGarland", hut, new Vector3(0f, 2.55f, -2.55f), new Vector3(2.8f, 0.14f, 0.14f), garlandMat);

            // Clay water vessels beside porch
            CreateCylinder("PorchJar_L", hut, new Vector3(-2.15f, 0.48f, -2.85f), new Vector3(0.36f, 0.28f, 0.36f), clayMat);
            CreateCylinder("PorchJar_R", hut, new Vector3(2.15f, 0.48f, -2.85f), new Vector3(0.32f, 0.24f, 0.32f), clayMat);

            // Sacred Havan Kund Fire Altar in front courtyard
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

            // Warm interior hut lantern light
            GameObject hutLightGo = new GameObject("HutInteriorLight");
            hutLightGo.transform.SetParent(hut, false);
            hutLightGo.transform.localPosition = new Vector3(0f, 2.2f, -0.5f);
            Light hl = hutLightGo.AddComponent<Light>();
            hl.type = LightType.Point;
            hl.color = new Color(1.0f, 0.78f, 0.44f);
            hl.range = 12f;
            hl.intensity = 2.6f;
        }

        private static void BuildGodavariLogBridge(Transform envRoot)
        {
            Material timberMat = CreateLitMat("Ch5_BridgeLogWood", new Color(0.32f, 0.20f, 0.11f), 0.12f);
            Material mossMat = CreateLitMat("Ch5_BridgeMoss", new Color(0.24f, 0.39f, 0.18f), 0.10f);

            Transform bridge = new GameObject("Godavari_LogBridge").transform;
            bridge.SetParent(envRoot, false);
            bridge.position = new Vector3(22f, 0f, 6f);

            // Walkable invisible slab ensuring CharacterController never snags on curved cylinders
            GameObject deckCollider = new GameObject("WalkableBridgeCollider");
            deckCollider.transform.SetParent(bridge, false);
            deckCollider.transform.localPosition = new Vector3(0f, -0.02f, 0f);
            BoxCollider bc = deckCollider.AddComponent<BoxCollider>();
            bc.size = new Vector3(11.0f, 0.26f, 3.2f);

            // Dual felled tree trunks spanning East-West across the Godavari stream
            CreateCylinder("LogTrunk_N", bridge, new Vector3(0f, 0.01f, 0.72f), new Vector3(0.95f, 5.4f, 0.95f), timberMat, Quaternion.Euler(0f, 0f, 90f), removeCollider: true);
            CreateCylinder("LogTrunk_S", bridge, new Vector3(0f, 0.01f, -0.72f), new Vector3(0.95f, 5.4f, 0.95f), timberMat, Quaternion.Euler(0f, 0f, 90f), removeCollider: true);

            // Plank deck and moss patches
            for (int i = -5; i <= 5; i++)
            {
                CreateBox("BridgePlank_" + i, bridge, new Vector3(i * 0.92f, 0.10f, 0f), new Vector3(0.76f, 0.10f, 2.7f), i % 3 == 0 ? mossMat : timberMat, null, removeCollider: true);
            }

            // Wooden handrail posts & rails
            for (int side = -1; side <= 1; side += 2)
            {
                for (float px = -4.2f; px <= 4.3f; px += 4.2f)
                {
                    CreateCylinder("BridgePost", bridge, new Vector3(px, 0.55f, side * 1.38f), new Vector3(0.16f, 0.55f, 0.16f), timberMat, removeCollider: true);
                }
                CreateBox("BridgeRail", bridge, new Vector3(0f, 0.98f, side * 1.38f), new Vector3(9.4f, 0.10f, 0.12f), timberMat);
            }
        }

        private static void BuildHiddenWaterfallGrove(Transform envRoot)
        {
            Material cliffMat = CreateLitMat("Ch5_CliffRock", new Color(0.36f, 0.34f, 0.30f), 0.12f);
            Material waterMat = CreateLitMat("Ch5_CascadeWater", new Color(0.36f, 0.74f, 0.82f), 0.82f);

            Transform grove = new GameObject("HiddenWaterfallGrove").transform;
            grove.SetParent(envRoot, false);
            grove.position = new Vector3(46f, 0f, 10f);

            // Stepped cliff rocks framing the hidden cascade
            CreateBox("WaterfallCliff_Center", grove, new Vector3(5.5f, 4.2f, 0f), new Vector3(5.0f, 8.8f, 10.5f), cliffMat);
            CreateBox("WaterfallCliff_North", grove, new Vector3(4.5f, 3.2f, 6.2f), new Vector3(5.2f, 6.6f, 4.5f), cliffMat);
            CreateBox("WaterfallCliff_South", grove, new Vector3(4.5f, 2.8f, -6.2f), new Vector3(5.2f, 5.8f, 4.5f), cliffMat);

            // Luminous cascade ribbon & mist plunge pool
            CreateBox("CascadeWaterFall", grove, new Vector3(2.8f, 3.8f, 0f), new Vector3(0.45f, 7.6f, 3.8f), waterMat, removeCollider: true);
            CreateCylinder("CascadePool", grove, new Vector3(-0.2f, 0.02f, 0f), new Vector3(7.2f, 0.08f, 7.2f), waterMat, removeCollider: true);

            GameObject poolLightGo = new GameObject("WaterfallGlowLight");
            poolLightGo.transform.SetParent(grove, false);
            poolLightGo.transform.localPosition = new Vector3(-1.5f, 2.8f, 0f);
            Light pl = poolLightGo.AddComponent<Light>();
            pl.type = LightType.Point;
            pl.color = new Color(0.65f, 0.92f, 1.0f);
            pl.range = 16f;
            pl.intensity = 2.8f;
        }

        private static void PlaceCenteredForestCanopy(Transform envRoot)
        {
            GameObject banyan = AssetDatabase.LoadAssetAtPath<GameObject>(ForestPrefabsFolder + "/Forest_Tree_BanyanGiant.prefab");
            GameObject sal = AssetDatabase.LoadAssetAtPath<GameObject>(ForestPrefabsFolder + "/Forest_Tree_SalCanopy.prefab");
            GameObject mossy = AssetDatabase.LoadAssetAtPath<GameObject>(ForestPrefabsFolder + "/Forest_Tree_MossyJungle.prefab");
            GameObject treeFern = AssetDatabase.LoadAssetAtPath<GameObject>(ForestPrefabsFolder + "/Forest_Tree_TreeFern.prefab");
            GameObject fern = AssetDatabase.LoadAssetAtPath<GameObject>(ForestPrefabsFolder + "/Forest_FernCluster.prefab");
            GameObject boulder = AssetDatabase.LoadAssetAtPath<GameObject>(ForestPrefabsFolder + "/Forest_MossyBoulder.prefab");

            Transform forest = new GameObject("Panchavati_ForestCanopy").transform;
            forest.SetParent(envRoot, false);

            Vector3[] banyanSpots =
            {
                new Vector3(-11f, 0f, 16f),
                new Vector3(-28f, 0f, 28f),
                new Vector3(11f, 0f, 40f),
                new Vector3(34f, 0f, 24f),
                new Vector3(-14f, 0f, -26f),
                new Vector3(13f, 0f, -26f),
                new Vector3(-2f, 0f, -38f)
            };
            SpawnPropGroup(banyan, forest, banyanSpots, 1.0f);

            Vector3[] salSpots =
            {
                new Vector3(-15f, 0f, 4f),
                new Vector3(-20f, 0f, 14f),
                new Vector3(12f, 0f, 19f),
                new Vector3(-6f, 0f, 34f),
                new Vector3(15f, 0f, 30f),
                new Vector3(31f, 0f, -4f),
                new Vector3(44f, 0f, -6f),
                new Vector3(-12f, 0f, -12f),
                new Vector3(12f, 0f, -12f)
            };
            SpawnPropGroup(sal, forest, salSpots, 1.0f);

            Vector3[] mossySpots =
            {
                new Vector3(-32f, 0f, 18f),
                new Vector3(-16f, 0f, 42f),
                new Vector3(0f, 0f, 48f),
                new Vector3(37f, 0f, 29f),
                new Vector3(-22f, 0f, -32f),
                new Vector3(16f, 0f, -34f)
            };
            SpawnPropGroup(mossy ?? sal, forest, mossySpots, 1.0f);

            Vector3[] boulderSpots =
            {
                new Vector3(-8.5f, 0f, -15f),
                new Vector3(8.5f, 0f, -15f),
                new Vector3(-9.5f, 0f, -25f),
                new Vector3(9.5f, 0f, -25f),
                new Vector3(-17f, 0f, 22f),
                new Vector3(34f, 0f, 12f),
                new Vector3(42f, 0f, 2f)
            };
            SpawnPropGroup(boulder, forest, boulderSpots, 1.15f);

            Vector3[] fernSpots =
            {
                new Vector3(-6.2f, 0f, 12f),
                new Vector3(6.2f, 0f, 12f),
                new Vector3(16.5f, 0f, 9f),
                new Vector3(27.5f, 0f, 9f),
                new Vector3(37f, 0f, 4f),
                new Vector3(-19f, 0f, 25f),
                new Vector3(9f, 0f, 33f),
                new Vector3(-4.5f, 0f, -8f),
                new Vector3(4.5f, 0f, -8f)
            };
            SpawnPropGroup(fern ?? treeFern, forest, fernSpots, 1.0f);
        }

        private static void SpawnPropGroup(GameObject prefab, Transform parent, Vector3[] positions, float scaleMult)
        {
            if (prefab == null || positions == null) return;
            for (int i = 0; i < positions.Length; i++)
            {
                GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
                go.transform.position = positions[i];
                go.transform.rotation = Quaternion.Euler(0f, (i * 53) % 360, 0f);
                go.transform.localScale = Vector3.one * scaleMult;
            }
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
            // Objective 1 Tracker: Speak with Sita & Lakshmana (2 / 2)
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

            // Objective 2 Tracker: Visit Forest Sages (2 / 2)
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

        private static void BuildHiddenGroveAltarAndLore(Transform envRoot)
        {
            Material pedestalMat = CreateLitMat("Ch5_AltarStonePedestal", new Color(0.56f, 0.48f, 0.36f), 0.24f);
            Material runeMat = CreateLitMat("Ch5_AltarGoldSeal", new Color(0.96f, 0.78f, 0.25f), 0.78f);

            GameObject altar = new GameObject("SacredAgastyaGroveAltar");
            altar.transform.SetParent(envRoot, false);
            altar.transform.position = new Vector3(39f, 0f, 8f);

            CreateBox("AltarBaseStep", altar.transform, new Vector3(0f, 0.20f, 0f), new Vector3(2.4f, 0.40f, 2.4f), pedestalMat);
            CreateCylinder("AltarPedestal", altar.transform, new Vector3(0f, 0.72f, 0f), new Vector3(0.95f, 0.50f, 0.95f), pedestalMat);

            GameObject landmarkPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(LandmarkPrefabPath);
            Transform orbVisual;
            if (landmarkPrefab != null)
            {
                GameObject lm = (GameObject)PrefabUtility.InstantiatePrefab(landmarkPrefab, altar.transform);
                lm.name = "AgastyaSanctuarySeal";
                lm.transform.localPosition = new Vector3(0f, 1.55f, 0f);
                lm.transform.localScale = Vector3.one * 0.65f;
                Collider col = lm.GetComponent<Collider>();
                if (col != null) Object.DestroyImmediate(col);
                orbVisual = lm.transform;
            }
            else
            {
                GameObject orb = CreateBox("AgastyaSanctuarySeal", altar.transform, new Vector3(0f, 1.55f, 0f), new Vector3(0.45f, 0.45f, 0.45f), runeMat, Quaternion.Euler(45f, 45f, 0f), true);
                orbVisual = orb.transform;
            }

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
            iSo.FindProperty("_autoCompleteObjectiveOnInteract").boolValue = true;
            iSo.ApplyModifiedPropertiesWithoutUndo();

            InteractableVfxFeedback vfx = altar.AddComponent<InteractableVfxFeedback>();
            SerializedObject vSo = new SerializedObject(vfx);
            vSo.FindProperty("_interactable").objectReferenceValue = inter;
            vSo.FindProperty("_visualTransform").objectReferenceValue = orbVisual;
            vSo.FindProperty("_style").enumValueIndex = (int)InteractableVfxStyle.MechanismActivate;
            vSo.FindProperty("_accentColor").colorValue = new Color(0.98f, 0.78f, 0.25f, 1f);
            vSo.FindProperty("_feedbackMessage").stringValue = "Agastya's blessing awakens! Return to Panchavati—raiders approach from the south!";
            vSo.ApplyModifiedPropertiesWithoutUndo();

            // Optional Lore Shrine overlooking the waterfall pool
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
                Health h = SpawnRakshasaRaider("NPC_JanasthanaRaider_" + (i + 1), envRoot, spawnPositions[i], Quaternion.Euler(0f, 0f, 0f));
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

        private static Health SpawnRakshasaRaider(string name, Transform parent, Vector3 pos, Quaternion rot)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RakshasaPrefabPath);
            if (prefab == null) return null;

            GameObject enemy = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            enemy.name = name;
            enemy.transform.SetPositionAndRotation(pos, rot);

            Health health = enemy.GetComponent<Health>();
            if (health != null)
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

            if (enemy.GetComponent<EnemyWorldHealthBar>() == null)
            {
                enemy.AddComponent<EnemyWorldHealthBar>();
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
