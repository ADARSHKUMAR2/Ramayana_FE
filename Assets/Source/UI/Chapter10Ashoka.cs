using Source.Player;
using Source.Quests;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static Source.Interaction.QuestObjectiveId;

namespace Source.UI
{
    public sealed partial class Chapter10Ashoka : MonoBehaviour
    {
        public QuestManager quest;
        public HanumanAnimationDriver hero;
        public Animator animator;
        public Camera lens;
        public Transform sita, ring, jewel, alarmGuard, marker;
        public Transform[] clues, guards, paths;
        public Vector3[] patrolEnds;
        public TMP_Text header, caption, controls;
        public CanvasGroup shade;
        public AudioSource sound;
        public AudioClip bell, alarm;
        public float speed=6, smallDuration=4, recharge=6;
        public Vector3 gate, gardenStart;
        public const float Sight=9, HalfAngle=35;
        enum Stage { Arrival, Infiltrate, Search, Gate, Garden, Greeting, Message, Answer, Alarm, Dahan, Complete }
        ChapterHud hud;
        Stage stage;
        Vector3 checkpoint, baseScale, cameraPoint;
        Vector3[] starts;
        Vector2 origin;
        bool dragging;
        int found, lastRange=-1;
        float time, suspicion, small, cooldown, notice, grace;
        GameObject mobileInteractGo;
        RectTransform mobileInteractRt;
        TMP_Text mobileInteractLbl;
        bool canShowInteractPrompt;
        Transform Body=>hero.transform;
        static readonly Vector3 Up=Vector3.up;
        static readonly Vector3 Follow=new Vector3(0,10,-8);
        static float Range(Vector3 a,Vector3 b) => Vector2.Distance(new Vector2(a.x,a.z),new Vector2(b.x,b.z));

        void Start()
        {
            hud = ChapterHud.Install(header, caption, controls, "X");
            Cursor.lockState=CursorLockMode.None;
            Cursor.visible=true;
            BuildMobileInteractButton();
            starts=System.Array.ConvertAll(guards,g=>g.position);
            foreach(var g in guards) g.GetComponent<Animator>().SetFloat("MoveSpeed",.53f);
            baseScale=Body.localScale;
            checkpoint=Body.position;
            animator.SetBool("IsGrounded",true);
            shade.alpha=1;
            header.text="THE GARDEN OF ASHOKA";
            caption.text="HANUMAN     Somewhere behind these walls, Mother Sita waits. I must pass unseen.";
            controls.text = Touchscreen.current != null ? "TAP TO SKIP" : "ENTER   /   TAP TO SKIP";
            cameraPoint=checkpoint+Follow;
        }

        void Shot(Vector3 eye,Vector3 focus,float field)
        {
            lens.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(focus-eye));
            lens.fieldOfView=field;
        }

        void Begin(Stage next)
        {
            stage=next;
            time=0;
            lastRange=-1;
        }

        void Say(string line,float seconds=3)
        {
            caption.text=line;
            notice=seconds;
            lastRange=-1;
        }

