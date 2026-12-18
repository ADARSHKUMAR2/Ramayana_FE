using System.Linq;
using Source.Interaction;
using Source.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static Source.Editor.Chapter8Builder;
using static Source.UI.Chapter14FinalBattle;

namespace Source.Editor
{
    public static class Chapter14Builder
    {
        const string Name = "Chapter14_TheFinalBattleOfLanka";
        const string Path = "Assets/Scenes/" + Name + ".unity";
        const string Island = "Assets/Scenes/Lanka_GoldenKingdom.unity";
        static readonly Color Gold = new Color(1,.76f,.29f);
        static readonly Color Red = new Color(1,.12f,.055f);

        static Transform Actor(string path, string label, Vector3 p, float yaw=0, float scale=1)
        {
            var t = Model(path,label,p,yaw,scale);
            foreach (var b in t.GetComponentsInChildren<MonoBehaviour>(true)) if (b) b.enabled=false;
            foreach (var canvas in t.GetComponentsInChildren<Canvas>(true)) canvas.gameObject.SetActive(false);
            foreach (var rb in t.GetComponentsInChildren<Rigidbody>(true)) rb.isKinematic=true;
            foreach (var a in t.GetComponentsInChildren<Animator>()) a.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            return t;
        }

        static Transform Ring(string name, Color color, bool flat=true)
        {
            var root = Wheel(name,1,Vector3.zero);
            foreach (var line in root.GetComponentsInChildren<LineRenderer>(true))
                line.startColor=line.endColor=color;
            if (flat) root.rotation=Quaternion.Euler(90,0,0);
            return root;
        }

        static Transform Projectile(string label, Color tint)
        {
            var t=Actor("Player/Rama_Arrow",label,Vector3.zero);
            var trail=t.gameObject.AddComponent<TrailRenderer>();
            trail.sharedMaterial=Asset<Material>("Art/Chapter7/Radiance.mat");
            trail.startWidth=.13f;
            trail.endWidth=0;
            trail.startColor=tint;
            trail.endColor=new Color(tint.r,tint.g,tint.b,0);
            trail.time=.23f;
            t.gameObject.SetActive(false);
            return t;
        }

        static void Battlefield(Chapter14FinalBattle c)
        {
            RenderSettings.fog=true;
            RenderSettings.fogDensity=.006f;
            RenderSettings.fogColor=new Color(.84f,.57f,.41f);
            var road=new GameObject("Lanka • The broken causeway").transform;
            road.position=P(0,0);
            var stone=Mat("AltarStone");
            var gold=Mat("AltarGoldSeal");
            var wood=Mat("BridgeLogWood");
            Part(road,"Causeway",PrimitiveType.Cube,Vector3.down*2,new Vector3(46,4,66),Mat("ClearingEarth"));
            Part(road,"Duel court",PrimitiveType.Cylinder,Vector3.down*.08f,new Vector3(35,.09f,35),Mat("CliffSandstone"));
            foreach (int side in new[]{-1,1})
            {
                for (int i=0; i<9; i++)
                {
                    float z=i*5-18;
                    var p=new Vector3(side*(15+i%3),0,z);
                    Forest(road,"MossyBoulder",road.position+p,1+i%4,37*i);
                    Part(road,"Broken parapet",PrimitiveType.Cube,p+Vector3.right*side*3,
                        new Vector3(2,2+i%3,4),stone).localRotation=Quaternion.Euler(0,i*19,side*11);
                    Part(road,"Splintered pike",PrimitiveType.Cylinder,p+Vector3.up,
                        new Vector3(.1f,3,.1f),wood).localRotation=Quaternion.Euler(22,0,side*(i%2==0?70:13));
                    if (i%2!=0)
                        Part(road,"Torn standard",PrimitiveType.Cube,p+new Vector3(-.69f*side,3,1.5f),
                            new Vector3(.06f,1.35f,1.85f),i<4?Mat("LanternFlame"):Mat("HavanEmbers"));
                    else
                        Part(road,"Abandoned shield",PrimitiveType.Cylinder,p+new Vector3(-side*2,.25f,1),
                            new Vector3(1.2f,.08f,1.2f),gold).localRotation=Quaternion.Euler(19,32,7);
                }
                for (int tier=0; tier<6; tier++)
                {
                    float d=7-tier*.84f;
                    var p=new Vector3(side*8,tier*1.65f,23);
                    Part(road,"Gate tower",PrimitiveType.Cylinder,p,new Vector3(d,1,d),stone);
                    Part(road,"Gilded eave",PrimitiveType.Cylinder,p+Vector3.up,
                        new Vector3(d+.55f,.12f,d+.55f),gold);
                }
            }
            c.rama=Actor("Player/Rama_Character","Rama",P(0,-11));
            c.hanuman=Actor("Characters/Hanuman_Character","Hanuman",P(0,-5));
            c.lakshmana=Actor("Characters/Lakshmana_Character","Lakshmana",P(-2,-11));
            c.ravana=Actor("Enemies/Ravana_Boss","Ravana",P(0,19),180);
            var hand=c.ravana.GetComponentsInChildren<Transform>(true).First(t=>t.name=="LeftHand");
            c.bow=Actor("Player/Kodanda_Bow","Ravana • war bow",Vector3.zero,0,1.2f);
            c.bow.SetParent(hand,false);
            c.vibhishana=Actor("Characters/Vibhishana_Character","Vibhishana",P(-3,-12));
            c.agastya=Actor("Characters/SageVishvamitra_Character","Agastya",P(-4,-12));
            c.vibhishana.gameObject.SetActive(false);
            c.agastya.gameObject.SetActive(false);
            c.guards=new Transform[3];
            c.allies=new Transform[3];
            for (int i=0; i<3; i++)
            {
                c.guards[i]=Actor("Enemies/Rakshasa_Enemy","Royal guard",P((i-1)*5,5),180);
                c.allies[i]=Actor("Characters/VanarSena/Vanar_Spearman","Vanara front",P((i-1)*5,-8));
            }
            c.arrow=Projectile("Rama • arrow",Gold);
            c.arrowTrail=c.arrow.GetComponent<TrailRenderer>();
            c.warnings=new Transform[5];
            c.bolts=new Transform[5];
            for (int i=0; i<5; i++)
            {
                c.warnings[i]=Ring("Volley • impact",Red);
                c.bolts[i]=Projectile("Ravana • arrow",Red);
            }
            c.pulse=Ring("Gada • reach",Gold);
            c.sun=Ring("Aditya Hridaya",Gold,false);
            c.ward=Ring("Counter",Color.cyan,false);
        }

