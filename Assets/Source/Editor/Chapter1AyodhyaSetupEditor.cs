using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using Source.Combat;
using Source.Interaction;
using Source.Player;
using Source.Quests;
using Source.UI;

namespace Source.Editor
{
    public static class Chapter1AyodhyaSetupEditor
    {
        private const string Chapter1ScenePath = "Assets/Scenes/Chapter1_Ayodhya.unity";
        private const string PalacePrefabPath = "Assets/Prefabs/Environment/Ayodhya_Palace.prefab";
        private const string RamaPrefabPath = "Assets/Prefabs/Player/Rama_Character.prefab";
        private const string HudPrefabPath = "Assets/Prefabs/UI/Ayodhya_GameHUD.prefab";
        private const string CampaignAssetPath = "Assets/GameData/Story/Campaigns/RamayanaCampaign.asset";
        private const string Chapter1QuestPath = "Assets/GameData/Story/Quests/QuestDefinition.asset";
        private const string InputActionsPath = "Assets/InputSystem_Actions.inputactions";
        private const string Chapter1MatFolder = "Assets/Art/Materials/Chapter1Ayodhya";

        [MenuItem("Project Ayodhya/Build Chapter 1 Ayodhya Scene")]
        public static void BuildChapter1AyodhyaScene()
        {
            GameObject palacePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PalacePrefabPath);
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

            // Refresh HUD prefab so DialoguePanel, ToastBanner, and ChapterCompletePanel are always present
            GameHudSetupEditor.CreateHudPrefab();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EnsureFolders();

            SetupLightingAndAtmosphere();

            Transform envRoot = new GameObject("Ayodhya_Environment").transform;
            BuildExteriorCourtyardAndGarden(envRoot);

            GameObject palace = (GameObject)PrefabUtility.InstantiatePrefab(palacePrefab);
            palace.name = "Ayodhya_Palace";
            palace.transform.SetParent(envRoot, false);
            palace.transform.position = Vector3.zero;

            // Spawn Player at South Entry Plaza facing the Giant Palace Doors (+Z)
            GameObject player = InstantiatePlayer(ramaPrefab, new Vector3(0f, 0.15f, -31.5f));
            Camera mainCam = CreateFollowCamera(player.transform);
            WirePlayerCamera(player, mainCam);

            // Quest & Campaign Systems
            GameObject systemsRoot = new GameObject("StorySystems");
            QuestManager questManager = CreateStorySystems(systemsRoot);

            // Interactive Chapter 1 Zones, Characters, Archery Range & Optional Lore
            BuildCourtyardZoneTrigger(systemsRoot.transform, questManager);
            BuildRoyalHouseholdCharacters(envRoot, systemsRoot.transform, questManager);
            BuildRoyalArcheryRange(envRoot, systemsRoot.transform, questManager);
            BuildVishvamitraInvitation(envRoot, systemsRoot.transform, questManager);
            BuildOptionalDynastyLorePillar(envRoot);

            // UI & EventSystem
            CreateEventSystem();
            InstantiateAndWireHud(player, questManager);
            CreateIntroCutscene(player.transform, palace.transform, mainCam);
            CreateDepartureCutscene(envRoot, player.transform, palace.GetComponentInChildren<PalaceGateController>(true));

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, Chapter1ScenePath);
            RegisterSceneInBuildSettings(Chapter1ScenePath);
            AssetDatabase.SaveAssets();

