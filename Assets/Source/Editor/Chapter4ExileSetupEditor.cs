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
    public static class Chapter4ExileSetupEditor
    {
        private const string Chapter4ScenePath = "Assets/Scenes/Chapter4_Exile.unity";
        private const string AyodhyaPalacePrefabPath = "Assets/Prefabs/Environment/Ayodhya_Palace.prefab";
        private const string RamaPrefabPath = "Assets/Prefabs/Player/Rama_Character.prefab";
        private const string SitaPrefabPath = "Assets/Prefabs/Characters/Sita_Character.prefab";
        private const string LakshmanaPrefabPath = "Assets/Prefabs/Characters/Lakshmana_Character.prefab";
        private const string DasharathaPrefabPath = "Assets/Prefabs/Characters/KingDasharatha_Character.prefab";
        private const string KaikeyiPrefabPath = "Assets/Prefabs/Characters/QueenKaikeyi_Character.prefab";
        private const string VashishthaPrefabPath = "Assets/Prefabs/Characters/GuruVashishtha_Character.prefab";
        private const string RakshasaPrefabPath = "Assets/Prefabs/Enemies/Rakshasa_Enemy.prefab";
        private const string HudPrefabPath = "Assets/Prefabs/UI/Ayodhya_GameHUD.prefab";

        private const string CampaignAssetPath = "Assets/GameData/Story/Campaigns/RamayanaCampaign.asset";
        private const string Chapter4AssetPath = "Assets/GameData/Story/Chapters/ChapterDefinition_Chapter4.asset";
        private const string Chapter4QuestPath = "Assets/GameData/Story/Quests/QuestDefinition_Chapter4.asset";
        private const string Chapter4ArtPath = "Assets/Art/Props/Chapter4_Exile.png";
        private const string InputActionsPath = "Assets/InputSystem_Actions.inputactions";
        private const string Chapter4MatFolder = "Assets/Art/Materials/Chapter4Exile";
        private const string ForestPrefabsFolder = "Assets/Prefabs/Environment/Forest";

        [MenuItem("Project Ayodhya/Build Chapter 4 Exile Scene")]
        public static void BuildChapter4ExileScene()
        {
            GameObject palacePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(AyodhyaPalacePrefabPath);
            if (palacePrefab == null)
            {
                EditorUtility.DisplayDialog(
                    "Missing Ayodhya Palace",
                    "Please run 'Project Ayodhya -> Build Ayodhya Palace Prefab' first so Ayodhya_Palace.prefab exists.",
                    "OK");
                return;
            }

            GameObject ramaPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(RamaPrefabPath);
            if (ramaPrefab == null)
            {
                EditorUtility.DisplayDialog(
                    "Missing Rama Character",
                    "Please run 'Project Ayodhya -> Build Rama 3D Character' first so Rama_Character.prefab exists.",
                    "OK");
                return;
            }

            GameHudSetupEditor.CreateHudPrefab();
            EnsureFolders();

            Sprite ch4Sprite = LoadOrConfigureSprite(Chapter4ArtPath);
            QuestDefinition ch4Quest = CreateOrUpdateChapter4Quest();
            ChapterDefinition ch4Def = CreateOrUpdateChapter4Definition(ch4Quest, ch4Sprite);
            RegisterChapterInCampaign(ch4Def);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SetupDuskLightingAndAtmosphere();

            Transform envRoot = new GameObject("AyodhyaExile_Environment").transform;
            BuildDuskGroundAndBorderForest(envRoot);

            GameObject palace = (GameObject)PrefabUtility.InstantiatePrefab(palacePrefab, envRoot);
            palace.name = "Ayodhya_Palace";
            palace.transform.position = Vector3.zero;

            // Disable ThroneSeatController while King Dasharatha sits on Ayodhya_Throne
            ThroneSeatController[] throneSeats = envRoot.GetComponentsInChildren<ThroneSeatController>(true);
            for (int i = 0; i < throneSeats.Length; i++)
            {
                throneSeats[i].enabled = false;
                Collider[] cols = throneSeats[i].GetComponents<Collider>();
                for (int c = 0; c < cols.Length; c++)
                {
                    if (cols[c].isTrigger) cols[c].enabled = false;
                }
            }

            GameObject player = InstantiatePlayer(ramaPrefab, new Vector3(0f, 1.25f, 4.0f));
            Camera mainCam = CreateFollowCamera(player.transform);
            WirePlayerCamera(player, mainCam);

            GameObject systemsRoot = new GameObject("StorySystems");
            QuestManager questManager = CreateStorySystems(systemsRoot, ch4Quest);

            Transform sitaTr;
            Transform lakshTr;
            BuildCourtAndCompanionCharacters(envRoot, systemsRoot.transform, questManager, player.transform, out sitaTr, out lakshTr);
            BuildExileProvisions(envRoot, systemsRoot.transform, questManager);
            BuildBorderTrailAmbushAndRiverCrossing(envRoot, systemsRoot.transform, questManager);
            BuildOptionalLorePillar(envRoot);

            CreateEventSystem();
            InstantiateAndWireHud(player, questManager);
            BuildExileCutsceneController(player.transform, sitaTr, lakshTr);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, Chapter4ScenePath);
            RegisterSceneInBuildSettings(Chapter4ScenePath);
            AssetDatabase.SaveAssets();

            Debug.Log("[Project Ayodhya] Built Chapter 4 Exile scene at " + Chapter4ScenePath + " and registered in Build Settings & RamayanaCampaign.");
        }

        private static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");
            if (!AssetDatabase.IsValidFolder("Assets/Art")) AssetDatabase.CreateFolder("Assets", "Art");
            if (!AssetDatabase.IsValidFolder("Assets/Art/Materials")) AssetDatabase.CreateFolder("Assets", "Art");
            if (!AssetDatabase.IsValidFolder(Chapter4MatFolder)) AssetDatabase.CreateFolder("Assets/Art/Materials", "Chapter4Exile");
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
            string path = Chapter4MatFolder + "/" + matName + ".mat";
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

        private static QuestDefinition CreateOrUpdateChapter4Quest()
        {
            QuestDefinition quest = AssetDatabase.LoadAssetAtPath<QuestDefinition>(Chapter4QuestPath);
            if (quest == null)
            {
                quest = ScriptableObject.CreateInstance<QuestDefinition>();
                AssetDatabase.CreateAsset(quest, Chapter4QuestPath);
            }

            SerializedObject so = new SerializedObject(quest);
            so.FindProperty("_questId").stringValue = "q4-path-of-exile";
            so.FindProperty("_title").stringValue = "The Path of Exile";
            so.FindProperty("_summary").stringValue =
                "Accept Queen Kaikeyi's succession decree in Ayodhya, counsel Goddess Sita and Lord Lakshmana, gather forest provisions, clear the borderland trail, and cross the Sarayu frontier into exile.";
            so.FindProperty("_sceneName").stringValue = "Chapter4_Exile";

            SerializedProperty objs = so.FindProperty("_objectives");
            objs.arraySize = 5;

            SetObjective(objs.GetArrayElementAtIndex(0), QuestObjectiveId.HearSuccessionDecree,
                "Hear Queen Kaikeyi and King Dasharatha's decree at the throne", ObjectiveCompletionType.Interact);
            SetObjective(objs.GetArrayElementAtIndex(1), QuestObjectiveId.ConsoleSitaAndLakshmana,
                "Speak with Goddess Sita and Lord Lakshmana in the courtyard", ObjectiveCompletionType.Interact);
            SetObjective(objs.GetArrayElementAtIndex(2), QuestObjectiveId.GatherExileProvisions,
                "Gather 3 travel provisions for the forest journey", ObjectiveCompletionType.Interact);
            SetObjective(objs.GetArrayElementAtIndex(3), QuestObjectiveId.ClearExileForestTrail,
                "Travel beyond the gates and defeat the border trail Rakshasas", ObjectiveCompletionType.DefeatTarget);
            SetObjective(objs.GetArrayElementAtIndex(4), QuestObjectiveId.ReachSarayuBorderCrossing,
                "Reach the Sarayu River frontier crossing", ObjectiveCompletionType.EnterLocation);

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

        private static ChapterDefinition CreateOrUpdateChapter4Definition(QuestDefinition ch4Quest, Sprite previewSprite)
        {
            ChapterDefinition def = AssetDatabase.LoadAssetAtPath<ChapterDefinition>(Chapter4AssetPath);
            if (def == null)
            {
                def = ScriptableObject.CreateInstance<ChapterDefinition>();
                AssetDatabase.CreateAsset(def, Chapter4AssetPath);
            }

            SerializedObject so = new SerializedObject(def);
            so.FindProperty("_chapterNumber").intValue = 4;
            so.FindProperty("_chapterId").stringValue = "ch4-the-path-of-exile";
            so.FindProperty("_title").stringValue = "The Path of Exile";
            so.FindProperty("_synopsis").stringValue =
                "On the eve of Lord Rama's coronation, Queen Kaikeyi invokes the two sacred boons granted long ago by King Dasharatha—crowning Bharata and sending Rama into fourteen years of forest exile.\n\nAccept the royal decree with steady dharma, counsel Goddess Sita and Lord Lakshmana as they vow to share your path, gather provisions, and depart beyond Ayodhya's gates toward the Sarayu wilderness.";
            so.FindProperty("_completionSummary").stringValue =
                "Leaving Ayodhya's twilight spires behind, Lord Rama, Goddess Sita, and Lord Lakshmana cross the Sarayu frontier together—stepping steadfastly into fourteen years of forest exile.";

            if (previewSprite != null)
            {
                so.FindProperty("_chapterImage").objectReferenceValue = previewSprite;
            }

            SerializedProperty mainQuests = so.FindProperty("_mainQuests");
            mainQuests.arraySize = 1;
            mainQuests.GetArrayElementAtIndex(0).objectReferenceValue = ch4Quest;

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(def);
            return def;
        }

        private static void RegisterChapterInCampaign(ChapterDefinition ch4Def)
        {
            CampaignDefinition campaign = AssetDatabase.LoadAssetAtPath<CampaignDefinition>(CampaignAssetPath);
            if (campaign == null || ch4Def == null) return;

            SerializedObject so = new SerializedObject(campaign);
            SerializedProperty chapters = so.FindProperty("_chapters");
            for (int i = 0; i < chapters.arraySize; i++)
            {
                if (chapters.GetArrayElementAtIndex(i).objectReferenceValue == ch4Def) return;
            }

            int idx = chapters.arraySize;
            chapters.InsertArrayElementAtIndex(idx);
            chapters.GetArrayElementAtIndex(idx).objectReferenceValue = ch4Def;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(campaign);
        }

        private static void SetupDuskLightingAndAtmosphere()
        {
            GameObject sunObj = new GameObject("Ayodhya Dusk Sun");
            Light sun = sunObj.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(24f, -42f, 0f);
            sun.color = new Color(1.0f, 0.72f, 0.45f);
            sun.intensity = 1.65f;
            sun.shadows = LightShadows.Soft;

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.56f, 0.54f, 0.70f);
            RenderSettings.ambientEquatorColor = new Color(0.76f, 0.52f, 0.36f);
            RenderSettings.ambientGroundColor = new Color(0.28f, 0.22f, 0.18f);

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.78f, 0.62f, 0.48f);
            RenderSettings.fogDensity = 0.0042f;
        }

        private static void BuildDuskGroundAndBorderForest(Transform parent)
        {
            Material sandstone = CreateLitMat("Exile_PlazaSandstone", new Color(0.72f, 0.57f, 0.42f), 0.14f);
            Material earthPath = CreateLitMat("Exile_ForestEarth", new Color(0.36f, 0.29f, 0.20f), 0.08f);
            Material meadowGrass = CreateLitMat("Exile_ForestGrass", new Color(0.20f, 0.36f, 0.17f), 0.08f);
            Material waterMat = CreateLitMat("Exile_SarayuWater", new Color(0.18f, 0.42f, 0.48f), 0.68f);
            Material stoneDark = CreateLitMat("Exile_MileStone", new Color(0.46f, 0.36f, 0.28f), 0.16f);

            // Broad terrain bed supporting Ayodhya Palace (z=-28..+28) + Outer Trail (z=-30..-111), stopping cleanly at the Sarayu riverbank
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.name = "ExileTerrainGround";
            ground.transform.SetParent(parent, false);
            ground.transform.position = new Vector3(0f, -0.52f, -13f);
            ground.transform.localScale = new Vector3(200f, 1f, 196f);
            ground.GetComponent<Renderer>().sharedMaterial = sandstone;

            // Flanking palace lawns
            for (int side = -1; side <= 1; side += 2)
            {
                GameObject lawn = GameObject.CreatePrimitive(PrimitiveType.Cube);
                lawn.name = side < 0 ? "WestPalaceLawn" : "EastPalaceLawn";
                lawn.transform.SetParent(parent, false);
                lawn.transform.position = new Vector3(side * 38f, 0.0f, -8f);
                lawn.transform.localScale = new Vector3(30f, 0.04f, 48f);
                lawn.GetComponent<Renderer>().sharedMaterial = meadowGrass;
            }

            // South Boulevard leading from Palace stairs (z=-31) to Forest Trailhead (z=-58)
            GameObject road = GameObject.CreatePrimitive(PrimitiveType.Cube);
            road.name = "SouthDepartureBoulevard";
            road.transform.SetParent(parent, false);
            road.transform.position = new Vector3(0f, -0.005f, -45f);
            road.transform.localScale = new Vector3(11f, 0.04f, 28f);
            road.GetComponent<Renderer>().sharedMaterial = sandstone;

            // Border meadow grass flanking the wilderness trail (z=-57..-111, ending flush at Sarayu bank)
            GameObject forestFloor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            forestFloor.name = "BorderWildernessBed";
            forestFloor.transform.SetParent(parent, false);
            forestFloor.transform.position = new Vector3(0f, -0.01f, -84f);
            forestFloor.transform.localScale = new Vector3(160f, 0.04f, 54f);
            forestFloor.GetComponent<Renderer>().sharedMaterial = meadowGrass;

            GameObject trailStrip = GameObject.CreatePrimitive(PrimitiveType.Cube);
            trailStrip.name = "SarayuForestTrail";
            trailStrip.transform.SetParent(parent, false);
            trailStrip.transform.position = new Vector3(0f, 0.015f, -83f);
            trailStrip.transform.localScale = new Vector3(8.5f, 0.04f, 50f);
            trailStrip.GetComponent<Renderer>().sharedMaterial = earthPath;

            // Deep riverbed floor under Sarayu River so water surface stays clearly visible without Z-fighting
            GameObject riverBed = GameObject.CreatePrimitive(PrimitiveType.Cube);
            riverBed.name = "SarayuRiverBed";
            riverBed.transform.SetParent(parent, false);
            riverBed.transform.position = new Vector3(0f, -0.75f, -128f);
            riverBed.transform.localScale = new Vector3(200f, 1f, 34f);
            riverBed.GetComponent<Renderer>().sharedMaterial = stoneDark;

            // Sarayu Riverbank Horizon Band (z = -111 .. -145, top at y = -0.04 below the riverbank edge)
            GameObject river = GameObject.CreatePrimitive(PrimitiveType.Cube);
            river.name = "SarayuRiverWater";
            river.transform.SetParent(parent, false);
            river.transform.position = new Vector3(0f, -0.08f, -128f);
            river.transform.localScale = new Vector3(200f, 0.08f, 34f);
            river.GetComponent<Renderer>().sharedMaterial = waterMat;

            // Frontier Stone Dock / Stepping Platform at Sarayu Crossing (z = -106)
            GameObject ghat = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ghat.name = "SarayuFrontierGhat";
            ghat.transform.SetParent(parent, false);
            ghat.transform.position = new Vector3(0f, 0.06f, -106.5f);
            ghat.transform.localScale = new Vector3(10.5f, 0.16f, 6.5f);
            ghat.GetComponent<Renderer>().sharedMaterial = sandstone;

            // Sacred Sandstone Bridge across the Sarayu River for the Departure Finale Walk (z = -109.75 .. -145.75)
            GameObject bridge = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bridge.name = "SarayuExileBridge";
            bridge.transform.SetParent(parent, false);
            bridge.transform.position = new Vector3(0f, 0.06f, -127.75f);
            bridge.transform.localScale = new Vector3(6.8f, 0.16f, 36.0f);
            bridge.GetComponent<Renderer>().sharedMaterial = sandstone;

            for (int side = -1; side <= 1; side += 2)
            {
                GameObject rail = GameObject.CreatePrimitive(PrimitiveType.Cube);
                rail.name = side < 0 ? "SarayuBridgeRail_W" : "SarayuBridgeRail_E";
                rail.transform.SetParent(parent, false);
                rail.transform.position = new Vector3(side * 3.35f, 0.42f, -127.75f);
                rail.transform.localScale = new Vector3(0.32f, 0.56f, 36.0f);
                rail.GetComponent<Renderer>().sharedMaterial = stoneDark;
            }

            // Southern Sarayu Bank extending into the distant exile forest (z = -145 .. -177)
            GameObject southBank = GameObject.CreatePrimitive(PrimitiveType.Cube);
            southBank.name = "SarayuSouthForestBank";
            southBank.transform.SetParent(parent, false);
            southBank.transform.position = new Vector3(0f, -0.50f, -161f);
            southBank.transform.localScale = new Vector3(200f, 1f, 32f);
            southBank.GetComponent<Renderer>().sharedMaterial = meadowGrass;

            // Dusk Stone Lamp Pillars along South Boulevard
            for (int lz = -34; lz >= -56; lz -= 11)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    GameObject pillar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    pillar.name = "BoulevardLampPillar";
                    pillar.transform.SetParent(parent, false);
                    pillar.transform.position = new Vector3(side * 6.2f, 1.35f, lz);
                    pillar.transform.localScale = new Vector3(0.45f, 1.35f, 0.45f);
                    pillar.GetComponent<Renderer>().sharedMaterial = stoneDark;

                    GameObject lampGo = new GameObject("DuskTorchLight");
                    lampGo.transform.SetParent(pillar.transform, false);
                    lampGo.transform.localPosition = new Vector3(0f, 1.25f, 0f);
                    Light l = lampGo.AddComponent<Light>();
                    l.type = LightType.Point;
                    l.color = new Color(1.0f, 0.65f, 0.25f);
                    l.range = 10f;
                    l.intensity = 2.4f;
                }
            }

            // Border Forest Foliage reusing modular Dandakaranya Forest prefabs
            PlaceForestBorderProps(parent);
        }

        private static void PlaceForestBorderProps(Transform parent)
        {
            GameObject banyanPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ForestPrefabsFolder + "/Forest_Tree_BanyanGiant.prefab");
            GameObject salPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ForestPrefabsFolder + "/Forest_Tree_SalCanopy.prefab");
            GameObject fernPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ForestPrefabsFolder + "/Forest_FernCluster.prefab");
            GameObject boulderPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ForestPrefabsFolder + "/Forest_MossyBoulder.prefab");
            GameObject shrinePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ForestPrefabsFolder + "/Forest_ShrineRuins.prefab");

            Transform forestGroup = new GameObject("BorderForestProps").transform;
            forestGroup.SetParent(parent, false);

            GameObject[] treePool = { banyanPrefab, salPrefab };
            int idx = 0;
            for (float fz = -58f; fz >= -104f; fz -= 8.5f)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    GameObject treePrefab = treePool[idx % treePool.Length];
                    if (treePrefab != null)
                    {
                        float jitterX = side * (8.2f + ((idx * 37) % 10));
                        GameObject tree = (GameObject)PrefabUtility.InstantiatePrefab(treePrefab, forestGroup);
                        tree.transform.position = new Vector3(jitterX, 0f, fz + ((idx % 3) - 1) * 1.6f);
                        tree.transform.rotation = Quaternion.Euler(0f, (idx * 67) % 360, 0f);
                    }

                    if (fernPrefab != null)
                    {
                        GameObject fern = (GameObject)PrefabUtility.InstantiatePrefab(fernPrefab, forestGroup);
                        fern.transform.position = new Vector3(side * (5.6f + (idx % 4)), 0f, fz - 2.0f);
                        fern.transform.rotation = Quaternion.Euler(0f, (idx * 43) % 360, 0f);
                    }
                    idx++;
                }
            }

            if (boulderPrefab != null)
            {
                Vector3[] rockPositions =
                {
                    new Vector3(-7.4f, 0f, -66f),
                    new Vector3(7.6f, 0f, -74f),
                    new Vector3(-8.2f, 0f, -86f),
                    new Vector3(6.8f, 0f, -94f),
                };
                for (int i = 0; i < rockPositions.Length; i++)
                {
                    GameObject rock = (GameObject)PrefabUtility.InstantiatePrefab(boulderPrefab, forestGroup);
                    rock.transform.position = rockPositions[i];
                    rock.transform.rotation = Quaternion.Euler(0f, i * 75f, 0f);
                }
            }

            if (shrinePrefab != null)
            {
                GameObject shrine = (GameObject)PrefabUtility.InstantiatePrefab(shrinePrefab, forestGroup);
                shrine.name = "SarayuBorderShrine";
                shrine.transform.position = new Vector3(-9.5f, 0f, -101f);
                shrine.transform.rotation = Quaternion.Euler(0f, 35f, 0f);
            }
        }

        private static GameObject InstantiatePlayer(GameObject ramaPrefab, Vector3 spawnPos)
        {
            GameObject player = (GameObject)PrefabUtility.InstantiatePrefab(ramaPrefab);
            player.name = "Rama_Player";
            player.tag = "Player";
            player.transform.position = spawnPos;
            player.transform.rotation = Quaternion.identity;

            InputActionAsset inputActions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);
            InteractionController interaction = player.GetComponent<InteractionController>() ?? player.AddComponent<InteractionController>();
            SerializedObject icSo = new SerializedObject(interaction);
            icSo.FindProperty("_inputActions").objectReferenceValue = inputActions;
            icSo.FindProperty("_interactionDistance").floatValue = 3.6f;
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

        private static QuestManager CreateStorySystems(GameObject root, QuestDefinition ch4Quest)
        {
            QuestManager questManager = root.AddComponent<QuestManager>();
            CampaignProgressionManager campaignManager = root.AddComponent<CampaignProgressionManager>();

            if (ch4Quest != null)
            {
                SerializedObject qmSo = new SerializedObject(questManager);
                qmSo.FindProperty("_questDefinition").objectReferenceValue = ch4Quest;
                qmSo.FindProperty("_questTitle").stringValue = ch4Quest.Title;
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

        private static void BuildCourtAndCompanionCharacters(
            Transform envRoot, Transform systemsParent, QuestManager questManager, Transform ramaTransform,
            out Transform sitaTransform, out Transform lakshmanaTransform)
        {
            // 1. King Dasharatha & Queen Kaikeyi at the Throne (chained cleanly into Objective 1 completion!)
            GameObject kaikeyi = SpawnChoiceDialogueNpc(
                "NPC_QueenKaikeyi", envRoot, new Vector3(-2.15f, 1.95f, 22.65f), new Vector3(0f, 162f, 0f),
                KaikeyiPrefabPath, new Vector3(0f, 1.0f, 0.5f), 3.4f,
                QuestObjectiveId.HearSuccessionDecree, InteractionAvailability.WhenObjectiveIsActive,
                "Hear Queen Kaikeyi's Decree", "Queen of Ayodhya", "Queen Kaikeyi", "RoyalDecree", true,
                new[] {
                    "By the two sacred boons King Dasharatha once swore to me, my son Bharata shall wear Ayodhya's crown.",
                    "And you, Rama, must depart the kingdom in ascetic bark robes to dwell in forest exile for fourteen years."
                },
                "Accept exile calmly to honor father's vow",
                new[] {
                    "Your father's honor weighs heavier than a crown. Go peacefully—Ayodhya remembers your word.",
                    "Speak with Sita and Lakshmana in the courtyard before gathering your provisions."
                },
                "Pray Bharata rules Ayodhya with compassion",
                new[] {
                    "Bharata will guard the Solar Throne justly. Prepare at once, Rama—your road begins beyond the gates.",
                    "Speak with Sita and Lakshmana in the courtyard before leaving."
                },
                "Decree accepted in calm Dharma.",
                "Bharata blessed before departure.");

            DialogueChoiceInteractable kaikeyiDlg = kaikeyi.GetComponent<DialogueChoiceInteractable>();

            GameObject dasharatha = SpawnDialogueNpc(
                "NPC_KingDasharatha", envRoot, new Vector3(0f, 2.34f, 22.88f), new Vector3(0f, 180f, 0f),
                DasharathaPrefabPath, new Vector3(0f, 0.8f, 1.4f), 3.6f,
                QuestObjectiveId.HearSuccessionDecree, InteractionAvailability.WhenObjectiveIsActive,
                "Speak with King Dasharatha", "Monarch of Ayodhya", "King Dasharatha", "RoyalDecree", false,
                new[] {
                    "Rama, my beloved son... my ancient pledge binds my tongue even as my heart breaks.",
                    "Hear Queen Kaikeyi's decree beside the throne, though I wish it could be undone."
                });

            if (dasharatha != null && kaikeyiDlg != null)
            {
                SerializedObject dSo = new SerializedObject(dasharatha.GetComponent<DialogueSequenceInteractable>());
                dSo.FindProperty("_nextDialogueOnComplete").objectReferenceValue = kaikeyiDlg;
                dSo.ApplyModifiedPropertiesWithoutUndo();
            }

            // 2. Multi-step tracker for Objective 2: Counsel Goddess Sita & Lord Lakshmana
            GameObject counselTrackerObj = new GameObject("Tracker_ConsoleCompanions");
            counselTrackerObj.transform.SetParent(systemsParent, false);
            MultiStepObjectiveTracker counselTracker = counselTrackerObj.AddComponent<MultiStepObjectiveTracker>();
            SerializedObject cSo = new SerializedObject(counselTracker);
            cSo.FindProperty("_questManagerComponent").objectReferenceValue = questManager;
            cSo.FindProperty("_objectiveId").enumValueIndex = (int)QuestObjectiveId.ConsoleSitaAndLakshmana;
            cSo.FindProperty("_sourceMode").enumValueIndex = (int)MultiStepSourceMode.DialogueSequence;
            cSo.FindProperty("_requiredCount").intValue = 2;
            cSo.FindProperty("_progressLabelFormat").stringValue = "Companions Counselled: {0} / {1}";
            cSo.ApplyModifiedPropertiesWithoutUndo();

            GameObject sita = SpawnChoiceDialogueNpc(
                "NPC_GoddessSita", envRoot, new Vector3(-6.8f, 1.20f, -2.5f), new Vector3(0f, 90f, 0f),
                SitaPrefabPath, new Vector3(0f, 0.6f, 0f), 3.4f,
                QuestObjectiveId.ConsoleSitaAndLakshmana, InteractionAvailability.WhenObjectiveIsActive,
                "Counsel Goddess Sita", "Princess of Mithila", "Goddess Sita", "SitaCounsel", false,
                new[] {
                    "Fourteen years in the forest will not frighten me, Rama. Where dharma leads you, there lies my home."
                },
                "Urge Sita to remain safely in Ayodhya",
                new[] {
                    "A palace without you is harsher than any forest, my lord. I vowed to walk with you through shade and sun alike."
                },
                "Honor Sita's vow to walk together",
                new[] {
                    "Then gather our simple garments, Rama—with calm hearts we shall step beyond the gates together."
                },
                "Goddess Sita stands steadfast beside you.",
                "You honor Sita's sacred resolve.");
            AttachCompanionFollower(sita, ramaTransform, questManager, new Vector3(-1.35f, 0f, -1.85f));
            sitaTransform = sita != null ? sita.transform : null;

            GameObject lakshmana = SpawnChoiceDialogueNpc(
                "NPC_Lakshmana", envRoot, new Vector3(6.8f, 1.20f, -2.5f), new Vector3(0f, -90f, 0f),
                LakshmanaPrefabPath, new Vector3(0f, 0.6f, 0f), 3.4f,
                QuestObjectiveId.ConsoleSitaAndLakshmana, InteractionAvailability.WhenObjectiveIsActive,
                "Counsel Lord Lakshmana", "Devoted Brother", "Lord Lakshmana", "LakshmanaCounsel", false,
                new[] {
                    "Say not that I stay behind, brother! My bow and my service belong beside you and Devi Sita in the wild."
                },
                "Ask Lakshmana to remain and guard Ayodhya",
                new[] {
                    "Shatrughna and Bharata will serve our elders. Grant me the honour of guarding your path day and night."
                },
                "Welcome Lakshmana onto the forest path",
                new[] {
                    "With Kodanda in your hands and mine at your flank, no shadow in the wilderness shall halt us!"
                },
                "Lakshmana insists on walking at your side.",
                "Lakshmana readies his bow to join you.");
            AttachCompanionFollower(lakshmana, ramaTransform, questManager, new Vector3(1.35f, 0f, -1.85f));
            lakshmanaTransform = lakshmana != null ? lakshmana.transform : null;

            // Guru Vashishtha offering optional sage farewell counsel in courtyard
            SpawnDialogueNpc(
                "NPC_GuruVashishtha", envRoot, new Vector3(6.0f, 1.20f, 10.5f), new Vector3(0f, -135f, 0f),
                VashishthaPrefabPath, new Vector3(0f, 0.8f, 0f), 3.0f,
                QuestObjectiveId.None, InteractionAvailability.AlwaysAvailable,
                "Receive Guru Vashishtha's Blessing", "Royal Preceptor", "Guru Vashishtha", "VashishthaFarewell", false,
                new[] {
                    "Even the sun sets only to rise anew, Rama. Walk the forest in peace—dharma protects those who uphold it."
                });
        }

        private static void AttachCompanionFollower(
            GameObject npc, Transform leaderTransform, QuestManager questManager, Vector3 formationOffset)
        {
            if (npc == null) return;

            SitaAnimationDriver sitaDriver = npc.GetComponent<SitaAnimationDriver>();
            if (sitaDriver != null) sitaDriver.enabled = false;

            Transform nockedArrow = npc.transform.Find("Hips/Spine/Chest/UpperChest/RightShoulder/RightUpperArm/RightLowerArm/RightHand/ArrowDrawSocket/NockedArrowVisual");
            if (nockedArrow != null) nockedArrow.gameObject.SetActive(false);

            CharacterController cc = npc.GetComponent<CharacterController>();
            if (cc != null) cc.stepOffset = Mathf.Max(cc.stepOffset, 0.40f);

            ExileCompanionFollower follower = npc.AddComponent<ExileCompanionFollower>();
            SerializedObject fSo = new SerializedObject(follower);
            fSo.FindProperty("_leaderTransform").objectReferenceValue = leaderTransform;
            fSo.FindProperty("_questManager").objectReferenceValue = questManager;
            fSo.FindProperty("_activateWhenObjectiveUnlocks").enumValueIndex = (int)QuestObjectiveId.ClearExileForestTrail;
            fSo.FindProperty("_formationOffset").vector3Value = formationOffset;
            fSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildExileProvisions(Transform envRoot, Transform systemsParent, QuestManager questManager)
        {
            GameObject trackerObj = new GameObject("Tracker_ExileProvisions");
            trackerObj.transform.SetParent(systemsParent, false);
            MultiStepObjectiveTracker tracker = trackerObj.AddComponent<MultiStepObjectiveTracker>();
            SerializedObject trSo = new SerializedObject(tracker);
            trSo.FindProperty("_questManagerComponent").objectReferenceValue = questManager;
            trSo.FindProperty("_objectiveId").enumValueIndex = (int)QuestObjectiveId.GatherExileProvisions;
            trSo.FindProperty("_sourceMode").enumValueIndex = (int)MultiStepSourceMode.InteractablePickups;
            trSo.FindProperty("_requiredCount").intValue = 3;
            trSo.FindProperty("_progressLabelFormat").stringValue = "Travel Provisions Gathered: {0} / {1}";
            trSo.ApplyModifiedPropertiesWithoutUndo();

            Material goldMat = CreateLitMat("Exile_GoldSupply", new Color(0.92f, 0.72f, 0.24f), 0.72f);
            Material saffronCloth = CreateLitMat("Exile_ValkalaCloth", new Color(0.86f, 0.44f, 0.14f), 0.18f);
            Material woodQuiver = CreateLitMat("Exile_QuiverWood", new Color(0.45f, 0.26f, 0.14f), 0.24f);

            CreateProvisionProp("Supply_WaterVessel", envRoot, new Vector3(-7.4f, 1.20f, -12.2f),
                PrimitiveType.Cylinder, new Vector3(0.42f, 0.36f, 0.42f), goldMat,
                "Collect Brass Water Vessel", "Essential vessel for the forest trail",
                "Brass Kamandalu gathered for the journey.");

            CreateProvisionProp("Supply_BarkAttire", envRoot, new Vector3(7.4f, 1.20f, -12.2f),
                PrimitiveType.Cube, new Vector3(0.65f, 0.28f, 0.50f), saffronCloth,
                "Collect Ascetic Valkala Robes", "Simple hermit garments of exile",
                "Ascetic Valkala robes prepared.");

            CreateProvisionProp("Supply_ExileQuiver", envRoot, new Vector3(5.2f, 1.20f, -18.0f),
                PrimitiveType.Capsule, new Vector3(0.32f, 0.45f, 0.32f), woodQuiver,
                "Collect Forest Arrow Quiver", "Full quiver for wilderness protection",
                "Fresh arrows stowed for the borderland path.");
        }

        private static void CreateProvisionProp(
            string name, Transform parent, Vector3 groundPos, PrimitiveType shape, Vector3 scale, Material mat,
            string prompt, string desc, string feedbackMsg)
        {
            GameObject pedestal = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pedestal.name = name;
            pedestal.transform.SetParent(parent, false);
            pedestal.transform.position = groundPos + Vector3.up * 0.28f;
            pedestal.transform.localScale = new Vector3(0.75f, 0.28f, 0.75f);
            pedestal.GetComponent<Renderer>().sharedMaterial = CreateLitMat("Exile_SupplyPedestal", new Color(0.78f, 0.70f, 0.56f), 0.20f);

            GameObject prop = GameObject.CreatePrimitive(shape);
            prop.name = name + "_Visual";
            prop.transform.SetParent(pedestal.transform, false);
            prop.transform.localPosition = new Vector3(0f, 1.55f, 0f);
            prop.transform.localScale = new Vector3(scale.x / 0.75f, scale.y / 0.28f, scale.z / 0.75f);
            prop.GetComponent<Renderer>().sharedMaterial = mat;
            Collider propCol = prop.GetComponent<Collider>();
            if (propCol != null) Object.DestroyImmediate(propCol);

            SphereCollider trigger = pedestal.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = 3.2f;

            Interactable inter = pedestal.AddComponent<Interactable>();
            SerializedObject iSo = new SerializedObject(inter);
            iSo.FindProperty("_interactionType").enumValueIndex = (int)InteractionType.Collect;
            iSo.FindProperty("_availability").enumValueIndex = (int)InteractionAvailability.WhenObjectiveIsActive;
            iSo.FindProperty("_objectiveId").enumValueIndex = (int)QuestObjectiveId.GatherExileProvisions;
            iSo.FindProperty("_interactionPrompt").stringValue = prompt;
            iSo.FindProperty("_interactionDescription").stringValue = desc;
            iSo.FindProperty("_canInteractMultipleTimes").boolValue = false;
            iSo.FindProperty("_autoCompleteObjectiveOnInteract").boolValue = false;
            iSo.ApplyModifiedPropertiesWithoutUndo();

            InteractableVfxFeedback vfx = pedestal.AddComponent<InteractableVfxFeedback>();
            SerializedObject vSo = new SerializedObject(vfx);
            vSo.FindProperty("_interactable").objectReferenceValue = inter;
            vSo.FindProperty("_visualTransform").objectReferenceValue = prop.transform;
            vSo.FindProperty("_style").enumValueIndex = (int)InteractableVfxStyle.ClueInspect;
            vSo.FindProperty("_accentColor").colorValue = new Color(1f, 0.80f, 0.28f, 1f);
            vSo.FindProperty("_feedbackMessage").stringValue = feedbackMsg;
            vSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildBorderTrailAmbushAndRiverCrossing(Transform envRoot, Transform systemsParent, QuestManager questManager)
        {
            Health h1 = SpawnBorderRakshasa("NPC_BorderRakshasa_1", envRoot, new Vector3(-2.4f, 0.05f, -72f), Quaternion.Euler(0f, 15f, 0f));
            Health h2 = SpawnBorderRakshasa("NPC_BorderRakshasa_2", envRoot, new Vector3(2.6f, 0.05f, -82f), Quaternion.Euler(0f, -15f, 0f));

            GameObject combatTrackerObj = new GameObject("Tracker_ClearBorderTrail");
            combatTrackerObj.transform.SetParent(systemsParent, false);
            MultiStepObjectiveTracker combatTracker = combatTrackerObj.AddComponent<MultiStepObjectiveTracker>();
            SerializedObject ctSo = new SerializedObject(combatTracker);
            ctSo.FindProperty("_questManagerComponent").objectReferenceValue = questManager;
            ctSo.FindProperty("_objectiveId").enumValueIndex = (int)QuestObjectiveId.ClearExileForestTrail;
            ctSo.FindProperty("_sourceMode").enumValueIndex = (int)MultiStepSourceMode.EnemyDefeat;
            ctSo.FindProperty("_requiredCount").intValue = 2;
            ctSo.FindProperty("_progressLabelFormat").stringValue = "Border Threats Cleared: {0} / {1}";

            SerializedProperty targetsProp = ctSo.FindProperty("_trackedTargets");
            List<Health> list = new List<Health>();
            if (h1 != null) list.Add(h1);
            if (h2 != null) list.Add(h2);
            targetsProp.arraySize = list.Count;
            for (int i = 0; i < list.Count; i++)
            {
                targetsProp.GetArrayElementAtIndex(i).objectReferenceValue = list[i];
            }
            ctSo.ApplyModifiedPropertiesWithoutUndo();

            // Final Sarayu Frontier Zone Trigger (z = -105)
            GameObject sarayuZone = new GameObject("Trigger_SarayuBorderCrossing");
            sarayuZone.transform.SetParent(systemsParent, false);
            sarayuZone.transform.position = new Vector3(0f, 1.6f, -105f);

            BoxCollider box = sarayuZone.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(14f, 4.5f, 6f);

            ObjectiveZoneTrigger zoneTrig = sarayuZone.AddComponent<ObjectiveZoneTrigger>();
            SerializedObject zSo = new SerializedObject(zoneTrig);
            zSo.FindProperty("_questManagerComponent").objectReferenceValue = questManager;
            zSo.FindProperty("_objectiveId").enumValueIndex = (int)QuestObjectiveId.ReachSarayuBorderCrossing;
            zSo.ApplyModifiedPropertiesWithoutUndo();

            // Glowing milestone pillar at Sarayu crossing
            GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            marker.name = "SarayuFrontierBeacon";
            marker.transform.SetParent(envRoot, false);
            marker.transform.position = new Vector3(-4.2f, 1.3f, -105.5f);
            marker.transform.localScale = new Vector3(0.45f, 1.25f, 0.45f);
            marker.GetComponent<Renderer>().sharedMaterial = CreateLitMat("Exile_FrontierBeacon", new Color(0.88f, 0.68f, 0.25f), 0.55f);

            GameObject beaconLight = new GameObject("FrontierBeaconLight");
            beaconLight.transform.SetParent(marker.transform, false);
            beaconLight.transform.localPosition = Vector3.up * 1.35f;
            Light bl = beaconLight.AddComponent<Light>();
            bl.type = LightType.Point;
            bl.color = new Color(1f, 0.78f, 0.35f);
            bl.range = 14f;
            bl.intensity = 3.5f;
        }

        private static Health SpawnBorderRakshasa(string name, Transform parent, Vector3 pos, Quaternion rot)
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
                hSo.FindProperty("_maximumHealth").floatValue = 120f;
                hSo.ApplyModifiedPropertiesWithoutUndo();
            }

            RakshasaCombatAI ai = enemy.GetComponent<RakshasaCombatAI>();
            if (ai != null)
            {
                SerializedObject aiSo = new SerializedObject(ai);
                aiSo.FindProperty("_waitForObjectiveActivation").boolValue = true;
                aiSo.FindProperty("_requiredObjectiveId").enumValueIndex = (int)QuestObjectiveId.ClearExileForestTrail;
                aiSo.ApplyModifiedPropertiesWithoutUndo();
            }

            if (enemy.GetComponent<EnemyWorldHealthBar>() == null)
            {
                enemy.AddComponent<EnemyWorldHealthBar>();
            }

            return health;
        }

        private static void BuildOptionalLorePillar(Transform envRoot)
        {
            GameObject pillar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pillar.name = "OptionalLore_SarayuEdict";
            pillar.transform.SetParent(envRoot, false);
            pillar.transform.position = new Vector3(-5.0f, 1.15f, -44f);
            pillar.transform.localScale = new Vector3(0.85f, 2.3f, 0.85f);
            pillar.GetComponent<Renderer>().sharedMaterial = CreateLitMat("Exile_LoreSandstone", new Color(0.76f, 0.63f, 0.44f), 0.22f);

            GameObject seal = GameObject.CreatePrimitive(PrimitiveType.Cube);
            seal.name = "OptionalLore_SarayuEdict_Seal";
            seal.transform.SetParent(pillar.transform, false);
            seal.transform.localPosition = new Vector3(0f, 0.65f, 0f);
            seal.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
            seal.transform.localScale = new Vector3(0.42f / 0.85f, 0.42f / 2.3f, 0.42f / 0.85f);
            seal.GetComponent<Renderer>().sharedMaterial = CreateLitMat("Exile_LoreGoldSeal", new Color(0.95f, 0.74f, 0.22f), 0.76f);
            Collider sealCol = seal.GetComponent<Collider>();
            if (sealCol != null) Object.DestroyImmediate(sealCol);

            SphereCollider trigger = pillar.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = 2.8f;

            DialogueSequenceInteractable lore = pillar.AddComponent<DialogueSequenceInteractable>();
            SerializedObject so = new SerializedObject(lore);
            so.FindProperty("_interactionType").enumValueIndex = (int)InteractionType.Inspect;
            so.FindProperty("_availability").enumValueIndex = (int)InteractionAvailability.AlwaysAvailable;
            so.FindProperty("_objectiveId").enumValueIndex = (int)QuestObjectiveId.None;
            so.FindProperty("_interactionPrompt").stringValue = "Inspect Sarayu Boundary Inscription";
            so.FindProperty("_interactionDescription").stringValue = "Optional Lore  ·  Southern Gate Edict";
            so.FindProperty("_canInteractMultipleTimes").boolValue = false;
            so.FindProperty("_autoCompleteObjectiveOnInteract").boolValue = false;
            so.FindProperty("_speakerName").stringValue = "Sarayu Boundary Inscription";
            so.FindProperty("_isOptionalLoreCard").boolValue = true;

            SerializedProperty linesProp = so.FindProperty("_dialogueLines");
            linesProp.arraySize = 2;
            linesProp.GetArrayElementAtIndex(0).stringValue = "Here end the walls of sunlit Ayodhya, guarded since the reign of King Ikshvaku.";
            linesProp.GetArrayElementAtIndex(1).stringValue = "Beyond these stones flow the sacred waters of the Sarayu and the ancient trails of the forest.";
            so.ApplyModifiedPropertiesWithoutUndo();

            InteractableVfxFeedback vfx = pillar.AddComponent<InteractableVfxFeedback>();
            SerializedObject vSo = new SerializedObject(vfx);
            vSo.FindProperty("_interactable").objectReferenceValue = lore;
            vSo.FindProperty("_visualTransform").objectReferenceValue = seal.transform;
            vSo.FindProperty("_style").enumValueIndex = (int)InteractableVfxStyle.ClueInspect;
            vSo.FindProperty("_accentColor").colorValue = new Color(1f, 0.78f, 0.24f, 1f);
            vSo.FindProperty("_feedbackMessage").stringValue = "Optional Lore Discovered: Sarayu Boundary Inscription";
            vSo.ApplyModifiedPropertiesWithoutUndo();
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

        private static void BuildExileCutsceneController(Transform ramaTransform, Transform sitaTransform, Transform lakshmanaTransform)
        {
            GameObject go = new GameObject("Chapter4ExileCutscene");
            Chapter4ExileCutsceneController ctrl = go.AddComponent<Chapter4ExileCutsceneController>();
            SerializedObject so = new SerializedObject(ctrl);
            so.FindProperty("_ramaTransform").objectReferenceValue = ramaTransform;
            so.FindProperty("_sitaTransform").objectReferenceValue = sitaTransform;
            so.FindProperty("_lakshmanaTransform").objectReferenceValue = lakshmanaTransform;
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
                if (scenes[i].path == scenePath) return;
            }
            scenes.Add(new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
