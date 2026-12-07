using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Source.Combat;
using Source.Interaction;
using Source.Player;
using Source.Quests;
using Source.UI;

namespace Source.Editor
{
    public static class GameHudSetupEditor
    {
        private const string HudPrefabPath = "Assets/Prefabs/UI/Ayodhya_GameHUD.prefab";

        [MenuItem("Project Ayodhya/Create Ayodhya HUD Prefab")]
        public static void CreateHudPrefab()
        {
            EnsureUiPrefabFolder();
            GameObject canvasObject = BuildHudCanvas();
            PrefabUtility.SaveAsPrefabAsset(canvasObject, HudPrefabPath);
            Object.DestroyImmediate(canvasObject);
            AssetDatabase.SaveAssets();
            Debug.Log("Ayodhya HUD prefab created: " + HudPrefabPath);
        }

        [MenuItem("Project Ayodhya/Wire Selected HUD References")]
        public static void WireSelectedHudReferences()
        {
            GameObject selectedObject = Selection.activeGameObject;
            if (selectedObject == null)
            {
                EditorUtility.DisplayDialog("Wire HUD", "Select the HUD root object in the Hierarchy first.", "OK");
                return;
            }

            GameHudController hudControllerComponent = selectedObject.GetComponent<GameHudController>();
            if (hudControllerComponent == null)
            {
                EditorUtility.DisplayDialog("Wire HUD", "The selected object does not have a GameHudController component.", "OK");
                return;
            }

            SerializedObject serializedObject = new SerializedObject(hudControllerComponent);
            AssignChildGameObject(serializedObject, "_healthPanel", selectedObject.transform, "SafeArea/HealthPanel");
            AssignChildGameObject(serializedObject, "_questPanel", selectedObject.transform, "SafeArea/QuestPanel");
            AssignChildGameObject(serializedObject, "_interactionPromptPanel", selectedObject.transform, "SafeArea/InteractionPrompt");
            AssignChildGameObject(serializedObject, "_aimReticle", selectedObject.transform, "SafeArea/AimReticle");
            AssignChildComponent<TMP_Text>(serializedObject, "_healthText", selectedObject.transform, "SafeArea/HealthPanel/HealthValue");
            AssignChildComponent<TMP_Text>(serializedObject, "_questTitleText", selectedObject.transform, "SafeArea/QuestPanel/QuestTitle");
            AssignChildComponent<TMP_Text>(serializedObject, "_chapterTitleText", selectedObject.transform, "SafeArea/QuestPanel/ChapterTitle");
            AssignChildComponent<TMP_Text>(serializedObject, "_objectiveText", selectedObject.transform, "SafeArea/QuestPanel/CurrentObjective");
            AssignChildComponent<TMP_Text>(serializedObject, "_objectiveProgressText", selectedObject.transform, "SafeArea/ObjectiveProgress");
            AssignChildComponent<TMP_Text>(serializedObject, "_interactionPromptText", selectedObject.transform, "SafeArea/InteractionPrompt/PromptText");
            AssignChildComponent<TMP_Text>(serializedObject, "_interactionDescriptionText", selectedObject.transform, "SafeArea/InteractionPrompt/DescriptionText");
            AssignChildComponent<Image>(serializedObject, "_healthFillImage", selectedObject.transform, "SafeArea/HealthPanel/HealthTrack/HealthFill");

            GameObject playerObject = GameObject.FindWithTag("Player");
            if (playerObject != null)
            {
                serializedObject.FindProperty("_playerHealthComponent").objectReferenceValue = playerObject.GetComponent<Health>();
                serializedObject.FindProperty("_playerCombatComponent").objectReferenceValue = playerObject.GetComponent<PlayerCombat>();
                serializedObject.FindProperty("_interactionControllerComponent").objectReferenceValue = playerObject.GetComponent<InteractionController>();
            }

            serializedObject.FindProperty("_questManagerComponent").objectReferenceValue = Object.FindAnyObjectByType<QuestManager>();
            serializedObject.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(hudControllerComponent);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            Debug.Log("Wired Ayodhya HUD references on " + selectedObject.name);
        }

