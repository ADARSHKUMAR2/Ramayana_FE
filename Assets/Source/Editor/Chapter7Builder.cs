using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using Source.Enemies;
using Source.Interaction;
using Source.Quests;
using Source.UI;

namespace Source.Editor
{
    public static class Chapter7Builder
    {
        const string Name="Chapter7_RiseOfDashanan";
        const string Path="Assets/Scenes/"+Name+".unity";
        const string Art="Assets/Art/Chapter7/";
        const string Story="Assets/GameData/Story/";
        const string Title="Ravana – The Rise of Dashanan";

        static T Load<T>(string path) where T: Object =>
            AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new System.IO.FileNotFoundException(path);

        static T Save<T>(T obj,string path) where T:Object
        {
            var old=AssetDatabase.LoadAssetAtPath<T>(path);
            if(old!=null) { EditorUtility.CopySerialized(obj,old); return old; }
            AssetDatabase.CreateAsset(obj,path);
            return obj;
        }

        static Transform Actor(string source,string name,Vector3 p,Transform parent=null)
        {
            var go=(GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>("Assets/"+source));
            go.name=name;
            go.transform.SetParent(parent,true);
            go.transform.position=p;
            foreach(var c in go.GetComponentsInChildren<Collider>(true)) c.enabled=false;
            foreach(var b in go.GetComponentsInChildren<MonoBehaviour>(true))
                if(b!=null && !(b is RavanaAnimationDriver)) b.enabled=false;
            foreach(var ui in go.GetComponentsInChildren<Canvas>(true)) ui.gameObject.SetActive(false);
            go.tag="Untagged";
            return go.transform;
        }

        static Transform Part(Transform parent,string name,PrimitiveType type,Vector3 p,Vector3 scale,Material m)
        {
            var go=GameObject.CreatePrimitive(type);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.name=name;
            go.transform.SetParent(parent,false);
            go.transform.localPosition=p;
            go.transform.localScale=scale;
            go.GetComponent<Renderer>().sharedMaterial=m;
            return go.transform;
        }

        static LineRenderer Ring(Transform parent,string name,Color color,float radius,Material mat)
        {
            var line=new GameObject(name).AddComponent<LineRenderer>();
            line.transform.SetParent(parent,false);
            line.sharedMaterial=mat;
            line.useWorldSpace=false;
            line.loop=true;
            line.widthMultiplier=.08f;
            line.positionCount=96;
            line.startColor=line.endColor=color;
            for(int i=0;i<96;i++)
                line.SetPosition(i,Quaternion.Euler(0,i*360f/96,0)*Vector3.forward*radius);
            return line;
        }

        static void Tint(Transform actor,Color tint)
        {
            var skin=actor.GetComponentInChildren<SkinnedMeshRenderer>();
            skin.sharedMaterials=skin.sharedMaterials.Select((m,i)=>Save(new Material(m){color=m.color*tint,name=actor.name+i},Art+actor.name+i+".mat")).ToArray();
        }