        static void Chariot(Chapter14FinalBattle c)
        {
            var cart=c.chariot=new GameObject("Indra • celestial chariot").transform;
            var gold=Mat("AltarGoldSeal");
            var red=Mat("HavanEmbers");
            var wood=Mat("BridgeLogWood");
            Part(cart,"Deck",PrimitiveType.Cylinder,new Vector3(.3f,.78f,0),new Vector3(3.5f,.14f,3.2f),wood);
            Part(cart,"Sun rim",PrimitiveType.Cylinder,new Vector3(.3f,.94f,0),new Vector3(3.6f,.01f,3.3f),gold);
            Part(cart,"Driver seat",PrimitiveType.Cube,new Vector3(1,1.18f,.52f),new Vector3(.75f,.45f,.72f),red);
            var matali=Actor("Characters/KingDasharatha_Character","Matali",new Vector3(1,.95f,.62f),0,.94f);
            matali.SetParent(cart,false);
            c.wheels=new Transform[2];
            for (int i=0; i<2; i++)
            {
                int side=i*2-1;
                var wheel=c.wheels[i]=new GameObject("Sun wheel").transform;
                wheel.SetParent(cart,false);
                wheel.localPosition=new Vector3(.3f+side*1.68f,.65f,0);
                var rim=Wheel("Gilded tyre",.64f,Vector3.zero);
                rim.SetParent(wheel,false);
                rim.localRotation=Quaternion.Euler(0,90,0);
                rim.gameObject.SetActive(true);
                Part(wheel,"Boss",PrimitiveType.Sphere,Vector3.zero,new Vector3(.38f,.38f,.38f),gold);
                for(int j=0; j<6; j++)
                    Part(wheel,"Spoke",PrimitiveType.Cylinder,Vector3.zero,new Vector3(.06f,.65f,.06f),gold)
                        .localRotation=Quaternion.Euler(j*30,0,0);
                var mast=new Vector3(.3f+side*1.31f,1.85f,-.67f);
                Part(cart,"Mast",PrimitiveType.Cylinder,mast,new Vector3(.07f,1.18f,.07f),gold);
                Part(cart,"Finial",PrimitiveType.Sphere,mast+Vector3.up*1.2f,Vector3.one*.18f,gold);
                Part(cart,"Pennant",PrimitiveType.Cube,mast+new Vector3(0,.9f,-.51f),new Vector3(.05f,.45f,1.1f),red);
            }
            for(int i=-6; i<=6; i++)
            {
                float a=i*Mathf.PI/12;
                var p=new Vector3(.3f+1.68f*Mathf.Sin(a),1.17f,1.48f*Mathf.Cos(a));
                var q=Quaternion.Euler(0,i*15,0);
                Part(cart,"Apron",PrimitiveType.Cube,p,new Vector3(.45f,.55f,.12f),red).localRotation=q;
                Part(cart,"Rail",PrimitiveType.Cube,p+Vector3.up*.28f,new Vector3(.46f,.09f,.16f),gold).localRotation=q;
                Part(cart,"Lotus stud",PrimitiveType.Sphere,p+q*Vector3.forward*.08f,Vector3.one*.15f,gold);
            }
            cart.gameObject.SetActive(false);
        }

