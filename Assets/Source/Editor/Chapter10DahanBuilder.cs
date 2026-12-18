using System.Linq;
using Source.Interaction;
using Source.Quests;
using Source.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static Source.Editor.Chapter8Builder;

namespace Source.Editor
{
    public static partial class Chapter10Builder
    {
        static Transform DahanSeal(Transform parent,string name,Vector3 p,float radius,Color color)
        {
            var seal=Wheel(name,radius,p);
            seal.SetParent(parent,true);
            seal.rotation=Quaternion.Euler(90,0,0);
            foreach(var line in seal.GetComponentsInChildren<LineRenderer>(true))
                line.startColor=line.endColor=color;
            return seal;
        }

        static void MilitaryRoof(Chapter10Ashoka c,int i)
        {
            bool watch=i==2 || i==5;
            bool water=i==1 || i==7;
            bool store=i==0 || i==6 || i==8;
            string label=watch?"Watchtower":water?"Sluice":store?"Supply depot":i==3?"Sea gate":"Yard";
            var t=c.roofs[i]=new GameObject(label).transform;
            t.SetParent(c.district.transform,false);
            t.position=new Vector3(-92+i%3*20,watch?29:water?25:26,-31+i/3*20);
            var gold=Finish("Antique_Gold");
            var stone=Finish("Black_Stone");
            var sand=Finish("Sandstone");
            var red=Finish("Royal_Red");
            Part(t,"Foundation",PrimitiveType.Cylinder,Vector3.down*16,new Vector3(12,14,12),stone);
            for(int j=0;j<3;j++)
            {
                float width=11+j*.9f;
                Part(t,"Stepped cornice",PrimitiveType.Cube,Vector3.down*(.4f+j*.86f),
                    new Vector3(width,.8f,width),j==1?gold:sand);
            }
            foreach(int side in new[]{-1,1})
            {
                Part(t,"Inlay",PrimitiveType.Cube,new Vector3(side*5,.015f,0),new Vector3(.13f,.04f,10),gold);
                for(int j=0;j<3;j++)
                {
                    var p=new Vector3(side*4.95f,.5f,(j-1)*4.7f);
                    Part(t,"Battlement",PrimitiveType.Cylinder,p,new Vector3(.8f,.5f,.8f),stone);
                    Part(t,"Finial",PrimitiveType.Sphere,p+Vector3.up*.51f,Vector3.one*.67f,gold);
                }
                if(watch)
                {
                    var p=new Vector3(side*3.5f,0,4.5f);
                    Part(t,"Signal mast",PrimitiveType.Cylinder,p+Vector3.up*2.6f,new Vector3(.18f,2.6f,.18f),gold);
                    Part(t,"Flag",PrimitiveType.Cube,p+new Vector3(side*.94f,4,0),new Vector3(1.88f,1.65f,.08f),red);
                    Part(t,"Beacon bowl",PrimitiveType.Cylinder,p+Vector3.up,new Vector3(1.8f,.4f,1.8f),gold);
                }
                if(store)
                {
                    for(int j=0;j<3;j++)
                    {
                        var p=new Vector3(side*(2+j*1.12f),.8f,4);
                        Part(t,"War stores",PrimitiveType.Cylinder,p,new Vector3(1.06f,.8f,1.06f),Mat("BridgeLogWood"));
                        foreach(int sign in new[]{-1,1})
                            Part(t,"Brass band",PrimitiveType.Cylinder,p+Vector3.up*(.5f*sign),new Vector3(1.1f,.08f,1.1f),gold);
                    }
                }
                if(water)
                {
                    Part(t,"Aqueduct",PrimitiveType.Cube,new Vector3(side*3.8f,.05f,0),new Vector3(1.7f,.12f,11),Finish("Ocean_Turquoise"));
                    Part(t,"Sluice wheel",PrimitiveType.Cylinder,new Vector3(side*3.8f,.57f,0),new Vector3(1.15f,.11f,1.15f),gold)
                        .localRotation=Quaternion.Euler(90,0,0);
                }
            }
            c.roofMarks[i]=DahanSeal(t,"Roof seal",t.position+Vector3.up*.13f,2.5f,
                water?Color.cyan:i==3?Color.white:new Color(1,.31f,.04f));
            var tile=Object.Instantiate(c.controls.transform.parent,c.controls.transform.parent.parent).GetComponent<RectTransform>();
            tile.name="District map • "+label;
            tile.anchorMin=new Vector2(.015f+.08f*(i%3),.56f+.11f*(i/3));
            tile.anchorMax=tile.anchorMin+new Vector2(.078f,.106f);
            tile.offsetMin=tile.offsetMax=Vector2.zero;
            var text=c.chart[i]=tile.GetComponentInChildren<TMP_Text>();
            text.rectTransform.offsetMin=new Vector2(3,0);
            text.rectTransform.offsetMax=new Vector2(-3,0);
            text.fontSizeMax=24;
            tile.gameObject.SetActive(false);
        }

