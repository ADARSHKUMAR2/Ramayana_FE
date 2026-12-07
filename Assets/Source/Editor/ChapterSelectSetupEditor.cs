using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Source.Quests;
using Source.UI;

namespace Source.Editor
{
    public static class ChapterSelectSetupEditor
    {
        private const string ChapterSelectPrefabPath = "Assets/Prefabs/UI/Ayodhya_ChapterSelect.prefab";

        [MenuItem("Project Ayodhya/Create Chapter Select UI Prefab")]
        public static void CreateChapterSelectPrefab()
        {
            EnsureUiFolder();
            GameObject chapterSelectCanvas = BuildChapterSelectCanvas();
            PrefabUtility.SaveAsPrefabAsset(chapterSelectCanvas, ChapterSelectPrefabPath);
            Object.DestroyImmediate(chapterSelectCanvas);
            AssetDatabase.SaveAssets();

            GameObject prefabAsset = AssetDatabase.LoadAssetAtPath<GameObject>(ChapterSelectPrefabPath);
            Selection.activeObject = prefabAsset;
            EditorGUIUtility.PingObject(prefabAsset);
            Debug.Log("Created Chapter Select prefab at " + ChapterSelectPrefabPath);
        }

        private static GameObject BuildChapterSelectCanvas()
        {
            GameObject canvasObject = new GameObject("Ayodhya_ChapterSelect", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 30;

            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            GameObject background = CreatePanel("Backdrop", canvasObject.transform, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, new Color(0.025f, 0.055f, 0.05f, 1f));
            background.GetComponent<RectTransform>().offsetMin = Vector2.zero;
            background.GetComponent<RectTransform>().offsetMax = Vector2.zero;

            GameObject safeArea = CreateRectObject("SafeArea", canvasObject.transform);
            RectTransform safeAreaRect = safeArea.GetComponent<RectTransform>();
            safeAreaRect.anchorMin = Vector2.zero;
            safeAreaRect.anchorMax = Vector2.one;
            safeAreaRect.offsetMin = new Vector2(36f, 28f);
            safeAreaRect.offsetMax = new Vector2(-36f, -28f);
            safeArea.AddComponent<SafeAreaFitter>();

            CreateAccent("TopRule", safeArea.transform, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(0f, -82f), new Vector2(0f, 3f), new Color(0.76f, 0.58f, 0.25f, 1f));

            TMP_Text campaignTitle = CreateText("CampaignTitle", safeArea.transform,
                new Vector2(0f, 1f), new Vector2(0.72f, 1f), new Vector2(0f, -16f), new Vector2(0f, -72f),
                34f, new Color(0.91f, 0.78f, 0.49f, 1f), TextAlignmentOptions.MidlineLeft);
            campaignTitle.text = "PROJECT AYODHYA";

            TMP_Text sectionLabel = CreateText("SectionLabel", safeArea.transform,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-360f, -18f), new Vector2(0f, -68f),
                18f, new Color(0.76f, 0.78f, 0.70f, 1f), TextAlignmentOptions.MidlineRight);
            sectionLabel.text = "CHAPTER SELECT";

            GameObject listPanel = CreatePanel("ChapterListPanel", safeArea.transform,
                new Vector2(0f, 0f), new Vector2(0.40f, 1f), new Vector2(0f, 18f), new Vector2(-24f, -120f),
                new Color(0.055f, 0.095f, 0.078f, 0.96f));
            RectTransform listPanelRect = listPanel.GetComponent<RectTransform>();
            listPanelRect.offsetMin = new Vector2(0f, 18f);
            listPanelRect.offsetMax = new Vector2(-24f, -120f);

            TMP_Text listHeading = CreateText("ChapterListHeading", listPanel.transform,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, -18f), new Vector2(-24f, -68f),
                17f, new Color(0.77f, 0.63f, 0.35f, 1f), TextAlignmentOptions.MidlineLeft);
            listHeading.text = "THE JOURNEY";

            ScrollRect scrollRect = listPanel.AddComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Clamped;