        void BuildMobileInteractButton()
        {
            mobileInteractGo = new GameObject("Chapter10InteractUI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            var canvas = mobileInteractGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 120;
            var scaler = mobileInteractGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var btnGo = new GameObject("InteractButton", typeof(RectTransform), typeof(Image));
            btnGo.transform.SetParent(mobileInteractGo.transform, false);
            mobileInteractRt = btnGo.GetComponent<RectTransform>();
            mobileInteractRt.anchorMin = mobileInteractRt.anchorMax = new Vector2(1f, 0f);
            mobileInteractRt.pivot = new Vector2(0.5f, 0.5f);
            mobileInteractRt.anchoredPosition = new Vector2(-185f, 195f);
            mobileInteractRt.sizeDelta = new Vector2(160f, 160f);
            var bg = btnGo.GetComponent<Image>();
            bg.sprite = Resources.Load<Sprite>("UI/Mobile/btn_fire");
            bg.color = Color.white;
            bg.raycastTarget = false;

            var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconGo.transform.SetParent(mobileInteractRt, false);
            var icon = iconGo.GetComponent<Image>();
            icon.sprite = Resources.Load<Sprite>("UI/Mobile/icon_use");
            icon.color = new Color(1f, 0.96f, 0.65f, 1f);
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            RoyalFrame.Fit(icon.rectTransform, 0.18f, 0.20f, 0.82f, 0.84f);

            var pillGo = new GameObject("LabelPill", typeof(RectTransform), typeof(Image));
            pillGo.transform.SetParent(mobileInteractRt, false);
            var pr = pillGo.GetComponent<RectTransform>();
            pr.anchorMin = new Vector2(-0.14f, -0.24f);
            pr.anchorMax = new Vector2(1.14f, 0.06f);
            pr.offsetMin = pr.offsetMax = Vector2.zero;
            var pi = pillGo.GetComponent<Image>();
            pi.color = new Color(0.10f, 0.05f, 0.06f, 0.90f);
            pi.raycastTarget = false;
            var po = pillGo.AddComponent<Outline>();
            po.effectColor = new Color(1f, 0.80f, 0.40f, 0.85f);
            po.effectDistance = new Vector2(1.2f, -1.2f);

            var lblGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            lblGo.transform.SetParent(pr, false);
            mobileInteractLbl = lblGo.GetComponent<TextMeshProUGUI>();
            if (controls != null) mobileInteractLbl.font = controls.font;
            mobileInteractLbl.text = "INTERACT";
            mobileInteractLbl.color = new Color(1f, 0.94f, 0.78f, 1f);
            mobileInteractLbl.fontStyle = FontStyles.Bold;
            mobileInteractLbl.alignment = TextAlignmentOptions.Center;
            mobileInteractLbl.enableAutoSizing = true;
            mobileInteractLbl.fontSizeMin = 12f;
            mobileInteractLbl.fontSizeMax = 20f;
            mobileInteractLbl.raycastTarget = false;
            RoyalFrame.Fit(mobileInteractLbl.rectTransform, 0.05f, 0.05f, 0.95f, 0.95f);

            mobileInteractGo.SetActive(false);
        }

        void UpdateMobileInteractVisual()
        {
            if (mobileInteractGo == null) return;
            bool show = Touchscreen.current != null && stage == Stage.Garden && canShowInteractPrompt;
            if (mobileInteractGo.activeSelf != show) mobileInteractGo.SetActive(show);
            if (!show || mobileInteractRt == null) return;
            float pulse = 1f + 0.06f * Mathf.Sin(Time.unscaledTime * 5.2f);
            mobileInteractRt.localScale = Vector3.one * pulse;
        }

        Vector2 InputMove(out bool use,out bool shrink,out bool tap)
        {
            var k=Keyboard.current;
            use=k!=null && (k.eKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame);
            shrink=k!=null && k.fKey.wasPressedThisFrame;
            var move=k==null?Vector2.zero:new Vector2(k.dKey.ReadValue()-k.aKey.ReadValue(),k.wKey.ReadValue()-k.sKey.ReadValue());
            tap=false;
            if(Touchscreen.current!=null)
            {
                Vector2 inv=new Vector2(1f/Mathf.Max(1f,Screen.width),1f/Mathf.Max(1f,Screen.height));
                foreach(var finger in Touchscreen.current.touches)
                {
                    bool pressed=finger.press.wasPressedThisFrame;
                    bool held=finger.press.isPressed;
                    if(!pressed && !held) continue;
                    var pos=finger.position.ReadValue();
                    var start=finger.startPosition.ReadValue();
                    var point=new Vector2(pos.x*inv.x,pos.y*inv.y);
                    var startN=new Vector2(start.x*inv.x,start.y*inv.y);
                    if(pressed)
                    {
                        tap=true;
                        origin=point;
                        bool hitBtn=mobileInteractRt!=null && mobileInteractGo!=null && mobileInteractGo.activeInHierarchy &&
                            RectTransformUtility.RectangleContainsScreenPoint(mobileInteractRt,pos,null);
                        use|=hitBtn || point.x>=.68f;
                        shrink|=!hitBtn && point.x>=.55f && point.x<.68f;
                    }
                    if(held && startN.x<.55f) move=(point-startN)*8;
                }
                return Vector2.ClampMagnitude(move,1);
            }
            var pointer=Pointer.current;
            tap=pointer!=null && pointer.press.wasPressedThisFrame;
            if(pointer!=null)
            {
                var point=pointer.position.ReadValue()/new Vector2(Mathf.Max(1f,Screen.width),Mathf.Max(1f,Screen.height));
                if(tap)
                {
                    origin=point;
                    dragging=point.x<.55f;
                    use|=point.x>=.78f;
                    shrink|=point.x>=.55f && point.x<.78f;
                }
                if(pointer.press.isPressed && dragging) move=(point-origin)*8;
            }
            return Vector2.ClampMagnitude(move,1);
        }

        bool Walkable(Vector3 p)
        {
            foreach(var path in paths)
            {
                if(path==paths[2] && stage!=Stage.Gate) continue;
                if(path==paths[1] && stage==Stage.Infiltrate) continue;
                if((path==paths[paths.Length-1])!=(stage==Stage.Garden)) continue;
                var local=path.InverseTransformPoint(p);
                if(Mathf.Abs(local.x)<=.5f-.35f/path.localScale.x && Mathf.Abs(local.z)<=.5f-.35f/path.localScale.z) return true;
            }
            return false;
        }

        void Move(Vector2 input,float dt)
        {
            Vector3 p=Body.position;
            float stride=dt*speed*(small>0?.78f:1);
            Vector3 x=p+Vector3.right*input.x*stride;
            if(Walkable(x)) p=x;
            Vector3 z=p+Vector3.forward*input.y*stride;
            if(Walkable(z)) p=z;
            var motion=p-Body.position;
            if(motion.sqrMagnitude>.000001f)
                Body.rotation=Quaternion.Slerp(Body.rotation,Quaternion.LookRotation(motion),1-Mathf.Exp(-17*dt));
            animator.SetFloat("MoveSpeed",motion.sqrMagnitude>.000001f?input.magnitude:0,.09f,dt);
            Body.position=p;
        }

        void Patrol(float dt)
        {
            bool seen=false;
            for(int i=0;i<guards.Length;i++)
            {
                var g=guards[i];
                Vector3 lane=patrolEnds[i]-starts[i];
                float t=Mathf.Repeat(Time.time*2.3f/lane.magnitude+i*.37f,2);
                g.position=starts[i]+lane*Mathf.PingPong(t,1);
                g.forward=t<1?lane:-lane;
                Vector3 d=Body.position-g.position;
                float distance=d.magnitude;
                if(distance<1.2f || (small<=0 && distance<Sight && Vector3.Dot(g.forward,d.normalized)>Mathf.Cos(HalfAngle*Mathf.Deg2Rad)))
                    seen=true;
            }
            suspicion=Mathf.Clamp01(suspicion+dt*(seen && grace<=0?1.15f:-.8f));
            if(suspicion<1) return;
            suspicion=small=0;
            grace=2;
            cooldown=0;
            Body.position=checkpoint;
            cameraPoint=checkpoint+Follow;
            shade.alpha=.85f;
            sound.PlayOneShot(alarm,.4f);
            Source.Quests.ChapterMastery.Observe(10, Source.Quests.ChapterMastery.First);
            Say("Spotted! Back at the last safe point. Use Anima to slip through the patrols.");
        }

        void Guide(Vector3 point,string label,bool interact)
        {
            marker.position=new Vector3(point.x,Body.position.y+.08f,point.z);
            if(notice>0) return;
            Vector3 d=point-Body.position;
            int range=Mathf.CeilToInt(Range(point,Body.position));
            string direction=Mathf.Abs(d.x)>Mathf.Abs(d.z)?(d.x>0?"EAST":"WEST"):(d.z>0?"NORTH":"SOUTH");
            int code=range*4+(direction=="NORTH"?0:direction=="SOUTH"?1:direction=="WEST"?2:3);
            if(code==lastRange) return;
            lastRange=code;
            string place = stage==Stage.Garden ? "ASHOKA VATIKA" : stage==Stage.Gate ? "WESTERN STAIR" : "LANKA";
            hud.Guide(place,label,direction.Substring(0,1),range,interact && range<=3);
        }

        void Update()
        {
            float dt=Time.deltaTime;
            if(dt<=0) return;
            time+=dt;
            notice-=dt;
            grace-=dt;
            shade.alpha=Mathf.MoveTowards(shade.alpha,0,dt*1.7f);
            Vector2 move=InputMove(out bool use,out bool shrink,out bool tap);
            UpdateMobileInteractVisual();
            if(stage==Stage.Dahan)
            {
                dahanMove=move;
                dahanUse=use;
                dahanTap=tap;
                return;
            }
            if(stage==Stage.Arrival)
            {
                float u=Mathf.SmoothStep(0,1,time/7);
                Shot(Vector3.Lerp(checkpoint+new Vector3(21,20,-24),cameraPoint,u),
                    Vector3.Lerp(new Vector3(0,22,15),checkpoint+Up,u),55);
                if(time>=7 || use || tap)
                {
                    Begin(Stage.Infiltrate);
                    Say("Stay outside red sight lines. Anima makes you tiny for four seconds. Keep clear of the guards themselves.",4);
                }
                return;
            }
            if(stage>=Stage.Greeting) { Meeting(use || tap,shrink); return; }
            small=Mathf.Max(0,small-dt);
            cooldown=Mathf.Max(0,cooldown-dt);
            if(stage!=Stage.Garden)
            {
                if(shrink && cooldown<=0)
                {
                    small=smallDuration;
                    cooldown=smallDuration+recharge*Source.Combat.PunyaSkills.Recharge;
                    sound.PlayOneShot(bell);
                }
                Patrol(dt);
            }
            Body.localScale=Vector3.Lerp(Body.localScale,baseScale*(small>0?.32f:1),1-Mathf.Exp(-15*dt));
            Move(move,dt);
            cameraPoint=Vector3.Lerp(cameraPoint,Body.position+Follow,1-Mathf.Exp(-10*dt));
            Shot(cameraPoint,Body.position+Up,55);
            if(suspicion>0) controls.SetText("<color=#FF855E>ALERT   {0}%</color>      •      LEAVE THE RED CONE",suspicion*100);
            else if(stage==Stage.Garden) controls.text = Touchscreen.current != null
                ? "DRAG TO MOVE                              TAP TALK TO INTERACT"
                : "WASD   /   DRAG TO MOVE                              E   /   INTERACT";
            else if(cooldown>0) controls.SetText(small>0?"MOVE          ANIMA ACTIVE   {0:1}s          E   INTERACT":"MOVE          ANIMA READY IN   {0:1}s          E   INTERACT",small>0?small:cooldown);
            else controls.text=ChapterHud.Travel;
            Vector3 p=Body.position;
            if(stage==Stage.Infiltrate)
            {
                header.text="Cross the Southern Rampart";
                Guide(paths[1].position,"Reach the crossroads",false);
                if(Range(p,paths[1].position)>4) return;
                checkpoint=paths[1].position+Up*.25f;
                quest.CompleteObjective(EnterLankaUnseen);
                Begin(Stage.Search);
            }
            if(stage==Stage.Search)
            {
                header.text=found==0?"SEARCH BOTH TERRACES     •     0 / 2":"SEARCH BOTH TERRACES     •     1 / 2";
                int i=clues[0].gameObject.activeSelf && (!clues[1].gameObject.activeSelf || p.x<0)?0:1;
                Guide(clues[i].position,i==0?"Read the watch orders":"Inspect the flower basket",true);
                if(!use || Range(p,clues[i].position)>3) return;
                clues[i].gameObject.SetActive(false);
                checkpoint=p;
                sound.PlayOneShot(bell);
                Say(i==0?"Watch orders     •     Guard the princess beyond the western stair. No visitors.":"Fresh Ashoka blossoms. The basket bears the seal of the royal garden.",4);
                if(++found<2) return;
                quest.CompleteObjective(TraceAshokaClues);
                Begin(Stage.Gate);
            }
            else if(stage==Stage.Gate)
            {
                header.text="Enter Ashoka Vatika";
                var corner=paths[2].position;
                corner.z=paths[1].position.z;
                bool turn=p.x>corner.x+5.5f && p.z>corner.z-6;
                Guide(turn?corner:gate,turn?"Follow the west terrace":"Open the garden passage",!turn);
                if(!use || Range(p,gate)>3) return;
                quest.CompleteObjective(ReachVatikaGate);
                Begin(Stage.Garden);
                shade.alpha=1;
                small=cooldown=suspicion=0;
                Body.localScale=baseScale;
                Body.SetPositionAndRotation(gardenStart,Quaternion.identity);
                cameraPoint=gardenStart+Follow;
                foreach(var g in guards) g.gameObject.SetActive(false);
                Say("A voice beneath the Ashoka trees whispers Rama’s name.");
            }
            else if(stage==Stage.Garden)
            {
                header.text="Approach Sita";
                Vector3 sitaSpot=sita.position+sita.forward*1.4f;
                float distToSita=Range(p,sitaSpot);
                canShowInteractPrompt=distToSita<=4.5f;
                if(mobileInteractLbl!=null) mobileInteractLbl.text="TALK";
                Guide(sita.position+sita.forward*2,"Speak to Sita",canShowInteractPrompt);
                if(!use || distToSita>4.5f) return;
                canShowInteractPrompt=false;
                Begin(Stage.Greeting);
                quest.CompleteObjective(FindSitaInGarden);
                marker.gameObject.SetActive(false);
                Body.SetPositionAndRotation(sita.position+sita.forward*2.3f,Quaternion.LookRotation(-sita.forward));
                animator.SetFloat("MoveSpeed",0);
                hero.SetNamastePose(true);
                shade.alpha=.65f;
            }
        }

        void Meeting(bool use,bool menu)
        {
            var k=Keyboard.current;
            if(stage==Stage.Complete)
            {
                if(time<.6f) return;
                if(menu || (Pointer.current!=null && Pointer.current.press.wasPressedThisFrame && origin.x>.5f)) SceneManager.LoadScene("Menu");
                else if(use || (k!=null && k.spaceKey.wasPressedThisFrame)) SceneManager.LoadScene(gameObject.scene.name);
                return;
            }
            var focus=sita.position+Up*1.4f;
            float u=Mathf.SmoothStep(0,1,time/4);
            header.text="ASHOKA VATIKA     •     RAMA’S MESSENGER";
            if(stage==Stage.Greeting)
            {
                Shot(focus+new Vector3(2.7f-u,.32f,-3),focus-Vector3.forward,43);
                caption.text="SITA     You speak my lord’s name in Ravana’s garden. How shall I know he sent you?";
                controls.text="E   /   TAP TO OFFER RAMA’S RING";
                if(!use || time<.65f) return;
                ring.gameObject.SetActive(true);
                Begin(Stage.Message);
            }
            else if(stage==Stage.Message)
            {
                ring.position=Vector3.Lerp(Body.position+Up*1.42f,focus,Mathf.SmoothStep(.24f,.84f,time/2));
                Shot(ring.position+new Vector3(.65f+.7f*u,.14f,-1.1f),ring.position,38);
                caption.text="HANUMAN     Mother, Shri Ram placed this ring in my hands. He and Lakshmana are safe. He will come for you.";
                controls.text="E   /   TAP TO CONTINUE";
                if(!use || time<2) return;
                quest.CompleteObjective(GiveRamasRing);
                ring.gameObject.SetActive(false);
                jewel.gameObject.SetActive(true);
                Begin(Stage.Answer);
            }
            else if(stage==Stage.Answer)
            {
                Shot(focus+new Vector3(.85f,.1f,-2.1f),focus,39);
                caption.text="SITA     Take my Chudamani to Rama. Remind him of the day at Chitrakuta. Tell him I wait.";
                controls.text="E   /   TAP TO ACCEPT THE CHUDAMANI";
                if(!use || time<1) return;
                jewel.gameObject.SetActive(false);
                alarmGuard.gameObject.SetActive(true);
                hero.SetNamastePose(false);
                Body.forward=sita.forward;
                sound.PlayOneShot(alarm,.6f);
                Begin(Stage.Alarm);
            }
            else
            {
                header.text="THE ALARM IS RAISED";
                Shot(Body.position+new Vector3(1.4f,2.1f,1.6f),alarmGuard.position+Up,50-15*u);
                caption.text="RAKSHASA     An intruder in the garden! Seal the gates!";
                controls.text = Touchscreen.current != null ? "TAP TO SKIP" : "ENTER   /   TAP TO SKIP";
                if(time<4 && !use) return;
                quest.CompleteObjective(ReceiveChudamani);
                Begin(Stage.Dahan);
                StartCoroutine(LankaDahan());
            }
        }
    }
}
