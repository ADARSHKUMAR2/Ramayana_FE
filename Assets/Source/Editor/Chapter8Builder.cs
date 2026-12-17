using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Source.UI;
using Source.Interaction;
using Source.Player;
using TMPro;

namespace Source.Editor
{
    public static class Chapter8Builder
    {
        const string Name="Chapter8_AllianceOfKishkindha";
        const string Path="Assets/Scenes/"+Name+".unity";
        internal static T Asset<T>(string path) where T:Object =>
            AssetDatabase.LoadAssetAtPath<T>("Assets/"+path) ?? throw new System.IO.FileNotFoundException(path);
        internal static Material Mat(string id) => Asset<Material>("Art/Materials/Chapter5Forest/Ch5_"+id+".mat");

        internal static Transform Model(string path,string name,Vector3 point,float yaw=0,float scale=1)
        {
            var go=Object.Instantiate(Asset<GameObject>("Prefabs/"+path+".prefab"),point,Quaternion.Euler(0,yaw,0));
            go.name=name;
            go.transform.localScale*=scale;
            go.tag="Untagged";
            foreach(var b in go.GetComponentsInChildren<MonoBehaviour>(true))
                if(b && !(b is HanumanAnimationDriver)) b.enabled=false;
            foreach(var col in go.GetComponentsInChildren<Collider>(true)) col.enabled=false;
            foreach(var anim in go.GetComponentsInChildren<Animator>(true)) anim.applyRootMotion=false;
            return go.transform;
        }

        internal static Transform Forest(Transform parent,string id,Vector3 point,float size,float yaw=0)
        {
            var t=Model("Environment/Forest/Forest_"+id,id,point,yaw);
            var r=t.GetComponentInChildren<Renderer>();
            t.localScale*=size/Mathf.Max(.1f,r.bounds.size.y);
            t.position+=Vector3.up*(point.y-r.bounds.min.y);
            t.SetParent(parent,true);
            return t;
        }

        internal static Transform Part(Transform parent,string id,PrimitiveType type,Vector3 p,Vector3 size,Material mat)
        {
            var go=GameObject.CreatePrimitive(type);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.name=id;
            go.transform.SetParent(parent,false);
            go.transform.localPosition=p;
            go.transform.localScale=size;
            go.GetComponent<Renderer>().sharedMaterial=mat;
            return go.transform;
        }

        internal static Transform Wheel(string name,float radius,Vector3 p)
        {
            var root=new GameObject(name).transform;
            root.position=p;
            for(int layer=0;layer<3;layer++)
            {
                var line=new GameObject("Solar tracery").AddComponent<LineRenderer>();
                line.transform.SetParent(root,false);
                line.useWorldSpace=false;
                line.loop=true;
                line.positionCount=144;
                line.sharedMaterial=Asset<Material>("Art/Chapter7/Radiance.mat");
                line.widthMultiplier=radius*(layer==0?.033f:.012f);
                line.startColor=line.endColor=layer==0?new Color(1,.83f,.32f):new Color(1,.49f,.06f);
                for(int j=0;j<144;j++)
                {
                    float a=j*Mathf.PI/72;
                    float r=radius*(layer==0?1:layer==1?1.15f:1.07f+.075f*Mathf.Cos(18*a));
                    line.SetPosition(j,new Vector3(Mathf.Cos(a)*r,Mathf.Sin(a)*r,0));
                }
            }
            root.gameObject.SetActive(false);
            return root;
        }