            GameObject viewport = CreateRectObject("Viewport", listPanel.transform);
            RectTransform viewportRect = viewport.GetComponent<RectTransform>();
            viewportRect.anchorMin = Vector2.zero;
            viewportRect.anchorMax = Vector2.one;
            viewportRect.offsetMin = new Vector2(18f, 18f);
            viewportRect.offsetMax = new Vector2(-18f, -82f);
            Image viewportImage = viewport.AddComponent<Image>();
            viewportImage.color = Color.white;
            viewportImage.alphaHitTestMinimumThreshold = 1f;
            viewport.AddComponent<Mask>().showMaskGraphic = false;

            GameObject content = CreateRectObject("ChapterListContent", viewport.transform);
            RectTransform contentRect = content.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.sizeDelta = Vector2.zero;
            VerticalLayoutGroup layoutGroup = content.AddComponent<VerticalLayoutGroup>();
            layoutGroup.spacing = 10f;
            layoutGroup.padding = new RectOffset(0, 0, 0, 0);
            layoutGroup.childControlWidth = true;
            layoutGroup.childControlHeight = true;
            layoutGroup.childForceExpandWidth = true;
            layoutGroup.childForceExpandHeight = false;
            ContentSizeFitter contentSizeFitter = content.AddComponent<ContentSizeFitter>();
            contentSizeFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            GameObject chapterButton = CreateChapterButtonTemplate(content.transform);
            chapterButton.SetActive(false);
            scrollRect.viewport = viewportRect;
            scrollRect.content = contentRect;

            GameObject detailsPanel = CreatePanel("ChapterDetailsPanel", safeArea.transform,
                new Vector2(0.40f, 0f), Vector2.one, new Vector2(24f, 18f), new Vector2(-24f, -120f),
                new Color(0.075f, 0.105f, 0.087f, 0.94f));
            RectTransform detailsRect = detailsPanel.GetComponent<RectTransform>();
            detailsRect.offsetMin = new Vector2(24f, 18f);
            detailsRect.offsetMax = new Vector2(-24f, -120f);

            TMP_Text chapterNumber = CreateText("ChapterNumber", detailsPanel.transform,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(42f, -40f), new Vector2(-42f, -90f),
                16f, new Color(0.77f, 0.63f, 0.35f, 1f), TextAlignmentOptions.MidlineLeft);
            chapterNumber.text = "CHAPTER 01";

            TMP_Text chapterTitle = CreateText("ChapterTitle", detailsPanel.transform,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(42f, -104f), new Vector2(-42f, -190f),
                38f, new Color(0.95f, 0.91f, 0.80f, 1f), TextAlignmentOptions.TopLeft);
            chapterTitle.text = "Select a chapter";

            TMP_Text chapterStatus = CreateText("ChapterStatus", detailsPanel.transform,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(42f, -205f), new Vector2(-42f, -250f),
                15f, new Color(0.77f, 0.63f, 0.35f, 1f), TextAlignmentOptions.MidlineLeft);
            chapterStatus.text = "";

            CreateAccent("DetailsDivider", detailsPanel.transform, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(42f, -270f), new Vector2(-84f, 2f), new Color(0.76f, 0.58f, 0.25f, 0.75f));

            TMP_Text synopsis = CreateText("ChapterSynopsis", detailsPanel.transform,
                Vector2.zero, Vector2.one, new Vector2(42f, 110f), new Vector2(-42f, -292f),
                18f, new Color(0.85f, 0.86f, 0.80f, 1f), TextAlignmentOptions.TopLeft);
            synopsis.text = "Choose a chapter to view its story summary.";
            synopsis.textWrappingMode = TextWrappingModes.Normal;
            synopsis.lineSpacing = 6f;

            Button backButton = CreateButton("BackButton", safeArea.transform, "BACK TO MENU",
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(42f, 24f), new Vector2(260f, 58f),
                new Color(0.12f, 0.16f, 0.13f, 1f));
            Button continueButton = CreateButton("ContinueButton", safeArea.transform, "CONTINUE JOURNEY",
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-42f, 24f), new Vector2(340f, 64f),
                new Color(0.47f, 0.32f, 0.14f, 1f));

