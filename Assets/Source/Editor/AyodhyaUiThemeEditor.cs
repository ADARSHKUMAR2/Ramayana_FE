using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Source.Editor
{
    public static class AyodhyaUiThemeEditor
    {
        public const string SpriteFolder = "Assets/Art/UI/Sprites";
        private const string ChapterSelectPrefabPath = "Assets/Prefabs/UI/Ayodhya_ChapterSelect.prefab";

        private struct SpriteImportSpec
        {
            public string FileName;
            public Vector4 Border;
            public float PixelsPerUnit;
        }

        private static readonly SpriteImportSpec[] Specs =
        {
            new SpriteImportSpec { FileName = "UI_Panel_OrnateFrame.png", Border = new Vector4(48, 48, 48, 48), PixelsPerUnit = 100f },
            new SpriteImportSpec { FileName = "UI_Card_ChapterRow.png", Border = new Vector4(36, 28, 36, 28), PixelsPerUnit = 100f },
            new SpriteImportSpec { FileName = "UI_Button_RoyalGold.png", Border = new Vector4(36, 28, 36, 28), PixelsPerUnit = 100f },
            new SpriteImportSpec { FileName = "UI_Button_RoyalSlate.png", Border = new Vector4(36, 28, 36, 28), PixelsPerUnit = 100f },
            new SpriteImportSpec { FileName = "UI_Badge_Pill.png", Border = new Vector4(34, 24, 34, 24), PixelsPerUnit = 100f },
            new SpriteImportSpec { FileName = "UI_Hud_VitBarFrame.png", Border = new Vector4(36, 24, 36, 24), PixelsPerUnit = 100f },
            new SpriteImportSpec { FileName = "UI_Hud_VitBarFill.png", Border = new Vector4(12, 8, 12, 8), PixelsPerUnit = 100f },
            new SpriteImportSpec { FileName = "UI_KeyCap_Gold.png", Border = new Vector4(22, 22, 22, 22), PixelsPerUnit = 100f },
            new SpriteImportSpec { FileName = "UI_Surya_Crest.png", Border = Vector4.zero, PixelsPerUnit = 100f },
            new SpriteImportSpec { FileName = "UI_Divider_Ornament.png", Border = new Vector4(48, 0, 48, 0), PixelsPerUnit = 100f },
            new SpriteImportSpec { FileName = "UI_Bow_Reticle.png", Border = Vector4.zero, PixelsPerUnit = 100f },
        };

        [MenuItem("Project Ayodhya/Apply Royal Ayodhya UI Theme (All Screens)")]
        public static void ApplyRoyalThemeAllScreens()
        {
            ConfigureUiSpriteImporters();
            GameHudSetupEditor.CreateHudPrefab();
            UpgradeChapterSelectPrefabPreservingLock();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Project Ayodhya] Applied Royal Ayodhya UI theme across Chapter Select and Game HUD prefabs.");
        }

        [MenuItem("Project Ayodhya/Configure UI Sprite 9-Slice Borders")]
        public static void ConfigureUiSpriteImporters()
        {
            AssetDatabase.Refresh();
            for (int i = 0; i < Specs.Length; i++)
            {
                SpriteImportSpec spec = Specs[i];
                string path = SpriteFolder + "/" + spec.FileName;
                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;

                bool dirty = false;
                if (importer.textureType != TextureImporterType.Sprite)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    dirty = true;
                }
                if (importer.spriteImportMode != SpriteImportMode.Single)
                {
                    importer.spriteImportMode = SpriteImportMode.Single;
                    dirty = true;
                }
                if (importer.spriteBorder != spec.Border)
                {
                    importer.spriteBorder = spec.Border;
                    dirty = true;
                }
                if (importer.mipmapEnabled)
                {
                    importer.mipmapEnabled = false;
                    dirty = true;
                }
                if (!importer.alphaIsTransparency)
                {
                    importer.alphaIsTransparency = true;
                    dirty = true;
                }
                if (importer.filterMode != FilterMode.Bilinear)
                {
                    importer.filterMode = FilterMode.Bilinear;
                    dirty = true;
                }
                if (Mathf.Abs(importer.spritePixelsPerUnit - spec.PixelsPerUnit) > 0.1f)
                {
                    importer.spritePixelsPerUnit = spec.PixelsPerUnit;
                    dirty = true;
                }

                if (dirty)
                {
                    importer.SaveAndReimport();
                }
            }
        }

        public static Sprite LoadSprite(string fileName)
        {
            string path = SpriteFolder + "/" + fileName;
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null)
            {
                ConfigureUiSpriteImporters();
                sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            }
            return sprite;
        }

        public static void ApplySlicedSprite(Image image, string spriteFileName, Color? tint = null)
        {
            if (image == null) return;
            Sprite sprite = LoadSprite(spriteFileName);
            if (sprite != null)
            {
                image.sprite = sprite;
                image.type = sprite.border.sqrMagnitude > 0.1f ? Image.Type.Sliced : Image.Type.Simple;
                image.pixelsPerUnitMultiplier = 1f;
            }
            if (tint.HasValue)
            {
                image.color = tint.Value;
            }
        }

        public static void AddTextShadow(TMP_Text text)
        {
            if (text == null) return;
            Shadow shadow = text.GetComponent<Shadow>();
            if (shadow == null) shadow = text.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.72f);
            shadow.effectDistance = new Vector2(1.5f, -1.5f);
        }

        public static void UpgradeChapterSelectPrefabPreservingLock()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(ChapterSelectPrefabPath);
            if (root == null)
            {
                Debug.LogError("[Project Ayodhya] Missing Chapter Select prefab at " + ChapterSelectPrefabPath);
                return;
            }

            try
            {
                Image backdrop = root.transform.Find("Backdrop")?.GetComponent<Image>();
                if (backdrop != null) backdrop.color = new Color(0.025f, 0.048f, 0.052f, 1f);

                Transform safeArea = root.transform.Find("SafeArea");
                if (safeArea != null)
                {
                    // Header framing + Surya Crest + non-clipped SectionLabel
                    TMP_Text title = safeArea.Find("CampaignTitle")?.GetComponent<TMP_Text>();
                    if (title != null)
                    {
                        RectTransform rt = title.rectTransform;
                        rt.offsetMin = new Vector2(88f, -72f);
                        rt.offsetMax = new Vector2(0f, -14f);
                        title.fontSize = 36f;
                        title.color = new Color(0.95f, 0.80f, 0.42f, 1f);
                        title.fontStyle = FontStyles.Bold;
                        AddTextShadow(title);
                    }

                    EnsureChildCrest(safeArea, "HeaderSuryaCrest", new Vector2(0f, 1f), new Vector2(0f, 1f),
                        new Vector2(12f, -15f), new Vector2(58f, 58f));

                    TMP_Text subtitle = (safeArea.Find("SectionLabel") ?? safeArea.Find("ScreenSubtitle"))?.GetComponent<TMP_Text>();
                    if (subtitle != null)
                    {
                        RectTransform rt = subtitle.rectTransform;
                        rt.anchorMin = new Vector2(1f, 1f);
                        rt.anchorMax = new Vector2(1f, 1f);
                        rt.pivot = new Vector2(1f, 1f);
                        rt.offsetMin = new Vector2(-380f, -68f);
                        rt.offsetMax = new Vector2(-12f, -18f);
                        subtitle.fontSize = 16f;
                        subtitle.characterSpacing = 3.5f;
                        subtitle.color = new Color(0.88f, 0.78f, 0.54f, 1f);
                        subtitle.alignment = TextAlignmentOptions.MidlineRight;
                        AddTextShadow(subtitle);
                    }

                    Image headerDiv = (safeArea.Find("TopRule") ?? safeArea.Find("HeaderDivider"))?.GetComponent<Image>();
                    if (headerDiv != null)
                    {
                        RectTransform rt = headerDiv.rectTransform;
                        rt.anchoredPosition = new Vector2(0f, -86f);
                        rt.sizeDelta = new Vector2(0f, 18f);
                        ApplySlicedSprite(headerDiv, "UI_Divider_Ornament.png", Color.white);
                    }

                    // Ornate frame panels
                    Image listPanel = safeArea.Find("ChapterListPanel")?.GetComponent<Image>();
                    ApplySlicedSprite(listPanel, "UI_Panel_OrnateFrame.png", new Color(0.95f, 0.98f, 0.96f, 0.98f));

                    TMP_Text listHeading = (safeArea.Find("ChapterListPanel/ChapterListHeading") ?? safeArea.Find("ChapterListPanel/ListHeading"))?.GetComponent<TMP_Text>();
                    if (listHeading != null)
                    {
                        listHeading.fontSize = 15f;
                        listHeading.characterSpacing = 4f;
                        listHeading.color = new Color(0.90f, 0.76f, 0.40f, 1f);
                        listHeading.fontStyle = FontStyles.Bold;
                        AddTextShadow(listHeading);
                    }

                    Image detailsPanel = safeArea.Find("ChapterDetailsPanel")?.GetComponent<Image>();
                    ApplySlicedSprite(detailsPanel, "UI_Panel_OrnateFrame.png", new Color(0.95f, 0.98f, 0.96f, 0.98f));

                    // Chapter Button Template (preserving LockImg child completely!)
                    Transform btnTpl = safeArea.Find("ChapterListPanel/Viewport/ChapterListContent/ChapterButtonTemplate")
                        ?? safeArea.Find("ChapterListPanel/ChapterListScroll/Viewport/ChapterListContent/ChapterButtonTemplate");
                    if (btnTpl != null)
                    {
                        LayoutElement le = btnTpl.GetComponent<LayoutElement>();
                        if (le != null) le.preferredHeight = 78f;

                        Image btnBg = btnTpl.GetComponent<Image>();
                        ApplySlicedSprite(btnBg, "UI_Card_ChapterRow.png", Color.white);

                        TMP_Text btnLbl = btnTpl.Find("Label")?.GetComponent<TMP_Text>();
                        if (btnLbl != null)
                        {
                            RectTransform lblRt = btnLbl.rectTransform;
                            lblRt.offsetMin = new Vector2(28f, 8f);
                            lblRt.offsetMax = new Vector2(-68f, -8f);
                            btnLbl.fontSize = 19f;
                            AddTextShadow(btnLbl);
                        }
                    }

                    // Details Panel Typography + Divider
                    TMP_Text chNum = safeArea.Find("ChapterDetailsPanel/ChapterNumber")?.GetComponent<TMP_Text>();
                    if (chNum != null)
                    {
                        chNum.fontSize = 15f;
                        chNum.characterSpacing = 4f;
                        chNum.color = new Color(0.88f, 0.74f, 0.40f, 1f);
                        chNum.fontStyle = FontStyles.Bold;
                        AddTextShadow(chNum);
                    }

                    TMP_Text chTitle = safeArea.Find("ChapterDetailsPanel/ChapterTitle")?.GetComponent<TMP_Text>();
                    if (chTitle != null)
                    {
                        chTitle.fontSize = 40f;
                        chTitle.color = new Color(0.98f, 0.94f, 0.82f, 1f);
                        chTitle.fontStyle = FontStyles.Bold;
                        AddTextShadow(chTitle);
                    }

                    TMP_Text chStatus = safeArea.Find("ChapterDetailsPanel/ChapterStatus")?.GetComponent<TMP_Text>();
                    if (chStatus != null)
                    {
                        chStatus.fontSize = 14f;
                        chStatus.characterSpacing = 3.5f;
                        chStatus.color = new Color(0.85f, 0.72f, 0.40f, 1f);
                        AddTextShadow(chStatus);
                    }

                    Image detailsDiv = safeArea.Find("ChapterDetailsPanel/DetailsDivider")?.GetComponent<Image>();
                    if (detailsDiv != null)
                    {
                        RectTransform rt = detailsDiv.rectTransform;
                        rt.anchoredPosition = new Vector2(42f, -262f);
                        rt.sizeDelta = new Vector2(-84f, 18f);
                        ApplySlicedSprite(detailsDiv, "UI_Divider_Ornament.png", Color.white);
                    }

                    TMP_Text synopsis = safeArea.Find("ChapterDetailsPanel/ChapterSynopsis")?.GetComponent<TMP_Text>();
                    if (synopsis != null)
                    {
                        RectTransform rt = synopsis.rectTransform;
                        rt.anchorMin = Vector2.zero;
                        rt.anchorMax = Vector2.one;
                        rt.offsetMin = new Vector2(44f, 114f);
                        rt.offsetMax = new Vector2(-44f, -296f);
                        synopsis.fontSize = 18.5f;
                        synopsis.lineSpacing = 8f;
                        synopsis.color = new Color(0.90f, 0.88f, 0.80f, 1f);
                        AddTextShadow(synopsis);
                    }

                    // Bottom Action Buttons
                    Image backImg = safeArea.Find("BackButton")?.GetComponent<Image>();
                    ApplySlicedSprite(backImg, "UI_Button_RoyalSlate.png", Color.white);
                    TMP_Text backLbl = safeArea.Find("BackButton/Label")?.GetComponent<TMP_Text>();
                    if (backLbl != null)
                    {
                        backLbl.fontSize = 16f;
                        backLbl.characterSpacing = 2.5f;
                        backLbl.color = new Color(0.94f, 0.89f, 0.76f, 1f);
                        backLbl.fontStyle = FontStyles.Bold;
                        AddTextShadow(backLbl);
                    }

                    Image contImg = safeArea.Find("ContinueButton")?.GetComponent<Image>();
                    ApplySlicedSprite(contImg, "UI_Button_RoyalGold.png", Color.white);
                    TMP_Text contLbl = safeArea.Find("ContinueButton/Label")?.GetComponent<TMP_Text>();
                    if (contLbl != null)
                    {
                        contLbl.fontSize = 17f;
                        contLbl.characterSpacing = 2.5f;
                        contLbl.color = new Color(1.0f, 0.98f, 0.90f, 1f);
                        contLbl.fontStyle = FontStyles.Bold;
                        AddTextShadow(contLbl);
                    }
                }

                PrefabUtility.SaveAsPrefabAsset(root, ChapterSelectPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void EnsureChildCrest(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size)
        {
            Transform existing = parent.Find(name);
            GameObject go = existing != null ? existing.gameObject : new GameObject(name, typeof(RectTransform), typeof(Image));
            if (existing == null) go.transform.SetParent(parent, false);

            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = new Vector2(anchorMin.x, anchorMax.y);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            Image img = go.GetComponent<Image>();
            ApplySlicedSprite(img, "UI_Surya_Crest.png", Color.white);
            img.preserveAspect = true;
            img.raycastTarget = false;
        }
    }
}
