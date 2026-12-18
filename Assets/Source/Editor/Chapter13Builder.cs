using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Source.UI;
using Source.Interaction;
using static Source.Editor.Chapter8Builder;
using static Source.UI.Chapter13Sanjeevani;

namespace Source.Editor
{
    public static class Chapter13Builder
    {
        const string Name="Chapter13_TheSanjeevaniMission";
        const string Path="Assets/Scenes/"+Name+".unity";
        const string Island="Assets/Scenes/Lanka_GoldenKingdom.unity";
        static Transform Group(string label,Vector3 position)
        {
            var t=new GameObject(label).transform;
            t.position=position;
            return t;
        }

        static Transform Ridge(Transform parent,Vector3 p,float width,float height)
        {
            var t=Group("Snow ridge",p);
            t.SetParent(parent,true);
            t.localScale=new Vector3(width,height,width);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=Asset<Mesh>("Art/Chapter7/Kailash.asset");
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterials=new[]{Mat("CliffRock"),Asset<Material>("Art/Chapter7/Snow.mat")};
            return t;
        }

        static Transform Seal(string label,Vector3 pos,float radius,Color tint,bool flat=false)
        {
            var seal=Wheel(label,radius,pos);
            foreach(var line in seal.GetComponentsInChildren<LineRenderer>(true)) line.startColor=line.endColor=tint;
            if(flat) seal.rotation=Quaternion.Euler(90,0,0);
            return seal;
        }

        static Transform Flower(Vector3 point,bool medicine)
        {
            var root=Group(medicine?"Sanjeevani":"Amber blossom",point);
            Forest(root,"FernCluster",point,.8f);
            var petals=medicine?Asset<Material>("Art/Chapter7/Snow.mat"):Mat("LanternFlame");
            for(int j=0;j<6;j++)
            {
                var rot=Quaternion.Euler(0,60*j,0);
                Part(root,"Petal",PrimitiveType.Sphere,Vector3.up*.76f+rot*Vector3.forward*.23f,
                    new Vector3(.24f,.14f,.55f),petals).localRotation=rot*Quaternion.Euler(-24,0,0);
            }
            var ring=Seal("Fragrance",point+Vector3.up*.1f,.92f,medicine?new Color(.2f,1,.55f):new Color(1,.44f,.08f),true);
            ring.SetParent(root,true);
            ring.gameObject.SetActive(true);
            return root;
        }

