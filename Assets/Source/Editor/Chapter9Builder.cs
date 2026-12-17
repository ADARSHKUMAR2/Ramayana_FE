using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Source.UI;
using Source.Player;
using Source.Interaction;
using static Source.Editor.Chapter8Builder;

namespace Source.Editor
{
    public static class Chapter9Builder
    {
        const string Name="Chapter9_TheGreatLeap";
        const string Path="Assets/Scenes/"+Name+".unity";
        const string Island="Assets/Scenes/Lanka_GoldenKingdom.unity";

        static Transform Rock(Transform parent,Vector3 top,float width)
        {
            var rock=Forest(parent,"MossyBoulder",new Vector3(top.x,-10,top.z),top.y+10);
            var renderer=rock.GetComponentInChildren<Renderer>();
            Vector3 size=renderer.bounds.size;
            rock.localScale=Vector3.Scale(rock.localScale,new Vector3(width/size.x,1,width/size.z));
            var bounds=renderer.bounds;
            rock.position+=top-new Vector3(bounds.center.x,bounds.max.y,bounds.center.z);
            return rock;
        }

        static Transform Shelf(Vector3 p)
        {
            var root=new GameObject("Cliff landing").transform;
            root.position=p;
            Rock(root,p-Vector3.up*.25f,10);
            Part(root,"Sandstone rim",PrimitiveType.Cylinder,Vector3.down*.46f,new Vector3(8.1f,.4f,8.1f),Mat("CliffSandstone"));
            Part(root,"Trail",PrimitiveType.Cylinder,Vector3.down*.08f,new Vector3(8,.08f,8),Mat("TrailEarth"));
            for(int j=0;j<8;j++)
            {
                var edge=Quaternion.Euler(0,j*45,0)*Vector3.forward;
                Rock(root,p+edge*3-Vector3.up*(.35f+j%3*.35f),2.6f);
            }
            Forest(root,"FernCluster",p+Vector3.right*3.45f,.72f);
            return root;
        }

        static Transform Vortex(Vector3 p,bool storm)
        {
            var root=Wheel(storm?"Storm":"Shadow seal",storm?4.7f:3.6f,p);
            Color color=storm?new Color(1,.09f,.015f):new Color(.69f,.23f,1);
            foreach(var line in root.GetComponentsInChildren<LineRenderer>(true))
                line.startColor=line.endColor=color;
            for(int i=0;i<4;i++)
            {
                var path=new GameObject("Spiral").AddComponent<LineRenderer>();
                path.transform.SetParent(root,false);
                path.useWorldSpace=false;
                path.sharedMaterial=Asset<Material>("Art/Chapter7/Radiance.mat");
                path.startWidth=storm?.65f:.28f;
                path.endWidth=.04f;
                path.startColor=color;
                path.endColor=new Color(1,.8f,.53f,.25f);
                path.positionCount=40;
                for(int j=0;j<40;j++)
                {
                    float u=j/39f, a=i*Mathf.PI/2+u*5;
                    float radius=u*(storm?4.7f:3.6f);
                    path.SetPosition(j,new Vector3(Mathf.Cos(a)*radius,Mathf.Sin(a)*radius,1-u));
                }
            }
            root.gameObject.SetActive(storm);
            return root;
        }