        [MenuItem("Project Ayodhya/Refresh Selected HUD Interaction Description")]
        public static void RefreshSelectedHudInteractionDescription()
        {
            GameObject selectedObject = Selection.activeGameObject;
            if (selectedObject == null || selectedObject.GetComponent<GameHudController>() == null)
            {
                EditorUtility.DisplayDialog("Refresh HUD", "Select the HUD root object with GameHudController first.", "OK");
                return;
            }

            Transform promptPanel = selectedObject.transform.Find("SafeArea/InteractionPrompt");
            if (promptPanel == null)
            {
                EditorUtility.DisplayDialog("Refresh HUD", "Could not find SafeArea/InteractionPrompt. Rebuild the HUD using Add Ayodhya HUD To Active Scene.", "OK");
                return;
            }

            TMP_Text existingDescription = promptPanel.Find("DescriptionText")?.GetComponent<TMP_Text>();
            if (existingDescription == null)
            {
                GameObject descriptionObject = CreateUiObject("DescriptionText", promptPanel);
                RectTransform descriptionRect = descriptionObject.GetComponent<RectTransform>();
                descriptionRect.anchorMin = Vector2.zero;
                descriptionRect.anchorMax = Vector2.one;
                descriptionRect.offsetMin = new Vector2(20f, -60f);
                descriptionRect.offsetMax = new Vector2(-20f, 8f);
                existingDescription = descriptionObject.AddComponent<TextMeshProUGUI>();
                if (TMP_Settings.defaultFontAsset != null) existingDescription.font = TMP_Settings.defaultFontAsset;
                existingDescription.fontSize = 16f;
                existingDescription.color = new Color(0.90f, 0.87f, 0.78f, 1f);
                existingDescription.alignment = TextAlignmentOptions.Center;
                existingDescription.textWrappingMode = TextWrappingModes.Normal;
                existingDescription.raycastTarget = false;
            }

            SerializedObject hudSerializedObject = new SerializedObject(selectedObject.GetComponent<GameHudController>());
            hudSerializedObject.FindProperty("_interactionDescriptionText").objectReferenceValue = existingDescription;
            hudSerializedObject.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(selectedObject.GetComponent<GameHudController>());
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            Debug.Log("Added and wired the interaction-description label on " + selectedObject.name);
        }

        [MenuItem("Project Ayodhya/Refresh Selected HUD Objective Progress")]
        public static void RefreshSelectedHudQuestCounter()
        {
            GameObject selectedObject = Selection.activeGameObject;
            if (selectedObject == null || selectedObject.GetComponent<GameHudController>() == null)
            {
                EditorUtility.DisplayDialog("Refresh HUD", "Select the HUD root object with GameHudController first.", "OK");
                return;
            }

            Transform safeArea = selectedObject.transform.Find("SafeArea");
            if (safeArea == null)
            {
                EditorUtility.DisplayDialog("Refresh HUD", "Could not find SafeArea under the selected HUD.", "OK");
                return;
            }

            TMP_Text completedCountText = safeArea.Find("ObjectiveProgress")?.GetComponent<TMP_Text>();
            if (completedCountText == null)
            {
                GameObject countObject = CreateUiObject("ObjectiveProgress", safeArea);
                RectTransform countRect = countObject.GetComponent<RectTransform>();
                countRect.anchorMin = new Vector2(1f, 1f);
                countRect.anchorMax = new Vector2(1f, 1f);
                countRect.pivot = new Vector2(1f, 1f);
                countRect.anchoredPosition = new Vector2(-42f, -42f);
                countRect.sizeDelta = new Vector2(340f, 54f);

                completedCountText = countObject.AddComponent<TextMeshProUGUI>();
                if (TMP_Settings.defaultFontAsset != null) completedCountText.font = TMP_Settings.defaultFontAsset;
                completedCountText.fontSize = 20f;
                completedCountText.color = new Color(0.89f, 0.75f, 0.43f, 1f);
                completedCountText.alignment = TextAlignmentOptions.MidlineRight;
                completedCountText.raycastTarget = false;
            }

            SerializedObject hudSerializedObject = new SerializedObject(selectedObject.GetComponent<GameHudController>());
            hudSerializedObject.FindProperty("_objectiveProgressText").objectReferenceValue = completedCountText;
            hudSerializedObject.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(selectedObject.GetComponent<GameHudController>());
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            Debug.Log("Added and wired objective progress on " + selectedObject.name);
        }

