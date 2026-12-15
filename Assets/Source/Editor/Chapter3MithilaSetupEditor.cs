using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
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
    public static class Chapter3MithilaSetupEditor
    {
        private const string Chapter3ScenePath = "Assets/Scenes/Chapter3_Mithila.unity";
        private const string MithilaPalacePrefabPath = "Assets/Prefabs/Environment/Mithila_Palace.prefab";
        private const string PinakaBowPrefabPath = "Assets/Prefabs/Environment/Mithila_PinakaBow.prefab";
        private const string RamaPrefabPath = "Assets/Prefabs/Player/Rama_Character.prefab";
        private const string SitaPrefabPath = "Assets/Prefabs/Characters/Sita_Character.prefab";
        private const string LakshmanaPrefabPath = "Assets/Prefabs/Characters/Lakshmana_Character.prefab";
        private const string VishvamitraPrefabPath = "Assets/Prefabs/Characters/SageVishvamitra_Character.prefab";
        private const string JanakaPrefabPath = "Assets/Prefabs/Characters/KingDasharatha_Character.prefab";
        private const string HudPrefabPath = "Assets/Prefabs/UI/Ayodhya_GameHUD.prefab";
        private const string CampaignAssetPath = "Assets/GameData/Story/Campaigns/RamayanaCampaign.asset";
        private const string Chapter3AssetPath = "Assets/GameData/Story/Chapters/ChapterDefinition_Chapter3.asset";
        private const string Chapter3QuestPath = "Assets/GameData/Story/Quests/QuestDefinition_Chapter3.asset";
        private const string InputActionsPath = "Assets/InputSystem_Actions.inputactions";
        private const string Chapter3MatFolder = "Assets/Art/Materials/Chapter3Mithila";
        private const string Ch1NpcAnimFolder = "Assets/Art/Characters/Chapter1NPCs/Animations";

        [MenuItem("Project Ayodhya/Build Chapter 3 Mithila Scene")]
        public static void BuildChapter3MithilaScene()
        {
            GameObject ramaPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(RamaPrefabPath);
            if (ramaPrefab == null)
            {
                Debug.LogError("[Project Ayodhya] Missing Rama_Character.prefab at " + RamaPrefabPath);
                return;
            }

            GameHudSetupEditor.CreateHudPrefab();
            EnsureFolders();

            QuestDefinition ch3Quest = CreateOrUpdateChapter3Quest();
            ChapterDefinition ch3Def = CreateOrUpdateChapter3Definition(ch3Quest);
            RegisterChapterInCampaign(ch3Def);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SetupLightingAndAtmosphere();

            Transform envRoot = new GameObject("Mithila_Environment").transform;
            BuildMithilaFestivalCourtyard(envRoot);

            GameObject player = InstantiatePlayer(ramaPrefab, new Vector3(0f, 0.15f, -27.5f));
            Camera mainCam = CreateFollowCamera(player.transform);
            WirePlayerCamera(player, mainCam);

            GameObject systemsRoot = new GameObject("StorySystems");
            QuestManager questManager = CreateStorySystems(systemsRoot, ch3Quest);

            BuildCourtyardZoneTrigger(systemsRoot.transform, questManager);
            BuildMithilaCharacters(envRoot, systemsRoot.transform, questManager);
            BuildPinakaBowTrial(envRoot, out Transform bowVisualTr, out Transform pedestalTr);
            BuildPinakaBreakCutsceneController(player.transform, bowVisualTr, pedestalTr);
            BuildWeddingCutsceneController(player.transform);

            CreateEventSystem();
            InstantiateAndWireHud(player, questManager);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, Chapter3ScenePath);
            RegisterSceneInBuildSettings(Chapter3ScenePath);
            AssetDatabase.SaveAssets();

            Debug.Log("[Project Ayodhya] Built Chapter 3 Mithila scene at " + Chapter3ScenePath);
        }

        private static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");
            if (!AssetDatabase.IsValidFolder("Assets/Art")) AssetDatabase.CreateFolder("Assets", "Art");
            if (!AssetDatabase.IsValidFolder("Assets/Art/Materials")) AssetDatabase.CreateFolder("Assets", "Art");
            if (!AssetDatabase.IsValidFolder(Chapter3MatFolder)) AssetDatabase.CreateFolder("Assets/Art/Materials", "Chapter3Mithila");
        }

        private static Material CreateLitMat(string matName, Color color, float smoothness = 0.25f)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            string path = Chapter3MatFolder + "/" + matName + ".mat";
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

        private static QuestDefinition CreateOrUpdateChapter3Quest()
        {
            QuestDefinition quest = AssetDatabase.LoadAssetAtPath<QuestDefinition>(Chapter3QuestPath);
            if (quest == null)
            {
                quest = ScriptableObject.CreateInstance<QuestDefinition>();
                AssetDatabase.CreateAsset(quest, Chapter3QuestPath);
            }

            SerializedObject so = new SerializedObject(quest);
            so.FindProperty("_questId").stringValue = "q3-bow-of-mithila";
            so.FindProperty("_title").stringValue = "The Bow of Mithila";
            so.FindProperty("_summary").stringValue =
                "Enter the festive city of Mithila, converse with King Janaka and Sage Vishvamitra, lift and string Shiva's mighty bow Pinaka, and receive Goddess Sita's garland.";
            so.FindProperty("_sceneName").stringValue = "Chapter3_Mithila";

            SerializedProperty objs = so.FindProperty("_objectives");
            objs.arraySize = 4;

            SetObjective(objs.GetArrayElementAtIndex(0), QuestObjectiveId.ExploreMithilaCourtyard,
                "Explore the festival courtyard of Mithila", ObjectiveCompletionType.EnterLocation);
            SetObjective(objs.GetArrayElementAtIndex(1), QuestObjectiveId.SpeakWithMithilaCourt,
                "Speak with King Janaka and Sage Vishvamitra", ObjectiveCompletionType.Interact);
            SetObjective(objs.GetArrayElementAtIndex(2), QuestObjectiveId.CompletePinakaBowChallenge,
                "Lift and string the Sacred Shiva Bow (Pinaka)", ObjectiveCompletionType.CompletePuzzle);
            SetObjective(objs.GetArrayElementAtIndex(3), QuestObjectiveId.ReceiveSitaBlessingAndUnion,
                "Approach Goddess Sita at the Swayamvara Mandap", ObjectiveCompletionType.Interact);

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

        private static ChapterDefinition CreateOrUpdateChapter3Definition(QuestDefinition ch3Quest)
        {
            ChapterDefinition def = AssetDatabase.LoadAssetAtPath<ChapterDefinition>(Chapter3AssetPath);
            if (def == null)
            {
                def = ScriptableObject.CreateInstance<ChapterDefinition>();
                AssetDatabase.CreateAsset(def, Chapter3AssetPath);
            }

            SerializedObject so = new SerializedObject(def);
            so.FindProperty("_chapterNumber").intValue = 3;
            so.FindProperty("_chapterId").stringValue = "ch3-the-bow-of-mithila";
            so.FindProperty("_title").stringValue = "The Bow of Mithila";
            so.FindProperty("_synopsis").stringValue =
                "Guided by Sage Vishvamitra, Lord Rama arrives in the radiant festival city of Mithila where King Janaka holds the Swayamvara of Goddess Sita around the mighty Shiva Bow, Pinaka.\n\nExplore the Mithila courtyard, speak with King Janaka and Sage Vishvamitra, lift and string Pinaka on the Swayamvara Dais, and unite with Goddess Sita.";
            so.FindProperty("_completionSummary").stringValue =
                "With effortless grace, Lord Rama lifted and strung the mighty Pinaka, uniting Mithila and Ayodhya in celebration before the fateful return home.";

            SerializedProperty mainQuests = so.FindProperty("_mainQuests");
            mainQuests.arraySize = 1;
            mainQuests.GetArrayElementAtIndex(0).objectReferenceValue = ch3Quest;

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(def);
            return def;
        }

        private static void RegisterChapterInCampaign(ChapterDefinition ch3Def)
        {
            CampaignDefinition campaign = AssetDatabase.LoadAssetAtPath<CampaignDefinition>(CampaignAssetPath);
            if (campaign == null || ch3Def == null) return;

            SerializedObject so = new SerializedObject(campaign);
            SerializedProperty chapters = so.FindProperty("_chapters");
            for (int i = 0; i < chapters.arraySize; i++)
            {
                if (chapters.GetArrayElementAtIndex(i).objectReferenceValue == ch3Def) return;
            }

            int idx = chapters.arraySize;
            chapters.InsertArrayElementAtIndex(idx);
            chapters.GetArrayElementAtIndex(idx).objectReferenceValue = ch3Def;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(campaign);
        }

        private static void SetupLightingAndAtmosphere()
        {
            GameObject sunObj = new GameObject("Mithila Festival Sun");
            Light sun = sunObj.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(36f, 28f, 0f);
            sun.color = new Color(1.0f, 0.90f, 0.72f);
            sun.intensity = 1.95f;
            sun.shadows = LightShadows.Soft;

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.75f, 0.78f, 0.88f);
            RenderSettings.ambientEquatorColor = new Color(0.84f, 0.65f, 0.48f);
            RenderSettings.ambientGroundColor = new Color(0.40f, 0.28f, 0.20f);
        }

        private static void BuildMithilaFestivalCourtyard(Transform parent)
        {
            Material sandstone = CreateLitMat("Mithila_PlazaSandstone", new Color(0.82f, 0.68f, 0.50f), 0.10f);
            Material lawnGrass = CreateLitMat("Mithila_GardenLawn", new Color(0.24f, 0.45f, 0.22f), 0.06f);

            GameObject plaza = GameObject.CreatePrimitive(PrimitiveType.Cube);
            plaza.name = "MithilaPlazaGround";
            plaza.transform.SetParent(parent, false);
            plaza.transform.position = new Vector3(0f, -0.52f, 0f);
            plaza.transform.localScale = new Vector3(160f, 1f, 160f);
            plaza.GetComponent<Renderer>().sharedMaterial = sandstone;

            // Festive Royal Gardens flanking outside the Mithila Palace plinth (x = +/-34..58, zero plinth overlap)
            for (int side = -1; side <= 1; side += 2)
            {
                GameObject garden = GameObject.CreatePrimitive(PrimitiveType.Cube);
                garden.name = side < 0 ? "WestMithilaGarden" : "EastMithilaGarden";
                garden.transform.SetParent(parent, false);
                garden.transform.position = new Vector3(side * 46f, -0.01f, 2f);
                garden.transform.localScale = new Vector3(24f, 0.04f, 54f);
                garden.GetComponent<Renderer>().sharedMaterial = lawnGrass;
            }

            GameObject palacePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(MithilaPalacePrefabPath);
            if (palacePrefab == null)
            {
                MithilaPalaceBuilderEditor.BuildMithilaPalace();
                palacePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(MithilaPalacePrefabPath);
            }

            if (palacePrefab != null)
            {
                GameObject palace = (GameObject)PrefabUtility.InstantiatePrefab(palacePrefab, parent);
                palace.name = "Mithila_Palace";
                palace.transform.position = Vector3.zero;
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

        private static QuestManager CreateStorySystems(GameObject root, QuestDefinition ch3Quest)
        {
            QuestManager questManager = root.AddComponent<QuestManager>();
            CampaignProgressionManager campaignManager = root.AddComponent<CampaignProgressionManager>();

            if (ch3Quest != null)
            {
                SerializedObject qmSo = new SerializedObject(questManager);
                qmSo.FindProperty("_questDefinition").objectReferenceValue = ch3Quest;
                qmSo.FindProperty("_questTitle").stringValue = ch3Quest.Title;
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

        private static void BuildCourtyardZoneTrigger(Transform systemsParent, QuestManager questManager)
        {
            GameObject zoneObj = new GameObject("Trigger_ExploreMithilaCourtyard");
            zoneObj.transform.SetParent(systemsParent, false);
            zoneObj.transform.position = new Vector3(0f, 2.2f, -10.5f);

            BoxCollider col = zoneObj.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(14f, 4f, 12f);

            ObjectiveZoneTrigger trigger = zoneObj.AddComponent<ObjectiveZoneTrigger>();
            SerializedObject so = new SerializedObject(trigger);
            so.FindProperty("_questManagerComponent").objectReferenceValue = questManager;
            so.FindProperty("_objectiveId").enumValueIndex = (int)QuestObjectiveId.ExploreMithilaCourtyard;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildMithilaCharacters(Transform envRoot, Transform systemsParent, QuestManager questManager)
        {
            GameObject trackerObj = new GameObject("Tracker_MithilaCourt");
            trackerObj.transform.SetParent(systemsParent, false);
            MultiStepObjectiveTracker tracker = trackerObj.AddComponent<MultiStepObjectiveTracker>();
            SerializedObject trSo = new SerializedObject(tracker);
            trSo.FindProperty("_questManagerComponent").objectReferenceValue = questManager;
            trSo.FindProperty("_objectiveId").enumValueIndex = (int)QuestObjectiveId.SpeakWithMithilaCourt;
            trSo.FindProperty("_sourceMode").enumValueIndex = (int)MultiStepSourceMode.DialogueSequence;
            trSo.FindProperty("_requiredCount").intValue = 2;
            trSo.FindProperty("_progressLabelFormat").stringValue = "Mithila Counsel: {0} / {1}";
            trSo.ApplyModifiedPropertiesWithoutUndo();

            GameObject janaka = SpawnDialogueNpc("NPC_KingJanaka", envRoot, new Vector3(-4.5f, 0.80f, 2.5f), new Vector3(0f, 145f, 0f),
                JanakaPrefabPath, QuestObjectiveId.SpeakWithMithilaCourt, InteractionAvailability.WhenObjectiveIsActive,
                "Speak with King Janaka", "King of Mithila", "King Janaka", "Janaka", false,
                new[] {
                    "Welcome to Mithila, Prince Rama. None among the gathered kings could even stir Lord Shiva's great bow, Pinaka.",
                    "Seek Sage Vishvamitra's blessing and step up to the Swayamvara Dais if you wish to lift Pinaka."
                });
            ApplyStandingControllerToJanaka(janaka);

            SpawnDialogueNpc("NPC_SageVishvamitra", envRoot, new Vector3(4.5f, 0.80f, 2.5f), new Vector3(0f, -145f, 0f),
                VishvamitraPrefabPath, QuestObjectiveId.SpeakWithMithilaCourt, InteractionAvailability.WhenObjectiveIsActive,
                "Speak with Sage Vishvamitra", "Royal Guide", "Sage Vishvamitra", "Vishvamitra", false,
                new[] {
                    "Arise, Rama! With calm heart and steady dharma, approach the Sacred Shiva Bow at the center of the Swayamvara Dais.",
                    "Lift Pinaka and string it cleanly to fulfill King Janaka's sacred vow."
                });

            SpawnDialogueNpc("NPC_GoddessSita", envRoot, new Vector3(0f, 0.72f, 19.8f), new Vector3(0f, 180f, 0f),
                SitaPrefabPath, QuestObjectiveId.ReceiveSitaBlessingAndUnion, InteractionAvailability.WhenObjectiveIsActive,
                "Approach Goddess Sita", "Princess of Mithila", "Goddess Sita", "SitaUnion", true,
                new[] {
                    "By dharma and valour you have strung Lord Shiva's mighty bow, Prince Rama.",
                    "May this sacred union bring peace and light to Mithila and Ayodhya."
                });

            GameObject lakshPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(LakshmanaPrefabPath);
            if (lakshPrefab != null)
            {
                GameObject laksh = (GameObject)PrefabUtility.InstantiatePrefab(lakshPrefab, envRoot);
                laksh.name = "NPC_Lakshmana";
                laksh.transform.SetPositionAndRotation(new Vector3(3.2f, 0.80f, -1.5f), Quaternion.Euler(0f, -20f, 0f));
            }
        }

        private static GameObject SpawnDialogueNpc(
            string objName, Transform parent, Vector3 pos, Vector3 rot, string prefabPath,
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
            trigger.center = new Vector3(0f, 0.4f, 0f);
            trigger.radius = objName == "NPC_GoddessSita" ? 4.2f : 3.4f;

            DialogueSequenceInteractable dialogue = npc.AddComponent<DialogueSequenceInteractable>();
            SerializedObject so = new SerializedObject(dialogue);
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

            SerializedProperty linesProp = so.FindProperty("_dialogueLines");
            linesProp.arraySize = lines.Length;
            for (int i = 0; i < lines.Length; i++)
            {
                linesProp.GetArrayElementAtIndex(i).stringValue = lines[i];
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            return npc;
        }

        private static void ApplyStandingControllerToJanaka(GameObject janaka)
        {
            if (janaka == null) return;
            Animator animator = janaka.GetComponent<Animator>();
            if (animator == null) return;

            Transform hips = janaka.transform.Find("Hips");
            float baseHipsY = hips != null ? hips.localPosition.y : 0.9696f;

            if (!AssetDatabase.IsValidFolder(Ch1NpcAnimFolder))
            {
                AssetDatabase.CreateFolder("Assets/Art/Characters/Chapter1NPCs", "Animations");
            }

            string clipPath = Ch1NpcAnimFolder + "/Janaka_StandingIdle.anim";
            AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            if (clip == null)
            {
                clip = new AnimationClip();
                AssetDatabase.CreateAsset(clip, clipPath);
            }

            clip.ClearCurves();
            clip.name = "Janaka_StandingIdle";
            clip.frameRate = 30f;

            const float duration = 2.8f;
            const int sampleCount = 21;
            float[] times = new float[sampleCount];
            for (int i = 0; i < sampleCount; i++)
            {
                times[i] = duration * (i / (float)(sampleCount - 1));
            }

            AddRotTrack(clip, times, duration, "Hips", _ => new Vector3(1f, 0f, 0f));
            AddRotTrack(clip, times, duration, "Hips/Spine", br => new Vector3(-1f + 0.8f * br, 0f, 0f));
            AddRotTrack(clip, times, duration, "Hips/Spine/Chest", br => new Vector3(1.5f + 1.0f * br, 0f, 0f));
            AddRotTrack(clip, times, duration, "Hips/Spine/Chest/UpperChest", _ => new Vector3(-1f, 0f, 0f));
            AddRotTrack(clip, times, duration, "Hips/Spine/Chest/UpperChest/Neck", _ => new Vector3(1f, 0f, 0f));
            AddRotTrack(clip, times, duration, "Hips/Spine/Chest/UpperChest/Neck/Head",
                br => new Vector3(1.5f - 0.8f * br, 2.0f * br, 0f));

            AddRotTrack(clip, times, duration, "Hips/Spine/Chest/UpperChest/LeftShoulder/LeftUpperArm",
                br => new Vector3(-8f, 10f, 62f + 1.2f * br));
            AddRotTrack(clip, times, duration, "Hips/Spine/Chest/UpperChest/LeftShoulder/LeftUpperArm/LeftLowerArm",
                _ => new Vector3(0f, 32f, 6f));
            AddRotTrack(clip, times, duration, "Hips/Spine/Chest/UpperChest/LeftShoulder/LeftUpperArm/LeftLowerArm/LeftHand",
                _ => new Vector3(0f, 4f, -8f));

            AddRotTrack(clip, times, duration, "Hips/Spine/Chest/UpperChest/RightShoulder/RightUpperArm",
                br => new Vector3(-8f, -10f, -62f - 1.2f * br));
            AddRotTrack(clip, times, duration, "Hips/Spine/Chest/UpperChest/RightShoulder/RightUpperArm/RightLowerArm",
                _ => new Vector3(0f, -32f, -6f));
            AddRotTrack(clip, times, duration, "Hips/Spine/Chest/UpperChest/RightShoulder/RightUpperArm/RightLowerArm/RightHand",
                _ => new Vector3(0f, -4f, 8f));

            AddRotTrack(clip, times, duration, "Hips/LeftUpperLeg", _ => new Vector3(-1.5f, 2.5f, -1.5f));
            AddRotTrack(clip, times, duration, "Hips/LeftUpperLeg/LeftLowerLeg", _ => new Vector3(3f, 0f, 0f));
            AddRotTrack(clip, times, duration, "Hips/LeftUpperLeg/LeftLowerLeg/LeftFoot", _ => new Vector3(-1.5f, 0f, 0f));

            AddRotTrack(clip, times, duration, "Hips/RightUpperLeg", _ => new Vector3(-1.5f, -2.5f, 1.5f));
            AddRotTrack(clip, times, duration, "Hips/RightUpperLeg/RightLowerLeg", _ => new Vector3(3f, 0f, 0f));
            AddRotTrack(clip, times, duration, "Hips/RightUpperLeg/RightLowerLeg/RightFoot", _ => new Vector3(-1.5f, 0f, 0f));

            AnimationCurve px = new AnimationCurve();
            AnimationCurve py = new AnimationCurve();
            AnimationCurve pz = new AnimationCurve();
            for (int i = 0; i < times.Length; i++)
            {
                float br = Mathf.Sin(2f * Mathf.PI * (times[i] / duration));
                px.AddKey(times[i], 0f);
                py.AddKey(times[i], baseHipsY + 0.004f * br);
                pz.AddKey(times[i], 0f);
            }
            clip.SetCurve("Hips", typeof(Transform), "localPosition.x", px);
            clip.SetCurve("Hips", typeof(Transform), "localPosition.y", py);
            clip.SetCurve("Hips", typeof(Transform), "localPosition.z", pz);

            clip.EnsureQuaternionContinuity();
            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            EditorUtility.SetDirty(clip);

            string ctrlPath = Ch1NpcAnimFolder + "/Janaka_Controller.controller";
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrlPath) != null)
            {
                AssetDatabase.DeleteAsset(ctrlPath);
            }
            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
            AnimatorStateMachine sm = controller.layers[0].stateMachine;
            AnimatorState state = sm.AddState("Janaka_StandingIdle");
            state.motion = clip;
            sm.defaultState = state;
            EditorUtility.SetDirty(controller);

            animator.runtimeAnimatorController = controller;
            EditorUtility.SetDirty(animator);
        }

        private static void AddRotTrack(
            AnimationClip clip, float[] times, float duration, string path, System.Func<float, Vector3> eulerAtBreath)
        {
            AnimationCurve cx = new AnimationCurve();
            AnimationCurve cy = new AnimationCurve();
            AnimationCurve cz = new AnimationCurve();
            AnimationCurve cw = new AnimationCurve();

            for (int i = 0; i < times.Length; i++)
            {
                float br = Mathf.Sin(2f * Mathf.PI * (times[i] / duration));
                Quaternion q = Quaternion.Euler(eulerAtBreath(br));
                cx.AddKey(times[i], q.x);
                cy.AddKey(times[i], q.y);
                cz.AddKey(times[i], q.z);
                cw.AddKey(times[i], q.w);
            }

            clip.SetCurve(path, typeof(Transform), "localRotation.x", cx);
            clip.SetCurve(path, typeof(Transform), "localRotation.y", cy);
            clip.SetCurve(path, typeof(Transform), "localRotation.z", cz);
            clip.SetCurve(path, typeof(Transform), "localRotation.w", cw);
        }

        private static void BuildPinakaBowTrial(Transform envRoot, out Transform bowVisualTr, out Transform pedestalRootTr)
        {
            Material stoneMat = CreateLitMat("Mithila_PedestalStone", new Color(0.42f, 0.22f, 0.18f), 0.18f);

            // Unscaled pedestal root (scale 1,1,1) so SacredPinakaBow never inherits non-uniform scaling!
            GameObject pedestal = new GameObject("PinakaBowPedestal");
            pedestal.transform.SetParent(envRoot, false);
            pedestal.transform.position = new Vector3(0f, 1.40f, 9.5f);
            pedestalRootTr = pedestal.transform;

            GameObject pedestalVisual = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pedestalVisual.name = "PinakaPedestalStone";
            pedestalVisual.transform.SetParent(pedestal.transform, false);
            pedestalVisual.transform.localPosition = new Vector3(0f, 0.45f, 0f);
            pedestalVisual.transform.localScale = new Vector3(2.2f, 0.9f, 1.3f);
            pedestalVisual.GetComponent<Renderer>().sharedMaterial = stoneMat;

            GameObject bowPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PinakaBowPrefabPath);
            if (bowPrefab != null)
            {
                GameObject bowObj = (GameObject)PrefabUtility.InstantiatePrefab(bowPrefab, pedestal.transform);
                bowObj.name = "SacredPinakaBow";
                bowObj.transform.localPosition = new Vector3(0f, 1.02f, 0f);
                bowObj.transform.localRotation = Quaternion.identity;
                bowObj.transform.localScale = Vector3.one * 1.08f;
                bowVisualTr = bowObj.transform;
            }
            else
            {
                GameObject bowCyl = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                bowCyl.name = "SacredPinakaBow";
                bowCyl.transform.SetParent(pedestal.transform, false);
                bowCyl.transform.localPosition = new Vector3(0f, 1.02f, 0f);
                bowCyl.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                bowCyl.transform.localScale = new Vector3(0.16f, 1.35f, 0.16f);
                bowVisualTr = bowCyl.transform;
            }

            SphereCollider trigger = pedestal.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 0.7f, 0f);
            trigger.radius = 2.8f;

            Interactable inter = pedestal.AddComponent<Interactable>();
            SerializedObject interSo = new SerializedObject(inter);
            interSo.FindProperty("_interactionType").enumValueIndex = (int)InteractionType.Activate;
            interSo.FindProperty("_availability").enumValueIndex = (int)InteractionAvailability.WhenObjectiveIsActive;
            interSo.FindProperty("_objectiveId").enumValueIndex = (int)QuestObjectiveId.CompletePinakaBowChallenge;
            interSo.FindProperty("_interactionPrompt").stringValue = "Lift Sacred Shiva Bow (Pinaka)";
            interSo.FindProperty("_interactionDescription").stringValue = "Attempt King Janaka's Swayamvara Bow Trial";
            interSo.FindProperty("_autoCompleteObjectiveOnInteract").boolValue = false;
            interSo.ApplyModifiedPropertiesWithoutUndo();

            PinakaBowChallengeController challenge = pedestal.AddComponent<PinakaBowChallengeController>();
            SerializedObject chSo = new SerializedObject(challenge);
            chSo.FindProperty("_interactable").objectReferenceValue = inter;
            chSo.FindProperty("_pinakaBowVisual").objectReferenceValue = bowVisualTr;
            chSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildPinakaBreakCutsceneController(
            Transform ramaTransform, Transform bowVisualTr, Transform pedestalTr)
        {
            GameObject go = new GameObject("PinakaBreakCutscene");
            PinakaBreakCutsceneController ctrl = go.AddComponent<PinakaBreakCutsceneController>();
            SerializedObject so = new SerializedObject(ctrl);
            so.FindProperty("_ramaTransform").objectReferenceValue = ramaTransform;
            so.FindProperty("_pinakaBowTransform").objectReferenceValue = bowVisualTr;
            so.FindProperty("_pinakaPedestalTransform").objectReferenceValue = pedestalTr;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildWeddingCutsceneController(Transform ramaTransform)
        {
            GameObject go = new GameObject("MithilaWeddingCutscene");
            MithilaWeddingCutsceneController ctrl = go.AddComponent<MithilaWeddingCutsceneController>();
            SerializedObject so = new SerializedObject(ctrl);
            so.FindProperty("_ramaTransform").objectReferenceValue = ramaTransform;
            GameObject sitaObj = GameObject.Find("NPC_GoddessSita");
            if (sitaObj != null) so.FindProperty("_sitaTransform").objectReferenceValue = sitaObj.transform;
            GameObject lakshObj = GameObject.Find("NPC_Lakshmana");
            if (lakshObj != null) so.FindProperty("_lakshmanaTransform").objectReferenceValue = lakshObj.transform;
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