        static void Valley(Chapter8Kishkindha c)
        {
            RenderSettings.skybox=Asset<Material>("Art/Materials/Chapter1Ayodhya/Skybox_Ayodhya.mat");
            RenderSettings.fog=true;
            RenderSettings.fogMode=FogMode.ExponentialSquared;
            RenderSettings.fogColor=new Color(.85f,.75f,.59f);
            RenderSettings.fogDensity=.009f;
            RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=new Color(.69f,.78f,.93f);
            RenderSettings.ambientEquatorColor=new Color(.6f,.5f,.42f);
            RenderSettings.ambientGroundColor=new Color(.32f,.26f,.21f);
            var sun=new GameObject("Sunrise").AddComponent<Light>();
            sun.type=LightType.Directional;
            sun.transform.rotation=Quaternion.Euler(27,35,0);
            sun.color=new Color(1,.81f,.57f);
            sun.intensity=1.55f;
            sun.shadows=LightShadows.Soft;
            RenderSettings.sun=sun;
            var valley=new GameObject("Pampa and the hills of Kishkindha").transform;
            Part(valley,"Lake Pampa",PrimitiveType.Plane,new Vector3(0,-4,95),new Vector3(60,1,60),Mat("GodavariWater"));
            var random=new System.Random(81);
            for(int i=0;i<54;i++)
            {
                int side=i%2==0?1:-1;
                float z=i/2*11-40;
                float height=random.Next(18,48)+z*.06f;
                float x=side*random.Next(43,63);
                var rock=Forest(valley,"MossyBoulder",new Vector3(x,-10,z),height,i*43);
                var bounds=rock.GetComponentInChildren<Renderer>().bounds;
                rock.localScale=Vector3.Scale(rock.localScale,new Vector3(32/bounds.size.x,1,28/bounds.size.z));
                rock.position+=new Vector3(x-bounds.center.x,0,z-bounds.center.z);
                Forest(valley,"Tree_SalCanopy",new Vector3(x,height-13,z),random.Next(7,15),i*29);
                if(i%7==0) Forest(valley,"WaterfallCliff",new Vector3(side*40,-5,z),22,side*-90);
            }
            for(int k=0;k<3;k++)
            {
                var p=new Vector3(0,k==0?0:k==1?12:18,k*90);
                var island=new GameObject(new[]{"Pampa shore","Rishyamukha","Kishkindha gate"}[k]).transform;
                island.position=p;
                Part(island,"Hill",PrimitiveType.Cylinder,new Vector3(0,-16,0),new Vector3(26,15.9f,26),Mat("CliffRock"));
                Part(island,"Clearing",PrimitiveType.Cylinder,new Vector3(0,-.16f,0),new Vector3(27,.16f,27),Mat("ClearingEarth"));
                for(int j=0;j<20;j++)
                {
                    var radial=Quaternion.Euler(0,18*j,0)*Vector3.forward;
                    Forest(island,"MossyBoulder",p+radial*13-Vector3.up*(p.y+6),p.y+5.8f,j*51);
                    if(Mathf.Abs(radial.x)<.6f) continue;
                    Forest(island,j%3==0?"Tree_BanyanGiant":"Tree_MossyJungle",p+radial*11,8+j%6,j*47);
                    Forest(island,"FernCluster",p+radial*8,1.3f,j*11);
                }
                if(k==2)
                {
                    Forest(island,"ShrineRuins",p+Vector3.forward*8,8,180);
                    foreach(int side in new[]{-1,1})
                    {
                        var col=new Vector3(side*4,0,5);
                        Part(island,"Gate pillar",PrimitiveType.Cylinder,col+Vector3.up*3,new Vector3(1,3,1),Mat("CliffSandstone"));
                        for(int j=0;j<5;j++)
                            Part(island,"Gilded capital",PrimitiveType.Cylinder,col+Vector3.up*(5.4f+j*.26f),
                                Vector3.one*(2-.27f*j)+Vector3.up*(-1.86f+.27f*j),Mat("AltarGoldSeal"));
                    }
                }
            }
            Part(valley,"Vow altar",PrimitiveType.Cylinder,new Vector3(0,12.15f,90),new Vector3(1,.15f,1),Mat("AltarStone"));
            Part(valley,"Sacred flame",PrimitiveType.Sphere,new Vector3(0,12.46f,90),new Vector3(.34f,.55f,.34f),Mat("LanternFlame"));
        }

        public static void Stage(Chapter8Kishkindha c)
        {
            if(c.garland) return;
            var bones=c.hero.GetComponentsInChildren<Transform>(true);
            c.leftArm=bones.First(t=>t.name=="LeftUpperArm");
            c.forearm=bones.First(t=>t.name=="LeftLowerArm");
            c.neck=bones.First(t=>t.name=="Neck");
            c.garland=new GameObject("Gajapushpi garland").transform;
            c.garland.SetParent(c.sugriva,false);
            for(int i=0;i<32;i++)
            {
                float a=i*Mathf.PI/16;
                Part(c.garland,"Bloom",PrimitiveType.Sphere,new Vector3(.24f*Mathf.Sin(a),1.43f-.31f*Mathf.Cos(a),.22f+.05f*Mathf.Cos(a)),
                    Vector3.one*.079f,Mat(i%4==0?"AltarGoldSeal":"FlowerGarland"));
            }
            c.garland.gameObject.SetActive(false);
            c.arrow=new GameObject("Rama's arrow").transform;
            Part(c.arrow,"Shaft",PrimitiveType.Cylinder,Vector3.zero,new Vector3(.035f,.44f,.035f),Mat("AltarGoldSeal")).localRotation=Quaternion.Euler(90,0,0);
            Part(c.arrow,"Point",PrimitiveType.Sphere,Vector3.forward*.44f,new Vector3(.07f,.07f,.19f),Mat("LanternFlame"));
            c.arrow.gameObject.SetActive(false);
            EditorUtility.SetDirty(c);
        }

