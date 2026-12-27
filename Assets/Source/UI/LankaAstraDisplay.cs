using Source.Audio;
using System.Collections.Generic;
using Source.Combat;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace Source.UI
{
    // Shared battle effects. One dynamic mesh batches the water, wind, wings, fire and ground scars.
    // The projectile and damage remain owned by the duel, including on touch devices.
    internal sealed partial class LankaAstraDisplay
    {
        internal enum Astra { None, Varuna, Vayavya, Garuda, Agneya, Brahmastra }
        enum Surface { Light, Feather, Water, Spray, Flame, Ground }
        readonly Mesh mesh = new Mesh { name = "Lanka • Astra geometry" };
        readonly List<Vector3> vertices = new(8192);
        readonly List<Vector4> uv = new(8192);
        readonly List<Color32> colors = new(8192);
        readonly List<int> indices = new(12288);
        readonly MeshRenderer renderer;
        readonly Material material;
        readonly Texture2D noise;
        readonly Transform eye;
        static readonly Color Gold = new(1,.51f,.055f);
        static readonly Color Foam = new(.65f,.94f,1);
        static readonly Color Ember = new(1,.21f,.026f);
        static readonly Vector3 Up = Vector3.up;
        Astra kind;
        Vector3 center, forward, right;
        float age, intensity, scale;
        bool flying;

        public LankaAstraDisplay(Camera camera)
        {
            eye = camera.transform;
            var node = new GameObject("Lanka • Astras",typeof(MeshFilter),typeof(MeshRenderer));
            mesh.MarkDynamic();
            node.GetComponent<MeshFilter>().sharedMesh = mesh;
            renderer = node.GetComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.enabled = false;
            material = new Material(Resources.Load<Shader>("VFX/LankaAstras"));
            const int size = 128;
            noise = new Texture2D(size,size,TextureFormat.RGBA32,true,true) { name = "Lanka • Turbulence" };
            var pixels = new Color32[size*size];
            for (int i=0; i<pixels.Length; i++)
            {
                float x = (i%size)/(float)size, y = (i/size)/(float)size;
                float n = .52f*PerlinNoise(x*6,y*6)+.28f*PerlinNoise(x*15,y*15)
                    + .14f*PerlinNoise(x*36,y*36)+.06f*PerlinNoise(x*63,y*63);
                pixels[i] = Color.white * Clamp01(.5f+(n-.5f)*1.65f);
            }
            noise.SetPixels32(pixels);
            noise.Apply(true,true);
            material.SetTexture("_Noise",noise);
            renderer.sharedMaterial = material;
        }

        public void Dispose()
        {
            if (renderer) Object.Destroy(renderer.gameObject);
            Object.Destroy(mesh);
            Object.Destroy(material);
            Object.Destroy(noise);
        }

        public void Clear()
        {
            boltLife = 0;
            kind = Astra.None;
            if (renderer) renderer.enabled = false;
        }

        public void Begin(Astra element, Vector3 direction, float size = 1f)
        {
            scale = size;
            kind = element;
            forward = Vector3.ProjectOnPlane(direction,Up).normalized;
            if (forward.sqrMagnitude < .01f) forward = Vector3.forward;
            right = Vector3.Cross(Up,forward);
            intensity = CombatHitVfxController.ReducedImpacts ? .47f : 1f;
            flying = true;
            age = 0;
        }

        public void Land(Vector3 ground)
        {
            if (flying && kind != Astra.None)
            {
                var cue = kind switch
                {
                    Astra.Varuna => CombatSfx.TidalCrash,
                    Astra.Vayavya => CombatSfx.Cyclone,
                    Astra.Garuda => CombatSfx.EagleCry,
                    Astra.Agneya => CombatSfx.FireBurst,
                    _ => CombatSfx.DivineImpact
                };
                GameAudioManager.Instance?.PlayEffect(cue, .68f * Clamp(scale, .65f, 1f));
            }
            flying = false;
            center = ground + Up*.075f;
            age = 0;
        }

        public void Tick(Vector3 arrow, float dt)
        {
            if (kind == Astra.None) return;
            bool final = kind == Astra.Brahmastra;
            float duration = final ? 4.5f : 1.42f;
            if (!flying && age >= duration) { Clear(); return; }
            vertices.Clear(); uv.Clear(); colors.Clear(); indices.Clear();
            if (flying)
            {
                center = arrow;
                Wake(final);
            }
            else
            {
                float t = age/duration;
                switch (kind)
                {
                    case Astra.Varuna: Flood(t); break;
                    case Astra.Vayavya: Wind(t); break;
                    case Astra.Garuda: Eagles(t); break;
                    default: Eruption(t,final); break;
                }
            }
            age += dt;
            Upload();
        }

        void Upload()
        {
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetUVs(0,uv);
            mesh.SetTriangles(indices,0);
            renderer.enabled = vertices.Count != 0;
        }

        static Color Tint(Color c,float alpha) { c.a = Clamp01(alpha); return c; }
        static Vector3 Radial(float angle) => new Vector3(Cos(angle),0,Sin(angle));
        static float Ease(float t) => 1-(1-t)*(1-t);

        void Vertex(Vector3 p,float u,float v,Surface surface,float time,Color color)
        {
            vertices.Add(scale == 1f ? p : center + (p-center)*scale);
            uv.Add(new Vector4(u,v,(float)surface,time));
            color.a *= intensity;
            colors.Add(color);
        }

        // Two successive edges of a ribbon form one quad.
        int previousEdge;
        void Edge(Vector3 p,Vector3 half,float u,Color color,bool start=false,Surface surface=Surface.Light)
        {
            int k=vertices.Count;
            Vertex(p-half,u,0,surface,age,color);
            Vertex(p+half,u,1,surface,age,color);
            if (!start) Join(previousEdge,k);
            previousEdge=k;
        }

        void Join(int previous,int k)
        {
            indices.Add(previous); indices.Add(previous+1); indices.Add(k);
            indices.Add(k); indices.Add(previous+1); indices.Add(k+1);
        }

        void Cloud(Vector3 p,float size,Color color,float time,Surface surface)
        {
            var x=eye.right*size*.5f;
            var y=eye.up*size*.5f;
            Vertex(p-x-y,0,0,surface,time,color);
            Vertex(p-x+y,0,1,surface,time,color);
            Vertex(p+x-y,1,0,surface,time,color);
            Vertex(p+x+y,1,1,surface,time,color);
            Join(vertices.Count-4,vertices.Count-2);
        }

        void Ground(float radius,Color color)
        {
            Vector3 x=Vector3.right*radius, z=Vector3.forward*radius;
            Vertex(center-x-z,0,0,Surface.Ground,age,color);
            Vertex(center-x+z,0,1,Surface.Ground,age,color);
            Vertex(center+x-z,1,0,Surface.Ground,age,color);
            Vertex(center+x+z,1,1,Surface.Ground,age,color);
            Join(vertices.Count-4,vertices.Count-2);
        }

        void Wake(bool final)
        {
            Color c = kind switch { Astra.Varuna => Color.cyan, Astra.Vayavya => Foam,
                Astra.Agneya => Ember, _ => Gold };
            if (kind==Astra.Garuda) Eagle(center,forward,1.3f,age*13,1);
            float length=final ? Min(age*6,3.6f) : Min(age*48,5);
            for (int j=0;j<3;j++)
            {
                for (int i=0;i<=22;i++)
                {
                    float t=i/22f, a=t*8+age*9+j*2*PI/3;
                    Vector3 r=right*Cos(a)+Up*Sin(a);
                    float spread=final ? .19f : .52f;
                    float ripple=final ? .04f*Sin(i*7.6f+age*18)*t : 0;
                    Vector3 p=center-forward*(length*t)+r*(spread*Sin(t*PI*.65f)+ripple);
                    Edge(p,eye.up*(final ? .043f : .14f),t,Tint(c,1-t),i==0);
                }
            }
            if (kind==Astra.Agneya)
                for (int i=6;i>=0;i--)
                    Cloud(center-forward*(length*i/7),1.1f-i*.08f,Tint(c,.78f),i*.1f,Surface.Flame);
            if (final)
            {
                Cloud(center,.34f,Tint(Foam,.72f),age,Surface.Spray);
                Edge(center-forward*1.8f,eye.up*.04f,0,Tint(Foam,.05f),true);
                Edge(center,eye.up*.072f,1,Foam);
                // Concentric air breaks travel backwards past the arrow.
                for (int j=0;j<2;j++)
                {
                    float t=Repeat(age*1.6f+j*.5f,1);
                    for (int i=0;i<=48;i++)
                    {
                        float a=i*PI/24;
                        Vector3 r=right*Cos(a)+Up*Sin(a);
                        Edge(center-forward*t*1.55f+r*(.08f+.86f*t),r*.035f,t,
                            Tint(j==0 ? Gold : Foam,Sin(PI*t)*.68f),i==0);
                    }
                }
            }
        }

        void Flood(float t)
        {
            float radius=.3f+6.6f*Ease(t);
            float fade=1-SmoothStep(0,1,InverseLerp(.5f,1,t));
            Ground(radius*1.17f,new Color(.005f,.16f,.35f,.84f*fade));
            for(int band=0;band<3;band++)
            {
                // Rising column, rolling breaker and trailing foam.
                float r=band==0 ? .5f+1.8f*t : radius*(band==1 ? 1 : .76f);
                float height=band==0 ? 4.6f*Sin(PI*Clamp01(t*1.65f)) : 1.85f*(band==1 ? 1 : .45f);
                for(int i=0;i<=80;i++)
                {
                    float a=i*PI/40;
                    var dir=Radial(a);
                    float swell=.83f+.12f*Sin(7*a+age*8)+.07f*Cos(19*a-age*12);
                    var foot=center+dir*r*(1+.04f*Sin(9*a+age));
                    var crest=foot+Up*(height*fade*swell)+dir*(band==0 ? .75f : -.48f);
                    if (height>.01f)
                        Edge((foot+crest)*.5f,(crest-foot)*.5f,i/16f,Tint(Foam,fade),i==0,Surface.Water);
                    if(i%4==0 && band==1) Cloud(crest,1.25f,Tint(Foam,fade*.68f),t+i*.13f,Surface.Spray);
                }
            }
            for (int i=0;i<44;i++)
            {
                float u=Clamp01(t*(1.1f+i%4*.16f));
                var dir=Radial(i*2.4f);
                var p=center+dir*(u*(4+i%5))+Up*(4*u*(1-u)*(2+i%6*.62f));
                Edge(p,(dir+Up*(1-2*u))*.062f,0,Tint(Foam,fade),true);
                Edge(p+(dir+Up*(2-4*u))*.58f,Vector3.zero,1,Tint(Foam,0));
            }
        }

        void Wind(float t)
        {
            for(int j=0;j<23;j++)
            {
                float lane=(j-11)*.57f;
                float fade=Sin(PI*t);
                for(int i=0;i<=20;i++)
                {
                    float u=i*.05f;
                    float d=t*20-u*12-3+j%4*.48f;
                    float wave=Sin(d*.55f+j+age*5);
                    Vector3 p=center+right*(lane*(1+.06f*d)+.28f*wave)+forward*d+Up*(.75f+j%5*.53f+.32f*Cos(.62f*d+j));
                    Edge(p,eye.up*(.05f+.24f*u),u,Tint(Foam,fade*(1-u)),i==0);
                    if(i==6) Cloud(p,2.6f,Tint(Foam,.32f*fade),t+j*.13f,Surface.Spray);
                }
            }
        }

        void Eagle(Vector3 p,Vector3 dir,float scale,float flap,float alpha)
        {
            var span=Vector3.Cross(Up,dir).normalized;
            var lift=Vector3.Cross(dir,span);
            Color c=Tint(Gold,alpha);
            for (int s=-1;s<=1;s+=2)
            {
                var wing=span*s+lift*(.32f+.48f*Sin(flap));
                for(int i=0;i<12;i++)
                {
                    float u=i/11f;
                    Vector3 root=p+scale*(wing*u*.79f+dir*(.16f*Sin(u*PI)));
                    Vector3 tip=root+scale*(wing*(.13f+.47f*u)-dir*(.52f-.28f*u)+lift*(u*u*.26f));
                    Edge(root,wing*(scale*.086f),0,c,true,Surface.Feather);
                    Edge(Vector3.Lerp(root,tip,.55f),wing*(scale*.069f),.55f,c,false,Surface.Feather);
                    Edge(tip,Vector3.zero,1,c,false,Surface.Feather);
                }
            }
            Edge(p+dir*scale*.36f,span*.04f*scale,0,c,true,Surface.Feather);
            Edge(p,span*.16f*scale,.45f,c,false,Surface.Feather);
            Edge(p-dir*scale*.76f,span*.2f*scale,1,c,false,Surface.Feather);
            Cloud(p,scale*1.35f,Tint(Gold,alpha*.58f),age,Surface.Spray);
        }

        void Eagles(float t)
        {
            for (int j=-1;j<=1;j++)
            {
                float u=Clamp01((t-Abs(j)*.11f)*1.16f);
                float a=u*PI;
                Vector3 dir=right*j*5+forward*(j==0 ? 2 : -1);
                Vector3 p=center+Up*(1+(j==0 ? 4.3f : 2.25f)*Sin(a))+dir*Sin(a)+forward*(u*4-2);
                Eagle(p,(forward*4+(Up*5+dir)*(PI*Cos(a))).normalized,
                    1.87f,age*10+j,Min(1,Sin(a)*4));
            }
        }

        void Eruption(float t,bool final)
        {
            float radius=final ? 10 : 5;
            float wave=Ease(Clamp01(t*3));
            float fade=1-SmoothStep(0,1,InverseLerp(.48f,1,t));
            Ground(radius*wave*1.12f,new Color(.052f,.018f,.009f,.94f*fade));
            // Short ballistic fragments crest above the smoke before falling back.
            for(int j=0;j<(final ? 88 : 30);j++)
            {
                float u=t*(1.3f+.14f*(j%7));
                if(u>=1) continue;
                var v=Radial(j*2.4f)*(.62f+.1f*(j%6));
                float h=.27f+.062f*(j%11);
                var p=center+radius*(v*u+Up*(4*u*(1-u)*h));
                Edge(p,eye.right*.052f,0,Tint(Gold,1-u*u),true);
                Edge(p-(v+Up*(4*h*(1-2*u)))*.28f,eye.right*.02f,1,Tint(Ember,.22f));
            }
            for(int j=0;j<25;j++)
            {
                float a=j*2.4f;
                float reach=radius*wave*(.66f+.08f*(j%5));
                for(int i=0;i<=22;i++)
                {
                    float u=i/22f;
                    Vector3 p=center+Radial(a+.055f*Sin(i*1.83f+j)+.088f*Sin(i*.56f))*reach*u+Up*.019f;
                    Edge(p,Radial(a+PI*.5f)*(.22f*(1-u)+.068f),u,Tint(Ember,fade),i==0);
                }
            }
            for(int i=0;i<=96;i++)
            {
                float a=i*PI/48;
                Edge(center+Radial(a)*radius*wave,Up*(.6f+.48f*Sin(a*12+t*33)),a,
                    Tint(Gold,1-wave),i==0);
            }
            int count=final ? 30 : 15;
            for(int i=0;i<count;i++)
            {
                float u=Clamp01((t-.015f*(i%8))*1.14f);
                if (u<=0) continue;
                float spread=(i%3==0 ? .16f : .53f+.038f*(i%5))*radius*Ease(u);
                Vector3 p=center+Radial(i*2.4f+u*.47f)*spread+Up*radius*(i%3==0 ? u*1.12f : u*.29f);
                float size=radius*(.15f+.47f*Ease(Clamp01(u*4)))*(1-.08f*(i%4));
                Cloud(p,size,Tint(Color.white,fade*.76f),u+.04f*(i%4),Surface.Flame);
            }
        }
    }
}
