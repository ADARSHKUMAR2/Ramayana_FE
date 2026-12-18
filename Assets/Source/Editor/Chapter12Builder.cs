using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Source.UI;
using Source.Interaction;
using static Source.Editor.Chapter8Builder;

namespace Source.Editor
{
    public static class Chapter12Builder
    {
        const string Name="Chapter12_TheBattleForLanka";
        const string Path="Assets/Scenes/"+Name+".unity";
        const string Island="Assets/Scenes/Lanka_GoldenKingdom.unity";
        const string Sena="Characters/VanarSena/Vanar_";
        static Vector3 P(float x,float z)=>new Vector3(x,0,-135+z);

        static Transform Actor(string prefab,string label,float x,float z,bool enemy=false,float size=1)
        {
            var t=Model(prefab,label,P(x,z),enemy?180:0,size);
            foreach(var bar in t.GetComponentsInChildren<Canvas>(true)) bar.gameObject.SetActive(false);
            foreach(var rb in t.GetComponentsInChildren<Rigidbody>(true)) rb.isKinematic=true;
            foreach(var a in t.GetComponentsInChildren<Animator>()) a.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            return t;
        }

        static void Stage(Chapter12Battle c)
        {
            var field=new GameObject("Lanka • Gate approach").transform;
            field.position=P(0,0);
            void Block(string name,Vector3 p,Vector3 size,string mat)=>
                Part(field,name,PrimitiveType.Cube,p,size,Mat(mat));
            Block("Marching ground",Vector3.down*2,new Vector3(60,4,84),"ClearingEarth");
            Block("Processional road",Vector3.down*.09f,new Vector3(19,.2f,80),"CliffSandstone");
            foreach(int side in new[]{-1,1})
            {
                for(int i=0;i<10;i++)
                {
                    var basePoint=new Vector3(side*20,0,i*6-25);
                    Block("Parapet",basePoint,new Vector3(2,2,6),"AltarStone");
                    Block("Coping",basePoint+Vector3.up,new Vector3(2.3f,.22f,6),"AltarGoldSeal");
                    Part(field,"Spear",PrimitiveType.Cylinder,basePoint+Vector3.up*3,new Vector3(.13f,3,.13f),Mat("BridgeLogWood"));
                    Block("War banner",basePoint+new Vector3(0,4,1),new Vector3(.06f,1.7f,2),i<5?"LanternFlame":"HavanEmbers");
                    Forest(field,"MossyBoulder",P(side*25,i*7-28),3+i%5,i*41);
                }
                Block("Rampart",new Vector3(side*17,3,26),new Vector3(22,8,4),"AltarStone");
                for(int j=0;j<4;j++)
                {
                    Part(field,"Gate tower",PrimitiveType.Cylinder,new Vector3(side*8,3+j*2,24),new Vector3(5-j*.75f,4-j*.7f,5-j*.75f),Mat("CliffSandstone"));
                    Part(field,"Cornice",PrimitiveType.Cylinder,new Vector3(side*8,7+j*1.3f,24),new Vector3(5.5f-j*.75f,.18f,5.5f-j*.75f),Mat("AltarGoldSeal"));
                }
            }
            Block("Lintel",new Vector3(0,9,25),new Vector3(15,1,3),"AltarGoldSeal");
            for(int i=0;i<7;i++) Forest(field,"MossyBoulder",P(i*12-36,-105+Mathf.Abs(i-3)*6),45-Mathf.Abs(i-3)*8,i*61);
            c.heroes=new[]{Actor("Player/Rama_Character","Rama",0,-9),Actor("Characters/Lakshmana_Character","Lakshmana",-3,-8),Actor("Characters/Hanuman_Character","Hanuman",3,-8)};
            var hand=c.heroes[1].GetComponentsInChildren<Transform>().First(t=>t.name=="RightHand");
            var sword=Model("Enemies/Ravana_Chandrahas","Lakshmana • blade",Vector3.zero);
            sword.SetParent(hand,false);
            sword.localPosition=Vector3.zero;
            sword.localRotation=Quaternion.Euler(0,0,90);
            c.arm=c.heroes[1].GetComponentsInChildren<Transform>().First(t=>t.name=="RightUpperArm");
            c.ravana=Actor("Enemies/Ravana_Boss","Ravana",0,30,true);
            c.healer=Actor(Sena+"Captain","Sushena",-3,-15);
            c.healer.gameObject.SetActive(false);
            c.foes=new Transform[7];
            string[] names={"Prahastha","Akampana","Vajradamshtra","Siege guard","Kumbhakarna","Royal guard","Indrajit"};
            for(int i=0;i<7;i++)
            {
                var f=c.foes[i]=Actor(i==4?"Enemies/Kumbhakarna_Giant":"Enemies/Rakshasa_Enemy",names[i],0,12,true,i==6?1.45f:i==2?1.27f:1);
                if(i==4)
                {
                    var renderers=f.GetComponentsInChildren<Renderer>();
                    Bounds bounds=renderers[0].bounds;
                    foreach(var r in renderers) bounds.Encapsulate(r.bounds);
                    f.localScale*=7/bounds.size.y;
                }
                if(i==6)
                {
                    var halo=Wheel("Indrajit • storm crown",.85f,f.position+Vector3.up*2.1f);
                    halo.SetParent(f,true);
                    halo.gameObject.SetActive(true);
                }
                f.gameObject.SetActive(false);
            }
            c.allies=new Transform[12];
            c.raiders=new Transform[12];
            for(int i=0;i<12;i++)
            {
                float x=(i%2==0?-1:1)*(11+i%3*2.5f);
                c.allies[i]=Actor(Sena+(i%3==0?"Captain":"Spearman"),"Vanara",x,-10-i/2);
                c.raiders[i]=Actor("Enemies/Rakshasa_Enemy","Lanka guard",x,10+i/2,true);
            }
            c.beam=Part(field,"Fallen barricade",PrimitiveType.Cylinder,new Vector3(0,.66f,4),new Vector3(1.3f,5,1.3f),Mat("BridgeLogWood"));
            c.beam.localRotation=Quaternion.Euler(0,0,90);
            c.beam.gameObject.SetActive(false);
            c.wounded=Actor(Sena+"Scout","Trapped scout",0,5);
            c.wounded.gameObject.SetActive(false);
            c.arrow=Model("Player/Rama_Arrow","Divine arrow",Vector3.zero);
            c.arrow.gameObject.SetActive(false);
            c.ring=Wheel("Impact",1,Vector3.zero);
            c.warning=Wheel("Danger",1,Vector3.zero);
            foreach(var line in c.warning.GetComponentsInChildren<LineRenderer>(true)) line.startColor=line.endColor=new Color(1,.16f,.04f);
            c.warning.rotation=Quaternion.Euler(90,0,0);
            c.ring.rotation=c.warning.rotation;
            c.lens.transform.position=P(0,-21)+Vector3.up*7;
            c.lens.transform.LookAt(P(0,0));
        }