        [MenuItem("Project Ayodhya/Build Chapter 8 Alliance of Kishkindha")]
        public static void Build()
        {
            if(EditorApplication.isPlaying || SceneManager.GetSceneByPath(Path).isLoaded || AssetDatabase.LoadAssetAtPath<SceneAsset>(Path))
                throw new System.InvalidOperationException("Build requires Edit Mode and a new Chapter 8 scene path.");
            var previous=SceneManager.GetActiveScene();
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            try
            {
                var c=new GameObject("Chapter 8").AddComponent<Chapter8Kishkindha>();
                c.lens=new GameObject("Valley camera",typeof(AudioListener)).AddComponent<Camera>();
                c.lens.tag="MainCamera";
                c.lens.transform.position=new Vector3(0,2,-8);
                c.lens.nearClipPlane=.06f;
                c.sound=c.gameObject.AddComponent<AudioSource>();
                c.bell=Asset<AudioClip>("Art/UI/Abilities/Ready.wav");
                c.thunder=Asset<AudioClip>("Resources/VFX/GuardianThunder.wav");
                Valley(c);
                c.rama=Model("Player/Rama_Character","Rama",new Vector3(-.9f,0,-3.7f));
                c.lakshmana=Model("Characters/Lakshmana_Character","Lakshmana",new Vector3(1.1f,0,-4.3f));
                c.hero=Model("Characters/Hanuman_Character","Hanuman",Vector3.zero,180).GetComponent<HanumanAnimationDriver>();
                c.sugriva=Model("Characters/VanarSena/Vanar_Spearman","Sugriva",new Vector3(0,12,92),180,1.05f);
                c.vali=Model("Characters/VanarSena/Vanar_Captain","Vali",new Vector3(0,18,182),180,1.24f);
                Stage(c);
                c.halo=Wheel("Vayu aura",1.15f,new Vector3(0,1.46f,.6f));
                c.gate=Wheel("Wind passage",3,Vector3.zero);
                c.signal=Wheel("Beacon",1,new Vector3(-4,20,177.8f));
                c.wake=new GameObject("Wind trail").AddComponent<TrailRenderer>();
                c.wake.transform.SetParent(c.hero.transform,false);
                c.wake.transform.localPosition=Vector3.up;
                c.wake.sharedMaterial=Asset<Material>("Art/Chapter7/Radiance.mat");
                c.wake.startColor=new Color(1,.72f,.18f,.72f);
                c.wake.endColor=new Color(1,.28f,.02f,0);
                c.wake.time=.52f;
                c.wake.startWidth=.43f;
                c.wake.endWidth=0;
                c.wake.emitting=false;
                c.ascent=new[]{new Vector3(0,9,22),new Vector3(-10,17,43),new Vector3(8,23,65),new Vector3(0,19,85)};
                c.scouting=new[]{new Vector3(9,23,112),new Vector3(-9,30,135),new Vector3(6,26,154),new Vector3(0,24,175)};
                Chapter7Builder.CreateHud("Kishkindha HUD",out c.header,out c.caption,out c.controls,out c.shade);
                c.title=Object.Instantiate(c.header,c.shade.transform.parent);
                c.title.transform.SetAsFirstSibling();
                c.title.rectTransform.anchorMin=new Vector2(0,.215f);
                c.title.rectTransform.anchorMax=new Vector2(1,.4f);
                c.title.fontSizeMax=59;
                c.title.text="";
                if(!EditorSceneManager.SaveScene(scene,Path)) throw new System.IO.IOException(Path);
                c.quest=Chapter7Builder.RegisterChapter(c.gameObject,8,Name,"The Alliance of Kishkindha","ch8-alliance-of-kishkindha",
                    "Meet Hanuman at Pampa and carry the search for Sita into Kishkindha.",
                    "The trail left by Jatayu leads Rama and Lakshmana to Lake Pampa. High above its waters, a stranger watches from the cliffs. He is Hanuman, son of the wind and minister to an exiled king.\n\nFly as Hanuman through the mountain passes of Rishyamukha. Bring Rama to Sugriva, witness their pledge before the sacred fire and scout the gates where Vali stands guard.",
                    "Sugriva sends the Vanaras in search of Sita. Hanuman turns south.",
                    QuestObjectiveId.MeetHanumanAtPampa,new[]{"Meet Hanuman at Lake Pampa","Fly through the passes to Rishyamukha","Witness the pledge of friendship","Scout the gates of Kishkindha","Signal Sugriva","Begin the search for Sita"});
                if(!EditorSceneManager.SaveScene(scene)) throw new System.IO.IOException(Path);
            }
            finally
            {
                SceneManager.SetActiveScene(previous);
                EditorSceneManager.CloseScene(scene,true);
            }
        }
    }
}
