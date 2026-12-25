using UnityEngine;
using UnityEngine.UI;

namespace Source.UI
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class StormGlyph : MaskableGraphic
    {
        public bool Wind, Herb;

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var r = rectTransform.rect;
            float size = Mathf.Min(r.width, r.height);
            void Vertex(float x, float y) => mesh.AddVert(r.center + size * new Vector2(x,y), color, Vector2.zero);
            if (Herb)
            {
                for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i <= 18; i++)
                {
                    float t = i/18f;
                    float x = Mathf.Lerp(-.34f,.38f,t), y = Mathf.Lerp(-.31f,.39f,t);
                    float d = side * .214f * Mathf.Sin(t*Mathf.PI);
                    Vertex(x - side*.018f, y + side*.018f);
                    Vertex(x-d, y+d);
                    if (i == 0) continue;
                    int k = mesh.currentVertCount-4;
                    mesh.AddTriangle(k,k+1,k+2);
                    mesh.AddTriangle(k+1,k+3,k+2);
                }
                return;
            }
            if (!Wind)
            {
                Vertex(.05f,.47f); Vertex(.32f,.47f); Vertex(.034f,.06f);
                Vertex(.29f,.06f); Vertex(-.26f,-.48f); Vertex(-.063f,-.045f); Vertex(-.32f,-.045f);
                mesh.AddTriangle(0,1,2);
                mesh.AddTriangle(0,2,6);
                mesh.AddTriangle(6,2,5);
                mesh.AddTriangle(2,3,5);
                mesh.AddTriangle(5,3,4);
                return;
            }
            for (int arm = 0; arm < 3; arm++)
            for (int i = 0; i <= 28; i++)
            {
                float t = i/28f, angle = arm * 2.0944f + t * 3.8f;
                float radius = .072f + t*t*.40f;
                float width = Mathf.Sin(t*Mathf.PI)*.067f;
                Vertex(Mathf.Cos(angle)*(radius-width),Mathf.Sin(angle)*(radius-width));
                Vertex(Mathf.Cos(angle)*(radius+width),Mathf.Sin(angle)*(radius+width));
                if (i == 0) continue;
                int v = mesh.currentVertCount-4;
                mesh.AddTriangle(v,v+2,v+1);
                mesh.AddTriangle(v+2,v+3,v+1);
            }
        }
    }
}
