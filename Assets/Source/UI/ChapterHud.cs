using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using static Source.UI.RoyalFrame;

namespace Source.UI
{
    public sealed class ChapterHud : MonoBehaviour
    {
        TMP_Text heading, line, hints, chapter, bearing, distance;
        RoyalFrame headingFrame, lineFrame, hintFrame, waypoint;
        RectTransform top, bottom, strip, compass, keys;
        string lastTitle, lastLine, lastHints, navigation, number;
        Rect safe;
        int width, height;
        bool battle;

        static RectTransform Container(Transform parent,string name)
        {
            var rect = new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent,false);
            return rect;
        }

        static TMP_Text Label(Transform parent,TMP_Text source,string value,float size)
        {
            var rect = Container(parent,"Inscription");
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            label.font = source.font;
            label.raycastTarget = false;
            label.alignment = TextAlignmentOptions.Center;
            Type(label,Gold,size);
            label.text = value;
            Fit(rect,0,0,1,1);
            return label;
        }

        public static ChapterHud Install(TMP_Text title,TMP_Text caption,TMP_Text controls,string roman)
        {
            var hud = title.transform.parent.parent.gameObject.AddComponent<ChapterHud>();
            hud.heading = title;
            hud.line = caption;
            hud.hints = controls;
            hud.number = "CHAPTER " + roman;
            hud.battle = roman=="XII" || roman=="XIV";
            hud.top = (RectTransform)title.transform.parent;
            hud.bottom = (RectTransform)caption.transform.parent;
            hud.strip = (RectTransform)controls.transform.parent;
            hud.headingFrame = Mount(hud.top.gameObject,hud.battle?Kind.Panel:Kind.Crest);
            hud.lineFrame = Mount(hud.bottom.gameObject);
            hud.hintFrame = Mount(hud.strip.gameObject);
            Type(title,Ivory,hud.battle?30:27);
            Type(caption,Ivory,26);
            Type(controls,Gold,21);
            Fit(caption.rectTransform,.04f,.08f,.96f,.92f);
            Fit(controls.rectTransform,.03f,.08f,.97f,.92f);
            if (!hud.battle)
            {
                hud.chapter = Label(hud.top,title,hud.number,20);
                hud.chapter.alignment = title.alignment = TextAlignmentOptions.Left;
                Fit(hud.chapter.rectTransform,.055f,.59f,.95f,.94f);
                Fit(title.rectTransform,.055f,.045f,.96f,.54f);
            }
            if (hud.battle) CombatChainHud.Install(title);
            if (roman=="X") hud.BuildRoute();
            return hud;
        }

        void BuildRoute()
        {
            compass = Container(transform,"Route compass");
            compass.SetSiblingIndex(top.GetSiblingIndex());
            Mount(compass.gameObject,Kind.Compass);
            bearing = Label(compass,heading,"N",27);
            bearing.color = Ivory;
            bearing.gameObject.AddComponent<UnityEngine.UI.Shadow>().effectDistance = new Vector2(1,-2);
            Fit(bearing.rectTransform,0,.35f,1,1);
            waypoint = Mount(bottom.gameObject,Kind.Waypoint);
            distance = Label(bottom,line,"",22);
            Fit(distance.rectTransform,.81f,.1f,.98f,.9f);
            keys = Container(strip,"Travel controls");
            Fit(keys,0,0,1,1);
            bool touch = Touchscreen.current!=null;
            void Hint(float left,float right,string key,string action)
            {
                var chip = Container(keys,action);
                Fit(chip,left,0,right,1);
                Mount(chip.gameObject);
                void Key(string value,float x,float y,float w,float h)
                {
                    var badge = Container(chip,"Key");
                    Fit(badge,x,y,x+w,y+h);
                    Mount(badge.gameObject,Kind.Key);
                    Label(badge,hints,value,18);
                }
                if (key=="WASD")
                {
                    Key("W",.177f,.51f,.106f,.39f);
                    Key("A",.06f,.09f,.106f,.39f);
                    Key("S",.177f,.09f,.106f,.39f);
                    Key("D",.294f,.09f,.106f,.39f);
                }
                else Key(key,.11f,.19f,.24f,.62f);
                var text = Label(chip,hints,action,21);
                text.color = Ivory;
                Fit(text.rectTransform,.405f,.1f,.965f,.9f);
            }
            Hint(touch ? .04f:.21f,touch ? .33f:.385f,touch?"DRAG":"WASD","MOVE");
            Hint(touch ? .555f:.425f,touch ? .77f:.575f,touch?"TAP":"F","ANIMA");
            Hint(touch ? .785f:.615f,touch ? .99f:.79f,touch?"TAP":"E","INTERACT");
        }

