using Source.Quests;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace Source.UI
{
    // Illustrated story geography. Points are normalized against JourneyAtlas.png, from the top left.
    public sealed class JourneyAtlas : MonoBehaviour
    {
        static readonly Vector2[] Points = {
            new(.15f,.205f),new(.49f,.233f),new(.81f,.19f),new(.306f,.319f),
            new(.459f,.403f),new(.655f,.432f),new(.365f,.083f),new(.214f,.565f),
            new(.394f,.72f),new(.715f,.746f),new(.532f,.806f),new(.815f,.864f),
            new(.65f,.08f),new(.905f,.752f),new(.125f,.324f)
        };
        static readonly string[] Regions = {
            "Ayodhya","Siddhashrama","Mithila","The forest road","Panchavati",
            "Panchavati","Mount Kailash","Kishkindha","Mahendra","Ashoka Vatika",
            "Ram Setu","Lanka","The Himalayas","Lanka","Ayodhya"
        };
        static readonly Color Honey = new(1,.79f,.38f), Paper = new(1,.94f,.8f), Ink = new(.105f,.046f,.054f);
        static JourneyAtlas current;
        public static bool Visible => current;
        ChapterSelectController menu;
        ChapterDefinition[] chapters;
        TMP_Text font, heading, region, status, goal, total, actionLabel;
        Button origin, action, prev, next;
        RectTransform safe, map, selection;
        AtlasInk route;
        Image picture;
        AspectRatioFitter artFrame;
        Button[] pins;
        TMP_Text[] numbers;
        int index;
        Rect area;
        Vector2 size;

        public static void Show(ChapterSelectController owner, TMP_Text type, Button opener, ChapterDefinition initial)
        {
            if (current || !owner.Campaign || owner.Campaign.Chapters.Length == 0) return;
            var go = new GameObject("Journey atlas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1200;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600,900);
            scaler.matchWidthOrHeight = .7f;
            var atlas = go.AddComponent<JourneyAtlas>();
            current=atlas;
            atlas.menu=owner;
            atlas.font=type;
            atlas.origin=opener;
            atlas.chapters=owner.Campaign.Chapters;
            atlas.Build(Mathf.Max(0,System.Array.IndexOf(atlas.chapters,initial)));
        }

        static RectTransform Box(Transform parent,string id,float l,float b,float r,float t)
        {
            var box=new GameObject(id,typeof(RectTransform)).GetComponent<RectTransform>();
            box.SetParent(parent,false);
            RoyalFrame.Fit(box,l,b,r,t);
            return box;
        }

        TMP_Text Type(Transform parent,string text,float l,float b,float r,float t,int max,Color color)
        {
            var label=ChapterSelectController.CreatePopupText("Inscription",parent,font,text,color,max,FontStyles.Normal);
            RoyalFrame.Fit(label.rectTransform,l,b,r,t);
            return label;
        }

        Button Control(Transform parent,string name,float l,float b,float r,float t,UnityEngine.Events.UnityAction tap)
        {
            var box=Box(parent,name,l,b,r,t);
            box.gameObject.AddComponent<Image>();
            RoyalFrame.Mount(box.gameObject,RoyalFrame.Kind.Key);
            var label=Type(box,name,.035f,.07f,.965f,.93f,25,Paper);
            label.fontStyle=FontStyles.Bold;
            var button=box.gameObject.AddComponent<Button>();
            button.targetGraphic=label;
            button.onClick.AddListener(tap);
            return button;
        }

        void Build(int start)
        {
            var backdrop=Box(transform,"Backdrop",0,0,1,1).gameObject.AddComponent<Image>();
            backdrop.color=Ink;
            safe=Box(transform,"Safe area",0,0,1,1);
            Fit();
            map=Box(safe,"Map",0,0,.602f,1);
            var art=map.gameObject.AddComponent<RawImage>();
            art.texture=Resources.Load<Texture2D>("JourneyAtlas");
            art.color=new Color(.88f,.86f,.83f);
            route=Box(map,"Pilgrimage",0,0,1,1).gameObject.AddComponent<AtlasInk>();
            route.raycastTarget=false;
            route.DrawRoute(Points);
            PlaceName("AYODHYA",.143f,.145f,.22f);
            PlaceName("MITHILA",.82f,.133f,.2f);
            PlaceName("KISHKINDHA",.216f,.495f,.27f);
            PlaceName("LANKA",.802f,.665f,.18f);
            var cartouche=Box(map,"Journey",.022f,.022f,.53f,.122f);
            RoyalFrame.Mount(cartouche.gameObject,RoyalFrame.Kind.Key);
            Type(cartouche,"THE JOURNEY",.03f,.47f,.97f,.96f,26,Honey).characterSpacing=7;
            total=Type(cartouche,"",.02f,.06f,.98f,.47f,20,Paper);
            int length=Mathf.Min(chapters.Length,Points.Length);
            pins=new Button[length];
            numbers=new TMP_Text[length];
            selection=Box(map,"Sunburst",0,0,0,0);
            selection.gameObject.AddComponent<AtlasInk>().Halo();
            for(int i=0;i<length;i++)
            {
                int chapter=i;
                var p=Points[i];
                var target=Box(map,"Chapter "+(i+1),p.x-.051f,1-p.y-.052f,p.x+.051f,1-p.y+.052f);
                target.gameObject.AddComponent<Image>().color=Color.clear;
                var disc=Box(target,"Seal",.17f,.17f,.83f,.83f);
                disc.gameObject.AddComponent<AspectRatioFitter>().aspectMode=AspectRatioFitter.AspectMode.FitInParent;
                disc.localScale = Vector3.one * .76f; // Preserve the full touch target around each medallion.
                var ink=disc.gameObject.AddComponent<AtlasInk>();
                ink.raycastTarget=false;
                numbers[i]=Type(disc,(i+1).ToString(),.06f,.06f,.94f,.96f,29,Paper);
                numbers[i].fontStyle=FontStyles.Bold;
                var pin=target.gameObject.AddComponent<Button>();
                pins[i]=pin;
                pin.targetGraphic=ink;
                pin.onClick.AddListener(()=>Choose(chapter));
            }
            var panel=Box(safe,"Chapter",.602f,0,1,1);
            RoyalFrame.Mount(panel.gameObject);
            Control(panel,"BACK",.05f,.894f,.31f,.976f,Close);
            region=Type(panel,"",.33f,.896f,.95f,.978f,23,Honey);
            var window=Box(panel,"Scene",.055f,.577f,.945f,.866f);
            var frame=Box(window,"Artwork frame",0,0,1,1);
            frame.gameObject.AddComponent<RectMask2D>();
            artFrame=frame.gameObject.AddComponent<AspectRatioFitter>();
            picture=Box(frame,"Chapter art",0,0,1,1).gameObject.AddComponent<Image>();
            picture.gameObject.AddComponent<AspectRatioFitter>();
            Box(panel,"Inlay",.055f,.574f,.945f,.578f).gameObject.AddComponent<Image>().color=Honey;
            heading=Type(panel,"",.052f,.438f,.948f,.565f,40,Paper);
            status=Type(panel,"",.05f,.371f,.95f,.438f,24,Honey);
            var line=Box(panel,"Rule",.17f,.362f,.83f,.364f);
            line.gameObject.AddComponent<Image>().color=new Color(1,.72f,.32f,.45f);
            var jewel=Box(panel,"Diamond",.5f,.363f,.5f,.363f);
            jewel.sizeDelta=new Vector2(8,8);
            jewel.localRotation=Quaternion.Euler(0,0,45);
            jewel.gameObject.AddComponent<Image>().color=Honey;
            goal=Type(panel,"",.065f,.19f,.935f,.347f,23,Paper);
            prev=Control(panel,"<",.055f,.055f,.208f,.164f,()=>Choose(index-1));
            next=Control(panel,">",.792f,.055f,.945f,.164f,()=>Choose(index+1));
            action=Control(panel,"CHAPTER",.225f,.055f,.775f,.164f,Launch);
            actionLabel=action.GetComponentInChildren<TMP_Text>();
            actionLabel.color=Honey;
            if (CampaignPurchase.Instance) CampaignPurchase.Instance.Changed+=Refresh;
            index=Mathf.Clamp(start,0,pins.Length-1);
            Refresh();
            pins[index].Select();
        }

        void PlaceName(string name,float x,float y,float width)
        {
            var label=Type(map,name,x-width/2,1-y-.021f,x+width/2,1-y+.021f,21,Paper);
            label.fontStyle=FontStyles.Bold;
            label.characterSpacing=5;
            var shadow=label.gameObject.AddComponent<Outline>();
            shadow.effectColor=new Color(.08f,.04f,.03f,.92f);
            shadow.effectDistance=new Vector2(1.4f,-1.4f);
        }

        void Choose(int i)
        {
            if(i<0 || i>=pins.Length || !chapters[i]) return;
            index=i;
            Refresh();
        }

        void Refresh()
        {
            int completed=0, seals=0, cleared=0;
            for(int i=0;i<pins.Length;i++)
            {
                int best=ChapterMastery.Best(menu.Campaign,i+1);
                seals+=ChapterMastery.Count(best);
                if(best!=0) { completed++; cleared |= 1<<i; }
                bool locked=menu.GetAccessState(i)==ChapterAccessState.Locked;
                var ink=(AtlasInk)pins[i].targetGraphic;
                ink.SetSeal(i==index,best!=0,locked);
                numbers[i].color=i==index ? Ink : locked ? new Color(.85f,.82f,.76f) : Paper;
            }
            route.SetProgress(cleared);
            total.text=$"{completed} / {pins.Length} CHAPTERS     •     {seals} / {pins.Length*3} SEALS";
            Vector2 p=Points[index];
            RoyalFrame.Fit(selection,p.x-.052f,1-p.y-.052f,p.x+.052f,1-p.y+.052f);
            var chapter=chapters[index];
            int rank=ChapterMastery.Best(menu.Campaign,chapter.ChapterNumber);
            bool premium=CampaignPurchase.RequiresPurchase(index);
            bool unavailable=menu.GetAccessState(index)==ChapterAccessState.Locked;
            region.text=$"{index+1:00}   •   {Regions[index].ToUpperInvariant()}";
            heading.text=chapter.Title;
            picture.sprite=chapter.ChapterImage;
            picture.enabled=picture.sprite;
            if(picture.sprite)
            {
                FrameArt(chapter.ChapterNumber);
            }
            status.text=premium ? "FULL GAME" : unavailable ? "LOCKED" : rank==0 ? "AVAILABLE" :
                $"{ChapterMastery.Rank(rank)}     •     {ChapterMastery.Count(rank)} / 3 SEALS";
            goal.text=premium ? "Unlock Chapters 5–15 with a single purchase. Continue in story order." :
                unavailable ? $"Complete Chapter {index} to continue." :
                rank==7 ? "Title earned\n"+ChapterMastery.Titles[index] :
                "MASTERY GOALS\n"+ChapterMastery.Goal(index+1,0)+"\n"+ChapterMastery.Goal(index+1,1);
            action.interactable=premium || (!unavailable && chapter.MainQuests is {Length:>0});
            actionLabel.text=premium ? "UNLOCK FULL GAME" : unavailable ? "LOCKED" : rank==0 ? "START JOURNEY" : "REPLAY";
            prev.interactable=index>0;
            next.interactable=index+1<pins.Length;
        }

        void FrameArt(int chapter)
        {
            // Reserve a vertical slice of the portrait, measured from the top.
            // Fit that slice within the banner even on ultrawide displays.
            (float top, float bottom) = chapter switch
            {
                1 => (0f, .56f),
                7 => (.21f, .56f),
                8 => (.23f, .59f),
                9 => (.06f, .50f),
                11 => (.22f, .58f),
                13 => (.02f, .50f),
                _ => (0f, 0f)
            };
            var rect = picture.sprite.rect;
            var fitter = picture.GetComponent<AspectRatioFitter>();
            var art = picture.rectTransform;
            if (bottom == 0f)
            {
                artFrame.aspectMode = AspectRatioFitter.AspectMode.None;
                RoyalFrame.Fit(artFrame.GetComponent<RectTransform>(), 0, 0, 1, 1);
                art.pivot = new Vector2(.5f, .38f);
                fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                fitter.aspectRatio = rect.width / rect.height;
                return;
            }

            fitter.aspectMode = AspectRatioFitter.AspectMode.None;
            art.pivot = new Vector2(.5f, .5f);
            float height = 1f / (bottom - top);
            artFrame.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            artFrame.aspectRatio = height * rect.width / rect.height;
            float upper = 1f + top * height;
            RoyalFrame.Fit(art, 0, upper-height, 1, upper);
        }

        void Launch()
        {
            menu.SelectChapter(chapters[index]);
            Close();
            menu.ContinueSelectedChapter();
        }

        void Fit()
        {
            area=Screen.safeArea;
            size=new Vector2(Screen.width,Screen.height);
            if(area.width>0 && area.height>0)
                RoyalFrame.Fit(safe,area.xMin/size.x,area.yMin/size.y,area.xMax/size.x,area.yMax/size.y);
        }

        void Update()
        {
            if (!menu || !menu.isActiveAndEnabled) { Close(); return; }
            if(area!=Screen.safeArea || Screen.width!=size.x || Screen.height!=size.y) Fit();
            selection.localScale=Vector3.one*(1+.055f*Mathf.Sin(Time.unscaledTime*2.8f));
            var keys=Keyboard.current;
            if(keys?.escapeKey.wasPressedThisFrame==true || Gamepad.current?.buttonEast.wasPressedThisFrame==true) Close();
        }

        void Close()
        {
            if(origin) origin.Select();
            Destroy(gameObject);
        }

        void OnDestroy()
        {
            if(current==this) current=null;
            if(CampaignPurchase.Instance) CampaignPurchase.Instance.Changed-=Refresh;
        }
    }
}
