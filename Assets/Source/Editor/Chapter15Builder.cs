using System.Linq;
using Source.Interaction;
using Source.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static Source.Editor.Chapter8Builder;

namespace Source.Editor
{
    public static class Chapter15Builder
    {
        const string Name="Chapter15_TheCoronation";
        const string Path="Assets/Scenes/"+Name+".unity";
        const string Island="Assets/Scenes/Lanka_GoldenKingdom.unity";

        static Transform Actor(string path,string label,Vector3 p,float yaw=0,Transform parent=null)
        {
            var t=Model(path,label,p,yaw);
            t.SetParent(parent,true);
            foreach(var script in t.GetComponentsInChildren<MonoBehaviour>(true)) if(script) script.enabled=false;
            foreach(var ui in t.GetComponentsInChildren<Canvas>(true)) ui.gameObject.SetActive(false);
            foreach(var rb in t.GetComponentsInChildren<Rigidbody>(true)) rb.isKinematic=true;
            foreach(var anim in t.GetComponentsInChildren<Animator>(true)) anim.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            return t;
        }

        static void Court(Chapter15Coronation c)
        {
            var gold=Mat("AltarGoldSeal");
            c.palace=Model("Environment/Ayodhya_Palace","Ayodhya",Vector3.zero);
            Actor("Characters/GuruVashishtha_Character","Vashishtha",new Vector3(-1.65f,1.95f,22),145,c.palace);
            Actor("Characters/Hanuman_Character","Hanuman",new Vector3(2.65f,1.2f,18),-35,c.palace);
            Actor("Characters/Lakshmana_Character","Lakshmana",new Vector3(-2.65f,1.2f,18),35,c.palace);
            c.flames=new Transform[3];
            for(int i=0;i<3;i++)
            {
                var lamp=new GameObject("Lamp of remembrance "+(i+1)).transform;
                lamp.SetParent(c.palace,false);
                lamp.localPosition=new Vector3(i==1?1.65f:-1.65f,1.2f,7+i*4);
                Part(lamp,"Foot",PrimitiveType.Cylinder,Vector3.up*.06f,new Vector3(.58f,.06f,.58f),gold);
                Part(lamp,"Stem",PrimitiveType.Cylinder,Vector3.up*.4f,new Vector3(.14f,.32f,.14f),gold);
                Part(lamp,"Bowl",PrimitiveType.Sphere,Vector3.up*.71f,new Vector3(.63f,.18f,.63f),gold);
                var flame=c.flames[i]=Part(lamp,"Sacred flame",PrimitiveType.Sphere,Vector3.up*.86f,
                    new Vector3(.15f,.38f,.15f),Mat("LanternFlame"));
                var light=flame.gameObject.AddComponent<Light>();
                light.color=new Color(1,.48f,.09f);
                light.range=3;
                light.intensity=2;
                flame.gameObject.SetActive(false);
            }
            c.palace.gameObject.SetActive(false);
            c.crown=new GameObject("Solar diadem").transform;
            c.crown.SetParent(c.rama.GetComponentsInChildren<Transform>().First(t=>t.name=="Head"),false);
            for(int j=0;j<3;j++)
            {
                float width=.33f-.07f*j;
                Part(c.crown,"Gold fillet",PrimitiveType.Cylinder,Vector3.up*j*.059f,
                    new Vector3(width,.035f,width),gold);
            }
            for(int j=0;j<12;j++)
            {
                var radial=Quaternion.Euler(0,j*30,0)*Vector3.forward;
                Part(c.crown,"Lotus petal",PrimitiveType.Sphere,radial*.134f+Vector3.up*.063f,
                    new Vector3(.052f,j%2==0?.18f:.12f,.052f),gold);
            }
            Part(c.crown,"Sun jewel",PrimitiveType.Sphere,new Vector3(0,.041f,.164f),Vector3.one*.061f,Mat("HavanEmbers"));
            c.crown.gameObject.SetActive(false);
        }