            ChapterSelectController controller = canvasObject.AddComponent<ChapterSelectController>();
            SerializedObject serializedController = new SerializedObject(controller);
            serializedController.FindProperty("_chapterListRoot").objectReferenceValue = content.transform;
            serializedController.FindProperty("_chapterButtonTemplate").objectReferenceValue = chapterButton.GetComponent<Button>();
            serializedController.FindProperty("_campaignTitleText").objectReferenceValue = campaignTitle;
            serializedController.FindProperty("_chapterNumberText").objectReferenceValue = chapterNumber;
            serializedController.FindProperty("_chapterTitleText").objectReferenceValue = chapterTitle;
            serializedController.FindProperty("_chapterSynopsisText").objectReferenceValue = synopsis;
            serializedController.FindProperty("_chapterStatusText").objectReferenceValue = chapterStatus;
            serializedController.FindProperty("_continueButton").objectReferenceValue = continueButton;
            serializedController.FindProperty("_backButton").objectReferenceValue = backButton;
            serializedController.ApplyModifiedPropertiesWithoutUndo();

            return canvasObject;
        }

        private static GameObject CreateChapterButtonTemplate(Transform parent)
        {
            GameObject buttonObject = new GameObject("ChapterButtonTemplate", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            buttonObject.transform.SetParent(parent, false);
            LayoutElement layoutElement = buttonObject.GetComponent<LayoutElement>();
            layoutElement.preferredHeight = 82f;
            Image image = buttonObject.GetComponent<Image>();
            image.color = new Color(0.10f, 0.15f, 0.12f, 1f);
            Button button = buttonObject.GetComponent<Button>();
            button.targetGraphic = image;

            GameObject labelObject = CreateRectObject("Label", buttonObject.transform);
            RectTransform labelRect = labelObject.GetComponent<RectTransform>();
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = new Vector2(18f, 0f);
            labelRect.offsetMax = new Vector2(-18f, 0f);
            TMP_Text label = labelObject.AddComponent<TextMeshProUGUI>();
            if (TMP_Settings.defaultFontAsset != null) label.font = TMP_Settings.defaultFontAsset;
            label.fontSize = 18f;
            label.color = Color.white;
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.raycastTarget = false;
            return buttonObject;
        }

        private static Button CreateButton(string name, Transform parent, string label, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 position, Vector2 size, Color color)
        {
            GameObject buttonObject = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(parent, false);
            RectTransform rect = buttonObject.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = anchorMin;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;

            Image image = buttonObject.GetComponent<Image>();
            image.color = color;
            Button button = buttonObject.GetComponent<Button>();
            button.targetGraphic = image;

            GameObject textObject = CreateRectObject("Label", buttonObject.transform);
            RectTransform textRect = textObject.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;
            TMP_Text text = textObject.AddComponent<TextMeshProUGUI>();
            if (TMP_Settings.defaultFontAsset != null) text.font = TMP_Settings.defaultFontAsset;
            text.text = label;
            text.fontSize = 17f;
            text.color = Color.white;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            return button;
        }

        private static TMP_Text CreateText(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 offsetMin, Vector2 offsetMax, float fontSize, Color color, TextAlignmentOptions alignment)
        {
            GameObject textObject = CreateRectObject(name, parent);
            RectTransform rect = textObject.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;

            TMP_Text text = textObject.AddComponent<TextMeshProUGUI>();
            if (TMP_Settings.defaultFontAsset != null) text.font = TMP_Settings.defaultFontAsset;
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = alignment;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.raycastTarget = false;
            return text;
        }

        private static GameObject CreatePanel(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 position, Vector2 size, Color color)
        {
            GameObject panel = CreateRectObject(name, parent);
            RectTransform rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = new Vector2(anchorMin.x, anchorMin.y);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            Image image = panel.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return panel;
        }

        private static void CreateAccent(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 position, Vector2 size, Color color)
        {
            GameObject accent = CreateRectObject(name, parent);
            RectTransform rect = accent.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = new Vector2(anchorMin.x, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            Image image = accent.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
        }

        private static GameObject CreateRectObject(string name, Transform parent)
        {
            GameObject child = new GameObject(name, typeof(RectTransform));
            child.transform.SetParent(parent, false);
            return child;
        }

        private static void EnsureUiFolder()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Prefabs")) AssetDatabase.CreateFolder("Assets", "Prefabs");
            if (!AssetDatabase.IsValidFolder("Assets/Prefabs/UI")) AssetDatabase.CreateFolder("Assets/Prefabs", "UI");
        }
    }
}