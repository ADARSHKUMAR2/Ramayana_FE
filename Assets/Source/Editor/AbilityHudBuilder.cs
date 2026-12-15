using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Source.UI;

namespace Source.Editor
{
    public static class AbilityHudBuilder
    {
        private const string Art = "Assets/Art/UI/Abilities/";
        private const string SlotPath = "Assets/Prefabs/UI/AbilitySlotUI.prefab";
        private const string HudPath = "Assets/Prefabs/UI/Ayodhya_GameHUD.prefab";

        private static Sprite SpriteFor(string name)
        {
            string path = Art + name + ".png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single ||
                importer.mipmapEnabled || importer.textureCompression != TextureImporterCompression.Uncompressed)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static RectTransform Rect(string name, Transform parent, float x, float y, float w, float h)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.sizeDelta = new Vector2(w,h);
            rect.anchoredPosition = new Vector2(x,y);
            return rect;
        }

        private static Image ImageAt(Transform parent, string name, string art, float size, Color color)
        {
            var image = Rect(name,parent,0,0,size,size).gameObject.AddComponent<Image>();
            image.sprite = SpriteFor(art);
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static TMP_Text Label(Transform parent, string name, float y, float w, float h, float size, string value)
        {
            var text = Rect(name,parent,0,y,w,h).gameObject.AddComponent<TextMeshProUGUI>();
            text.font = TMP_Settings.defaultFontAsset;
            text.fontStyle = FontStyles.Bold;
            text.alignment = TextAlignmentOptions.Center;
            text.fontSize = size;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            text.text = value;
            return text;
        }

        private static GameObject CreateSlot()
        {
            var root = Rect("AbilitySlotUI",null,0,0,172,184);
            try
            {
                var slot = root.gameObject.AddComponent<AbilitySlotUI>();
                var so = new SerializedObject(slot);
                void Bind(string name, Object target) => so.FindProperty(name).objectReferenceValue = target;
                var audio = root.gameObject.AddComponent<AudioSource>();
                audio.playOnAwake = false;
                audio.spatialBlend = 0;
                Bind("_audio",audio);
                Bind("_chime",AssetDatabase.LoadAssetAtPath<AudioClip>(Art+"Ready.wav"));
                var disc = Rect("Medallion",root,0,27,116,116);
                Bind("_medallion",disc);
                Bind("_glow",ImageAt(disc,"Glow","Halo",156,Color.white));
                ImageAt(disc,"Obsidian","Disc",112,new Color(.03f,.046f,.075f,.97f));
                ImageAt(disc,"Track","Ring",101,new Color(.29f,.27f,.26f));
                var progress = ImageAt(disc,"Recovery","Ring",101,Color.white);
                progress.type = Image.Type.Filled;
                progress.fillMethod = Image.FillMethod.Radial360;
                progress.fillOrigin = (int)Image.Origin360.Top;
                progress.fillClockwise = true;
                Bind("_progress",progress);
                Bind("_ornament",ImageAt(disc,"Filigree","Filigree",122,Color.white));
                Bind("_icon",ImageAt(disc,"Icon","Guard",72,Color.white));
                Bind("_flash",ImageAt(disc,"Flash","Disc",99,Color.clear));
                Bind("_countdown",Label(disc,"Countdown",0,114,54,36,""));
                var key = Rect("Keycap",disc,42,-39,34,34);
                ImageAt(key,"Enamel","Key",34,new Color(.04f,.05f,.08f));
                Bind("_keyBorder",ImageAt(key,"Trim","KeyLine",34,Color.white));
                Label(key,"Binding",0,32,32,20,"G");
                var title=Label(root,"Name",-45,171,26,18,"GUARD");
                title.characterSpacing=3;
                title.color=new Color(1,.94f,.8f);
                var status=Label(root,"Status",-69,166,24,16,"READY");
                status.characterSpacing=7;
                Bind("_status",status);
                so.ApplyModifiedPropertiesWithoutUndo();
                Configure(root, "Guard", "GUARD", "G", "ON", new Color32(244,195,97,255));
                return PrefabUtility.SaveAsPrefabAsset(root.gameObject, SlotPath);
            }
            finally { Object.DestroyImmediate(root.gameObject); }
        }

        private static void Configure(Transform root, string glyph, string name, string key, string active, Color color)
        {
            var so=new SerializedObject(root.GetComponent<AbilitySlotUI>());
            so.FindProperty("_accent").colorValue=color;
            so.FindProperty("_activeLabel").stringValue=active;
            so.ApplyModifiedPropertiesWithoutUndo();
            root.Find("Medallion/Icon").GetComponent<Image>().sprite=SpriteFor(glyph);
            foreach (string path in new[]{"Medallion/Icon","Medallion/Filigree","Medallion/Recovery","Medallion/Keycap/Trim","Status"})
                root.Find(path).GetComponent<Graphic>().color=color;
            color.a=.3f;
            root.Find("Medallion/Glow").GetComponent<Image>().color=color;
            root.Find("Name").GetComponent<TMP_Text>().text=name;
            root.Find("Medallion/Keycap/Binding").GetComponent<TMP_Text>().text=key;
        }

        public static void Install(GameObject hud)
        {
            var safe = hud.transform.Find("SafeArea");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SlotPath);
            if (!prefab) prefab = CreateSlot();
            foreach (string old in new[]{"Guard Status","Astra Strike Status","Special Arrow Status","Combat Abilities"})
            {
                var item = safe.Find(old);
                if (item) Object.DestroyImmediate(item.gameObject);
            }
            var badge = (RectTransform)safe.Find("ObjectiveBadge");
            badge.anchoredPosition = new Vector2(-36, badge.anchoredPosition.y);
            var row=Rect("Combat Abilities",safe,0,0,528,192);
            row.anchorMin=row.anchorMax=row.pivot=Vector2.one;
            row.anchoredPosition=new Vector2(-24,-105);
            row.SetSiblingIndex(badge.GetSiblingIndex()+1);
            var panel=row.gameObject.AddComponent<Image>();
            panel.sprite=SpriteFor("Panel");
            panel.raycastTarget=false;
            row.gameObject.AddComponent<AbilityRowLayout>();
            var controller=new SerializedObject(hud.GetComponent<GameHudController>());
            void Add(string id, int column, string glyph, string label, string key, string active, Color32 color)
            {
                var instance=(GameObject)PrefabUtility.InstantiatePrefab(prefab,row);
                instance.name=label;
                ((RectTransform)instance.transform).anchoredPosition=new Vector2(column*172,0);
                Configure(instance.transform,glyph,label,key,active,color);
                foreach(var component in instance.GetComponentsInChildren<Component>(true))
                    PrefabUtility.RecordPrefabInstancePropertyModifications(component);
                PrefabUtility.RecordPrefabInstancePropertyModifications(instance);
                controller.FindProperty(id).objectReferenceValue=instance.GetComponent<AbilitySlotUI>();
            }
            Add("_guard",-1,"Guard","GUARD","G","ON",new Color32(244,195,97,255));
            Add("_astra",0,"Astra","ASTRA STRIKE","F","CASTING",new Color32(100,226,255,255));
            Add("_surya",1,"Surya","SURYA ARROW","R","DRAWING",new Color32(255,151,66,255));
            controller.ApplyModifiedPropertiesWithoutUndo();
        }

        [MenuItem("Project Ayodhya/Install Combat Ability HUD")]
        public static void Upgrade()
        {
            var hud=PrefabUtility.LoadPrefabContents(HudPath);
            try
            {
                Install(hud);
                PrefabUtility.SaveAsPrefabAsset(hud,HudPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(hud); }
        }
    }
}