        [MenuItem("Project Ayodhya/Build Chapter 15 The Coronation")]
        public static void Build()
        {
            if(Application.isPlaying || SceneManager.GetSceneByPath(Island).isLoaded || AssetDatabase.LoadAssetAtPath<SceneAsset>(Path))
                throw new System.InvalidOperationException("Close Lanka, exit Play Mode and use an unused scene path.");
            var previous=SceneManager.GetActiveScene();
            var scene=EditorSceneManager.OpenScene(Island,OpenSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            try
            {
                var roots=scene.GetRootGameObjects();
                var c=new GameObject("Chapter 15").AddComponent<Chapter15Coronation>();
                c.lanka=roots.First(o=>o.name.StartsWith("Lanka •")).transform;
                var nodes=c.lanka.GetComponentsInChildren<Transform>(true);
                nodes.First(t=>t.name=="Sita in Ashoka Vatika").gameObject.SetActive(false);
                nodes.First(t=>t.name=="Ocean").localScale*=4;
                c.lens=roots.Select(o=>o.GetComponent<Camera>()).First(cam=>cam);
                c.lens.nearClipPlane=.05f;
                c.lens.farClipPlane=900;
                c.lens.fieldOfView=54;
                if(!c.lens.GetComponent<AudioListener>()) c.lens.gameObject.AddComponent<AudioListener>();
                c.sound=c.gameObject.AddComponent<AudioSource>();
                c.bell=Asset<AudioClip>("Art/UI/Abilities/Ready.wav");
                var garden=new Vector3(-83.5f,15.25f,-81.25f);
                c.sita=Actor("Characters/Sita_Character","Sita",garden,180);
                c.rama=Actor("Player/Rama_Character","Rama",garden+Vector3.back*14);
                c.lens.transform.position=garden+new Vector3(4,6,-10);
                c.lens.transform.LookAt(garden+Vector3.up);
                Part(c.lanka,"Lotus walk",PrimitiveType.Cube,garden+new Vector3(0,-.25f,-7),
                    new Vector3(5,.5f,18),Mat("CliffSandstone")).position=garden+new Vector3(0,-.25f,-7);
                Actor("Characters/Hanuman_Character","Messenger",garden+new Vector3(-2,0,-2),125,c.lanka);
                c.marker=Wheel("Approach",.76f,Vector3.zero);
                c.marker.rotation=Quaternion.Euler(90,0,0);
                c.ship=Object.Instantiate(Asset<GameObject>("Art/Chapter6/PushpakaVimana_Mobile.fbx")).transform;
                c.ship.position=new Vector3(0,44,150);
                c.ship.gameObject.SetActive(false);
                c.gates=new[]{Wheel("Ocean",9,new Vector3(-16,52,240)),Wheel("Bridge",9,new Vector3(19,34,340)),
                    Wheel("Sarayu",9,new Vector3(-9,54,440))};
                RenderSettings.fogDensity=.004f;
                Court(c);
                Chapter7Builder.CreateHud("Homecoming",out c.header,out c.caption,out c.controls,out c.fade);
                if(!EditorSceneManager.SaveScene(scene,Path,true)) throw new System.IO.IOException(Path);
                AssetDatabase.ImportAsset(Path,ImportAssetOptions.ForceSynchronousImport);
                c.quest=Chapter7Builder.RegisterChapter(c.gameObject,15,Name,"The Coronation","ch15-coronation",
                    "Reunite with Sita and return to Ayodhya.",
                    "The gates of Lanka stand open. Under the trees of Ashoka Vatika, Sita waits with the ring that carried Rama’s promise across the sea.\n\nWalk to her as Rama, guide Pushpak home through three sun seals, and light the lamps of remembrance in Ayodhya. At the end of the hall, Guru Vashishtha waits with the crown of the Solar Dynasty.",
                    "Rama and Sita return to Ayodhya. The people welcome their king and queen, and a new reign begins.",
                    QuestObjectiveId.ReuniteInAshoka,new[]{"Rejoin Sita in Ashoka Vatika","Guide Pushpak through three sun seals",
                        "Light the three lamps of Ayodhya","Accept the crown beside Sita"});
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