        [MenuItem("Project Ayodhya/Refresh Selected HUD Chapter Title")]
        public static void RefreshSelectedHudChapterTitle()
        {
            GameObject selectedObject = Selection.activeGameObject;
            if (selectedObject == null || selectedObject.GetComponent<GameHudController>() == null)
            {
                EditorUtility.DisplayDialog("Refresh HUD", "Select the HUD root object with GameHudController first.", "OK");
                return;
            }

            Transform questPanel = selectedObject.transform.Find("SafeArea/QuestPanel");
            if (questPanel == null)
            {
                EditorUtility.DisplayDialog("Refresh HUD", "Could not find SafeArea/QuestPanel.", "OK");
                return;
            }

            TMP_Text chapterTitleText = questPanel.Find("ChapterTitle")?.GetComponent<TMP_Text>();
            if (chapterTitleText == null)
            {
                GameObject chapterTitleObject = CreateUiObject("ChapterTitle", questPanel);
                RectTransform chapterRect = chapterTitleObject.GetComponent<RectTransform>();
                chapterRect.anchorMin = new Vector2(0f, 1f);
                chapterRect.anchorMax = new Vector2(1f, 1f);
                chapterRect.pivot = new Vector2(0f, 1f);
                chapterRect.anchoredPosition = new Vector2(24f, -6f);
                chapterRect.sizeDelta = new Vector2(-48f, 24f);

                chapterTitleText = chapterTitleObject.AddComponent<TextMeshProUGUI>();
                if (TMP_Settings.defaultFontAsset != null) chapterTitleText.font = TMP_Settings.defaultFontAsset;
                chapterTitleText.fontSize = 14f;
                chapterTitleText.color = new Color(0.89f, 0.75f, 0.43f, 1f);
                chapterTitleText.alignment = TextAlignmentOptions.MidlineLeft;
                chapterTitleText.raycastTarget = false;

                TMP_Text questTitleText = questPanel.Find("QuestTitle")?.GetComponent<TMP_Text>();
                if (questTitleText != null)
                {
                    RectTransform questTitleRect = questTitleText.rectTransform;
                    questTitleRect.offsetMin = new Vector2(24f, -48f);
                    questTitleRect.offsetMax = new Vector2(-40f, 8f);
                }
            }

            SerializedObject hudSerializedObject = new SerializedObject(selectedObject.GetComponent<GameHudController>());
            hudSerializedObject.FindProperty("_chapterTitleText").objectReferenceValue = chapterTitleText;
            hudSerializedObject.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(selectedObject.GetComponent<GameHudController>());
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            Debug.Log("Added and wired the chapter-title label on " + selectedObject.name);
        }

        private static void AssignChildGameObject(SerializedObject serializedObject, string propertyName, Transform root, string childPath)
        {
            Transform child = root.Find(childPath);
            if (child != null) serializedObject.FindProperty(propertyName).objectReferenceValue = child.gameObject;
        }

        private static void AssignChildComponent<TComponent>(SerializedObject serializedObject, string propertyName, Transform root, string childPath)
            where TComponent : Component
        {
            Transform child = root.Find(childPath);
            if (child == null) return;

            TComponent component = child.GetComponent<TComponent>();
            if (component != null) serializedObject.FindProperty(propertyName).objectReferenceValue = component;
        }

