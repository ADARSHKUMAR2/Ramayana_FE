using Source.Audio;
using Astra = Source.UI.LankaAstraDisplay.Astra;
using Source.Player;
using Source.Quests;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using static Source.Interaction.QuestObjectiveId;

namespace Source.UI
{
    public sealed class Chapter11RamSetu : MonoBehaviour
    {
        public QuestManager quest;
        public HanumanAnimationDriver hero;
        public Animator animator;
        public Camera lens;
        public Transform rama, marker, pulse, army, builders, leftArm;
        public Transform[] stones, spans, foes, seals;
        public TMP_Text header, caption, controls;
        public CanvasGroup shade;
        public AudioSource sound;
        public AudioClip bell, crash;
        public const float Shore=-210, Span=40;
        public enum Phase { Return, Report, Supply, Build, Defend, Signal, Cross, Finish }
        public Phase phase;
        public int built, delivered, aligned;
        public float integrity=100;
        public Transform cargo;
        Vector2 origin;
        bool dragging;
        float elapsed, recovery, wave, notice;
        readonly int[] health=new int[3];
        Animator[] marchers;
        Animator[] crew;
        bool marching;
        Vector3 eye;
        Transform Body=>hero.transform;
        static Vector3 At(float z)=>new Vector3(0,0,Shore+z);
        static readonly Vector3 Follow=new Vector3(0,6,-8);
        void Start()
        {
            ChapterHud.Install(header, caption, controls, "XI");
            Cursor.lockState=CursorLockMode.None;
            Cursor.visible=true;
            shade.alpha=1;
            animator.SetBool("IsGrounded",true);
            marchers=army.GetComponentsInChildren<Animator>();
            marching=true;
            March(false);
            crew=builders.GetComponentsInChildren<Animator>();
            foreach(var worker in crew) worker.SetBool("IsGrounded",true);
            header.text="THE BRIDGE TO LANKA";
            caption.text="HANUMAN     I escaped Lanka, my lord. Mother Sita sent this jewel. She awaits you in Ashoka Vatika.";
            controls.text = Touchscreen.current != null ? "TAP TO SKIP" : "ENTER   /   TAP TO SKIP";
            eye=Body.position+Follow;
        }

        void Shot(Vector3 eye,Vector3 focus,float field)
        {
            lens.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(focus-eye));
            lens.fieldOfView=field;
        }