        public void SetBattleMode(bool active)
        {
            if (battle == active) return;
            battle = active;
            if (chapter != null) chapter.enabled = !active;
            if (headingFrame != null) { Destroy(headingFrame); headingFrame = Mount(top.gameObject, battle ? Kind.Panel : Kind.Crest); }
            Type(heading, Ivory, battle ? 28 : 27);
            if (!battle && chapter != null)
            {
                heading.alignment = TextAlignmentOptions.Left;
                Fit(chapter.rectTransform, .055f, .59f, .95f, .94f);
                Fit(heading.rectTransform, .055f, .045f, .96f, .54f);
            }
            else
            {
                heading.alignment = TextAlignmentOptions.Center;
                Fit(heading.rectTransform, .04f, .08f, .96f, .92f);
            }
            lastTitle = lastLine = lastHints = null;
        }

        public const string Travel = "WASD   MOVE       F   ANIMA       E   INTERACT";

        public void Guide(string place,string destination,string direction,int metres,bool use)
        {
            chapter.text = number + "   •   " + place;
            bearing.text = direction;
            distance.text = use ? (Touchscreen.current!=null?"TAP":"E") : metres+" m";
            navigation = destination.ToUpperInvariant();
            line.text = navigation;
            lastLine = null;
        }

        void LateUpdate()
        {
            bool resize = Screen.safeArea!=safe || width!=Screen.width || height!=Screen.height;
            if (resize)
            {
                safe=Screen.safeArea;
                width=Mathf.Max(1,Screen.width);
                height=Mathf.Max(1,Screen.height);
            }
            void Place(RectTransform r,float x,float y,float right,float high)
            {
                Fit(r,(safe.x+x*safe.width)/width,(safe.y+y*safe.height)/height,
                    (safe.x+right*safe.width)/width,(safe.y+high*safe.height)/height);
            }
            if (resize || lastTitle!=heading.text)
            {
                lastTitle=heading.text;
                headingFrame.enabled=!string.IsNullOrEmpty(lastTitle);
                if (chapter) chapter.enabled = !battle && headingFrame.enabled;
                if (battle) Place(top,.23f,.924f,.77f,.986f);
                else if (lastTitle!=null && lastTitle.StartsWith("LANKA DAHAN"))
                    Place(top,.29f,.842f,.71f,.985f);
                else Place(top,.024f,.825f,width < height * 1.55f ?.48f:.355f,.964f);
            }
            if (resize || lastLine!=line.text)
            {
                lastLine=line.text;
                bool guiding=navigation!=null && lastLine==navigation;
                lineFrame.enabled=!guiding && !string.IsNullOrEmpty(lastLine);
                if (compass)
                {
                    compass.gameObject.SetActive(guiding);
                    distance.enabled=waypoint.enabled=guiding;
                    Place(compass,width < height * 1.55f ?.51f:.39f,.905f,width < height * 1.55f ?.83f:.61f,.978f);
                    if (!guiding)
                    {
                        navigation=null;
                        chapter.text=number;
                    }
                }
                if (guiding)
                {
                    Place(bottom,.024f,.125f,width < height * 1.55f ?.57f:.38f,.198f);
                    Fit(line.rectTransform,.155f,.1f,.785f,.9f);
                    line.fontSizeMax=21;
                }
                else if (battle)
                {
                    bool mobileBattle = Touchscreen.current != null;
                    if (mobileBattle) Place(bottom,.20f,.032f,.72f,.098f);
                    else Place(bottom,.04f,.095f,.685f,.156f);
                    Fit(line.rectTransform,.03f,.10f,.97f,.90f);
                    line.fontSizeMax=21;
                }
                else
                {
                    Place(bottom,.11f,.123f,.89f,.235f);
                    Fit(line.rectTransform,.04f,.08f,.96f,.92f);
                    line.fontSizeMax=26;
                }
            }
            if (resize || lastHints!=hints.text)
            {
                lastHints=hints.text;
                bool travel=keys && lastHints==Travel;
                if (keys) keys.gameObject.SetActive(travel);
                hints.enabled=!travel;
                hintFrame.enabled=!travel && !string.IsNullOrEmpty(lastHints);
                if (battle)
                {
                    Place(strip,.04f,.022f,.685f,.076f);
                    hints.fontSizeMax=18;
                }
                else
                {
                    float inset=travel?0:lastHints==null || lastHints.Length < 35 ? .31f : .06f;
                    Place(strip,inset,.025f,1-inset,.096f);
                }
            }
        }
    }
}