        static GameObject Channel(Transform roof,Vector3 destination)
        {
            var channel=new GameObject("Water curtain");
            channel.transform.SetParent(roof,false);
            for(int i=-2;i<=2;i++)
            {
                var line=new GameObject("Stream").AddComponent<LineRenderer>();
                line.transform.SetParent(channel.transform,false);
                line.sharedMaterial=Asset<Material>("Art/Chapter7/Radiance.mat");
                line.startColor=new Color(.23f,.82f,1,.85f);
                line.endColor=new Color(.3f,.94f,1,.32f);
                line.widthMultiplier=.5f;
                line.positionCount=21;
                var from=roof.position+new Vector3(i*1.8f,.18f,Mathf.Sign(destination.z-roof.position.z)*5);
                for(int j=0;j<=20;j++)
                {
                    float u=j/20f;
                    var point=Vector3.Lerp(from,destination+Vector3.right*i*3,u);
                    point.y=Mathf.Lerp(from.y,destination.y,u*u);
                    line.SetPosition(j,point);
                }
            }
            channel.SetActive(false);
            return channel;
        }

        static void AddLankaDahan(Chapter10Ashoka c)
        {
            if(!c.district)
            {
                c.ravana=Model("Enemies/Ravana_Boss","Ravana • court",new Vector3(175,5,50.35f),180);
                c.vibhishana=Model("Characters/Vibhishana_Character","Vibhishana • court",new Vector3(171,3.5f,46),42);
                foreach(var canvas in c.ravana.GetComponentsInChildren<Canvas>(true))canvas.gameObject.SetActive(false);
                c.tailTip=c.hero.transform.Find("Hips/Tail1/Tail2/Tail3/Tail4");
                if(!c.tailTip)throw new System.InvalidOperationException("Missing Hanuman tail bone");
                c.bindings=new GameObject("Court • cords").transform;
                c.bindings.SetParent(c.hero.transform,false);
                for(int i=0;i<4;i++)
                {
                    var line=new GameObject("Woven cord").AddComponent<LineRenderer>();
                    line.transform.SetParent(c.bindings,false);
                    line.sharedMaterial=Asset<Material>("Art/Chapter7/Radiance.mat");
                    line.startColor=line.endColor=new Color(.8f,.49f,.18f);
                    line.widthMultiplier=.042f;
                    line.useWorldSpace=false;
                    line.loop=true;
                    line.positionCount=32;
                    for(int j=0;j<32;j++)
                    {
                        float a=j*Mathf.PI/16;
                        line.SetPosition(j,new Vector3(.44f*Mathf.Cos(a),1.08f+.082f*i+.04f*Mathf.Sin(a),.28f*Mathf.Sin(a)));
                    }
                }
                c.bindings.gameObject.SetActive(false);
                c.crackle=c.gameObject.AddComponent<AudioSource>();
                c.crackle.clip=Asset<AudioClip>("Resources/VFX/LankaHearth.wav");
                c.crackle.playOnAwake=false;
                c.crackle.loop=true;
                c.crackle.volume=.34f;
                c.district=new GameObject("Lanka Dahan • western military district");
                c.roofs=new Transform[9];
                c.roofMarks=new Transform[9];
                c.chart=new TMP_Text[9];
                for(int i=0;i<9;i++)MilitaryRoof(c,i);
                c.home=c.gameObject.scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true))
                    .Where(t=>t.name=="Residence roof").OrderBy(t=>(t.position-new Vector3(-84,17,36)).sqrMagnitude).First();
                c.groveShield=DahanSeal(c.district.transform,"Vatika • sanctuary",c.sita.position+Vector3.up*.25f,8,Color.cyan);
                c.homeShield=DahanSeal(c.district.transform,"Vibhishana • sanctuary",c.home.position+Vector3.up*1.6f,5,Color.cyan);
                c.streams=new[]{Channel(c.roofs[1],c.groveShield.position+Vector3.forward*7),
                    Channel(c.roofs[7],c.homeShield.position-Vector3.forward*5)};
                c.district.SetActive(false);
                c.shade.transform.SetAsLastSibling();
                var land=new Vector3(0,-5,-184);
                c.rama=Model("Player/Rama_Character","Rama • southern shore",land);
                foreach(var canvas in c.rama.GetComponentsInChildren<Canvas>(true))canvas.gameObject.SetActive(false);
                Part(null,"Mainland • beach",PrimitiveType.Cylinder,land-Vector3.up*2,new Vector3(50,2,26),Mat("ClearingSand"));
                for(int i=0;i<6;i++)Forest(null,"MossyBoulder",land+new Vector3(i%2==0?-11:11,0,(i/2-1)*6),4+i%3,i*43);
                EditorUtility.SetDirty(c);
            }
            var quest=new SerializedObject(Asset<QuestDefinition>("GameData/Story/Quests/QuestDefinition_Chapter10.asset"));
            var objectives=quest.FindProperty("_objectives");
            objectives.arraySize=9;
            string[] goals={"Break free from Ravana's court","Disable five military roofs, protect both sanctuaries and escape west","Check on Sita and return to Rama"};
            for(int i=0;i<3;i++)
            {
                var entry=objectives.GetArrayElementAtIndex(6+i);
                entry.FindPropertyRelative("_objectiveId").intValue=(int)QuestObjectiveId.EscapeRavanasCourt+i;
                entry.FindPropertyRelative("_description").stringValue=goals[i];
                entry.FindPropertyRelative("_completionType").intValue=(int)ObjectiveCompletionType.StoryEvent;
            }
            var chapter=new SerializedObject(Asset<ChapterDefinition>("GameData/Story/Chapters/ChapterDefinition_Chapter10.asset"));
            const string title="The Garden of Ashoka & Lanka Dahan";
            quest.FindProperty("_title").stringValue=chapter.FindProperty("_title").stringValue=title;
            quest.FindProperty("_summary").stringValue="Deliver Rama's ring, escape Ravana's court and protect Ashoka Vatika.";
            chapter.FindProperty("_synopsis").stringValue="Across the sea, Hanuman walks the ramparts of golden Lanka. Slip past the watch, search the royal terraces and carry Rama's signet to Sita.\n\nWhen the guards close in, a messenger must face the king. With Sita's blessing, leap across the military quarter, turn the watchfires against the garrison and keep the flames from the grove and Vibhishana's home.";
            chapter.FindProperty("_completionSummary").stringValue="Hanuman returns with news of Sita and her Chudamani. The army must now cross the sea.";
            foreach(var data in new[]{quest,chapter})
            {
                data.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssetIfDirty(data.targetObject);
            }
        }

        [MenuItem("Project Ayodhya/Add Lanka Dahan to Chapter 10")]
        public static void InstallDahan()
        {
            if(Application.isPlaying)throw new System.InvalidOperationException("Exit Play Mode first.");
            var previous=SceneManager.GetActiveScene();
            var scene=SceneManager.GetSceneByPath(Path);
            bool opened=!scene.isLoaded;
            if(opened)scene=EditorSceneManager.OpenScene(Path,OpenSceneMode.Additive);
            if(scene.isDirty)throw new System.InvalidOperationException("Chapter 10 has unsaved changes.");
            try
            {
                SceneManager.SetActiveScene(scene);
                var c=scene.GetRootGameObjects().Select(g=>g.GetComponent<Chapter10Ashoka>()).First(t=>t);
                AddLankaDahan(c);
                if(!EditorSceneManager.SaveScene(scene))throw new System.IO.IOException(Path);
            }
            finally
            {
                SceneManager.SetActiveScene(previous);
                if(opened)EditorSceneManager.CloseScene(scene,true);
            }
        }
    }
}
