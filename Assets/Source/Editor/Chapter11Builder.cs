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
    public static class Chapter11Builder
    {
        const string Name="Chapter11_TheBridgeToLanka";
        const string Path="Assets/Scenes/"+Name+".unity";
        const string Island="Assets/Scenes/Lanka_GoldenKingdom.unity";

        static Vector3 At(float x,float z)=>new Vector3(x,0,Chapter11RamSetu.Shore+z);

        static Transform Boulder(Transform parent,Vector3 p,Vector3 size,int turn)
        {
            var root=new GameObject("Reef stone").transform;
            root.SetParent(parent,false);
            root.localPosition=p;
            var rock=Forest(root,"MossyBoulder",root.position,1,turn);
            var r=rock.GetComponentInChildren<Renderer>();
            var b=r.bounds;
            rock.position+=root.position-b.center;
            root.localScale=new Vector3(size.x/b.size.x,size.y/b.size.y,size.z/b.size.z);
            return root;
        }

        static Transform Seal(string label,Vector3 point)
        {
            var t=Wheel(label,1.25f,point);
            t.rotation=Quaternion.Euler(90,0,0);
            return t;
        }

        static void Causeway(Chapter11RamSetu c)
        {
            c.spans=new Transform[3];
            var random=new System.Random(117);
            for(int i=0;i<3;i++)
            {
                var span=c.spans[i]=new GameObject("Setu • "+(i+1)).transform;
                span.position=At(0,i*Chapter11RamSetu.Span);
                for(int j=0;j<10;j++)
                {
                    var row=new GameObject("Stone course").transform;
                    row.SetParent(span,false);
                    row.localPosition=new Vector3(0,-5,2+4*j);
                    for(int k=-1;k<=1;k++)
                    {
                        float w=k==0?3.6f:3.15f;
                        Part(row,"Paving",PrimitiveType.Cube,new Vector3(k*3.32f,-.42f,0),new Vector3(w,.84f,3.98f),Mat((j+k)%3==0?"ClearingSand":"CliffSandstone"));
                    }
                    foreach(int side in new[]{-1,1})
                    {
                        Boulder(row,new Vector3(side*4.45f,-1.04f,0),new Vector3(3.1f,random.Next(23,33)*.1f,5.6f),random.Next(360));
                        if(j%4!=0) continue;
                        var foot=new Vector3(side*4.42f,.15f,0);
                        Part(row,"Standard",PrimitiveType.Cylinder,foot+Vector3.up*1.45f,new Vector3(.11f,1.55f,.11f),Mat("BridgeLogWood"));
                        Part(row,"Pennant",PrimitiveType.Cube,foot+new Vector3(side*.68f,2.5f,0),new Vector3(1.38f,.77f,.055f),Mat("LanternFlame")).localRotation=Quaternion.Euler(0,side*18,0);
                        Part(row,"Finial",PrimitiveType.Sphere,foot+Vector3.up*3,Vector3.one*.29f,Mat("AltarGoldSeal"));
                    }
                    Boulder(row,Vector3.down*1.48f,new Vector3(10.5f,2.8f,5.6f),random.Next(360));
                }
                span.gameObject.SetActive(false);
            }
        }

        static void Coast(Chapter11RamSetu c,Transform world)
        {
            var ocean=world.GetComponentsInChildren<Transform>(true).First(t=>t.name=="Ocean");
            ocean.localScale=new Vector3(1500,1,1500);
            ocean.position=new Vector3(0,-2.35f,-150);
            RenderSettings.fog=true;
            RenderSettings.fogMode=FogMode.ExponentialSquared;
            RenderSettings.fogDensity=.005f;
            RenderSettings.fogColor=new Color(.82f,.77f,.66f);
            var beach=new GameObject("Southern shore").transform;
            Part(beach,"Sand bank",PrimitiveType.Cube,At(0,-16)+Vector3.down*1.5f,new Vector3(45,3,32),Mat("ClearingSand"));
            for(int i=0;i<28;i++)
            {
                int side=i%2==0?-1:1;
                var p=At(side*(23+i%4),-32+i*1.35f);
                Boulder(beach,p,new Vector3(7,5+i%5,8),i*37);
                if(i%3==0) Forest(beach,"Tree_SalCanopy",p,11,i*17);
                if(i<12) Forest(beach,"Tree_SalCanopy",At(4*i-22,-27),10+i%4,i*29);
                if(i%2==0) Forest(beach,"FernCluster",At(side*19,-24+i),1.4f);
                if(i<14) Boulder(beach,At(side*(16+i%5*5),5+8*i),new Vector3(9,4+i%6,10),i*77);
            }
            Causeway(c);
            c.stones=new[]{Boulder(beach,At(-14,-9)+Vector3.up*.56f,new Vector3(1.65f,1.22f,1.55f),16),
                Boulder(beach,At(14,-9)+Vector3.up*.56f,new Vector3(1.7f,1.23f,1.56f),77)};
            c.hero=Model("Characters/Hanuman_Character","Hanuman",At(0,-21)).GetComponent<HanumanAnimationDriver>();
            c.animator=c.hero.GetComponent<Animator>();
            c.leftArm=c.hero.GetComponentsInChildren<Transform>(true).First(t=>t.name=="LeftUpperArm");
            c.army=new GameObject("Vanara Sena").transform;
            c.army.position=At(0,-13);
            c.rama=Model("Player/Rama_Character","Shri Ram",At(-1,-13),180);
            c.rama.SetParent(c.army,true);
            Model("Characters/Lakshmana_Character","Lakshmana",At(1,-13),180).SetParent(c.army,true);
            const string Sena="Characters/VanarSena/Vanar_";
            for(int i=0;i<12;i++)
                Model(Sena+(i%3==0?"Spearman":"Scout"),"Vanara",At((i%2==0?-1:1)*(2+i%3*.72f),-15-i/2*1.6f)).SetParent(c.army,true);
            c.builders=new GameObject("Setu builders").transform;
            c.builders.position=At(0,-2);
            Model(Sena+"Captain","Nala",At(-2.6f,-2)).SetParent(c.builders,true);
            Model(Sena+"BoulderBearer","Nila",At(2.6f,-2)).SetParent(c.builders,true);
            c.foes=new Transform[3];
            for(int i=0;i<3;i++)
            {
                var enemy=c.foes[i]=Model("Enemies/Rakshasa_Enemy","Raider",At(0,44),180);
                foreach(var bar in enemy.GetComponentsInChildren<Canvas>(true)) bar.gameObject.SetActive(false);
                enemy.gameObject.SetActive(false);
            }
            c.marker=Seal("Task",Vector3.zero);
            c.pulse=Seal("Gada strike",Vector3.zero);
            c.seals=new[]{Seal("West signal",At(-3,55)+Vector3.up*.14f),Seal("East signal",At(3,78)+Vector3.up*.14f)};
            c.lens.transform.position=At(0,-29)+Vector3.up*6;
            c.lens.transform.LookAt(c.hero.transform.position+Vector3.up);
        }

        [MenuItem("Project Ayodhya/Build Chapter 11 The Bridge to Lanka")]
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
                var c=new GameObject("Chapter 11").AddComponent<Chapter11RamSetu>();
                c.lens=roots.Select(o=>o.GetComponent<Camera>()).First(cam=>cam);
                c.lens.nearClipPlane=.08f;
                if(!c.lens.GetComponent<AudioListener>()) c.lens.gameObject.AddComponent<AudioListener>();
                c.sound=c.gameObject.AddComponent<AudioSource>();
                c.bell=Asset<AudioClip>("Art/UI/Abilities/Ready.wav");
                c.crash=Asset<AudioClip>("Resources/VFX/GuardianThunder.wav");
                Coast(c,roots.First(o=>o.name.StartsWith("Lanka •")).transform);
                Chapter7Builder.CreateHud("Ram Setu",out c.header,out c.caption,out c.controls,out c.shade);
                c.quest=Chapter7Builder.RegisterChapter(c.gameObject,11,Name,"The Bridge to Lanka","ch11-the-bridge-to-lanka",
                    "Build Ram Setu with the Vanara Sena and lead the crossing.",
                    "Hanuman has returned from Lanka with Sita’s Chudamani. Between Shri Ram and the golden city lies the ocean. On the southern shore, Nala and Nila gather the Vanara Sena.\n\nCarry the foundation stones, guard the builders against Rakshasas and signal the crews to complete Ram Setu. Lead the army across the sea.",
                    "The army stands before Lanka. The battle at the gates awaits.",
                    QuestObjectiveId.ReportToRama,new[]{"Return the Chudamani to Shri Ram","Bring two stones to the shore","Defend Nala and Nila","Signal both work crews","Lead the army across Ram Setu"});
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