        [MenuItem("Project Ayodhya/Build Chapter 12 The Battle for Lanka")]
        public static void Build()
        {
            if(Application.isPlaying || SceneManager.GetSceneByPath(Island).isLoaded || AssetDatabase.LoadAssetAtPath<SceneAsset>(Path))
                throw new System.InvalidOperationException("Exit play mode, close Lanka and use an unused chapter path.");
            var previous=SceneManager.GetActiveScene();
            var scene=EditorSceneManager.OpenScene(Island,OpenSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            try
            {
                var c=new GameObject("Chapter 12").AddComponent<Chapter12Battle>();
                c.lens=scene.GetRootGameObjects().Select(o=>o.GetComponent<Camera>()).First(cam=>cam);
                if(!c.lens.GetComponent<AudioListener>()) c.lens.gameObject.AddComponent<AudioListener>();
                c.sound=c.gameObject.AddComponent<AudioSource>();
                c.bell=Asset<AudioClip>("Art/UI/Abilities/Ready.wav");
                c.crash=Asset<AudioClip>("Resources/VFX/GuardianThunder.wav");
                RenderSettings.fog=true;
                RenderSettings.fogDensity=.006f;
                RenderSettings.fogColor=new Color(.86f,.61f,.43f);
                Stage(c);
                Chapter7Builder.CreateHud("Battle HUD",out c.header,out c.caption,out c.controls,out c.shade);
                c.quest=Chapter7Builder.RegisterChapter(c.gameObject,12,Name,"The Battle for Lanka","ch12-battle-for-lanka",
                    "Lead three warriors through the battle at Lanka’s gates.",
                    "Ram Setu lies behind you. Ahead, the gates of golden Lanka open and Ravana’s commanders march out. Hold the road as Rama, break the guard with Lakshmana and rescue the wounded as Hanuman.\n\nDeep inside the fortress, a sleeping giant stirs. Even if he falls, Indrajit waits above the field.",
                    "Lakshmana lies wounded. Hanuman races north. Next • The Search for Sanjeevani",
                    QuestObjectiveId.HoldLankaLine,new[]{"Protect the front line","Break the commander’s guard","Free the trapped scout","Defeat Kumbhakarna as Rama","Break Indrajit’s assault","Send Hanuman for Sanjeevani"});
                if(!EditorSceneManager.SaveScene(scene,Path,true)) throw new System.IO.IOException(Path);
                AssetDatabase.ImportAsset(Path,ImportAssetOptions.ForceSynchronousImport);
                EditorBuildSettings.scenes=EditorBuildSettings.scenes.Select(s=>s.path==Path?new EditorBuildSettingsScene(new GUID(AssetDatabase.AssetPathToGUID(Path)),true):s).ToArray();
            }
            finally
            {
                SceneManager.SetActiveScene(previous);
                EditorSceneManager.CloseScene(scene,true);
            }
        }
    }
}
