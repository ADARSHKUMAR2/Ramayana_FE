using Source.Audio;
using Source.Player;
using Source.Quests;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Source.UI
{
    public sealed class Chapter9GreatLeap : MonoBehaviour
    {
        public QuestManager quest;
        public HanumanAnimationDriver hero;
        public Animator animator;
        public Transform arm, elbow, neck, beacon, landing;
        public Transform[] ledges, passages, storms;
        public Camera lens;
        public TMP_Text header, caption, controls;
        public CanvasGroup fade;
        public TrailRenderer wake;
        public AudioSource sound;
        public AudioClip chime, impact;
        public float runSpeed=8, flightSpeed=17, jumpSpeed=11, gravity=19;
        public int firstSeal=5;
        enum Phase { Intro, Climb, Launch, Flight, Landing, ShoreBattle, End }
        Phase phase;
        Transform Body => hero.transform;
        Vector3 velocity, checkpoint, eye;
        Vector3[] stormCenters;
        Vector2 origin;
        int ledge, target, lastDistance=-1, moveTouchId=-1;
        float elapsed, vertical, boost, recharge, charge, pose, notice, jumpBuffer, grace;
        bool grounded=true, dragging, actionHeld;
        Chapter9FlightVfx flightVfx;
        GameObject mobileUiGo;
        RectTransform actionBtnRt;
        Image actionBtnIcon;
        TMP_Text actionBtnLabel;
        Sprite iconJump, iconDash;
        static readonly Vector3 Up=Vector3.up;
        static readonly Vector3 GroundView=new Vector3(0,4.7f,-7);
        static readonly Vector3 AirView=new Vector3(0,2.3f,-6.8f);

        void Start()
        {
            ChapterHud.Install(header, caption, controls, "IX");
            Cursor.lockState=CursorLockMode.None;
            Cursor.visible=true;
            checkpoint=Body.position;
            stormCenters=System.Array.ConvertAll(storms,t=>t.position);
            header.text="THE GREAT LEAP";
            caption.text="On the southern shore, the Vanaras face an ocean without a bridge.";
            controls.text = Touchscreen.current != null ? "TAP TO SKIP" : "ENTER   /   TAP TO SKIP";
            fade.alpha=1;
            animator.SetBool("IsGrounded",true);
            Frame(checkpoint+new Vector3(13,7,9),checkpoint+Up,52);
            flightVfx=Chapter9FlightVfx.Install(this);
            BuildMobileActionButton();
        }

        void BuildMobileActionButton()
        {
            iconJump = Resources.Load<Sprite>("UI/Mobile/icon_jump");
            iconDash = Resources.Load<Sprite>("UI/Mobile/icon_sprint");
            var frameSpr = Resources.Load<Sprite>("UI/Mobile/btn_fire");

            mobileUiGo = new GameObject("Chapter9MobileUI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            var canvas = mobileUiGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 120;
            var scaler = mobileUiGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var btnGo = new GameObject("ActionButton", typeof(RectTransform), typeof(Image));
            btnGo.transform.SetParent(mobileUiGo.transform, false);
            actionBtnRt = btnGo.GetComponent<RectTransform>();
            actionBtnRt.anchorMin = actionBtnRt.anchorMax = new Vector2(1f, 0f);
            actionBtnRt.pivot = new Vector2(0.5f, 0.5f);
            actionBtnRt.anchoredPosition = new Vector2(-180f, 175f);
            actionBtnRt.sizeDelta = new Vector2(168f, 168f);
            var bg = btnGo.GetComponent<Image>();
            bg.sprite = frameSpr;
            bg.color = Color.white;
            bg.raycastTarget = false;

            var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconGo.transform.SetParent(actionBtnRt, false);
            actionBtnIcon = iconGo.GetComponent<Image>();
            actionBtnIcon.sprite = iconJump;
            actionBtnIcon.color = Color.white;
            actionBtnIcon.preserveAspect = true;
            actionBtnIcon.raycastTarget = false;
            RoyalFrame.Fit(actionBtnIcon.rectTransform, 0.18f, 0.20f, 0.82f, 0.84f);

            var pillGo = new GameObject("LabelPill", typeof(RectTransform), typeof(Image));
            pillGo.transform.SetParent(actionBtnRt, false);
            var pr = pillGo.GetComponent<RectTransform>();
            pr.anchorMin = new Vector2(-0.08f, -0.22f);
            pr.anchorMax = new Vector2(1.08f, 0.06f);
            pr.offsetMin = pr.offsetMax = Vector2.zero;
            var pi = pillGo.GetComponent<Image>();
            pi.color = new Color(0.10f, 0.05f, 0.06f, 0.88f);
            pi.raycastTarget = false;
            var po = pillGo.AddComponent<Outline>();
            po.effectColor = new Color(1f, 0.80f, 0.40f, 0.80f);
            po.effectDistance = new Vector2(1.2f, -1.2f);

            var lblGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            lblGo.transform.SetParent(pr, false);
            actionBtnLabel = lblGo.GetComponent<TextMeshProUGUI>();
            if (controls != null) actionBtnLabel.font = controls.font;
            actionBtnLabel.text = "JUMP";
            actionBtnLabel.color = new Color(1f, 0.94f, 0.78f, 1f);
            actionBtnLabel.fontStyle = FontStyles.Bold;
            actionBtnLabel.alignment = TextAlignmentOptions.Center;
            actionBtnLabel.enableAutoSizing = true;
            actionBtnLabel.fontSizeMin = 12f;
            actionBtnLabel.fontSizeMax = 22f;
            actionBtnLabel.raycastTarget = false;
            RoyalFrame.Fit(actionBtnLabel.rectTransform, 0.05f, 0.05f, 0.95f, 0.95f);

            mobileUiGo.SetActive(false);
        }

        void UpdateMobileActionButton()
        {
            if (mobileUiGo == null) return;
            bool show = Touchscreen.current != null &&
                        (phase == Phase.Climb || phase == Phase.Launch || phase == Phase.Flight);
            if (mobileUiGo.activeSelf != show) mobileUiGo.SetActive(show);
            if (!show) return;

            if (phase == Phase.Climb)
            {
                if (actionBtnLabel != null) actionBtnLabel.text = "JUMP";
                if (actionBtnIcon != null && iconJump != null) actionBtnIcon.sprite = iconJump;
            }
            else if (phase == Phase.Launch)
            {
                if (actionBtnLabel != null) actionBtnLabel.text = "HOLD";
                if (actionBtnIcon != null && iconDash != null) actionBtnIcon.sprite = iconDash;
            }
            else
            {
                if (actionBtnLabel != null) actionBtnLabel.text = "DASH";
                if (actionBtnIcon != null && iconDash != null) actionBtnIcon.sprite = iconDash;
            }

            if (actionBtnRt != null)
            {
                float targetScale = actionHeld ? 0.88f : 1f;
                actionBtnRt.localScale = Vector3.Lerp(actionBtnRt.localScale, Vector3.one * targetScale, Time.unscaledDeltaTime * 18f);
            }
        }

        void OnDestroy()
        {
            if (mobileUiGo != null) Destroy(mobileUiGo);
        }

        void Frame(Vector3 position,Vector3 focus,float fov)
        {
            eye=position;
            lens.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(focus-eye));
            lens.fieldOfView=fov;
        }

        Vector2 ReadControls(out bool press,out bool tap)
        {
            var k=Keyboard.current;
            tap=false;
            press=k!=null && (k.spaceKey.wasPressedThisFrame || k.fKey.wasPressedThisFrame);
            actionHeld=k!=null && (k.spaceKey.isPressed || k.fKey.isPressed);
            Vector2 move=k==null?Vector2.zero:new Vector2(k.dKey.ReadValue()-k.aKey.ReadValue(),k.wKey.ReadValue()-k.sKey.ReadValue());

            if(Touchscreen.current!=null)
            {
                Vector2 invSize=new Vector2(1f/Mathf.Max(1f,Screen.width),1f/Mathf.Max(1f,Screen.height));
                bool moveFingerActive=false;
                foreach(var touch in Touchscreen.current.touches)
                {
                    int id=touch.touchId.ReadValue();
                    if(id==0 && !touch.press.isPressed && !touch.press.wasPressedThisFrame) continue;
                    Vector2 rawPos=touch.position.ReadValue();
                    Vector2 point=new Vector2(rawPos.x*invSize.x,rawPos.y*invSize.y);
                    bool pressedThisFrame=touch.press.wasPressedThisFrame;
                    bool isHeld=touch.press.isPressed;
                    if(!pressedThisFrame && !isHeld) continue;

                    bool onActionSide=point.x>=0.68f || (actionBtnRt!=null && mobileUiGo!=null && mobileUiGo.activeInHierarchy &&
                        RectTransformUtility.RectangleContainsScreenPoint(actionBtnRt,rawPos,null));

                    if(pressedThisFrame)
                    {
                        tap=true;
                        origin=point;
                        if(onActionSide)
                        {
                            press=true;
                        }
                        else if(moveTouchId==-1)
                        {
                            moveTouchId=id;
                            dragging=true;
                        }
                    }

                    if(isHeld)
                    {
                        if(id==moveTouchId)
                        {
                            moveFingerActive=true;
                            Vector2 startP=touch.startPosition.ReadValue();
                            Vector2 startNorm=new Vector2(startP.x*invSize.x,startP.y*invSize.y);
                            move=Vector2.ClampMagnitude((point-startNorm)*8f,1f);
                        }
                        else if(onActionSide)
                        {
                            actionHeld=true;
                        }
                    }
                }
                if(!moveFingerActive)
                {
                    moveTouchId=-1;
                    dragging=false;
                }
                return Vector2.ClampMagnitude(move,1);
            }

            var pointer=Pointer.current;
            if(pointer==null) return move;
            tap=pointer.press.wasPressedThisFrame;
            Vector2 p=pointer.position.ReadValue()/new Vector2(Mathf.Max(1f,Screen.width),Mathf.Max(1f,Screen.height));
            if(tap)
            {
                origin=p;
                dragging=p.x<.7f;
                press|=!dragging;
            }
            if(pointer.press.isPressed)
            {
                if(dragging) move=Vector2.ClampMagnitude((p-origin)*8,1);
                else actionHeld=true;
            }
            return Vector2.ClampMagnitude(move,1);
        }

        void Update()
        {
            float dt=Time.deltaTime;
            if(dt<=0) return;
            elapsed+=dt;
            notice-=dt;
            var move=ReadControls(out bool press,out bool tap);
            UpdateMobileActionButton();
            var k=Keyboard.current;
            fade.alpha=Mathf.MoveTowards(fade.alpha,0,dt*2);
            if(phase==Phase.ShoreBattle) return;
            if(phase==Phase.Intro)
            {
                float t=Mathf.SmoothStep(0,1,elapsed/8);
                if(elapsed>3.6f) caption.text="HANUMAN     For Shri Ram, I shall cross this sea and find Mother Sita.";
                Frame(checkpoint+Vector3.Lerp(new Vector3(13,7,9),GroundView,t)+Vector3.right*(6*Mathf.Sin(t*Mathf.PI)),
                    checkpoint+Up*1.3f+Vector3.forward*2*t,52+6*t);
                if(elapsed>=8 || tap || (k!=null && k.enterKey.wasPressedThisFrame))
                {
                    phase=Phase.Climb;
                    controls.text = Touchscreen.current != null
                        ? "DRAG LEFT SIDE   •   MOVE          TAP JUMP BUTTON   •   JUMP"
                        : "WASD   MOVE     SPACE   JUMP      /      DRAG LEFT SIDE TO MOVE     TAP RIGHT TO JUMP";
                    Frame(checkpoint+GroundView,checkpoint+Up*1.3f+Vector3.forward*2,58);
                    MarkLedge();
                }
                return;
            }
            if(phase==Phase.End)
            {
                float u=Mathf.SmoothStep(0,1,elapsed/6);
                Frame(landing.position+new Vector3(4*u,2+7*u,-6-6*u),landing.position+Up*(2+8*u)+Vector3.forward*16,54);
                if(elapsed<.75f) return;
                if((k!=null && k.spaceKey.wasPressedThisFrame) || (tap && origin.x<.5f))
                    SceneManager.LoadScene(gameObject.scene.name);
                else if((k!=null && k.fKey.wasPressedThisFrame) || tap) SceneManager.LoadScene("Menu");
                return;
            }
            if(phase==Phase.Climb) Climb(move,press,dt);
            else if(phase==Phase.Launch)
            {
                charge=Mathf.MoveTowards(charge,actionHeld?1:0,dt*.8f);
                caption.SetText("Gather the wind     {0}%",Mathf.Floor(charge*100));
                lens.fieldOfView=58-13*charge;
                if(charge>=1)
                {
                    quest.CompleteObjective(Source.Interaction.QuestObjectiveId.LeapAcrossOcean);
                    phase=Phase.Flight;
                    GameAudioManager.Instance?.PlayShankha(0.78f);
                    GameAudioManager.Instance?.SetMood(MusicMood.Battle);
                    sound.PlayOneShot(impact);
                    checkpoint=Body.position+Up*4+Vector3.forward*6;
                    velocity=new Vector3(0,12,20);
                    wake.emitting=true;
                    animator.SetBool("IsGrounded",false);
                    controls.text = Touchscreen.current != null
                        ? "DRAG LEFT SIDE   •   STEER          TAP DASH BUTTON   •   DASH"
                        : "A / D   STEER      W / S   RISE / DIVE      SPACE   DASH      /      DRAG LEFT SIDE     TAP RIGHT";
                    passages[0].gameObject.SetActive(true);
                    flightVfx?.OnLaunch(Body.position);
                    Notice("Steer through the gold rings. Avoid the moving red storms.");
                }
                return;
            }
            else Fly(move,press,dt);
            if(phase==Phase.End || phase==Phase.ShoreBattle) return;
            bool air=phase==Phase.Flight || phase==Phase.Landing;
            Vector3 offset=air?AirView:GroundView;
            var focus=Body.position+Up*1.3f+Vector3.forward*2;
            if(air)
            {
                var destination=phase==Phase.Landing?landing:passages[target];
                focus+=Vector3.ClampMagnitude(destination.position-Body.position,8)*.18f;
            }
            Frame(Vector3.Lerp(eye,Body.position+offset,1-Mathf.Exp(-9*dt)),focus,
                Mathf.Lerp(lens.fieldOfView,air?(boost>0?76:63):58,1-Mathf.Exp(-5*dt)));
            flightVfx?.TickFlight(dt,Body.position,air,boost>0);
        }

        void MarkLedge()
        {
            header.text=$"MOUNT MAHENDRA     •     ASCEND THE CLIFFS     {ledge} / {ledges.Length-1}";
            beacon.position=ledges[ledge+1].position+Up*.08f;
            caption.text="Jump from the edge and land on the next golden seal.";
        }

        void Climb(Vector2 move,bool press,float dt)
        {
            if(press) jumpBuffer=.15f;
            else jumpBuffer-=dt;
            grace=grounded?.12f:grace-dt;
            if(grace>0 && jumpBuffer>0)
            {
                vertical=jumpSpeed;
                jumpBuffer=grace=0;
                animator.SetTrigger("Jump");
            }
            Vector3 direction=new Vector3(move.x,0,move.y);
            animator.SetFloat("MoveSpeed",move.magnitude,.1f,dt);
            if(move.sqrMagnitude>.01f) Body.forward=direction;
            float oldY=Body.position.y;
            vertical-=gravity*dt;
            Vector3 p=Body.position+(direction*runSpeed+Up*vertical)*dt;
            grounded=false;
            for(int i=0;i<ledges.Length;i++)
            {
                Vector3 d=p-ledges[i].position;
                if(vertical>0 || d.y>0 || oldY<ledges[i].position.y || d.x*d.x+d.z*d.z>16) continue;
                p.y=ledges[i].position.y;
                vertical=0;
                grounded=true;
                if(i!=ledge+1) break;
                ledge=i;
                checkpoint=ledges[i].position;
                sound.PlayOneShot(chime);
                if(i<ledges.Length-1) MarkLedge();
                else
                {
                    quest.CompleteObjective(Source.Interaction.QuestObjectiveId.ClimbMahendra);
                    phase=Phase.Launch;
                    header.text="THE GREAT LEAP     •     CALL UPON VAYU";
                    controls.text = Touchscreen.current != null
                        ? "HOLD THE RIGHT BUTTON TO LAUNCH"
                        : "HOLD SPACE   /   HOLD RIGHT SIDE TO LAUNCH";
                    animator.SetFloat("MoveSpeed",0);
                    Body.forward=Vector3.forward;
                }
                break;
            }
            Body.position=p;
            animator.SetBool("IsGrounded",grounded);
            if(p.y<checkpoint.y-6) Retry("Missed the ledge. Jump closer to the edge.");
            if(notice<=0 && phase==Phase.Climb) caption.text="Jump from the edge and land on the next golden seal.";
        }

        void Notice(string text)
        {
            notice=2;
            caption.text=text;
            lastDistance=-1;
        }

        void Retry(string reason)
        {
            Source.Quests.ChapterMastery.Observe(9,phase==Phase.Climb ? Source.Quests.ChapterMastery.First : Source.Quests.ChapterMastery.Second);
            Body.SetPositionAndRotation(checkpoint,Quaternion.identity);
            vertical=boost=recharge=0;
            velocity=Vector3.zero;
            wake.Clear();
            grounded=phase==Phase.Climb;
            eye=checkpoint+(grounded?GroundView:AirView);
            fade.alpha=.72f;
            sound.PlayOneShot(impact,.35f);
            Notice(reason);
        }

        void Fly(Vector2 move,bool press,float dt)
        {
            bool landingRun=phase==Phase.Landing;
            boost-=dt;
            recharge-=dt;
            if(press && recharge<=0 && !landingRun)
            {
                boost=.52f;
                recharge=1.5f;
                GameAudioManager.Instance?.PlayWindDash(0.72f);
                sound.PlayOneShot(chime,.45f);
                flightVfx?.OnDash(Body.position,Body.forward);
            }
            var goal=landingRun?landing:passages[target];
            bool seal=!landingRun && target>=firstSeal;
            float distance=goal.position.z-Body.position.z;
            float forward=landingRun?Mathf.Clamp(distance*.8f,0,11):Mathf.Min(boost>0?32:flightSpeed,Mathf.Max(0,distance*2));
            velocity=Vector3.Lerp(velocity,new Vector3(move.x*14,move.y*13,forward),1-Mathf.Exp(-8*dt));
            var p=Body.position+velocity*dt;
            p.x=Mathf.Clamp(p.x,-30,30);
            p.y=Mathf.Clamp(p.y,landingRun?landing.position.y:3,46);
            p.z=Mathf.Min(p.z,goal.position.z);
            Body.position=p;
            Body.rotation=Quaternion.Euler(velocity.z*2-velocity.y,velocity.x,-velocity.x*2);
            for(int i=0;i<storms.Length;i++)
            {
                var storm=storms[i];
                storm.position=stormCenters[i]+Vector3.right*(6*Mathf.Sin(elapsed*1.4f+i));
                storm.Rotate(0,0,-80*dt);
                if((storm.position-p-Up).sqrMagnitude<23)
                {
                    flightVfx?.OnStormHit(storm.position);
                    Retry("Caught in the storm. Fly above or around the red vortex.");
                    return;
                }
            }
            Vector3 gap=goal.position-p;
            if(!landingRun) gap-=Up;
            int metres=Mathf.CeilToInt(gap.magnitude);
            if(metres!=lastDistance && notice<=0)
            {
                lastDistance=metres;
                string hint=Mathf.Abs(gap.x)>3?(gap.x>0?"RIGHT":"LEFT"):Mathf.Abs(gap.y)>2?(gap.y>0?"RISE":"DIVE"):landingRun?"LAND":seal?"DASH":"FORWARD";
                caption.text=$"{hint}     •     {metres} m";
            }
            if(landingRun)
            {
                header.text="LANKA     •     DESCEND ONTO THE GOLDEN SEAL";
                if(gap.magnitude>1.8f) return;
                Body.SetPositionAndRotation(landing.position,Quaternion.identity);
                wake.emitting=false;
                beacon.gameObject.SetActive(false);
                animator.SetBool("IsGrounded",true);
                sound.PlayOneShot(chime);
                flightVfx?.OnLanded(landing.position);

                var battle = GetComponent<Chapter9ShoreBattle>();
                if (battle != null)
                {
                    phase = Phase.ShoreBattle;
                    if (fade != null) fade.alpha = 0f;
                    UpdateMobileActionButton();
                    battle.BeginBattle(Body, hero, animator, lens, landing.position, header, caption, controls, sound, chime, impact, CompleteChapterAfterBattle);
                    return;
                }

                CompleteChapterAfterBattle();
                return;
            }
            if(seal) header.SetText(recharge>0?"SHADOW SEALS    •    DASH RECHARGING    {0:1}":"SHADOW SEALS    •    DASH THROUGH THE VIOLET CENTRE    {0:0}",recharge>0?recharge:target-firstSeal+1);
            else header.SetText("OCEAN WINDS     •     PASSAGE   {0} / {1}",target+1f,(float)firstSeal);
            goal.Rotate(0,0,25*dt);
            if(gap.magnitude>3.6f || (seal && boost<=0)) return;
            sound.PlayOneShot(seal?impact:chime,.65f);
            flightVfx?.OnPassageCleared(goal.position,seal);
            goal.gameObject.SetActive(false);
            checkpoint=goal.position-Up;
            target++;
            if(target==firstSeal)
            {
                quest.CompleteObjective(Source.Interaction.QuestObjectiveId.RideOceanWinds);
                Notice("A shadow bars the way. Dash through each violet seal.");
            }
            if(target==passages.Length)
            {
                quest.CompleteObjective(Source.Interaction.QuestObjectiveId.BreakShadowSeals);
                phase=Phase.Landing;
                beacon.position=landing.position+Up*.07f;
                controls.text="A / D   STEER      S   DESCEND      /      DRAG DOWN TO LAND";
            }
            else passages[target].gameObject.SetActive(true);
        }

        void CompleteChapterAfterBattle()
        {
            Body.SetPositionAndRotation(landing.position, Quaternion.identity);
            animator.SetBool("IsGrounded", true);
            hero.SetVictoryPose(true);
            phase = Phase.End;
            elapsed = 0;
            header.text = "THE GREAT LEAP     •     COMPLETE";
            caption.text = "Beyond the walls of Lanka lies Ashoka Vatika. The search for Sita begins.";
            controls.text = Touchscreen.current != null
                ? "TAP LEFT   •   REPLAY                         TAP RIGHT   •   MENU"
                : "SPACE   /   REPLAY                         F   /   MENU";
            sound.PlayOneShot(chime);
            quest.CompleteObjective(Source.Interaction.QuestObjectiveId.LandAtLanka);
            if (JourneyRewards.ShowEnding(header)) enabled=false;
        }

        void LateUpdate()
        {
            pose=Mathf.MoveTowards(pose,wake.emitting?1:0,Time.deltaTime*4);
            if(pose<=0) return;
            arm.localRotation=Quaternion.Slerp(arm.localRotation,Quaternion.Euler(0,0,-112),pose);
            elbow.localRotation=Quaternion.Slerp(elbow.localRotation,Quaternion.identity,pose);
            neck.localRotation=Quaternion.Slerp(neck.localRotation,Quaternion.Euler(-32,0,0),pose);
        }
    }
}
