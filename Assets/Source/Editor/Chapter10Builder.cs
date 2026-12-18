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
    public static partial class Chapter10Builder
    {
        const string Name="Chapter10_TheGardenOfAshoka";
        const string Path="Assets/Scenes/"+Name+".unity";
        const string Island="Assets/Scenes/Lanka_GoldenKingdom.unity";
        static Vector3 Roof(float x,float z)=>new Vector3(x,22,z);
        static Material Finish(string id)=>Asset<Material>("Art/Environment/Lanka/Materials/"+id+".mat");

        static Transform Terrace(string name,Vector3 top,float w,float length)
        {
            var frame=new GameObject(name).transform;
            frame.position=top;
            var gold=Finish("Antique_Gold");
            var stone=Finish("Black_Stone");
            var deck=Part(frame,"Walkway",PrimitiveType.Cube,Vector3.down*.25f,new Vector3(w,.5f,length),Finish("Sandstone"));
            bool along=w<length;
            var axis=along?Vector3.forward:Vector3.right;
            var side=along?Vector3.right:Vector3.forward;
            float span=Mathf.Max(w,length), width=Mathf.Min(w,length);
            Part(frame,"Cornice",PrimitiveType.Cube,Vector3.down*.6f,new Vector3(w+.28f,.25f,length+.28f),gold);
            foreach(int sign in new[]{-1,1})
            {
                var edge=sign*side*(width/2-.18f);
                Part(frame,"Border",PrimitiveType.Cube,edge,axis*span+side*.34f+Vector3.up*.04f,stone);
                Part(frame,"Inlay",PrimitiveType.Cube,edge+Vector3.up*.023f,axis*span+side*.095f+Vector3.up*.012f,gold);
                if(width<6) continue;
                for(float t=-span/2+2;t<span/2;t+=8)
                {
                    var p=edge+t*axis;
                    if(along?p.z>-36:Mathf.Abs(p.x)<7 || Mathf.Abs(p.x+48)<7) continue;
                    Part(frame,"Pier",PrimitiveType.Cylinder,p-Vector3.up*10,new Vector3(1.4f,10,1.4f),stone);
                    Part(frame,"Lamp base",PrimitiveType.Cylinder,p,new Vector3(.63f,.5f,.63f),gold);
                    Part(frame,"Lamp",PrimitiveType.Sphere,p+Vector3.up*.65f,new Vector3(.38f,.55f,.38f),Finish("Vatika_Lamp_Glow"));
                }
            }
            return deck;
        }

        static Transform Guard(Vector3 p)
        {
            var g=Model("Enemies/Rakshasa_Enemy","Lanka watch",p);
            foreach(var canvas in g.GetComponentsInChildren<Canvas>(true)) canvas.gameObject.SetActive(false);
            return g;
        }

        static void Watch(Chapter10Ashoka c)
        {
            var lanes=new[]{Roof(0,-55),Roof(0,-43),Roof(-17,-29),Roof(17,-29),Roof(-48,-47),Roof(-48,-63),Roof(-48,-77)};
            c.guards=new Transform[lanes.Length];
            c.patrolEnds=new Vector3[lanes.Length];
            for(int i=0;i<lanes.Length;i++)
            {
                var offset=(i==2 || i==3?Vector3.forward:Vector3.right)*5;
                var g=c.guards[i]=Guard(lanes[i]-offset);
                c.patrolEnds[i]=lanes[i]+offset;
                var line=new GameObject("Sight boundary").AddComponent<LineRenderer>();
                line.transform.SetParent(g,false);
                line.transform.localScale=Vector3.one/g.localScale.x;
                line.useWorldSpace=false;
                line.loop=true;
                line.sharedMaterial=Asset<Material>("Art/Chapter7/Radiance.mat");
                line.startColor=line.endColor=new Color(1,.045f,.01f,.91f);
                line.widthMultiplier=.13f;
                line.positionCount=26;
                line.SetPosition(0,Vector3.up*.12f);
                for(int j=0;j<=24;j++)
                    line.SetPosition(j+1,Vector3.up*.12f+Quaternion.Euler(0,(j/12f-1)*Chapter10Ashoka.HalfAngle,0)*Vector3.forward*Chapter10Ashoka.Sight);
            }
        }

        static void Route(Chapter10Ashoka c,Transform world)
        {
            var nodes=world.GetComponentsInChildren<Transform>(true);
            nodes.First(t=>t.name=="Ashoka Vatika Blender Garden").localScale=Vector3.one*100;
            c.sita=nodes.First(t=>t.name=="Sita in Ashoka Vatika");
            c.sita.SetPositionAndRotation(new Vector3(-83.5f,15.25f,-81.25f),Quaternion.Euler(0,180,0));
            c.gardenStart=c.sita.position+Vector3.back*14;
            c.paths=new[]{
                Terrace("South rampart",Roof(0,-51),12,44),
                Terrace("Royal terrace",Roof(0,-29)+Vector3.up*.01f,108,12),
                Terrace("Western rampart",Roof(-48,-62),12,66),
                Terrace("Lotus walk",c.sita.position+Vector3.back*7,5,18)};
            c.hero=Model("Characters/Hanuman_Character","Hanuman",Roof(0,-69)).GetComponent<HanumanAnimationDriver>();
            c.animator=c.hero.GetComponent<Animator>();
            Watch(c);
            c.marker=Wheel("Destination",1.48f,Roof(0,-29));
            c.marker.rotation=Quaternion.Euler(90,0,0);
            c.marker.gameObject.SetActive(true);
            var gold=Finish("Antique_Gold");
            var red=Finish("Royal_Red");
            c.clues=new[]{new GameObject("Watch orders").transform,new GameObject("Flower basket").transform};
            for(int i=0;i<2;i++)
            {
                var t=c.clues[i];
                t.position=Roof(i==0?-35:35,-29);
                Part(t,"Plinth",PrimitiveType.Cylinder,Vector3.up*.45f,new Vector3(1,.45f,1),red);
                Part(t,"Tray",PrimitiveType.Cylinder,Vector3.up*.91f,new Vector3(1.3f,.06f,1.3f),gold);
                if(i==0) Part(t,"Orders",PrimitiveType.Cylinder,Vector3.up*1.1f,new Vector3(.28f,.55f,.28f),Finish("Sandstone")).localRotation=Quaternion.Euler(0,25,90);
                else for(int j=0;j<9;j++) Part(t,"Blossom",PrimitiveType.Sphere,Vector3.up*1.06f+Quaternion.Euler(0,40*j,0)*Vector3.forward*.36f,Vector3.one*.31f,Finish("Ashoka_Blossom"));
            }
            c.gate=Roof(-48,-90);
            var door=new GameObject("Vatika passage").transform;
            door.position=c.gate+Vector3.back*3;
            foreach(int s in new[]{-1,1})
            {
                var p=Vector3.right*2.7f*s;
                Part(door,"Column",PrimitiveType.Cylinder,p+Vector3.up*2,new Vector3(.65f,2,.65f),gold);
                Part(door,"Finial",PrimitiveType.Sphere,p+Vector3.up*4.6f,Vector3.one,gold);
            }
            Part(door,"Lintel",PrimitiveType.Cube,Vector3.up*4,new Vector3(7,.55f,1),red);
            c.alarmGuard=Guard(c.sita.position+Vector3.back*9);
            c.alarmGuard.gameObject.SetActive(false);
            c.ring=Wheel("Rama’s signet",.105f,c.sita.position);
            foreach(var line in c.ring.GetComponentsInChildren<LineRenderer>(true)) line.widthMultiplier=.018f;
            Part(c.ring,"Seal",PrimitiveType.Sphere,Vector3.up*.1f,new Vector3(.1f,.06f,.08f),gold);
            c.jewel=Part(null,"Chudamani",PrimitiveType.Sphere,c.sita.position+new Vector3(0,1.25f,-.52f),new Vector3(.16f,.21f,.12f),gold);
            Part(c.jewel,"Ruby",PrimitiveType.Sphere,Vector3.back*.36f,Vector3.one*.7f,red);
            c.jewel.gameObject.SetActive(false);
            c.lens.transform.position=c.hero.transform.position+new Vector3(0,10,-8);
            c.lens.transform.LookAt(c.hero.transform.position);
        }

        [MenuItem("Project Ayodhya/Build Chapter 10 The Garden of Ashoka")]
        public static void Build()
        {
            if(EditorApplication.isPlaying || SceneManager.GetSceneByPath(Island).isLoaded || AssetDatabase.LoadAssetAtPath<SceneAsset>(Path))
                throw new System.InvalidOperationException("Exit Play Mode, close Lanka and use an unused chapter path.");
            var previous=SceneManager.GetActiveScene();
            var scene=EditorSceneManager.OpenScene(Island,OpenSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            try
            {
                var roots=scene.GetRootGameObjects();
                var c=new GameObject("Chapter 10").AddComponent<Chapter10Ashoka>();
                c.lens=roots.Select(o=>o.GetComponent<Camera>()).First(cam=>cam);
                c.lens.nearClipPlane=.06f;
                if(!c.lens.GetComponent<AudioListener>()) c.lens.gameObject.AddComponent<AudioListener>();
                c.sound=c.gameObject.AddComponent<AudioSource>();
                c.bell=Asset<AudioClip>("Art/UI/Abilities/Ready.wav");
                c.alarm=Asset<AudioClip>("Resources/VFX/GuardianThunder.wav");
                Route(c,roots.First(o=>o.name.StartsWith("Lanka •")).transform);
                Chapter7Builder.CreateHud("Ashoka",out c.header,out c.caption,out c.controls,out c.shade);
                c.quest=Chapter7Builder.RegisterChapter(c.gameObject,10,Name,"The Garden of Ashoka","ch10-garden-of-ashoka",
                    "Slip past the watch and carry Rama’s ring to Sita.",
                    "Beyond the sea, Hanuman stands alone on the ramparts of golden Lanka. Somewhere within these walls, Sita waits for word of Rama.\n\nUse Anima to pass unseen. Search the royal terraces for clues, enter Ashoka Vatika and earn Sita’s trust with the ring entrusted to you.",
                    "With Sita’s Chudamani in his care, Hanuman must escape the city.",
                    QuestObjectiveId.EnterLankaUnseen,new[]{"Cross the southern rampart","Investigate both terraces","Enter Ashoka Vatika","Approach Sita","Deliver Rama’s ring","Receive the Chudamani"});
                AddLankaDahan(c);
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