        [MenuItem("Project Ayodhya/Add Ayodhya HUD To Active Scene")]
        public static void AddHudToActiveScene()
        {
            EnsureUiPrefabFolder();
            GameObject canvasObject = BuildHudCanvas();
            PrefabUtility.SaveAsPrefabAsset(canvasObject, HudPrefabPath);
            Object.DestroyImmediate(canvasObject);

            GameObject existingHud = GameObject.Find("Ayodhya_GameHUD");
            if (existingHud != null)
            {
                bool replaceExistingHud = EditorUtility.DisplayDialog(
                    "Replace Ayodhya HUD?",
                    "The active scene already contains Ayodhya_GameHUD. Replace it with a newly generated HUD?",
                    "Replace",
                    "Cancel");
                if (!replaceExistingHud) return;

                Object.DestroyImmediate(existingHud);
            }

            GameObject hudPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(HudPrefabPath);
            GameObject hudInstance = (GameObject)PrefabUtility.InstantiatePrefab(hudPrefab);
            hudInstance.name = "Ayodhya_GameHUD";

            EnsurePlayerHasHealth();
            WireSceneComponents(hudInstance);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            Debug.Log("Ayodhya HUD added to active scene.");
        }

        private static GameObject BuildHudCanvas()
        {
            GameObject canvasObject = new GameObject("Ayodhya_GameHUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvasComponent = canvasObject.GetComponent<Canvas>();
            canvasComponent.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasComponent.sortingOrder = 20;

            CanvasScaler scalerComponent = canvasObject.GetComponent<CanvasScaler>();
            scalerComponent.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scalerComponent.referenceResolution = new Vector2(1920f, 1080f);
            scalerComponent.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scalerComponent.matchWidthOrHeight = 0.5f;

            GameObject safeAreaObject = CreateUiObject("SafeArea", canvasObject.transform);
            RectTransform safeAreaRect = safeAreaObject.GetComponent<RectTransform>();
            safeAreaRect.anchorMin = Vector2.zero;
            safeAreaRect.anchorMax = Vector2.one;
            safeAreaRect.offsetMin = Vector2.zero;
            safeAreaRect.offsetMax = Vector2.zero;
            safeAreaObject.AddComponent<SafeAreaFitter>();

            GameHudController hudControllerComponent = canvasObject.AddComponent<GameHudController>();
            ChapterDialogueHudPanel dialogueHudPanel = canvasObject.AddComponent<ChapterDialogueHudPanel>();
            ChapterEndScreenController chapterEndController = canvasObject.AddComponent<ChapterEndScreenController>();

            GameObject healthPanel = CreatePanel("HealthPanel", safeAreaObject.transform,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(42f, -42f), new Vector2(380f, 106f),
                new Color(0.035f, 0.08f, 0.075f, 0.90f));
            CreateAccentStrip("GoldEdge", healthPanel.transform, new Vector2(0f, 0f), new Vector2(0f, 1f),
                new Vector2(0f, 0.5f), new Vector2(5f, -8f), new Color(0.78f, 0.60f, 0.27f, 1f));
            CreateLabel("VITALITY", healthPanel.transform, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(25f, -17f), new Vector2(-50f, 28f), 17, new Color(0.89f, 0.82f, 0.64f, 1f), TextAnchor.MiddleLeft);
            TMP_Text healthText = CreateLabel("HealthValue", healthPanel.transform, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-20f, -17f), new Vector2(155f, 30f), 19, Color.white, TextAnchor.MiddleRight);
            Image healthBarBack = CreateImage("HealthTrack", healthPanel.transform,
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(24f, 20f), new Vector2(-24f, 19f),
                new Color(0.12f, 0.17f, 0.14f, 1f));
            Image healthFill = CreateImage("HealthFill", healthBarBack.transform,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                new Color(0.73f, 0.22f, 0.16f, 1f));
            healthFill.type = Image.Type.Filled;
            healthFill.fillMethod = Image.FillMethod.Horizontal;
            healthFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            healthFill.fillAmount = 1f;

            GameObject questPanel = CreatePanel("QuestPanel", safeAreaObject.transform,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(42f, -166f), new Vector2(440f, 142f),
                new Color(0.035f, 0.08f, 0.075f, 0.84f));
            CreateAccentStrip("QuestGoldEdge", questPanel.transform, new Vector2(0f, 0f), new Vector2(0f, 1f),
                new Vector2(0f, 0.5f), new Vector2(5f, -8f), new Color(0.78f, 0.60f, 0.27f, 1f));
            TMP_Text questTitleText = CreateLabel("QuestTitle", questPanel.transform, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(24f, -48f), new Vector2(-40f, 8f), 18, Color.white, TextAnchor.MiddleLeft);
            TMP_Text chapterTitleText = CreateLabel("ChapterTitle", questPanel.transform, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(24f, -6f), new Vector2(-40f, 30f), 14, new Color(0.89f, 0.75f, 0.43f, 1f), TextAnchor.MiddleLeft);
            TMP_Text objectiveText = CreateLabel("CurrentObjective", questPanel.transform, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(24f, -78f), new Vector2(-40f, -26f), 22, Color.white, TextAnchor.UpperLeft);

            TMP_Text objectiveProgressText = CreateLabel("ObjectiveProgress", safeAreaObject.transform,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-42f, -42f), new Vector2(-382f, -96f),
                20, new Color(0.89f, 0.75f, 0.43f, 1f), TextAnchor.MiddleRight);