        Vector2 InputMove(out bool use,out bool strike,out bool tap)
        {
            var k=Keyboard.current;
            use=k!=null && (k.eKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame);
            strike=k!=null && k.fKey.wasPressedThisFrame || (Mouse.current!=null && Mouse.current.leftButton.wasPressedThisFrame);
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
                        use|=point.x>=.55f;
                        strike|=point.x>=.55f && point.x<.78f;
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
                    use|=point.x>=.55f;
                    strike|=point.x>=.55f && point.x<.78f;
                }
                if(pointer.press.isPressed && dragging) move=(point-origin)*8;
            }
            return Vector2.ClampMagnitude(move,1);
        }


        void Enter(Phase next)
        {
            if (next == Phase.Defend) GameAudioManager.Instance?.SetMood(MusicMood.Battle);
            else if (phase == Phase.Defend) GameAudioManager.Instance?.SetMood(MusicMood.Exploration);
            phase=next;
            elapsed=0;
            notice=0;
            marker.gameObject.SetActive(false);
            animator.SetFloat("MoveSpeed",0);
        }

        void Say(string text,float duration=3)
        {
            caption.text=text;
            notice=duration;
        }

        bool Guide(Vector3 goal,string action)
        {
            marker.gameObject.SetActive(true);
            goal.y=0;
            marker.position=goal+Vector3.up*.09f;
            Vector3 d=goal-Body.position;
            bool close=d.magnitude<2.6f;
            if(close || notice<=0)
            {
                string dir=Mathf.Abs(d.x)>Mathf.Abs(d.z)?(d.x>0?"EAST":"WEST"):(d.z>0?"NORTH":"SOUTH");
                caption.text=close?"E   /   "+action:action+"     •     "+dir+"    "+Mathf.CeilToInt(d.magnitude)+" m";
            }
            return close;
        }

        void Move(Vector2 input,float dt)
        {
            Vector3 p=Body.position+new Vector3(input.x,0,input.y)*dt*(cargo?5:8);
            if(p.z>Shore && Mathf.Abs(Body.position.x)>4) p.z=Shore;
            float width=p.z<=Shore?20:4;
            p.x=Mathf.Clamp(p.x,-width,width);
            p.z=Mathf.Clamp(p.z,Shore-24,Shore+built*Span-.45f);
            var d=p-Body.position;
            if(d.sqrMagnitude>.000001f && recovery<.3f)
                Body.rotation=Quaternion.Slerp(Body.rotation,Quaternion.LookRotation(d),1-Mathf.Exp(-16*dt));
            animator.SetFloat("MoveSpeed",d.sqrMagnitude>.000001f?input.magnitude:0,.1f,dt);
            Body.position=p;
            eye=Vector3.Lerp(eye,p+Follow,1-Mathf.Exp(-9*dt));
            Shot(eye,p+Vector3.up*1.25f+Vector3.forward*2,59);
        }

        void LateUpdate()
        {
            if(!cargo) return;
            leftArm.rotation=Quaternion.FromToRotation(leftArm.GetChild(0).position-leftArm.position,Vector3.up-Body.right*.32f)*leftArm.rotation;
            cargo.position=Body.position+Vector3.up*2.28f-Body.right*.53f;
        }

        void Build()
        {
            Enter(Phase.Build);
            foreach(var worker in crew) worker.SetFloat("MoveSpeed",1);
            spans[built].gameObject.SetActive(true);
            sound.PlayOneShot(crash,.38f);
            header.text="RAM SETU     •     "+(built+1)+" / 3";
            caption.text=new[]{"NALA     The first stones hold! Bring the next line forward.","NILA     The workers are safe. Lay the causeway along the reef!","HANUMAN     Jai Shri Ram! The way to Lanka is open."}[built];
            controls.text = Touchscreen.current != null ? "TAP TO SKIP" : "ENTER   /   TAP TO SKIP";
        }

        void RaiseSpan(bool skip)
        {
            var span=spans[built];
            float u=skip?1:Mathf.Clamp01(elapsed/5);
            for(int j=0;j<span.childCount;j++)
            {
                float t=Mathf.SmoothStep(0,1,(u*1.3f-j/(float)span.childCount)/.3f);
                var part=span.GetChild(j);
                part.localPosition=new Vector3(0,-5*(1-t),(j+.5f)*Span/span.childCount);
            }
            builders.position=At((built+u)*Span-2);
            Shot(span.position+new Vector3(16,10,-8+u*32),span.position+Vector3.forward*(6+u*30),52);
            if(u<1) return;
            built++;
            foreach(var worker in crew) worker.SetFloat("MoveSpeed",0);
            sound.PlayOneShot(bell);
            if(built==1) { Enter(Phase.Defend); ResetDefense(); }
            else if(built==2) Enter(Phase.Signal);
            else
            {
                Enter(Phase.Cross);
                army.position=At(Span*2-6);
                foreach(Transform soldier in army) soldier.forward=Vector3.forward;
                builders.gameObject.SetActive(false);
            }
        }

        void ResetDefense()
        {
            integrity=100;
            wave=0;
            for(int i=0;i<foes.Length;i++)
            {
                health[i]=2;
                foes[i].gameObject.SetActive(false);
            }
            Say("Race to the workers. Strike each attacker twice with the gada.");
        }

        void Defend(bool attack,float dt)
        {
            wave+=dt;
            int alive=0;
            Transform target=null;
            float near=4;
            for(int i=0;i<foes.Length;i++)
            {
                if(health[i]==0) continue;
                alive++;
                if(wave<3+i*3) continue;
                var f=foes[i];
                var destination=builders.position+Vector3.right*(i-1)*2.5f;
                if(!f.gameObject.activeSelf)
                {
                    f.position=destination+Vector3.forward*8+Vector3.down*2;
                    f.gameObject.SetActive(true);
                    f.GetComponent<Animator>().SetFloat("MoveSpeed",1);
                }
                bool approaching=Vector3.Distance(f.position,destination)>=.1f;
                f.position=Vector3.MoveTowards(f.position,destination,2.4f*dt);
                if(Vector3.Distance(f.position,destination)<.1f)
                {
                    integrity-=dt*10;
                    if(approaching)
                    {
                        f.GetComponent<Animator>().SetFloat("MoveSpeed",0);
                        f.GetComponent<Animator>().SetTrigger("Attack");
                        BattleSpectacle.Spark(lens,destination+Vector3.up,LankaDuelParticles.Fire);
                    }
                }
                float distance=Vector3.Distance(f.position,Body.position);
                if(distance<near) { target=f; near=distance; }
            }
            header.SetText("PROTECT THE BUILDERS     •     {0}%     •     {1} LEFT",Mathf.Max(0,integrity),alive);
            if(integrity<=0)
            {
                ResetDefense();
                Source.Quests.ChapterMastery.Observe(11, Source.Quests.ChapterMastery.First);
                Say("The line broke! Defend the workers again. Your bridge is safe.");
                return;
            }
            Guide(At(Span-3),"Reach the builders");
            if(wave<3 && elapsed>4) caption.text="The line broke! Defend the workers again. Your bridge is safe.";
            if(Body.position.z>Shore+Span-7)
                caption.text=target?"STRIKE NOW     •     Two hits drive off a Rakshasa":"Hold the line beside Nala and Nila";
            if(!attack || recovery>0) return;
            recovery=.54f*Source.Combat.PunyaSkills.Recharge;
            hero.TriggerAttack();
            pulse.position=Body.position+Vector3.up*.4f;
            pulse.gameObject.SetActive(true);
            if(!target) { Source.Quests.ChapterMastery.Observe(11, Source.Quests.ChapterMastery.Second); return; }
            var dir=target.position-Body.position;
            dir.y=0;
            if(dir.sqrMagnitude>.001f) Body.forward=dir;
            sound.PlayOneShot(crash,.17f);
            bool defeated=--health[System.Array.IndexOf(foes,target)]==0;
            BattleSpectacle.Strike(lens,target.position,defeated ? Astra.Varuna : Astra.None,defeated);
            if(defeated)
            {
                target.gameObject.SetActive(false);
                if(alive==1) { quest.CompleteObjective(ProtectSetu); Build(); }
            }
            else
            {
                target.position+=Vector3.forward*1.3f;
                target.GetComponent<Animator>().SetFloat("MoveSpeed",1);
            }
        }

        void March(bool moving)
        {
            if(marching==moving) return;
            marching=moving;
            foreach(var a in marchers)
            {
                if(!a.runtimeAnimatorController) continue;
                foreach(var parameter in a.parameters)
                {
                    if(parameter.name=="MoveSpeed") a.SetFloat("MoveSpeed",moving?1:0);
                    if(parameter.name=="IsGrounded") a.SetBool("IsGrounded",true);
                }
            }
        }

        void Update()
        {
            float dt=Time.deltaTime;
            if(dt<=0) return;
            elapsed+=dt;
            recovery-=dt;
            notice-=dt;
            shade.alpha=Mathf.MoveTowards(shade.alpha,0,dt);
            if(pulse.gameObject.activeSelf)
            {
                pulse.localScale=Vector3.one*(.55f-recovery)*8;
                if(recovery<.12f) pulse.gameObject.SetActive(false);
            }
            Vector2 input=InputMove(out bool use,out bool strike,out bool tap);
            if(phase==Phase.Return)
            {
                float u=Mathf.SmoothStep(0,1,elapsed/7);
                Shot(Vector3.Lerp(At(14)+new Vector3(20,13,0),eye,u),Vector3.Lerp(rama.position,Body.position+Vector3.forward*2,u)+Vector3.up,59);
                if(elapsed>7 || use || tap) Enter(Phase.Report);
                return;
            }
            if(phase==Phase.Build) { RaiseSpan(use || tap); return; }
            if(phase==Phase.Finish)
            {
                if(elapsed<.8f) return;
                if(tap?origin.x>.5f:Keyboard.current!=null && Keyboard.current.fKey.wasPressedThisFrame) SceneManager.LoadScene("Menu");
                else if(use || tap) SceneManager.LoadScene(gameObject.scene.name);
                return;
            }
            Move(input,dt);
            controls.text = Touchscreen.current != null
                ? (phase==Phase.Defend
                    ? "DRAG LEFT   •   MOVE                     TAP RIGHT   •   STRIKE"
                    : "DRAG LEFT   •   MOVE                     TAP RIGHT   •   INTERACT")
                : (phase==Phase.Defend
                    ? "WASD   /   DRAG LEFT                     F   /   CLICK   /   TAP RIGHT TO STRIKE"
                    : "WASD   /   DRAG LEFT                     E   /   TAP RIGHT TO INTERACT");
            switch(phase)
            {
                case Phase.Report:
                    header.text="SOUTHERN SHORE     •     RETURN TO SHRI RAM";
                    if(Guide(rama.position,"Give Sita’s Chudamani to Rama") && use)
                    {
                        quest.CompleteObjective(ReportToRama);
                        Enter(Phase.Supply);
                        Say("RAMA     Nala and Nila will guide the work. Bring two stones to the water’s edge.",4);
                    }
                    break;
                case Phase.Supply:
                    header.text=delivered==0?"FOUNDATION STONES     •     0 / 2":"FOUNDATION STONES     •     1 / 2";
                    if(cargo)
                    {
                        if(!Guide(At(-1),"Place the foundation stone") || !use) break;
                        cargo.position=At(1)+Vector3.right*(delivered==0?-2:2);
                        cargo=null;
                        sound.PlayOneShot(crash,.25f);
                        if(++delivered==2) { quest.CompleteObjective(SupplySetu); Build(); }
                        else Say("One more stone from the opposite quarry.");
                    }
                    else
                    {
                        var stone=stones[0].position.z>Shore?stones[1]:stones[1].position.z>Shore?stones[0]:Body.position.x<0?stones[0]:stones[1];
                        if(Guide(stone.position,"Lift the marked stone") && use) { cargo=stone; sound.PlayOneShot(bell); }
                    }
                    break;
                case Phase.Defend:
                    Defend(strike || use,dt);
                    break;
                case Phase.Signal:
                    header.text=aligned==0?"ALIGN THE FINAL SPAN     •     0 / 2":"ALIGN THE FINAL SPAN     •     1 / 2";
                    if(Guide(seals[aligned].position,"Signal the next crew") && use)
                    {
                        seals[aligned++].gameObject.SetActive(true);
                        sound.PlayOneShot(bell);
                        if(aligned==2) { quest.CompleteObjective(AlignSetu); Build(); }
                    }
                    break;
                case Phase.Cross:
                    header.text="RAM SETU     •     LEAD THE VANARA SENA";
                    float gap=Body.position.z-5-army.position.z;
                    March(gap>.01f);
                    if(gap>0) army.position+=Vector3.forward*Mathf.Min(gap,8*dt);
                    Guide(At(120),"Lead the crossing");
                    if(Body.position.z<Shore+117) break;
                    March(false);
                    Enter(Phase.Finish);
                    hero.SetVictoryPose(true);
                    quest.CompleteObjective(LeadSetu);
                    if (JourneyRewards.ShowEnding(header)) { enabled=false; break; }
                    Shot(Body.position+new Vector3(8,5,5),army.position+Vector3.up,55);
                    header.text="THE BRIDGE TO LANKA     •     COMPLETE";
                    caption.text="Across Ram Setu, the army of Shri Ram reaches the gates of Lanka.";
                    controls.text = Touchscreen.current != null
                        ? "TAP LEFT   •   REPLAY                                TAP RIGHT   •   MENU"
                        : "ENTER   /   REPLAY                                F   /   MENU";
                    sound.PlayOneShot(bell);
                    break;
            }
        }
    }
}