        static void Coast(Chapter9GreatLeap c,Transform world)
        {
            var ocean=world.GetComponentsInChildren<Transform>(true).First(t=>t.name=="Ocean");
            ocean.localScale=new Vector3(2800,1,2800);
            ocean.position=new Vector3(0,-8,-400);
            RenderSettings.fog=true;
            RenderSettings.fogMode=FogMode.ExponentialSquared;
            RenderSettings.fogDensity=.0039f;
            RenderSettings.fogColor=new Color(.76f,.74f,.68f);
            var coast=new GameObject("Southern shore").transform;
            c.ledges=new[]{Shelf(new Vector3(0,3,-850)),Shelf(new Vector3(-3,4.5f,-839)),
                Shelf(new Vector3(2,6,-828)),Shelf(new Vector3(0,7.5f,-817))};
            var start=c.ledges[0].position;
            Model("Characters/VanarSena/Vanar_Scout","Scout",start+new Vector3(-2,0,-1),45);
            Model("Characters/VanarSena/Vanar_Captain","Captain",start+new Vector3(2,0,-1),-45);
            var random=new System.Random(912);
            for(int i=0;i<64;i++)
            {
                int side=i%2==0?-1:1;
                var p=new Vector3(side*random.Next(47,99),random.Next(1,26),-868+i*12);
                if(i<6) p.x=side*19;
                Rock(coast,p,random.Next(13,28));
                if(i%3==0 || i<6)
                    Forest(coast,"Tree_SalCanopy",p-Vector3.up*1.8f,random.Next(7,14),i*71);
            }
            c.landing=Shelf(new Vector3(0,3,-94));
            c.beacon=Wheel("Landing seal",2,Vector3.zero);
            c.beacon.rotation=Quaternion.Euler(90,0,0);
            c.beacon.gameObject.SetActive(true);
            c.passages=new[]{
                Wheel("Ocean wind I",3.6f,new Vector3(0,16,-750)),
                Wheel("Ocean wind II",3.6f,new Vector3(-14,27,-668)),
                Wheel("Ocean wind III",3.6f,new Vector3(13,18,-580)),
                Wheel("Ocean wind IV",3.6f,new Vector3(-8,32,-496)),
                Wheel("Ocean wind V",3.6f,new Vector3(14,20,-410)),
                Vortex(new Vector3(-12,15,-327),false),
                Vortex(new Vector3(11,33,-250),false),
                Vortex(new Vector3(0,25,-165),false)};
            c.storms=new[]{Vortex(new Vector3(-7,21,-702),true),Vortex(new Vector3(0,23,-622),true),
                Vortex(new Vector3(3,25,-539),true),Vortex(new Vector3(5,26,-454),true),
                Vortex(new Vector3(0,18,-370),true),Vortex(new Vector3(0,24,-290),true),
                Vortex(new Vector3(6,28,-206),true)};
            c.hero=Model("Characters/Hanuman_Character","Hanuman",start).GetComponent<HanumanAnimationDriver>();
            c.animator=c.hero.GetComponent<Animator>();
            var bones=c.hero.GetComponentsInChildren<Transform>(true);
            c.arm=bones.First(t=>t.name=="LeftUpperArm");
            c.elbow=bones.First(t=>t.name=="LeftLowerArm");
            c.neck=bones.First(t=>t.name=="Neck");
            c.wake=new GameObject("Vayu trail").AddComponent<TrailRenderer>();
            c.wake.transform.SetParent(c.hero.transform,false);
            c.wake.transform.localPosition=Vector3.up;
            c.wake.sharedMaterial=Asset<Material>("Art/Chapter7/Radiance.mat");
            c.wake.startColor=new Color(1,.77f,.2f,.65f);
            c.wake.endColor=new Color(1,.31f,.04f,0);
            c.wake.startWidth=.45f;
            c.wake.endWidth=0;
            c.wake.time=.4f;
            c.wake.emitting=false;
            c.lens.transform.position=start+new Vector3(0,5,-8);
            c.lens.transform.LookAt(start+Vector3.up);
        }

        [MenuItem("Project Ayodhya/Build Chapter 9 The Great Leap")]
        public static void Build()
        {
            if(EditorApplication.isPlaying || SceneManager.GetSceneByPath(Island).isLoaded || AssetDatabase.LoadAssetAtPath<SceneAsset>(Path))
                throw new System.InvalidOperationException("Exit Play Mode, close the Lanka source and use an unused chapter path.");
            var previous=SceneManager.GetActiveScene();
            var scene=EditorSceneManager.OpenScene(Island,OpenSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            try
            {
                var roots=scene.GetRootGameObjects();
                var c=new GameObject("Chapter 9").AddComponent<Chapter9GreatLeap>();
                c.lens=roots.Select(o=>o.GetComponent<Camera>()).First(cam=>cam);
                c.lens.nearClipPlane=.08f;
                if(!c.lens.GetComponent<AudioListener>()) c.lens.gameObject.AddComponent<AudioListener>();
                c.sound=c.gameObject.AddComponent<AudioSource>();
                c.chime=Asset<AudioClip>("Art/UI/Abilities/Ready.wav");
                c.impact=Asset<AudioClip>("Resources/VFX/GuardianThunder.wav");
                Coast(c,roots.First(o=>o.name.StartsWith("Lanka •")).transform);
                Chapter7Builder.CreateHud("Ocean crossing",out c.header,out c.caption,out c.controls,out c.fade);
                c.quest=Chapter7Builder.RegisterChapter(c.gameObject,9,Name,"The Great Leap","ch9-the-great-leap",
                    "Climb Mount Mahendra and cross the sea as Hanuman.",
                    "At the southern shore, the Vanaras find their path cut short by the sea. Somewhere beyond the horizon, Sita waits in Lanka. Hanuman steps forward.\n\nTake control of Hanuman. Leap between the cliffs of Mount Mahendra, gather the wind and fly beyond the breakers. Evade the storms, shatter the shadow seals and descend unseen on the golden island.",
                    "Hanuman has crossed the sea. Beyond the gates of Lanka, his search for Sita begins.",
                    QuestObjectiveId.ClimbMahendra,new[]{"Climb the three ledges of Mount Mahendra","Gather the wind and launch","Navigate five ocean passages","Dash through three shadow seals","Land on the coast of Lanka"});
                if(!EditorSceneManager.SaveScene(scene,Path,true)) throw new System.IO.IOException(Path);
            }
            finally
            {
                SceneManager.SetActiveScene(previous);
                EditorSceneManager.CloseScene(scene,true);
            }
        }
    }
}
