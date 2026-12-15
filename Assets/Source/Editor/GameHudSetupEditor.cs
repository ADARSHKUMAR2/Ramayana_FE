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

        [MenuItem("Project Ayodhya/Add Guard Panel To HUD Prefab")]
        public static void AddGuardPanelToPrefab()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(HudPrefabPath);
            try
            {
                Transform safeArea = root.transform.Find("SafeArea");
                if (safeArea == null) throw new System.InvalidOperationException("HUD has no SafeArea.");
                AddGuardPanel(safeArea);
                AddAstraPanel(safeArea);
                AddSpecialArrowPanel(safeArea);
                PrefabUtility.SaveAsPrefabAsset(root, HudPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void AddGuardPanel(Transform safeArea)
        {
            if (safeArea.Find("Guard Status") != null) return;
            GameObject panel = new GameObject("Guard Status", typeof(RectTransform), typeof(Image));
            RectTransform rect = panel.GetComponent<RectTransform>();
            rect.SetParent(safeArea, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
            rect.anchoredPosition = new Vector2(-28f, -28f);
            rect.sizeDelta = new Vector2(230f, 72f);
            Image background = panel.GetComponent<Image>();
            background.color = new Color(.08f, .055f, .025f, .88f);
            background.raycastTarget = false;

            TMP_Text label = CreateLabel("Guard Text", rect, new Vector2(.5f, 1f), new Vector2(.5f, 1f),
                new Vector2(-107f, -46f), new Vector2(107f, -8f), 20, new Color(1f, .79f, .35f, 1f), TextAnchor.MiddleCenter);
            label.text = "GUARD READY  [G]";
            label.raycastTarget = false;
            Image track = CreateImage("Guard Track", rect, new Vector2(.5f, 0f), new Vector2(.5f, 0f),
                new Vector2(-99f, 10f), new Vector2(99f, 18f), new Color(.3f, .23f, .12f, 1f));
            track.raycastTarget = false;
            Image fill = CreateImage("Guard Fill", track.transform, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, new Color(1f, .79f, .35f, 1f));
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.raycastTarget = false;
        }

        private static void AddAstraPanel(Transform safeArea)
        {
            if (safeArea.Find("Astra Strike Status") != null) return;
            GameObject panel = new GameObject("Astra Strike Status", typeof(RectTransform), typeof(Image));
            RectTransform rect = panel.GetComponent<RectTransform>();
            rect.SetParent(safeArea, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
            rect.anchoredPosition = new Vector2(-28f, -110f);
            rect.sizeDelta = new Vector2(230f, 72f);
            Image background = panel.GetComponent<Image>();
            background.color = new Color(.04f, .08f, .12f, .88f);
            background.raycastTarget = false;

            TMP_Text label = CreateLabel("Astra Text", rect, new Vector2(.5f, 1f), new Vector2(.5f, 1f),
                new Vector2(-107f, -46f), new Vector2(107f, -8f), 17, new Color(.45f, .92f, 1f, 1f), TextAnchor.MiddleCenter);
            label.text = "ASTRA STRIKE READY  [F]";
            label.raycastTarget = false;
            Image track = CreateImage("Astra Track", rect, new Vector2(.5f, 0f), new Vector2(.5f, 0f),
                new Vector2(-99f, 10f), new Vector2(99f, 18f), new Color(.12f, .20f, .28f, 1f));
            track.raycastTarget = false;
            Image fill = CreateImage("Astra Fill", track.transform, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, new Color(.45f, .92f, 1f, 1f));
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.raycastTarget = false;
        }

        private static void AddSpecialArrowPanel(Transform safeArea)
        {
            Transform existing = safeArea.Find("Special Arrow Status");
            if (existing != null)
            {
                existing.GetComponent<RectTransform>().anchoredPosition = new Vector2(-28f, -192f);
                return;
            }
            GameObject panel = new GameObject("Special Arrow Status", typeof(RectTransform), typeof(Image));
            RectTransform rect = panel.GetComponent<RectTransform>();
            rect.SetParent(safeArea, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
            rect.anchoredPosition = new Vector2(-28f, -192f);
            rect.sizeDelta = new Vector2(230f, 72f);
            Image background = panel.GetComponent<Image>();
            background.color = new Color(.06f, .09f, .06f, .88f);
            background.raycastTarget = false;

            TMP_Text label = CreateLabel("Special Arrow Text", rect, new Vector2(.5f, 1f), new Vector2(.5f, 1f),
                new Vector2(-107f, -46f), new Vector2(107f, -8f), 17, new Color(.48f, 1f, .62f, 1f), TextAnchor.MiddleCenter);
            label.text = "SURYA ARROW READY  [R]";
            label.raycastTarget = false;
            Image track = CreateImage("Special Arrow Track", rect, new Vector2(.5f, 0f), new Vector2(.5f, 0f),
                new Vector2(-99f, 10f), new Vector2(99f, 18f), new Color(.14f, .24f, .16f, 1f));
            track.raycastTarget = false;
            Image fill = CreateImage("Special Arrow Fill", track.transform, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, new Color(.48f, 1f, .62f, 1f));
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.raycastTarget = false;
            panel.SetActive(false);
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
            AssignChildComponent<TMP_Text>(serializedObject, "_objectiveProgressText", selectedObject.transform, "SafeArea/ObjectiveBadge/ObjectiveProgress");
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
            PlayerDefeatScreenController defeatScreenController = canvasObject.AddComponent<PlayerDefeatScreenController>();

            GameObject healthPanel = CreatePanel("HealthPanel", safeAreaObject.transform,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36f, -36f), new Vector2(416f, 114f),
                Color.white, "UI_Panel_OrnateFrame.png");

            Image healthCrest = CreateImage("SuryaCrest", healthPanel.transform,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero, Color.white);
            RectTransform hcRt = healthCrest.rectTransform;
            hcRt.pivot = new Vector2(0f, 0.5f);
            hcRt.anchoredPosition = new Vector2(20f, 0f);
            hcRt.sizeDelta = new Vector2(54f, 54f);
            AyodhyaUiThemeEditor.ApplySlicedSprite(healthCrest, "UI_Surya_Crest.png", Color.white);
            healthCrest.preserveAspect = true;

            TMP_Text vitLabel = CreateLabel("VITALITY", healthPanel.transform, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(36f, -100f), new Vector2(-36f, -72f), 14, new Color(0.92f, 0.77f, 0.40f, 1f), TextAnchor.MiddleCenter);
            vitLabel.text = "VITALITY";
            vitLabel.characterSpacing = 3.5f;
            vitLabel.fontStyle = FontStyles.Bold;
            AyodhyaUiThemeEditor.AddTextShadow(vitLabel);

            TMP_Text healthText = CreateLabel("HealthValue", healthPanel.transform, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(36f, -150f), new Vector2(-36f, -112f), 27, new Color(0.99f, 0.96f, 0.88f, 1f), TextAnchor.MiddleCenter);
            healthText.fontStyle = FontStyles.Bold;
            AyodhyaUiThemeEditor.AddTextShadow(healthText);

            Image healthBarBack = CreateImage("HealthTrack", healthPanel.transform,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(48f, -180f), new Vector2(-48f, -166f),
                Color.white, "UI_Hud_VitBarFrame.png");
            Image healthFill = CreateImage("HealthFill", healthBarBack.transform,
                Vector2.zero, Vector2.one, new Vector2(6f, 6f), new Vector2(-6f, -6f),
                Color.white, "UI_Hud_VitBarFill.png");
            healthFill.type = Image.Type.Filled;
            healthFill.fillMethod = Image.FillMethod.Horizontal;
            healthFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            healthFill.fillAmount = 1f;

            GameObject questPanel = CreatePanel("QuestPanel", safeAreaObject.transform,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36f, -162f), new Vector2(468f, 162f),
                Color.white, "UI_Panel_OrnateFrame.png");
            TMP_Text chapterTitleText = CreateLabel("ChapterTitle", questPanel.transform, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(54f, 124f), new Vector2(-54f, -206f), 16, new Color(0.90f, 0.88f, 0.80f, 1f), TextAnchor.MiddleCenter);
            chapterTitleText.characterSpacing = 3f;
            chapterTitleText.fontStyle = FontStyles.Bold;
            AyodhyaUiThemeEditor.AddTextShadow(chapterTitleText);

            TMP_Text questTitleText = CreateLabel("QuestTitle", questPanel.transform, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(26f, -72f), new Vector2(-26f, -40f), 20, new Color(0.99f, 0.96f, 0.88f, 1f), TextAnchor.MiddleLeft);
            questTitleText.fontStyle = FontStyles.Bold;
            AyodhyaUiThemeEditor.AddTextShadow(questTitleText);

            Image questDiv = CreateImage("QuestDivider", questPanel.transform,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(22f, -84f), new Vector2(-22f, -70f),
                Color.white, "UI_Divider_Ornament.png");

            TMP_Text objectiveText = CreateLabel("CurrentObjective", questPanel.transform, new Vector2(0f, 0f), new Vector2(1f, 1f),
                new Vector2(26f, 18f), new Vector2(-26f, -88f), 17, new Color(0.90f, 0.86f, 0.74f, 1f), TextAnchor.UpperLeft);
            AyodhyaUiThemeEditor.AddTextShadow(objectiveText);

            // Top-Right Objective Counter inside dark-gold pill for guaranteed legibility over bright sandstone
            GameObject objectiveBadge = CreatePanel("ObjectiveBadge", safeAreaObject.transform,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-36f, -36f), new Vector2(296f, 52f),
                Color.white, "UI_Badge_Pill.png");
            objectiveBadge.GetComponent<RectTransform>().pivot = new Vector2(1f, 1f);
            Image objCrest = CreateImage("ObjCrest", objectiveBadge.transform,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero, Color.white);
            objCrest.rectTransform.pivot = new Vector2(0f, 0.5f);
            objCrest.rectTransform.anchoredPosition = new Vector2(18f, 0f);
            objCrest.rectTransform.sizeDelta = new Vector2(26f, 26f);
            AyodhyaUiThemeEditor.ApplySlicedSprite(objCrest, "UI_Surya_Crest.png", Color.white);
            objCrest.preserveAspect = true;

            TMP_Text objectiveProgressText = CreateLabel("ObjectiveProgress", objectiveBadge.transform,
                Vector2.zero, Vector2.one, new Vector2(52f, 2f), new Vector2(-20f, -2f),
                16, new Color(0.95f, 0.82f, 0.46f, 1f), TextAnchor.MiddleRight);
            objectiveProgressText.characterSpacing = 2.5f;
            objectiveProgressText.fontStyle = FontStyles.Bold;
            AyodhyaUiThemeEditor.AddTextShadow(objectiveProgressText);

            GameObject promptPanel = CreatePanel("InteractionPrompt", safeAreaObject.transform,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 138f), new Vector2(500f, 102f),
                Color.white, "UI_Badge_Pill.png");
            TMP_Text promptText = CreateLabel("PromptText", promptPanel.transform, new Vector2(0f, 0.42f), new Vector2(1f, 1f),
                new Vector2(26f, 2f), new Vector2(-26f, -12f), 20, new Color(0.98f, 0.90f, 0.62f, 1f), TextAnchor.MiddleCenter);
            promptText.fontStyle = FontStyles.Bold;
            AyodhyaUiThemeEditor.AddTextShadow(promptText);
            TMP_Text descriptionText = CreateLabel("DescriptionText", promptPanel.transform, new Vector2(0f, 0f), new Vector2(1f, 0.48f),
                new Vector2(26f, 12f), new Vector2(-26f, 0f), 15, new Color(0.88f, 0.85f, 0.76f, 1f), TextAnchor.MiddleCenter);
            AyodhyaUiThemeEditor.AddTextShadow(descriptionText);
            promptPanel.SetActive(false);
            descriptionText.gameObject.SetActive(false);

            GameObject reticle = CreateUiObject("AimReticle", safeAreaObject.transform);
            RectTransform reticleRect = reticle.GetComponent<RectTransform>();
            reticleRect.anchorMin = new Vector2(0.5f, 0.5f);
            reticleRect.anchorMax = new Vector2(0.5f, 0.5f);
            reticleRect.pivot = new Vector2(0.5f, 0.5f);
            reticleRect.anchoredPosition = Vector2.zero;
            reticleRect.sizeDelta = new Vector2(46f, 46f);
            Image reticleImage = reticle.AddComponent<Image>();
            AyodhyaUiThemeEditor.ApplySlicedSprite(reticleImage, "UI_Bow_Reticle.png", Color.white);
            reticleImage.preserveAspect = true;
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

            BuildDialogueAndChapterPanels(safeAreaObject.transform, dialogueHudPanel, chapterEndController, defeatScreenController);

            AddGuardPanel(safeAreaObject.transform);
            AddAstraPanel(safeAreaObject.transform);
            AddSpecialArrowPanel(safeAreaObject.transform);
            return canvasObject;
        }

        private static void BuildDialogueAndChapterPanels(
            Transform safeArea,
            ChapterDialogueHudPanel dialoguePanelController,
            ChapterEndScreenController chapterEndController,
            PlayerDefeatScreenController defeatScreenController)
        {
            // Notification Toast Banner (Top-Center)
            GameObject toastBanner = CreatePanel("ToastBanner", safeArea,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -44f), new Vector2(580f, 58f),
                Color.white, "UI_Badge_Pill.png");
            toastBanner.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 1f);
            TMP_Text toastText = CreateLabel("ToastText", toastBanner.transform, Vector2.zero, Vector2.one,
                new Vector2(24f, 4f), new Vector2(-24f, -4f), 19, new Color(0.96f, 0.85f, 0.52f, 1f), TextAnchor.MiddleCenter);
            toastText.fontStyle = FontStyles.Bold;
            AyodhyaUiThemeEditor.AddTextShadow(toastText);
            toastBanner.SetActive(false);

            // Narrative Dialogue Panel (Lower-Center)
            GameObject dialoguePanel = CreatePanel("DialoguePanel", safeArea,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(920f, 224f),
                Color.white, "UI_Panel_OrnateFrame.png");
            dialoguePanel.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);
            dialoguePanel.GetComponent<Image>().raycastTarget = true;

            Image dlgCrest = CreateImage("DialogueCrest", dialoguePanel.transform,
                new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, Vector2.zero, Color.white);
            dlgCrest.rectTransform.pivot = new Vector2(0f, 1f);
            dlgCrest.rectTransform.anchoredPosition = new Vector2(26f, -18f);
            dlgCrest.rectTransform.sizeDelta = new Vector2(36f, 36f);
            AyodhyaUiThemeEditor.ApplySlicedSprite(dlgCrest, "UI_Surya_Crest.png", Color.white);
            dlgCrest.preserveAspect = true;

            TMP_Text speakerName = CreateLabel("SpeakerName", dialoguePanel.transform, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(72f, -54f), new Vector2(-32f, -16f), 23, new Color(0.95f, 0.81f, 0.44f, 1f), TextAnchor.MiddleLeft);
            speakerName.fontStyle = FontStyles.Bold;
            AyodhyaUiThemeEditor.AddTextShadow(speakerName);

            CreateImage("DialogueDivider", dialoguePanel.transform,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, -68f), new Vector2(-24f, -52f),
                Color.white, "UI_Divider_Ornament.png");

            TMP_Text dialogueBody = CreateLabel("DialogueBody", dialoguePanel.transform, Vector2.zero, Vector2.one,
                new Vector2(32f, 64f), new Vector2(-32f, -70f), 21, new Color(0.97f, 0.94f, 0.86f, 1f), TextAnchor.UpperLeft);
            dialogueBody.lineSpacing = 4f;
            AyodhyaUiThemeEditor.AddTextShadow(dialogueBody);

            Button nextBtn = CreateHudButton("NextButton", dialoguePanel.transform, "Continue  [E / Click]",
                new Vector2(1f, 0f), new Vector2(-150f, 38f), new Vector2(248f, 44f), Color.white, "UI_Button_RoyalGold.png");
            TMP_Text nextLabel = nextBtn.GetComponentInChildren<TMP_Text>(true);
            nextLabel.gameObject.name = "NextLabel";
            nextLabel.fontSize = 15f;
            nextLabel.fontStyle = FontStyles.Bold;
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
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(820f, 440f),
                Color.white, "UI_Panel_OrnateFrame.png");
            endPanel.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0.5f);
            endPanel.GetComponent<Image>().raycastTarget = true;

            Image endCrest = CreateImage("EndSuryaCrest", endPanel.transform,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, Vector2.zero, Color.white);
            endCrest.rectTransform.pivot = new Vector2(0.5f, 1f);
            endCrest.rectTransform.anchoredPosition = new Vector2(0f, -20f);
            endCrest.rectTransform.sizeDelta = new Vector2(64f, 64f);
            AyodhyaUiThemeEditor.ApplySlicedSprite(endCrest, "UI_Surya_Crest.png", Color.white);
            endCrest.preserveAspect = true;

            TMP_Text endHeading = CreateLabel("BannerHeading", endPanel.transform, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(36f, -100f), new Vector2(-36f, -72f), 14, new Color(0.92f, 0.77f, 0.40f, 1f), TextAnchor.MiddleCenter);
            endHeading.characterSpacing = 4f;
            endHeading.fontStyle = FontStyles.Bold;
            AyodhyaUiThemeEditor.AddTextShadow(endHeading);

            TMP_Text endTitle = CreateLabel("ChapterName", endPanel.transform, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(36f, -150f), new Vector2(-36f, -112f), 27, new Color(0.99f, 0.96f, 0.88f, 1f), TextAnchor.MiddleCenter);
            endTitle.fontStyle = FontStyles.Bold;
            AyodhyaUiThemeEditor.AddTextShadow(endTitle);

            CreateImage("EndDivider", endPanel.transform,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(48f, -180f), new Vector2(-48f, -166f),
                Color.white, "UI_Divider_Ornament.png");

            TMP_Text endBody = CreateLabel("ClosingSummary", endPanel.transform, Vector2.zero, Vector2.one,
                new Vector2(54f, 124f), new Vector2(-54f, -206f), 16, new Color(0.90f, 0.88f, 0.80f, 1f), TextAnchor.MiddleCenter);
            endBody.lineSpacing = 5f;
            endBody.textWrappingMode = TextWrappingModes.Normal;
            endBody.overflowMode = TextOverflowModes.Ellipsis;
            endBody.maxVisibleLines = 3;
            AyodhyaUiThemeEditor.AddTextShadow(endBody);

            Button continueBtn = CreateHudButton("ContinueButton", endPanel.transform, "CONTINUE",
                new Vector2(0.5f, 0f), new Vector2(-150f, 58f), new Vector2(280f, 54f), Color.white, "UI_Button_RoyalGold.png");
            Button menuBtn = CreateHudButton("MenuButton", endPanel.transform, "MAIN MENU",
                new Vector2(0.5f, 0f), new Vector2(155f, 58f), new Vector2(226f, 54f), Color.white, "UI_Button_RoyalSlate.png");
            endPanel.SetActive(false);

            SerializedObject eSo = new SerializedObject(chapterEndController);
            eSo.FindProperty("_chapterCompletePanel").objectReferenceValue = endPanel;
            eSo.FindProperty("_chapterBannerTitle").objectReferenceValue = endHeading;
            eSo.FindProperty("_chapterBannerSubtitle").objectReferenceValue = endTitle;
            eSo.FindProperty("_chapterBannerBody").objectReferenceValue = endBody;
            eSo.FindProperty("_continueNextChapterButton").objectReferenceValue = continueBtn;
            eSo.FindProperty("_mainMenuButton").objectReferenceValue = menuBtn;
            eSo.ApplyModifiedPropertiesWithoutUndo();

            // Player Defeat / Replay Modal Panel
            GameObject defeatPanel = CreatePanel("ChapterDefeatPanel", safeArea,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(780f, 420f),
                Color.white, "UI_Panel_OrnateFrame.png");
            defeatPanel.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0.5f);
            defeatPanel.GetComponent<Image>().raycastTarget = true;

            Image defCrest = CreateImage("DefeatSuryaCrest", defeatPanel.transform,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, Vector2.zero, Color.white);
            defCrest.rectTransform.pivot = new Vector2(0.5f, 1f);
            defCrest.rectTransform.anchoredPosition = new Vector2(0f, -20f);
            defCrest.rectTransform.sizeDelta = new Vector2(60f, 60f);
            AyodhyaUiThemeEditor.ApplySlicedSprite(defCrest, "UI_Surya_Crest.png", new Color(0.95f, 0.55f, 0.45f, 1f));
            defCrest.preserveAspect = true;

            TMP_Text defHeading = CreateLabel("DefeatHeading", defeatPanel.transform, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(36f, -114f), new Vector2(-36f, -84f), 16, new Color(0.94f, 0.48f, 0.36f, 1f), TextAnchor.MiddleCenter);
            defHeading.characterSpacing = 4f;
            defHeading.fontStyle = FontStyles.Bold;
            AyodhyaUiThemeEditor.AddTextShadow(defHeading);

            TMP_Text defTitle = CreateLabel("DefeatTitle", defeatPanel.transform, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(36f, -164f), new Vector2(-36f, -116f), 34, new Color(0.99f, 0.96f, 0.88f, 1f), TextAnchor.MiddleCenter);
            defTitle.fontStyle = FontStyles.Bold;
            AyodhyaUiThemeEditor.AddTextShadow(defTitle);

            CreateImage("DefeatDivider", defeatPanel.transform,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(48f, -182f), new Vector2(-48f, -166f),
                Color.white, "UI_Divider_Ornament.png");

            TMP_Text defBody = CreateLabel("DefeatBody", defeatPanel.transform, Vector2.zero, Vector2.one,
                new Vector2(54f, 112f), new Vector2(-54f, -192f), 19, new Color(0.90f, 0.88f, 0.80f, 1f), TextAnchor.MiddleCenter);
            defBody.lineSpacing = 5f;
            AyodhyaUiThemeEditor.AddTextShadow(defBody);

            Button replayBtn = CreateHudButton("ReplayButton", defeatPanel.transform, "REPLAY CHAPTER",
                new Vector2(0.5f, 0f), new Vector2(-145f, 58f), new Vector2(260f, 54f), Color.white, "UI_Button_RoyalGold.png");
            Button defMenuBtn = CreateHudButton("DefeatMenuButton", defeatPanel.transform, "MAIN MENU",
                new Vector2(0.5f, 0f), new Vector2(145f, 58f), new Vector2(226f, 54f), Color.white, "UI_Button_RoyalSlate.png");
            defeatPanel.SetActive(false);

            SerializedObject defSo = new SerializedObject(defeatScreenController);
            defSo.FindProperty("_defeatPanel").objectReferenceValue = defeatPanel;
            defSo.FindProperty("_headingText").objectReferenceValue = defHeading;
            defSo.FindProperty("_titleText").objectReferenceValue = defTitle;
            defSo.FindProperty("_bodyText").objectReferenceValue = defBody;
            defSo.FindProperty("_replayButton").objectReferenceValue = replayBtn;
            defSo.FindProperty("_mainMenuButton").objectReferenceValue = defMenuBtn;
            defSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Button CreateHudButton(
            string name,
            Transform parent,
            string label,
            Vector2 anchor,
            Vector2 pos,
            Vector2 size,
            Color bgColor,
            string spriteName = null)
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
            if (!string.IsNullOrEmpty(spriteName))
            {
                AyodhyaUiThemeEditor.ApplySlicedSprite(img, spriteName, bgColor);
            }
            Button btn = btnObj.AddComponent<Button>();
            btn.targetGraphic = img;
            TMP_Text txt = CreateLabel("Label", btnObj.transform, Vector2.zero, Vector2.one,
                new Vector2(8f, 4f), new Vector2(-8f, -4f), 17, new Color(0.99f, 0.96f, 0.88f, 1f), TextAnchor.MiddleCenter);
            txt.fontStyle = FontStyles.Bold;
            txt.text = label;
            AyodhyaUiThemeEditor.AddTextShadow(txt);
            return btn;
        }

        private static GameObject CreatePanel(string objectName, Transform parent, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 anchoredPosition, Vector2 size, Color color, string spriteName = null)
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
            if (!string.IsNullOrEmpty(spriteName))
            {
                AyodhyaUiThemeEditor.ApplySlicedSprite(image, spriteName, color);
            }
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
            Vector2 offsetMin, Vector2 offsetMax, Color color, string spriteName = null)
        {
            GameObject imageObject = CreateUiObject(objectName, parent);
            RectTransform rectTransform = imageObject.GetComponent<RectTransform>();
            rectTransform.anchorMin = anchorMin;
            rectTransform.anchorMax = anchorMax;
            rectTransform.offsetMin = offsetMin;
            rectTransform.offsetMax = offsetMax;
            Image image = imageObject.AddComponent<Image>();
            image.color = color;
            if (!string.IsNullOrEmpty(spriteName))
            {
                AyodhyaUiThemeEditor.ApplySlicedSprite(image, spriteName, color);
            }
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