        static void Landscape(Chapter13Sanjeevani c,Transform world)
        {
            var ocean=world.GetComponentsInChildren<Transform>(true).First(t=>t.name=="Ocean");
            ocean.localScale=new Vector3(2600,1,2600);
            ocean.position=new Vector3(0,-6,-400);
            RenderSettings.fog=true;
            RenderSettings.fogMode=FogMode.ExponentialSquared;
            RenderSettings.fogDensity=.0065f;
            RenderSettings.fogColor=new Color(.09f,.14f,.28f);
            RenderSettings.skybox=null;
            c.lens.clearFlags=CameraClearFlags.SolidColor;
            c.lens.backgroundColor=RenderSettings.fogColor;
            c.moon.color=new Color(.58f,.7f,1);
            c.moon.intensity=1.25f;
            c.moon.transform.rotation=Quaternion.Euler(38,-42,0);
            var route=Group("Northern winds",Vector3.zero);
            var random=new System.Random(130);
            for(int i=0;i<54;i++)
            {
                int side=i%2==0?-1:1;
                float z=-185-11*i;
                float height=random.Next(42,91);
                float width=random.Next(16,33);
                Ridge(route,new Vector3(side*(width+random.Next(12,29)),-8,z),width,height);
                for(int j=0;j<3;j++)
                {
                    var cloud=Group("Cloud wisp",new Vector3(side*random.Next(13,49),random.Next(12,46),z+j*3));
                    cloud.SetParent(route,true);
                    var line=cloud.gameObject.AddComponent<LineRenderer>();
                    line.sharedMaterial=Asset<Material>("Art/Chapter7/Radiance.mat");
                    line.useWorldSpace=false;
                    line.positionCount=3;
                    line.SetPositions(new[]{Vector3.left*14,Vector3.up,Vector3.right*14});
                    line.widthCurve=new AnimationCurve(new Keyframe(0,0),new Keyframe(.5f,3),new Keyframe(1,0));
                    line.startColor=line.endColor=new Color(.76f,.87f,1,.14f);
                }
            }
            c.gates=new Transform[7];
            c.storms=new Transform[6];
            for(int i=0;i<7;i++)
            {
                float x=i%2==0?-10:10;
                float z=-228-i*69;
                var at=new Vector3(x,22+i%3*8,z);
                c.gates[i]=Wheel("Wind pass "+(i+1),4,at);
                foreach(int side in new[]{-1,1})
                    Ridge(route,new Vector3(x+side*17,-8,z),13,at.y+27);
                if(i==6) continue;
                var storm=c.storms[i]=Seal("Crosswind",new Vector3(0,26+i%3*6,z-34),4.4f,new Color(1,.17f,.08f));
                storm.gameObject.SetActive(true);
            }
            for(int i=0;i<9;i++) Ridge(route,new Vector3((i-4)*21,-7,-778),28,65+i%4*14);
            c.summit=Group("Dronagiri • healing grove",Peak);
            var baseRock=Forest(c.summit,"MossyBoulder",Peak-Vector3.up*44,44);
            baseRock.localScale=Vector3.Scale(baseRock.localScale,new Vector3(.42f,1,.42f));
            Part(c.summit,"Meadow",PrimitiveType.Cylinder,Vector3.down*.65f,new Vector3(19,.65f,19),Mat("LushGrass"));
            for(int i=0;i<16;i++)
            {
                var p=Peak+Quaternion.Euler(0,i*22.5f,0)*Vector3.forward*9;
                Forest(c.summit,"MossyBoulder",p-Vector3.up*.45f,1.3f,i*21);
                if(p.z>Peak.z) Forest(c.summit,"Tree_SalCanopy",p,5,i*63);
            }
            c.plants=new Transform[6];
            for(int i=0;i<6;i++)
            {
                c.plants[i]=Flower(Peak+Quaternion.Euler(0,i*60,0)*Vector3.forward*5.6f,i%2==0);
                c.plants[i].SetParent(c.summit,true);
            }
            c.mountain=Group("Carried crag",Peak);
            Forest(c.mountain,"MossyBoulder",Peak-Vector3.up*2,3);
            Ridge(c.mountain,Peak,1.7f,2.4f);
            Forest(c.mountain,"Tree_SalCanopy",Peak+Vector3.right,1.8f);
            c.mountain.gameObject.SetActive(false);
            c.remedy=Flower(Peak,true);
            c.remedy.localScale=Vector3.one*.42f;
            c.remedy.gameObject.SetActive(false);
        }

        static void Stage(Chapter13Sanjeevani c)
        {
            var field=Group("Lanka • field hospital",Camp);
            Part(field,"Road to Lanka",PrimitiveType.Cube,new Vector3(0,-5,10),new Vector3(38,10,60),Mat("ClearingEarth"));
            Part(field,"Resting mat",PrimitiveType.Cube,Vector3.up*.04f,new Vector3(3,.08f,1.4f),Mat("ClearingSand"));
            for(int i=0;i<12;i++)
            {
                int side=i%2==0?-1:1;
                var p=new Vector3(10*side,0,i/2*5-4);
                Forest(field,"MossyBoulder",Camp+p,2+i%3,i*51);
                Part(field,"Lamp",PrimitiveType.Cylinder,p-Vector3.right*side*2+Vector3.up*.6f,new Vector3(.6f,.6f,.6f),Mat("AltarGoldSeal"));
                Part(field,"Flame",PrimitiveType.Sphere,p-Vector3.right*side*2+Vector3.up*1.4f,new Vector3(.4f,.8f,.4f),Mat("LanternFlame"));
            }
            c.hero=Model("Characters/Hanuman_Character","Hanuman",Camp+new Vector3(-3,0,-1),180);
            c.animator=c.hero.GetComponent<Animator>();
            var bones=c.hero.GetComponentsInChildren<Transform>(true);
            c.arm=bones.First(t=>t.name=="LeftUpperArm");
            c.elbow=bones.First(t=>t.name=="LeftLowerArm");
            c.hand=bones.First(t=>t.name=="LeftHand");
            c.neck=bones.First(t=>t.name=="Neck");
            c.trail=Group("Vayu",c.hero.position+Vector3.up).gameObject.AddComponent<TrailRenderer>();
            c.trail.transform.SetParent(c.hero,true);
            c.trail.sharedMaterial=Asset<Material>("Art/Chapter7/Radiance.mat");
            c.trail.time=.46f;
            c.trail.startWidth=.4f;
            c.trail.endWidth=0;
            c.trail.startColor=new Color(1,.7f,.18f,.64f);
            c.trail.endColor=new Color(1,.42f,.08f,0);
            c.trail.emitting=false;
            c.rama=Model("Player/Rama_Character","Rama",Camp+new Vector3(-1.45f,0,1),130);
            c.lakshmana=Model("Characters/Lakshmana_Character","Lakshmana",Camp+new Vector3(-.8f,.37f,0));
            c.lakshmana.rotation=Quaternion.Euler(0,180,90);
            const string Sena="Characters/VanarSena/Vanar_";
            c.sushena=Model(Sena+"Captain","Sushena",Camp+new Vector3(1.6f,0,.6f),-110);
            c.ravana=Model("Enemies/Ravana_Boss","Ravana",Camp+Vector3.forward*17,180);
            foreach(var bar in c.ravana.GetComponentsInChildren<Canvas>(true)) bar.gameObject.SetActive(false);
            c.ravana.gameObject.SetActive(false);
            c.troops=new Transform[8];
            for(int i=0;i<8;i++) c.troops[i]=Model(Sena+"Spearman","Vanara",Camp+new Vector3(i%2==0?-7:7,0,i/2*2+2));
            c.healing=Seal("Breath of life",Camp+Vector3.up*.15f,1,new Color(.4f,1,.54f),true);
            c.lens.transform.position=Camp+new Vector3(8,3,-6);
            c.lens.transform.LookAt(Camp+Vector3.up);
        }