        static void Mountains(Chapter7Dashanan c)
        {
            var stone=Load<Material>("Assets/Art/Materials/Chapter5Forest/Ch5_CliffRock.mat");
            var gold=Load<Material>("Assets/Art/Materials/Chapter5Forest/Ch5_AltarGoldSeal.mat");
            var snow=Save(new Material(Shader.Find("Universal Render Pipeline/Lit")){name="Snow",color=new Color(.82f,.93f,1)},Art+"Snow.mat");
            var light=Save(new Material(Shader.Find("Sprites/Default")){name="Radiance"},Art+"Radiance.mat");
            var arena=c.arena=new GameObject("Kailash").transform;
            Part(arena,"Mountain shelf",PrimitiveType.Cylinder,new Vector3(0,-1,0),new Vector3(35,1,35),stone);
            Ring(arena,"Boundary",new Color(1,.77f,.36f),14,light);
            c.marker=Ring(arena,"Trial seal",Color.yellow,1.55f,light).transform;
            var mesh=new Mesh{name="Kailash ridges"};
            var vertices=new List<Vector3>();
            var rock=new List<int>();
            var ice=new List<int>();
            var uv=new List<Vector2>();
            for(int y=0;y<=24;y++)
            for(int i=0;i<=72;i++)
            {
                float a=i*Mathf.PI/36, h=y/24f;
                float ridge=Mathf.PerlinNoise(4+3*Mathf.Sin(a),5+3*Mathf.Cos(a)+h);
                float radius=(1-h)*(.73f+ridge*.57f+.035f*Mathf.Sin(y*2+a*6));
                vertices.Add(new Vector3(radius*Mathf.Sin(a),h,radius*Mathf.Cos(a)));
                uv.Add(new Vector2(i/6f,h*5));
                if(i==72||y==24) continue;
                int k=y*73+i;
                var list=h>.4f+.36f*ridge?ice:rock;
                list.AddRange(new[]{k,k+1,k+73,k+1,k+74,k+73});
            }
            mesh.SetVertices(vertices);
            mesh.SetUVs(0,uv);
            mesh.subMeshCount=2;
            mesh.SetTriangles(rock,0);
            mesh.SetTriangles(ice,1);
            mesh.RecalculateNormals();
            mesh=Save(mesh,Art+"Kailash.asset");
            for(int i=0;i<17;i++)
            {
                var t=new GameObject("Snow ridge",typeof(MeshFilter),typeof(MeshRenderer)).transform;
                t.SetParent(arena,false);
                t.GetComponent<MeshFilter>().sharedMesh=mesh;
                t.GetComponent<MeshRenderer>().sharedMaterials=new[]{stone,snow};
                t.position=i==0?new Vector3(0,-5,37):Quaternion.Euler(0,i*22.5f,0)*Vector3.forward*(55+i%3*8)-Vector3.up*7;
                t.localScale=new Vector3(21,i==0?48:20+i%5*5,21);
                if(i==0)c.peak=t;
            }
            c.shiva=Actor("Prefabs/Characters/SageVishvamitra_Character.prefab","Mahadeva",Vector3.forward*4,arena);
            c.shiva.rotation=Quaternion.Euler(0,180,0);
            c.shiva.localScale=Vector3.one*1.35f;
            Tint(c.shiva,new Color(.35f,.8f,1.65f));
            var halo=Ring(c.shiva,"Moon halo",Color.cyan,.63f,light).transform;
            halo.localPosition=new Vector3(0,1.72f,-.35f);
            halo.localRotation=Quaternion.Euler(90,0,0);
            var crescent=Ring(c.shiva,"Crescent",Color.white,.16f,light);
            crescent.loop=false;
            crescent.positionCount=55;
            crescent.widthMultiplier=.045f;
            crescent.transform.localPosition=new Vector3(.18f,2.25f,.1f);
            crescent.transform.localRotation=Quaternion.Euler(90,80,0);
            for(int i=0;i<12;i++)
            {
                var pos=Quaternion.Euler(0,i*30,0)*Vector3.forward*16;
                Part(arena,"Prayer pillar",PrimitiveType.Cylinder,pos+Vector3.up,new Vector3(.55f,1,.55f),gold);
                Part(arena,"Finial",PrimitiveType.Sphere,pos+Vector3.up*2,new Vector3(.65f,.8f,.65f),snow);
            }
            c.echoes=new Animator[3];
            for(int i=0;i<3;i++)
            {
                var echo=Actor("Prefabs/Enemies/Rakshasa_Enemy.prefab","Echo "+i,Vector3.zero,arena);
                c.echoes[i]=echo.GetComponentInChildren<Animator>();
                echo.gameObject.SetActive(false);
            }
        }

        static void Hud(Chapter7Dashanan c)
        {
            var canvas=new GameObject("Dashanan HUD",typeof(Canvas),typeof(CanvasScaler)).GetComponent<Canvas>();
            canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            var scaler=canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1600,900);
            scaler.matchWidthOrHeight=.65f;
            RectTransform Panel(string id,float lo,float hi,Color color)
            {
                var img=new GameObject(id,typeof(RectTransform),typeof(Image)).GetComponent<Image>();
                img.color=color;
                var r=img.rectTransform;
                r.SetParent(canvas.transform,false);
                r.anchorMin=new Vector2(0,lo);
                r.anchorMax=new Vector2(1,hi);
                r.offsetMin=r.offsetMax=Vector2.zero;
                return r;
            }
            TMP_Text Label(string name,float lo,float hi,int size,Color tint)
            {
                var p=Panel(name,lo,hi,new Color(.028f,.018f,.06f,.88f));
                var txt=new GameObject("Text",typeof(RectTransform),typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
                var r=txt.rectTransform;
                r.SetParent(p,false);
                r.anchorMin=Vector2.zero;
                r.anchorMax=Vector2.one;
                r.offsetMin=new Vector2(32,2);
                r.offsetMax=new Vector2(-32,-2);
                txt.alignment=TextAlignmentOptions.Center;
                txt.enableAutoSizing=true;
                txt.fontSizeMin=14;
                txt.fontSizeMax=size;
                txt.color=tint;
                return txt;
            }
            Color gold=new Color(1,.78f,.4f);
            c.header=Label("Act",.916f,1,32,gold);
            Panel("Gold rule",.912f,.916f,gold);
            c.caption=Label("Dialogue",.074f,.212f,33,Color.white);
            c.controls=Label("Controls",0,.074f,24,gold);
            c.shade=Panel("Fade",0,1,Color.black).gameObject.AddComponent<CanvasGroup>();
        }