            GameObject promptPanel = CreatePanel("InteractionPrompt", safeAreaObject.transform,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 155f), new Vector2(480f, 118f),
                new Color(0.035f, 0.08f, 0.075f, 0.91f));
            CreateAccentStrip("PromptAccent", promptPanel.transform, new Vector2(0f, 0f), new Vector2(0f, 1f),
                new Vector2(0f, 0.5f), new Vector2(5f, -8f), new Color(0.78f, 0.60f, 0.27f, 1f));
            TMP_Text promptText = CreateLabel("PromptText", promptPanel.transform, Vector2.zero, Vector2.one,
                new Vector2(20f, -10f), new Vector2(-20f, -58f), 20, Color.white, TextAnchor.MiddleCenter);
            TMP_Text descriptionText = CreateLabel("DescriptionText", promptPanel.transform, Vector2.zero, Vector2.one,
                new Vector2(20f, -60f), new Vector2(-20f, 8f), 16, new Color(0.90f, 0.87f, 0.78f, 1f), TextAnchor.MiddleCenter);
            promptPanel.SetActive(false);
            descriptionText.gameObject.SetActive(false);

            GameObject reticle = CreateUiObject("AimReticle", safeAreaObject.transform);
            RectTransform reticleRect = reticle.GetComponent<RectTransform>();
            reticleRect.anchorMin = new Vector2(0.5f, 0.5f);
            reticleRect.anchorMax = new Vector2(0.5f, 0.5f);
            reticleRect.pivot = new Vector2(0.5f, 0.5f);
            reticleRect.anchoredPosition = Vector2.zero;
            reticleRect.sizeDelta = new Vector2(20f, 20f);
            Image reticleImage = reticle.AddComponent<Image>();
            reticleImage.color = new Color(0.95f, 0.84f, 0.55f, 0.95f);
            reticleImage.raycastTarget = false;
            reticle.SetActive(false);

            SerializedObject hudSerializedObject = new SerializedObject(hudControllerComponent);
            hudSerializedObject.FindProperty("_healthPanel").objectReferenceValue = healthPanel;
            hudSerializedObject.FindProperty("_questPanel").objectReferenceValue = questPanel;
            hudSerializedObject.FindProperty("_interactionPromptPanel").objectReferenceValue = promptPanel;
            hudSerializedObject.FindProperty("_aimReticle").objectReferenceValue = reticle;
            hudSerializedObject.FindProperty("_healthText").objectReferenceValue = healthText;
            hudSerializedObject.FindProperty("_questTitleText").objectReferenceValue = questTitleText;
            hudSerializedObject.FindProperty("_chapterTitleText").objectReferenceValue = chapterTitleText;
            hudSerializedObject.FindProperty("_objectiveText").objectReferenceValue = objectiveText;
            hudSerializedObject.FindProperty("_objectiveProgressText").objectReferenceValue = objectiveProgressText;
            hudSerializedObject.FindProperty("_interactionPromptText").objectReferenceValue = promptText;
            hudSerializedObject.FindProperty("_interactionDescriptionText").objectReferenceValue = descriptionText;
            hudSerializedObject.FindProperty("_healthFillImage").objectReferenceValue = healthFill;
            hudSerializedObject.ApplyModifiedPropertiesWithoutUndo();

            BuildDialogueAndChapterPanels(safeAreaObject.transform, dialogueHudPanel, chapterEndController);