        [MenuItem("Project Ayodhya/Build Chapter 13 The Sanjeevani Mission")]
        public static void Build()
        {
            if(Application.isPlaying || SceneManager.GetSceneByPath(Island).isLoaded || AssetDatabase.LoadAssetAtPath<SceneAsset>(Path))
                throw new System.InvalidOperationException("Exit Play Mode, close the Lanka source and use an unused chapter path.");
            var previous=SceneManager.GetActiveScene();
            var scene=EditorSceneManager.OpenScene(Island,OpenSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            try
            {
                var roots=scene.GetRootGameObjects();
                var c=new GameObject("Chapter 13").AddComponent<Chapter13Sanjeevani>();
                c.lens=roots.Select(o=>o.GetComponent<Camera>()).First(cam=>cam);
                c.lens.nearClipPlane=.08f;
                c.moon=roots.SelectMany(o=>o.GetComponentsInChildren<Light>()).First(l=>l.type==LightType.Directional);
                if(!c.lens.GetComponent<AudioListener>()) c.lens.gameObject.AddComponent<AudioListener>();
                c.sound=c.gameObject.AddComponent<AudioSource>();
                c.bell=Asset<AudioClip>("Art/UI/Abilities/Ready.wav");
                c.thunder=Asset<AudioClip>("Resources/VFX/GuardianThunder.wav");
                Landscape(c,roots.First(o=>o.name.StartsWith("Lanka •")).transform);
                Stage(c);
                Chapter7Builder.CreateHud("Sanjeevani",out c.header,out c.caption,out c.controls,out c.fade);
                c.quest=Chapter7Builder.RegisterChapter(c.gameObject,13,Name,"The Sanjeevani Mission","ch13-sanjeevani-mission",
                    "Bring the healing remedy to Lakshmana before sunrise.",
                    "Lakshmana lies silent outside Lanka. Sushena knows of a remedy, but it grows far to the north and must reach the camp before dawn.\n\nFly as Hanuman through the mountain passes. Search the moonlit grove for Sanjeevani. If the herbs elude you, carry the summit itself back to Rama.",
                    "Lakshmana opens his eyes. As the Vanaras regroup, Ravana marches out to face Rama.",
                    QuestObjectiveId.ReachHealingPeak,new[]{"Follow the winds to the mountain","Find Sanjeevani or lift the summit","Reach Lanka before dawn","Bring Lakshmana back to Rama"});
                if(!EditorSceneManager.SaveScene(scene,Path,true)) throw new System.IO.IOException(Path);
                AssetDatabase.ImportAsset(Path,ImportAssetOptions.ForceSynchronousImport);
                var scenes=EditorBuildSettings.scenes;
                EditorBuildSettings.scenes=scenes.Where(s=>s.path!=Path).ToArray();
                EditorBuildSettings.scenes=scenes.Select(s=>s.path==Path?new EditorBuildSettingsScene(new GUID(AssetDatabase.AssetPathToGUID(Path)),true):s).ToArray();
            }
            finally
            {
                SceneManager.SetActiveScene(previous);
                EditorSceneManager.CloseScene(scene,true);
            }
        }
    }
}