        static void Register(Chapter7Dashanan c)
        {
            var q=AssetDatabase.LoadAssetAtPath<QuestDefinition>(Story+"Quests/QuestDefinition_Chapter7.asset");
            if(!q) q=Save(ScriptableObject.CreateInstance<QuestDefinition>(),Story+"Quests/QuestDefinition_Chapter7.asset");
            var ch=AssetDatabase.LoadAssetAtPath<ChapterDefinition>(Story+"Chapters/ChapterDefinition_Chapter7.asset");
            if(!ch) ch=Save(ScriptableObject.CreateInstance<ChapterDefinition>(),Story+"Chapters/ChapterDefinition_Chapter7.asset");
            const string id="ch7-rise-of-dashanan";
            var so=new SerializedObject(q);
            so.FindProperty("_questId").stringValue=id;
            so.FindProperty("_title").stringValue=Title;
            so.FindProperty("_summary").stringValue="Relive Ravana’s trials on Kailash and witness his choice in Lanka.";
            so.FindProperty("_sceneName").stringValue=Name;
            var objectives=so.FindProperty("_objectives");
            string[] labels={"Arrive in golden Lanka","Remember the origins of Dashanan","Lift Kailash and offer a hymn to Shiva","Master Chandrahasa and the storm","Hear Vibhishana’s warning","Witness Sita’s faith in Ashok Vatika"};
            objectives.arraySize=labels.Length;
            for(int i=0;i<labels.Length;i++)
            {
                var o=objectives.GetArrayElementAtIndex(i);
                o.FindPropertyRelative("_objectiveId").intValue=(int)QuestObjectiveId.ArriveInGoldenLanka+i;
                o.FindPropertyRelative("_description").stringValue=labels[i];
                o.FindPropertyRelative("_completionType").intValue=(int)ObjectiveCompletionType.StoryEvent;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            var chapter=new SerializedObject(ch);
            chapter.FindProperty("_chapterId").stringValue=id;
            chapter.FindProperty("_chapterNumber").intValue=7;
            chapter.FindProperty("_title").stringValue=Title;
            chapter.FindProperty("_synopsis").stringValue="Across the southern sea, Ravana returns to golden Lanka with Sita. Her words draw him back to the day his flying palace halted at Mount Kailash.\n\nStep into Ravana’s past. Raise the mountain, offer a hymn to Lord Shiva and receive Chandrahasa. Master its gifts in a vision of combat.\n\nBack in the royal court, Vibhishana asks his brother to remember what it meant to bow before Shiva.";
            chapter.FindProperty("_completionSummary").stringValue="Ravana refuses Vibhishana’s plea. In Ashok Vatika, Sita holds fast to hope as Rama journeys toward Kishkindha.";
            var main=chapter.FindProperty("_mainQuests");
            main.arraySize=1;
            main.GetArrayElementAtIndex(0).objectReferenceValue=q;
            chapter.ApplyModifiedPropertiesWithoutUndo();
            var campaign=Load<CampaignDefinition>(Story+"Campaigns/RamayanaCampaign.asset");
            if(!campaign.Chapters.Contains(ch))
            {
                var data=new SerializedObject(campaign);
                var chapters=data.FindProperty("_chapters");
                chapters.arraySize++;
                chapters.GetArrayElementAtIndex(chapters.arraySize-1).objectReferenceValue=ch;
                data.ApplyModifiedPropertiesWithoutUndo();
            }
            c.quest=c.gameObject.AddComponent<QuestManager>();
            var quests=new SerializedObject(c.quest);
            quests.FindProperty("_questDefinition").objectReferenceValue=q;
            quests.ApplyModifiedPropertiesWithoutUndo();
            var progress=new SerializedObject(c.gameObject.AddComponent<CampaignProgressionManager>());
            progress.FindProperty("_campaignDefinition").objectReferenceValue=campaign;
            progress.FindProperty("_questManagerComponent").objectReferenceValue=c.quest;
            progress.ApplyModifiedPropertiesWithoutUndo();
            var builds=EditorBuildSettings.scenes.ToList();
            if(!builds.Any(s=>s.path==Path)) builds.Add(new EditorBuildSettingsScene(Path,true));
            EditorBuildSettings.scenes=builds.ToArray();
            AssetDatabase.SaveAssetIfDirty(q);
            AssetDatabase.SaveAssetIfDirty(ch);
            AssetDatabase.SaveAssetIfDirty(campaign);
        }

        [MenuItem("Project Ayodhya/Build Chapter 7 Rise of Dashanan")]
        public static void Build()
        {
            if(Application.isPlaying || SceneManager.GetSceneByPath(Path).isLoaded)
                throw new System.InvalidOperationException("Close Chapter 7 and exit Play Mode first.");
            if(AssetDatabase.LoadAssetAtPath<SceneAsset>(Path)!=null)
                throw new System.InvalidOperationException("Chapter 7 already exists.");
            if(!AssetDatabase.IsValidFolder("Assets/Art/Chapter7")) AssetDatabase.CreateFolder("Assets/Art","Chapter7");
            var previous=SceneManager.GetActiveScene();
            var scene=EditorSceneManager.OpenScene("Assets/Scenes/Lanka_GoldenKingdom.unity",OpenSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            try
            {
                var c=new GameObject("Chapter 7").AddComponent<Chapter7Dashanan>();
                var roots=scene.GetRootGameObjects();
                c.lanka=roots.First(x=>x.name.StartsWith("Lanka •")).transform;
                c.lens=roots.Select(x=>x.GetComponent<Camera>()).First(x=>x!=null);
                if(!c.lens.GetComponent<AudioListener>())c.lens.gameObject.AddComponent<AudioListener>();
                c.sound=c.gameObject.AddComponent<AudioSource>();
                c.bell=Load<AudioClip>("Assets/Art/UI/Abilities/Ready.wav");
                c.thunder=Load<AudioClip>("Assets/Resources/VFX/GuardianThunder.wav");
                c.gardenSita=c.lanka.GetComponentsInChildren<Transform>(true).First(t=>t.name=="Sita in Ashoka Vatika");
                c.ship=Actor("Art/Chapter6/PushpakaVimana_Mobile.fbx","Pushpak",new Vector3(-38,39,-170));
                c.sita=Actor("Prefabs/Characters/Sita_Character.prefab","Sita aboard Pushpak",Vector3.zero);
                c.hero=Actor("Prefabs/Enemies/Ravana_Boss.prefab","Dashanan",Vector3.zero).GetComponent<RavanaAnimationDriver>();
                c.sword=c.hero.GetComponentsInChildren<Transform>(true).First(t=>t.name=="SwordHandSocket").GetChild(0);
                c.brother=Actor("Prefabs/Characters/Lakshmana_Character.prefab","Vibhishana",new Vector3(175,3.6f,41));
                foreach(var t in c.brother.GetComponentsInChildren<Transform>(true))
                    if(t.name.StartsWith("Lakshmana_Bow")||t.name.StartsWith("Lakshmana_Quiver")) t.gameObject.SetActive(false);
                Tint(c.brother,new Color(.46f,1,.82f));
                c.rama=Actor("Prefabs/Player/Rama_Character.prefab","Rama on the southern trail",new Vector3(300,0,0));
                c.rama.rotation=Quaternion.Euler(0,180,0);
                Part(null,"Southern trail",PrimitiveType.Cylinder,new Vector3(300,-1,0),new Vector3(48,1,48),Load<Material>("Assets/Art/Materials/Chapter5Forest/Ch5_ClearingEarth.mat"));
                for(int i=0;i<12;i++)
                    Actor("Prefabs/Environment/Forest/Forest_Tree_SalCanopy.prefab","Sal",new Vector3(300+(i%2==0?1:-1)*(4+i%3),0,i-2));
                c.rama.gameObject.SetActive(false);
                Mountains(c);
                Hud(c);
                Register(c);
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