            return canvasObject;
        }

        private static void BuildDialogueAndChapterPanels(
            Transform safeArea,
            ChapterDialogueHudPanel dialoguePanelController,
            ChapterEndScreenController chapterEndController)
        {
            // Notification Toast Banner (Top-Center)
            GameObject toastBanner = CreatePanel("ToastBanner", safeArea,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -52f), new Vector2(540f, 54f),
                new Color(0.045f, 0.095f, 0.082f, 0.94f));
            toastBanner.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 1f);
            CreateAccentStrip("ToastGoldEdge", toastBanner.transform, new Vector2(0f, 0f), new Vector2(0f, 1f),
                new Vector2(0f, 0.5f), new Vector2(5f, -6f), new Color(0.85f, 0.68f, 0.30f, 1f));
            TMP_Text toastText = CreateLabel("ToastText", toastBanner.transform, Vector2.zero, Vector2.one,
                new Vector2(18f, 4f), new Vector2(-18f, -4f), 20, new Color(0.95f, 0.87f, 0.62f, 1f), TextAnchor.MiddleCenter);
            toastBanner.SetActive(false);

            // Narrative Dialogue Panel (Lower-Center)
            GameObject dialoguePanel = CreatePanel("DialoguePanel", safeArea,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 44f), new Vector2(860f, 210f),
                new Color(0.032f, 0.072f, 0.068f, 0.95f));
            dialoguePanel.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);
            dialoguePanel.GetComponent<Image>().raycastTarget = true;
            CreateAccentStrip("DialogueGoldEdge", dialoguePanel.transform, new Vector2(0f, 0f), new Vector2(0f, 1f),
                new Vector2(0f, 0.5f), new Vector2(6f, -10f), new Color(0.84f, 0.66f, 0.28f, 1f));
            TMP_Text speakerName = CreateLabel("SpeakerName", dialoguePanel.transform, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(28f, -52f), new Vector2(-28f, -14f), 22, new Color(0.92f, 0.78f, 0.44f, 1f), TextAnchor.MiddleLeft);
            TMP_Text dialogueBody = CreateLabel("DialogueBody", dialoguePanel.transform, Vector2.zero, Vector2.one,
                new Vector2(28f, 58f), new Vector2(-28f, -56f), 22, Color.white, TextAnchor.UpperLeft);

            GameObject nextBtnObj = CreateUiObject("NextButton", dialoguePanel.transform);
            RectTransform nextRect = nextBtnObj.GetComponent<RectTransform>();
            nextRect.anchorMin = new Vector2(1f, 0f);
            nextRect.anchorMax = new Vector2(1f, 0f);
            nextRect.pivot = new Vector2(1f, 0f);
            nextRect.anchoredPosition = new Vector2(-22f, 16f);
            nextRect.sizeDelta = new Vector2(240f, 38f);
            Image nextBg = nextBtnObj.AddComponent<Image>();
            nextBg.color = new Color(0.68f, 0.50f, 0.20f, 0.92f);
            Button nextBtn = nextBtnObj.AddComponent<Button>();
            nextBtn.targetGraphic = nextBg;
            TMP_Text nextLabel = CreateLabel("NextLabel", nextBtnObj.transform, Vector2.zero, Vector2.one,
                new Vector2(8f, 2f), new Vector2(-8f, -2f), 16, Color.white, TextAnchor.MiddleCenter);
            nextLabel.text = "Continue  [E / Click]";
            dialoguePanel.SetActive(false);

            SerializedObject dSo = new SerializedObject(dialoguePanelController);
            dSo.FindProperty("_dialoguePanel").objectReferenceValue = dialoguePanel;
            dSo.FindProperty("_speakerText").objectReferenceValue = speakerName;
            dSo.FindProperty("_dialogueBodyText").objectReferenceValue = dialogueBody;
            dSo.FindProperty("_nextHintText").objectReferenceValue = nextLabel;
            dSo.FindProperty("_nextButton").objectReferenceValue = nextBtn;
            dSo.FindProperty("_toastPanel").objectReferenceValue = toastBanner;
            dSo.FindProperty("_toastText").objectReferenceValue = toastText;
            dSo.ApplyModifiedPropertiesWithoutUndo();

            // Chapter Complete Modal Panel
            GameObject endPanel = CreatePanel("ChapterCompletePanel", safeArea,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760f, 390f),
                new Color(0.03f, 0.068f, 0.062f, 0.97f));
            endPanel.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0.5f);
            endPanel.GetComponent<Image>().raycastTarget = true;
            CreateAccentStrip("EndTopRule", endPanel.transform, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(0f, 0f), new Vector2(-16f, 6f), new Color(0.84f, 0.66f, 0.28f, 1f));
            TMP_Text endHeading = CreateLabel("BannerHeading", endPanel.transform, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(32f, -72f), new Vector2(-32f, -26f), 22, new Color(0.90f, 0.75f, 0.40f, 1f), TextAnchor.MiddleCenter);
            TMP_Text endTitle = CreateLabel("ChapterName", endPanel.transform, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(32f, -124f), new Vector2(-32f, -74f), 34, Color.white, TextAnchor.MiddleCenter);
            TMP_Text endBody = CreateLabel("ClosingSummary", endPanel.transform, Vector2.zero, Vector2.one,
                new Vector2(46f, 108f), new Vector2(-46f, -140f), 20, new Color(0.88f, 0.87f, 0.82f, 1f), TextAnchor.MiddleCenter);

            Button continueBtn = CreateHudButton("ContinueButton", endPanel.transform, "CONTINUE TO CHAPTER 2",
                new Vector2(0.5f, 0f), new Vector2(-145f, 54f), new Vector2(270f, 52f), new Color(0.73f, 0.54f, 0.22f, 1f));
            Button menuBtn = CreateHudButton("MenuButton", endPanel.transform, "MAIN MENU",
                new Vector2(0.5f, 0f), new Vector2(155f, 54f), new Vector2(220f, 52f), new Color(0.14f, 0.21f, 0.18f, 1f));
            endPanel.SetActive(false);

            SerializedObject eSo = new SerializedObject(chapterEndController);
            eSo.FindProperty("_chapterCompletePanel").objectReferenceValue = endPanel;
            eSo.FindProperty("_chapterBannerTitle").objectReferenceValue = endHeading;
            eSo.FindProperty("_chapterBannerSubtitle").objectReferenceValue = endTitle;
            eSo.FindProperty("_chapterBannerBody").objectReferenceValue = endBody;
            eSo.FindProperty("_continueNextChapterButton").objectReferenceValue = continueBtn;
            eSo.FindProperty("_mainMenuButton").objectReferenceValue = menuBtn;
            eSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Button CreateHudButton(
            string name,
            Transform parent,
            string label,
            Vector2 anchor,
            Vector2 pos,
            Vector2 size,
            Color bgColor)
        {
            GameObject btnObj = CreateUiObject(name, parent);
            RectTransform rt = btnObj.GetComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            Image img = btnObj.AddComponent<Image>();
            img.color = bgColor;
            Button btn = btnObj.AddComponent<Button>();
            btn.targetGraphic = img;
            TMP_Text txt = CreateLabel("Label", btnObj.transform, Vector2.zero, Vector2.one,
                new Vector2(8f, 4f), new Vector2(-8f, -4f), 18, Color.white, TextAnchor.MiddleCenter);
            txt.text = label;
            return btn;
        }

        private static GameObject CreatePanel(string objectName, Transform parent, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 anchoredPosition, Vector2 size, Color color)
        {
            GameObject panelObject = CreateUiObject(objectName, parent);
            RectTransform rectTransform = panelObject.GetComponent<RectTransform>();
            rectTransform.anchorMin = anchorMin;
            rectTransform.anchorMax = anchorMax;
            rectTransform.pivot = new Vector2(anchorMin.x, anchorMin.y);
            rectTransform.anchoredPosition = anchoredPosition;
            rectTransform.sizeDelta = size;
            Image image = panelObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return panelObject;
        }

        private static void CreateAccentStrip(string objectName, Transform parent, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 anchoredPosition, Vector2 size, Color color)
        {
            GameObject stripObject = CreateUiObject(objectName, parent);
            RectTransform rectTransform = stripObject.GetComponent<RectTransform>();
            rectTransform.anchorMin = anchorMin;
            rectTransform.anchorMax = anchorMax;
            rectTransform.pivot = new Vector2(anchorMin.x, 0.5f);
            rectTransform.anchoredPosition = anchoredPosition;
            rectTransform.sizeDelta = size;
            Image image = stripObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
        }

        private static Image CreateImage(string objectName, Transform parent, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 offsetMin, Vector2 offsetMax, Color color)
        {
            GameObject imageObject = CreateUiObject(objectName, parent);
            RectTransform rectTransform = imageObject.GetComponent<RectTransform>();
            rectTransform.anchorMin = anchorMin;
            rectTransform.anchorMax = anchorMax;
            rectTransform.offsetMin = offsetMin;
            rectTransform.offsetMax = offsetMax;
            Image image = imageObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static TMP_Text CreateLabel(string objectName, Transform parent, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 offsetMin, Vector2 offsetMax, int fontSize, Color color, TextAnchor alignment)
        {
            GameObject labelObject = CreateUiObject(objectName, parent);
            RectTransform rectTransform = labelObject.GetComponent<RectTransform>();
            rectTransform.anchorMin = anchorMin;
            rectTransform.anchorMax = anchorMax;
            rectTransform.offsetMin = offsetMin;
            rectTransform.offsetMax = offsetMax;
            TextMeshProUGUI text = labelObject.AddComponent<TextMeshProUGUI>();
            if (TMP_Settings.defaultFontAsset != null) text.font = TMP_Settings.defaultFontAsset;
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = ConvertAlignment(alignment);
            text.textWrappingMode = TextWrappingModes.Normal;
            text.raycastTarget = false;
            return text;
        }

        private static TextAlignmentOptions ConvertAlignment(TextAnchor alignment)
        {
            switch (alignment)
            {
                case TextAnchor.MiddleLeft: return TextAlignmentOptions.MidlineLeft;
                case TextAnchor.MiddleRight: return TextAlignmentOptions.MidlineRight;
                case TextAnchor.UpperLeft: return TextAlignmentOptions.TopLeft;
                default: return TextAlignmentOptions.Center;
            }
        }

        private static GameObject CreateUiObject(string objectName, Transform parent)
        {
            GameObject uiObject = new GameObject(objectName, typeof(RectTransform));
            uiObject.transform.SetParent(parent, false);
            return uiObject;
        }

        private static void EnsureUiPrefabFolder()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Prefabs/UI"))
            {
                if (!AssetDatabase.IsValidFolder("Assets/Prefabs")) AssetDatabase.CreateFolder("Assets", "Prefabs");
                AssetDatabase.CreateFolder("Assets/Prefabs", "UI");
            }
        }

        private static void EnsurePlayerHasHealth()
        {
            GameObject player = GameObject.FindWithTag("Player");
            if (player == null) return;

            Health existingHealthComponent = player.GetComponent<Health>();
            if (existingHealthComponent != null) return;

            Health healthComponent = player.AddComponent<Health>();
            EditorUtility.SetDirty(player);
            EditorUtility.SetDirty(healthComponent);
        }

        private static void WireSceneComponents(GameObject hudInstance)
        {
            GameHudController hudControllerComponent = hudInstance.GetComponent<GameHudController>();
            if (hudControllerComponent == null) return;

            SerializedObject serializedObject = new SerializedObject(hudControllerComponent);
            GameObject player = GameObject.FindWithTag("Player");
            if (player != null)
            {
                serializedObject.FindProperty("_playerHealthComponent").objectReferenceValue = player.GetComponent<Health>();
                serializedObject.FindProperty("_playerCombatComponent").objectReferenceValue = player.GetComponent<PlayerCombat>();
                serializedObject.FindProperty("_interactionControllerComponent").objectReferenceValue = player.GetComponent<InteractionController>();
            }

            serializedObject.FindProperty("_questManagerComponent").objectReferenceValue = Object.FindAnyObjectByType<QuestManager>();
            serializedObject.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(hudControllerComponent);
        }
    }
}