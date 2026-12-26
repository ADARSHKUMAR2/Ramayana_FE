using UnityEngine;
using UnityEngine.UI;

namespace Source.UI
{
    // One batched mesh for the whole trail, plus small vector medallions at each stop.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class AtlasInk : MaskableGraphic
    {
        static readonly Color Gold=new(1,.78f,.35f), Dark=new(.12f,.046f,.047f);
        Vector2[] route;
        int cleared;
        public void SetProgress(int mask)
        {
            if (mask==cleared) return;
            cleared=mask;
            SetVerticesDirty();
        }
        bool halo, selected, complete, locked;
        public void DrawRoute(Vector2[] points) { route=points; SetVerticesDirty(); }
        public void Halo() { halo=true; raycastTarget=false; SetVerticesDirty(); }
        public void SetSeal(bool active,bool clear,bool gated)
        {
            selected=active; complete=clear; locked=gated; SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var rect=rectTransform.rect;
            float radius=Mathf.Min(rect.width,rect.height)*.49f;
            if(radius<=0) return;
            Vector2 Ray(float turns)
            {
                float angle=turns*Mathf.PI*2;
                return new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
            }
            void Disc(Vector2 at,float r,Color tint,int steps=40)
            {
                int first=vh.currentVertCount;
                vh.AddVert(at,tint,Vector2.zero);
                for(int j=0;j<=steps;j++)
                {
                    vh.AddVert(at+r*Ray(j/(float)steps),tint,Vector2.zero);
                    if(j>0) vh.AddTriangle(first,first+j+1,first+j);
                }
            }
            if(route!=null)
            {
                Vector2 Pos(int index)=>rect.min+Vector2.Scale(rect.size,new Vector2(route[index].x,1-route[index].y));
                void Path(int a,int b,float bend)
                {
                    var start=Pos(a-1);
                    var end=Pos(b-1);
                    Vector2 offset=Vector2.Perpendicular(end-start)*bend;
                    int steps=Mathf.RoundToInt((end-start).magnitude/(radius*.032f));
                    for(int i=1;i<steps;i++)
                    {
                        float t=(float)i/steps;
                        var at=Vector2.Lerp(start,end,t)+4*t*(1-t)*offset;
                        Disc(at,radius*.008f,new Color(.13f,.047f,.02f,.82f),8);
                        Disc(at,radius*.005f,(cleared & (1<<(a-1)))!=0 ? Gold : new Color(.88f,.8f,.66f,.62f),8);
                    }
                }
                // Keep flashbacks and the separate mountain mission off the main land route.
                Path(1,2,.14f); Path(2,3,-.13f); Path(3,4,.07f); Path(4,5,-.12f);
                Path(5,6,-.16f); Path(6,8,.08f); Path(8,9,-.15f); Path(9,10,.21f);
                Path(10,11,-.09f); Path(11,12,-.08f); Path(12,14,-.12f); Path(1,15,.1f);
                return;
            }
            var center=rect.center;
            if(halo)
            {
                Disc(center,radius,new Color(1,.61f,.075f,.24f));
                for(int i=0;i<16;i++) Disc(center+Ray(i/16f)*radius*.86f,radius*.041f,Gold,8);
                return;
            }
            Disc(center+Vector2.down*radius*.08f,radius,new Color(.09f,.04f,.025f,.7f));
            Disc(center,radius,Dark);
            Disc(center,radius*.95f,locked&&!selected?new Color(.69f,.59f,.47f):Gold);
            Disc(center,radius*.86f,selected?Gold:locked?new Color(.17f,.16f,.17f):
                complete?new Color(.04f,.25f,.235f):new Color(.48f,.105f,.09f));
            if(selected)
            {
                Disc(center,radius*.805f,new Color(.69f,.31f,.086f));
                Disc(center,radius*.76f,new Color(1,.84f,.46f));
            }
        }
    }
}