            Debug.Log("[Project Ayodhya] Built Chapter 1 Ayodhya scene at " + Chapter1ScenePath + " and registered in Build Settings.");
        }

        private static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");
            if (!AssetDatabase.IsValidFolder("Assets/Art")) AssetDatabase.CreateFolder("Assets", "Art");
            if (!AssetDatabase.IsValidFolder("Assets/Art/Materials")) AssetDatabase.CreateFolder("Assets/Art", "Materials");
            if (!AssetDatabase.IsValidFolder(Chapter1MatFolder)) AssetDatabase.CreateFolder("Assets/Art/Materials", "Chapter1Ayodhya");
        }

        private static Material CreateLitMat(string matName, Color color, float smoothness = 0.25f)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");

            string path = Chapter1MatFolder + "/" + matName + ".mat";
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

        private static void SetupLightingAndAtmosphere()
        {
            GameObject sunObj = new GameObject("Ayodhya Morning Sun");
            Light sun = sunObj.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(40f, -32f, 0f);
            sun.color = new Color(1.0f, 0.92f, 0.78f);
            sun.intensity = 1.9f;
            sun.shadows = LightShadows.Soft;

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.68f, 0.78f, 0.86f);
            RenderSettings.ambientEquatorColor = new Color(0.74f, 0.62f, 0.44f);
            RenderSettings.ambientGroundColor = new Color(0.35f, 0.28f, 0.20f);

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.92f, 0.86f, 0.76f);
            RenderSettings.fogDensity = 0.0032f;
        }

        private static void BuildExteriorCourtyardAndGarden(Transform parent)
        {
            Material sandstoneGround = CreateLitMat("AyodhyaPlazaGround", new Color(0.74f, 0.61f, 0.44f), 0.18f);
            Material lawnGrass = CreateLitMat("AyodhyaGardenLawn", new Color(0.24f, 0.42f, 0.20f), 0.12f);

            GameObject plaza = GameObject.CreatePrimitive(PrimitiveType.Cube);
            plaza.name = "RoyalPlazaGround";
            plaza.transform.SetParent(parent, false);
            plaza.transform.position = new Vector3(0f, -0.5f, 0f);
            plaza.transform.localScale = new Vector3(150f, 1f, 150f);
            plaza.GetComponent<Renderer>().sharedMaterial = sandstoneGround;

            // Sunlit Garden Lawns bordering East (Training Yard) and West
            GameObject eastLawn = GameObject.CreatePrimitive(PrimitiveType.Cube);
            eastLawn.name = "EastArcheryGardenLawn";
            eastLawn.transform.SetParent(parent, false);
            eastLawn.transform.position = new Vector3(36f, 0.02f, -14f);
            eastLawn.transform.localScale = new Vector3(28f, 0.08f, 38f);
            eastLawn.GetComponent<Renderer>().sharedMaterial = lawnGrass;

            // Stone path connecting South Entry Plaza smoothly out to the East Archery Range
            GameObject rangePath = GameObject.CreatePrimitive(PrimitiveType.Cube);
            rangePath.name = "EastArcheryWalkway";
            rangePath.transform.SetParent(parent, false);
            rangePath.transform.position = new Vector3(16.5f, 0.05f, -24.5f);
            rangePath.transform.rotation = Quaternion.Euler(0f, -20f, 0f);
            rangePath.transform.localScale = new Vector3(22f, 0.08f, 3.6f);
            rangePath.GetComponent<Renderer>().sharedMaterial = sandstoneGround;

            GameObject westLawn = GameObject.CreatePrimitive(PrimitiveType.Cube);
            westLawn.name = "WestRoyalGardenLawn";
            westLawn.transform.SetParent(parent, false);
            westLawn.transform.position = new Vector3(-36f, 0.02f, -14f);
            westLawn.transform.localScale = new Vector3(28f, 0.08f, 38f);
            westLawn.GetComponent<Renderer>().sharedMaterial = lawnGrass;
        }

        private static GameObject InstantiatePlayer(GameObject ramaPrefab, Vector3 spawnPos)
        {
            GameObject player = (GameObject)PrefabUtility.InstantiatePrefab(ramaPrefab);
            player.name = "Rama_Player";
            player.tag = "Player";
            player.transform.position = spawnPos;
            player.transform.rotation = Quaternion.identity;

            InputActionAsset inputActions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);
            InteractionController interaction = player.GetComponent<InteractionController>();
            if (interaction == null)
            {
                interaction = player.AddComponent<InteractionController>();
            }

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

            SerializedObject combatSo = new SerializedObject(combat);
            combatSo.FindProperty("_mainCameraComponent").objectReferenceValue = mainCam;
            combatSo.FindProperty("_cameraControllerComponent").objectReferenceValue = mainCam.GetComponent<CameraController>();
            combatSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static QuestManager CreateStorySystems(GameObject root)
        {
            QuestManager questManager = root.AddComponent<QuestManager>();
            CampaignProgressionManager campaignManager = root.AddComponent<CampaignProgressionManager>();

            QuestDefinition ch1Quest = AssetDatabase.LoadAssetAtPath<QuestDefinition>(Chapter1QuestPath);
            CampaignDefinition campaign = AssetDatabase.LoadAssetAtPath<CampaignDefinition>(CampaignAssetPath);

            if (ch1Quest != null)
            {
                SerializedObject qmSo = new SerializedObject(questManager);
                qmSo.FindProperty("_questDefinition").objectReferenceValue = ch1Quest;
                qmSo.FindProperty("_questTitle").stringValue = ch1Quest.Title;
                qmSo.ApplyModifiedPropertiesWithoutUndo();
            }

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

        private static void BuildCourtyardZoneTrigger(Transform systemsParent, QuestManager questManager)
        {
            GameObject zoneObj = new GameObject("Trigger_ExploreAyodhyaCourtyard");
            zoneObj.transform.SetParent(systemsParent, false);
            zoneObj.transform.position = new Vector3(0f, 2.5f, -5.0f);

            BoxCollider col = zoneObj.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(16f, 4.5f, 15f);

            ObjectiveZoneTrigger trigger = zoneObj.AddComponent<ObjectiveZoneTrigger>();
            SerializedObject tzSo = new SerializedObject(trigger);
            tzSo.FindProperty("_questManagerComponent").objectReferenceValue = questManager;
            tzSo.FindProperty("_objectiveId").enumValueIndex = (int)QuestObjectiveId.ExploreAyodhyaCourtyard;
            tzSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildRoyalHouseholdCharacters(Transform envRoot, Transform systemsParent, QuestManager questManager)
        {
            // Multi-step tracker requiring the Royal Court at the throne (Dasharatha / Kaikeyi = 1) and Guru Vashishtha (1)
            GameObject trackerObj = new GameObject("Tracker_RoyalHousehold");
            trackerObj.transform.SetParent(systemsParent, false);
            MultiStepObjectiveTracker tracker = trackerObj.AddComponent<MultiStepObjectiveTracker>();
            SerializedObject trSo = new SerializedObject(tracker);
            trSo.FindProperty("_questManagerComponent").objectReferenceValue = questManager;
            trSo.FindProperty("_objectiveId").enumValueIndex = (int)QuestObjectiveId.SpeakWithRoyalHousehold;
            trSo.FindProperty("_sourceMode").enumValueIndex = (int)MultiStepSourceMode.DialogueSequence;
            trSo.FindProperty("_requiredCount").intValue = 2;
            trSo.FindProperty("_progressLabelFormat").stringValue = "Royal Court Spoken: {0} / {1}";
            trSo.ApplyModifiedPropertiesWithoutUndo();

            Material royalCrimson = CreateLitMat("NPC_RoyalCrimson", new Color(0.68f, 0.16f, 0.14f), 0.35f);
            Material sageSaffron = CreateLitMat("NPC_SageSaffron", new Color(0.84f, 0.45f, 0.14f), 0.25f);
            Material skinMat = CreateLitMat("NPC_SkinWarm", new Color(0.86f, 0.67f, 0.50f), 0.28f);
            Material goldMat = CreateLitMat("NPC_GoldCrown", new Color(0.92f, 0.72f, 0.22f), 0.78f);

            const string dasharathaPrefabPath = "Assets/Prefabs/Characters/KingDasharatha_Character.prefab";
            const string kaikeyiPrefabPath = "Assets/Prefabs/Characters/QueenKaikeyi_Character.prefab";
            const string vashishthaPrefabPath = "Assets/Prefabs/Characters/GuruVashishtha_Character.prefab";

            // Disable ThroneSeatController & its trigger on Ayodhya_Throne while King Dasharatha is seated there
            ThroneSeatController[] throneSeats = envRoot.GetComponentsInChildren<ThroneSeatController>(true);
            for (int i = 0; i < throneSeats.Length; i++)
            {
                throneSeats[i].enabled = false;
                Collider[] throneCols = throneSeats[i].GetComponents<Collider>();
                for (int c = 0; c < throneCols.Length; c++)
                {
                    if (throneCols[c].isTrigger) throneCols[c].enabled = false;
                }
            }

            CreateDialogueNpc(
                "NPC_KingDasharatha",
                envRoot,
                new Vector3(0f, 2.34f, 22.88f),
                new Vector3(0f, 180f, 0f),
                dasharathaPrefabPath,
                new Vector3(0f, 0.8f, 1.4f),
                3.6f,
                royalCrimson, skinMat, goldMat, true,
                QuestObjectiveId.SpeakWithRoyalHousehold,
                InteractionAvailability.WhenObjectiveIsActive,
                "Speak with King Dasharatha",
                "Monarch of Ayodhya",
                "King Dasharatha",
                "RoyalCourt",
                false,
                new[]
                {
                    "Ayodhya rests in peace, Rama, yet word has arrived that Sage Vishvamitra seeks your aid against forest rakshasas.",
                    "Converse with Queen Kaikeyi if you wish, receive Guru Vashishtha's counsel, and test your bow at the eastern range."
                });

            CreateDialogueNpc(
                "NPC_QueenKaikeyi",
                envRoot,
                new Vector3(-2.15f, 1.95f, 22.65f),
                new Vector3(0f, 162f, 0f),
                kaikeyiPrefabPath,
                new Vector3(0f, 1.0f, 0.5f),
                3.2f,
                royalCrimson, skinMat, goldMat, true,
                QuestObjectiveId.SpeakWithRoyalHousehold,
                InteractionAvailability.WhenObjectiveIsActive,
                "Speak with Queen Kaikeyi",
                "Queen of Ayodhya",
                "Queen Kaikeyi",
                "RoyalCourt",
                false,
                new[]
                {
                    "Walk with steady grace, Rama—all of Ayodhya takes pride in your calm restraint and devotion to Dharma.",
                    "Seek Guru Vashishtha's blessing and sharpen your aim at the eastern range before answering the great sage at our gates."
                });

            CreateDialogueNpc(
                "NPC_GuruVashishtha",
                envRoot,
                new Vector3(8.5f, 1.20f, -4.5f),
                new Vector3(0f, -65f, 0f),
                vashishthaPrefabPath,
                new Vector3(0f, 1.0f, 0f),
                2.6f,
                sageSaffron, skinMat, goldMat, false,
                QuestObjectiveId.SpeakWithRoyalHousehold,
                InteractionAvailability.WhenObjectiveIsActive,
                "Speak with Guru Vashishtha",
                "Royal Preceptor",
                "Guru Vashishtha",
                "GuruVashishtha",
                false,
                new[]
                {
                    "Dharma rests on steady discipline, Rama. Your composure in the palace reflects true restraint.",
                    "Step outside the Grand Gate onto the East Royal Archery Range and loose three true arrows."
                });
        }

        private static void BuildRoyalArcheryRange(Transform envRoot, Transform systemsParent, QuestManager questManager)
        {
            GameObject trackerObj = new GameObject("Tracker_ArcheryPractice");
            trackerObj.transform.SetParent(systemsParent, false);
            MultiStepObjectiveTracker tracker = trackerObj.AddComponent<MultiStepObjectiveTracker>();
            SerializedObject trSo = new SerializedObject(tracker);
            trSo.FindProperty("_questManagerComponent").objectReferenceValue = questManager;
            trSo.FindProperty("_objectiveId").enumValueIndex = (int)QuestObjectiveId.CompleteArcheryPractice;
            trSo.FindProperty("_sourceMode").enumValueIndex = (int)MultiStepSourceMode.ArcheryTargets;
            trSo.FindProperty("_requiredCount").intValue = 3;
            trSo.FindProperty("_progressLabelFormat").stringValue = "Training Targets Hit: {0} / {1}";
            trSo.ApplyModifiedPropertiesWithoutUndo();

            GameObject rangeRoot = new GameObject("RoyalArcheryRange");
            rangeRoot.transform.SetParent(envRoot, false);

            Material stoneMat = CreateLitMat("RangeSandstone", new Color(0.72f, 0.56f, 0.36f), 0.25f);
            Material woodMat = CreateLitMat("RangeTimber", new Color(0.36f, 0.22f, 0.11f), 0.20f);
            Material bullseyeMat = CreateLitMat("RangeBullseye", new Color(0.84f, 0.20f, 0.14f), 0.30f);

            // Firing line dais
            GameObject dais = GameObject.CreatePrimitive(PrimitiveType.Cube);
            dais.name = "ArcheryFiringLine";
            dais.transform.SetParent(rangeRoot.transform, false);
            dais.transform.position = new Vector3(26.5f, 0.10f, -18.0f);
            dais.transform.localScale = new Vector3(2.8f, 0.20f, 14f);
            dais.GetComponent<Renderer>().sharedMaterial = stoneMat;

            // Backstop berm wall behind targets
            GameObject backstop = GameObject.CreatePrimitive(PrimitiveType.Cube);
            backstop.name = "ArcheryBackstopWall";
            backstop.transform.SetParent(rangeRoot.transform, false);
            backstop.transform.position = new Vector3(44.5f, 1.8f, -18.0f);
            backstop.transform.localScale = new Vector3(1.2f, 3.6f, 18f);
            backstop.GetComponent<Renderer>().sharedMaterial = stoneMat;

            float[] targetZs = new[] { -23.0f, -18.0f, -13.0f };
            for (int i = 0; i < targetZs.Length; i++)
            {
                GameObject stand = new GameObject("ArcheryTarget_" + (i + 1));
                stand.transform.SetParent(rangeRoot.transform, false);
                stand.transform.position = new Vector3(41.0f, 0f, targetZs[i]);

                GameObject post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                post.name = "StandPost";
                post.transform.SetParent(stand.transform, false);
                post.transform.localPosition = new Vector3(0f, 0.85f, 0f);
                post.transform.localScale = new Vector3(0.18f, 0.85f, 0.18f);
                post.GetComponent<Renderer>().sharedMaterial = woodMat;

                GameObject board = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                board.name = "TargetBoard";
                board.transform.SetParent(stand.transform, false);
                board.transform.localPosition = new Vector3(-0.08f, 1.55f, 0f);
                board.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                board.transform.localScale = new Vector3(1.35f, 0.12f, 1.35f);
                board.GetComponent<Renderer>().sharedMaterial = bullseyeMat;

                ArcheryTrainingTarget targetComp = stand.AddComponent<ArcheryTrainingTarget>();
                SerializedObject tgtSo = new SerializedObject(targetComp);
                tgtSo.FindProperty("_targetId").stringValue = "ArcheryTarget_" + (i + 1);
                tgtSo.FindProperty("_visualBoardTransform").objectReferenceValue = board.transform;
                tgtSo.FindProperty("_bullseyeRendererComponent").objectReferenceValue = board.GetComponent<Renderer>();
                tgtSo.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void BuildVishvamitraInvitation(Transform envRoot, Transform systemsParent, QuestManager questManager)
        {
            Material sageRobe = CreateLitMat("NPC_VishvamitraRobe", new Color(0.76f, 0.34f, 0.10f), 0.25f);
            Material skinMat = CreateLitMat("NPC_SkinWarm", new Color(0.86f, 0.67f, 0.50f), 0.28f);
            Material goldMat = CreateLitMat("NPC_GoldCrown", new Color(0.92f, 0.72f, 0.22f), 0.78f);

            GameObject sageObj = CreateDialogueNpc(
                "NPC_SageVishvamitra",
                envRoot,
                new Vector3(1.8f, 1.20f, -15.6f),
                new Vector3(0f, 192f, 0f),
                "Assets/Prefabs/Characters/SageVishvamitra_Character.prefab",
                new Vector3(0f, 1.0f, 0f),
                2.6f,
                sageRobe, skinMat, goldMat, false,
                QuestObjectiveId.ReceiveVishvamitraInvitation,
                InteractionAvailability.WhenObjectiveIsActive,
                "Answer Sage Vishvamitra",
                "Rishi of Siddhashrama",
                "Sage Vishvamitra",
                "SageVishvamitra",
                true,
                new[]
                {
                    "Prince Rama! I have journeyed from Siddhashrama seeking your unerring bow.",
                    "Dark forces disrupt our sacred forest sacrifices. Your father has entrusted me with your strength.",
                    "Come, let us depart Ayodhya at once for the forest hermitage."
                });

            GameObject trackerObj = new GameObject("Tracker_VishvamitraInvitation");
            trackerObj.transform.SetParent(systemsParent, false);
            MultiStepObjectiveTracker tracker = trackerObj.AddComponent<MultiStepObjectiveTracker>();
            SerializedObject trSo = new SerializedObject(tracker);
            trSo.FindProperty("_questManagerComponent").objectReferenceValue = questManager;
            trSo.FindProperty("_objectiveId").enumValueIndex = (int)QuestObjectiveId.ReceiveVishvamitraInvitation;
            trSo.FindProperty("_sourceMode").enumValueIndex = (int)MultiStepSourceMode.DialogueSequence;
            trSo.FindProperty("_requiredCount").intValue = 1;
            trSo.FindProperty("_progressLabelFormat").stringValue = string.Empty;
            trSo.ApplyModifiedPropertiesWithoutUndo();

            sageObj.name = "NPC_SageVishvamitra";
        }

        private static void BuildOptionalDynastyLorePillar(Transform envRoot)
        {
            Material pillarGold = CreateLitMat("LorePillarGold", new Color(0.84f, 0.65f, 0.24f), 0.70f);
            GameObject pillar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pillar.name = "Lore_SuryaVamsaInscription";
            pillar.transform.SetParent(envRoot, false);
            pillar.transform.position = new Vector3(17.5f, 2.2f, 15.0f);
            pillar.transform.localScale = new Vector3(0.65f, 1.0f, 0.65f);
            pillar.GetComponent<Renderer>().sharedMaterial = pillarGold;

            SphereCollider trigger = pillar.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = 2.4f;

            DialogueSequenceInteractable lore = pillar.AddComponent<DialogueSequenceInteractable>();
            SerializedObject so = new SerializedObject(lore);
            so.FindProperty("_interactionType").enumValueIndex = (int)InteractionType.Inspect;
            so.FindProperty("_availability").enumValueIndex = (int)InteractionAvailability.AlwaysAvailable;
            so.FindProperty("_objectiveId").enumValueIndex = (int)QuestObjectiveId.InspectOptionalAyodhyaLore;
            so.FindProperty("_interactionPrompt").stringValue = "Inspect Surya Vamsa Inscription";
            so.FindProperty("_interactionDescription").stringValue = "Optional Ayodhya Lore Discovery";
            so.FindProperty("_canInteractMultipleTimes").boolValue = true;
            so.FindProperty("_autoCompleteObjectiveOnInteract").boolValue = false;
            so.FindProperty("_speakerName").stringValue = "Solar Dynasty Edict";
            so.FindProperty("_stepId").stringValue = "SuryaLore";
            so.FindProperty("_completeObjectiveWhenFinished").boolValue = false;
            so.FindProperty("_isOptionalLoreCard").boolValue = true;
            SerializedProperty linesProp = so.FindProperty("_dialogueLines");
            linesProp.arraySize = 2;
            linesProp.GetArrayElementAtIndex(0).stringValue = "Carved in sandstone: 'In the lineage of Ikshvaku, a ruler's word stands unshaken as the mountain peaks.'";
            linesProp.GetArrayElementAtIndex(1).stringValue = "'May Ayodhya stand as a beacon of truth, courage, and sanctuary across all lands.'";
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static GameObject CreateDialogueNpc(
            string objectName,
            Transform parent,
            Vector3 position,
            Vector3 eulerRot,
            string prefabPath,
            Vector3 triggerCenter,
            float triggerRadius,
            Material robeMat,
            Material skinMat,
            Material goldMat,
            bool hasCrown,
            QuestObjectiveId objectiveId,
            InteractionAvailability availability,
            string prompt,
            string description,
            string speakerName,
            string stepId,
            bool completeWhenFinished,
            string[] lines)
        {
            GameObject prefab = !string.IsNullOrEmpty(prefabPath)
                ? AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath)
                : null;
            if (prefab == null && !string.IsNullOrEmpty(prefabPath))
            {
                if (prefabPath.Contains("Kaikeyi"))
                {
                    KaikeyiCharacterBuilderEditor.BuildKaikeyiPrefab();
                }
                else
                {
                    Chapter1NPCBuilderEditor.BuildChapter1NPCs();
                }
                prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            }

            GameObject npc;
            if (prefab != null)
            {
                npc = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
                npc.name = objectName;
                npc.transform.SetPositionAndRotation(position, Quaternion.Euler(eulerRot));
            }
            else
            {
                npc = new GameObject(objectName);
                npc.transform.SetParent(parent, false);
                npc.transform.SetPositionAndRotation(position, Quaternion.Euler(eulerRot));

                GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                body.name = "Body";
                body.transform.SetParent(npc.transform, false);
                body.transform.localPosition = new Vector3(0f, 0.9f, 0f);
                body.transform.localScale = new Vector3(0.55f, 0.9f, 0.45f);
                body.GetComponent<Renderer>().sharedMaterial = robeMat;

                GameObject head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                head.name = "Head";
                head.transform.SetParent(npc.transform, false);
                head.transform.localPosition = new Vector3(0f, 1.92f, 0f);
                head.transform.localScale = new Vector3(0.32f, 0.36f, 0.32f);
                head.GetComponent<Renderer>().sharedMaterial = skinMat;

                if (hasCrown)
                {
                    GameObject crown = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    crown.name = "Crown";
                    crown.transform.SetParent(npc.transform, false);
                    crown.transform.localPosition = new Vector3(0f, 2.18f, 0f);
                    crown.transform.localScale = new Vector3(0.24f, 0.16f, 0.24f);
                    crown.GetComponent<Renderer>().sharedMaterial = goldMat;
                }
            }

            SphereCollider trigger = npc.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.center = triggerCenter;
            trigger.radius = triggerRadius;

            DialogueSequenceInteractable interactable = npc.AddComponent<DialogueSequenceInteractable>();
            SerializedObject so = new SerializedObject(interactable);
            so.FindProperty("_interactionType").enumValueIndex = (int)InteractionType.Inspect;
            so.FindProperty("_availability").enumValueIndex = (int)availability;
            so.FindProperty("_objectiveId").enumValueIndex = (int)objectiveId;
            so.FindProperty("_interactionPrompt").stringValue = prompt;
            so.FindProperty("_interactionDescription").stringValue = description;
            so.FindProperty("_canInteractMultipleTimes").boolValue = false;
            so.FindProperty("_autoCompleteObjectiveOnInteract").boolValue = false;
            so.FindProperty("_speakerName").stringValue = speakerName;
            so.FindProperty("_stepId").stringValue = stepId;
            so.FindProperty("_completeObjectiveWhenFinished").boolValue = completeWhenFinished;

            SerializedProperty linesProp = so.FindProperty("_dialogueLines");
            linesProp.arraySize = lines.Length;
            for (int i = 0; i < lines.Length; i++)
            {
                linesProp.GetArrayElementAtIndex(i).stringValue = lines[i];
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            return npc;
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

        private static void CreateIntroCutscene(Transform ramaTransform, Transform palaceTransform, Camera mainCam)
        {
            GameObject introObj = new GameObject("AyodhyaIntroCutscene");
            AyodhyaIntroCutsceneController intro = introObj.AddComponent<AyodhyaIntroCutsceneController>();

            SerializedObject so = new SerializedObject(intro);
            so.FindProperty("_ramaTransform").objectReferenceValue = ramaTransform;
            so.FindProperty("_palaceRoot").objectReferenceValue = palaceTransform;
            so.FindProperty("_cameraController").objectReferenceValue = mainCam != null ? mainCam.GetComponent<CameraController>() : null;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CreateDepartureCutscene(Transform envRoot, Transform ramaTransform, PalaceGateController gateController)
        {
            GameObject lakshmanPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Characters/Lakshmana_Character.prefab");
            Transform lakshTransform = null;
            if (lakshmanPrefab != null)
            {
                GameObject lakshObj = (GameObject)PrefabUtility.InstantiatePrefab(lakshmanPrefab);
                lakshObj.name = "Cutscene_Lakshmana";
                lakshObj.SetActive(false);
                lakshTransform = lakshObj.transform;
            }

            GameObject departureObj = new GameObject("AyodhyaDepartureCutscene");
            AyodhyaDepartureCutsceneController departure = departureObj.AddComponent<AyodhyaDepartureCutsceneController>();

            SerializedObject so = new SerializedObject(departure);
            so.FindProperty("_ramaTransform").objectReferenceValue = ramaTransform;
            so.FindProperty("_lakshmanaTransform").objectReferenceValue = lakshTransform;
            so.FindProperty("_kingDasharathaTransform").objectReferenceValue = envRoot != null ? envRoot.Find("NPC_KingDasharatha") : null;
            so.FindProperty("_vishvamitraTransform").objectReferenceValue = envRoot != null ? envRoot.Find("NPC_SageVishvamitra") : null;
            so.FindProperty("_palaceGateController").objectReferenceValue = gateController;
            so.ApplyModifiedPropertiesWithoutUndo();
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

            int insertIdx = scenes.Count > 0 ? 1 : 0;
            scenes.Insert(insertIdx, new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