        static void Hud(Chapter14FinalBattle c)
        {
            Chapter7Builder.CreateHud("Lanka • Final battle",out c.header,out c.caption,out c.controls,out c.fade);
            var canvas=c.header.transform.parent.parent;
            var bars=new GameObject("Battle meters",typeof(RectTransform)).GetComponent<RectTransform>();
            c.meters=bars.gameObject;
            void Stretch(RectTransform rect,Transform parent,float l,float b,float r,float t)
            {
                rect.SetParent(parent,false);
                rect.anchorMin=new Vector2(l,b);
                rect.anchorMax=new Vector2(r,t);
                rect.offsetMin=rect.offsetMax=Vector2.zero;
            }
            Stretch(bars,canvas,.06f,.891f,.94f,.91f);
            Image Meter(string name,Color color,float x)
            {
                var bg=new GameObject(name,typeof(Image)).GetComponent<Image>();
                bg.color=new Color(.06f,.025f,.02f,.92f);
                Stretch(bg.rectTransform,bars,x,0,x+.49f,1);
                var fill=new GameObject("Health",typeof(Image)).GetComponent<Image>();
                fill.sprite=AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
                fill.type=Image.Type.Filled;
                fill.fillMethod=Image.FillMethod.Horizontal;
                fill.color=color;
                Stretch(fill.rectTransform,bg.transform,.005f,.14f,.995f,.86f);
                return fill;
            }
            c.vitality=Meter("Allies",Gold,0);
            c.enemyHealth=Meter("Enemy",Red,.51f);
            c.touchButtons=new TMP_Text[4];
            float[] bounds={0,.4f,.58f,.76f,1};
            string[] labels={"DRAG TO MOVE","DODGE","COUNTER","SHOOT"};
            for (int i=0; i<4; i++)
            {
                var p=Object.Instantiate(c.controls.transform.parent,canvas).GetComponent<RectTransform>();
                p.name=labels[i];
                Stretch(p,canvas,bounds[i]+.002f,0,bounds[i+1]-.002f,.09f);
                var label=c.touchButtons[i]=p.GetComponentInChildren<TMP_Text>();
                label.text=labels[i];
                label.fontSizeMax=32;
                label.rectTransform.offsetMin=new Vector2(4,0);
                label.rectTransform.offsetMax=new Vector2(-4,0);
                p.gameObject.SetActive(false);
            }
            c.fade.transform.SetAsLastSibling();
            c.fade.alpha=0;
            c.meters.SetActive(false);
        }

        [MenuItem("Project Ayodhya/Build Chapter 14 The Final Battle of Lanka")]
        public static void Build()
        {
            if (Application.isPlaying || SceneManager.GetSceneByPath(Island).isLoaded || AssetDatabase.LoadAssetAtPath<SceneAsset>(Path))
                throw new System.InvalidOperationException("Exit Play Mode, close the Lanka source and use an unused chapter path.");
            var previous=SceneManager.GetActiveScene();
            var scene=EditorSceneManager.OpenScene(Island,OpenSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            try
            {
                var c=new GameObject("Chapter 14").AddComponent<Chapter14FinalBattle>();
                c.lens=scene.GetRootGameObjects().Select(o=>o.GetComponent<Camera>()).First(cam=>cam);
                c.lens.nearClipPlane=.06f;
                c.lens.transform.position=P(-10,-18,6);
                c.lens.transform.LookAt(P(-2,-11,1.25f));
                if (!c.lens.GetComponent<AudioListener>()) c.lens.gameObject.AddComponent<AudioListener>();
                c.sound=c.gameObject.AddComponent<AudioSource>();
                c.bell=Asset<AudioClip>("Art/UI/Abilities/Ready.wav");
                c.thunder=Asset<AudioClip>("Resources/VFX/GuardianThunder.wav");
                Battlefield(c);
                Chariot(c);
                Hud(c);
                // Import the scene before RegisterChapter records its GUID in Build Settings.
                if (!EditorSceneManager.SaveScene(scene,Path,true)) throw new System.IO.IOException(Path);
                AssetDatabase.ImportAsset(Path,ImportAssetOptions.ForceSynchronousImport);
                c.quest=Chapter7Builder.RegisterChapter(c.gameObject,14,Name,"The Final Battle of Lanka","ch14-final-battle",
                    "Protect the Vanaras and face Ravana in the last duel at Lanka.",
                    "The sun rises over a broken causeway. Lakshmana stands beside Rama once more. Beyond the shattered banners, Ravana leads his last guards from Lanka.\n\nDefend the line as Hanuman. Take up Rama's bow, evade the volleys and guide Indra's chariot. In the stillness before the final arrow, listen to Agastya and Matali.",
                    "Vibhishana takes responsibility for Lanka. Ahead lie Rama's reunion with Sita and the journey home to Ayodhya.",
                    QuestObjectiveId.DefendVanaraFront,new[]{"Defend the Vanaras as Hanuman","Break Ravana's volleys as Rama",
                        "Face Ravana from Indra's chariot","Draw and release the Brahmastra","Stand with Vibhishana"});
                if (!EditorSceneManager.SaveScene(scene,Path,true)) throw new System.IO.IOException(Path);
            }
            finally
            {
                SceneManager.SetActiveScene(previous);
                EditorSceneManager.CloseScene(scene,true);
            }
        }
    }
}
