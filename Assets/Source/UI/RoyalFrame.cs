using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Source.UI
{
    // Canvas geometry keeps the gilt edges sharp without a texture per panel size.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class RoyalFrame : MaskableGraphic
    {
        public enum Kind { Panel, Crest, Key, Compass, Waypoint }
        public static readonly Color32 Gold = new Color32(255,199,103,255);
        public static readonly Color32 Ivory = new Color32(255,241,211,255);
        Kind kind;

        public static RoyalFrame Mount(GameObject host, Kind style = Kind.Panel)
        {
            if (!host) return null;
            if (host.TryGetComponent<Image>(out var old)) old.color = Color.clear;
            var frame = new GameObject("Gilt frame", typeof(RectTransform), typeof(RoyalFrame)).GetComponent<RoyalFrame>();
            frame.kind = style;
            frame.raycastTarget = false;
            frame.transform.SetParent(host.transform,false);
            frame.transform.SetAsFirstSibling();
            Fit(frame.rectTransform,0,0,1,1);
            return frame;
        }

        public static void Fit(RectTransform r,float x,float y,float right,float top)
        {
            r.anchorMin = new Vector2(x,y);
            r.anchorMax = new Vector2(right,top);
            r.offsetMin = r.offsetMax = Vector2.zero;
        }

        public static void Type(TMP_Text t, Color tint, float max)
        {
            if (!t) return;
            t.color = tint;
            t.fontStyle = FontStyles.Normal;
            t.enableAutoSizing = true;
            t.fontSizeMin = 14;
            t.fontSizeMax = max;
            t.characterSpacing = 1;
        }

        protected override void OnPopulateMesh(VertexHelper v)
        {
            v.Clear();
            Rect r = rectTransform.rect;
            float w = r.width, h = r.height;
            if (w < 8 || h < 8) return;
            void Point(float x,float y,Color32 c) => v.AddVert(new Vector3(r.xMin+x,r.yMin+y),c,Vector2.zero);
            void Tri(float x,float y,float a,float b,float u,float z,Color32 c)
            {
                int n=v.currentVertCount;
                Point(x,y,c); Point(a,b,c); Point(u,z,c);
                v.AddTriangle(n,n+1,n+2);
            }
            void Box(float x,float y,float a,float b,Color32 c)
            {
                Tri(x,y,x,b,a,b,c);
                Tri(x,y,a,b,a,y,c);
            }
            void Jewel(float x,float y,float d,Color32 c)
            {
                Tri(x-d,y,x,y+d,x+d,y,c);
                Tri(x-d,y,x+d,y,x,y-d,c);
            }
            Color32 bronze = new Color32(153,93,43,255);
            Color32 ink = new Color32(27,16,21,255);
            if (kind == Kind.Compass)
            {
                float y = h*.32f;
                Box(0,y-3,w,y+2,new Color32(32,12,9,145));
                Box(0,y,w,y+1.8f,Gold);
                for (int i=0;i<4;i++)
                {
                    float x=w*(i<2?.012f+.043f*i:.988f-.043f*(i-2));
                    Jewel(x,y,6,Gold); Jewel(x,y,3,ink);
                }
                Tri(w*.5f-12,y,w*.5f+12,y,w*.5f,y-17,Gold);
                return;
            }
            float cut = Mathf.Min(kind==Kind.Key?4:15,Mathf.Min(w,h)*.22f);
            void Plate(float inset,Color32 bottom,Color32 top)
            {
                float l=inset,b=inset,a=w-inset,t=h-inset,k=cut-inset*.5f;
                int start=v.currentVertCount;
                Point(l+k,b,bottom); Point(l,b+k,bottom);
                Point(l,t-k,top); Point(l+k,t,top);
                Point(a-k,t,top); Point(a,t-k,top);
                Point(a,b+k,bottom); Point(a-k,b,bottom);
                for(int j=1;j<7;j++) v.AddTriangle(start,start+j,start+j+1);
            }
            Plate(0,bronze,Gold);
            Plate(1.7f,new Color32(20,14,18,250),new Color32(67,29,29,248));
            if (kind==Kind.Crest)
            {
                Color32 haze=new Color32(155,45,33,69);
                for(int i=0;i<5;i++)
                {
                    float x=w*(.68f+i*.065f), y=h*(.24f+i*.09f+(i%2)*.14f), d=w*.032f;
                    Box(x-d,5,x+d,y,haze);
                    Tri(x-d*1.2f,y,x,y+h*.15f,x+d*1.2f,y,haze);
                    Box(x-1,y,x+1,y+h*.21f,haze);
                    Tri(x,y+h*.21f,x-d,y+h*.19f,x,y+h*.16f,haze);
                }
                float mid=h*.56f;
                Box(w*.055f,mid,w*.54f,mid+1,Gold);
                Jewel(w*.3f,mid,5,Gold); Jewel(w*.3f,mid,3,ink);
            }
            if (kind==Kind.Waypoint)
            {
                float x=w*.055f;
                Box(x,h*.29f,x+2,h*.75f,Gold);
                Tri(x,h*.75f,x+w*.046f,h*.64f,x,h*.5f,Gold);
                Box(w*.14f,h*.24f,w*.14f+1,h*.76f,Gold);
                Box(w*.8f,h*.24f,w*.8f+1,h*.76f,Gold);
            }
        }
    }
}
