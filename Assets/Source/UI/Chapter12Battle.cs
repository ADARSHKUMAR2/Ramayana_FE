using Astra = Source.UI.LankaAstraDisplay.Astra;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using Source.Audio;
using Source.Combat;
using Source.Quests;
using static Source.Interaction.QuestObjectiveId;

namespace Source.UI
{
    public sealed class Chapter12Battle : MonoBehaviour
    {
        public QuestManager quest;
        public Transform[] heroes,foes,allies,raiders;
        public Transform arm,ravana,healer,wounded,beam,arrow,ring,warning;
        public Camera lens;
        public TMP_Text header,caption,controls;
        public CanvasGroup shade;
        public GameObject abilityBar;
        public AbilitySlotUI attackSlot, guardSlot, specialSlot;
        public AudioSource sound;
        public AudioClip bell,crash;
        public bool autoPrompts;
        readonly Animator[] actors=new Animator[3];
        Animator[] friends,enemies;
        int active,health=100,line=100;
        float timer,swing,beat,pulse,evade,cooldown,shakeTimer,shakeAmp;
        AudioClip drum;
        int rhythm;
        readonly float[] flankAttack=new float[12];
        readonly float[] stagger=new float[12];
        readonly float[] pressure=new float[12];
        readonly TMP_Text[] buttons=new TMP_Text[4];
        RoyalMobileBattleControls mobileHud;
        RectTransform enemyPanel;
        TMP_Text enemyLabel;
        Image enemyFill;
        AnimatedHealthBarEffect enemyBarFx;
        int shownHp;

        float powerCooldown;

        void PrepareEnemyBar()
        {
            enemyPanel=(RectTransform)Instantiate(header.transform.parent,header.transform.parent.parent);
            enemyPanel.name="Opponent health";
            enemyPanel.anchorMin=enemyPanel.anchorMax=Vector2.zero;
            enemyPanel.pivot=new Vector2(.5f,0);
            enemyPanel.sizeDelta=new Vector2(330,52);
            enemyLabel=enemyPanel.GetComponentInChildren<TMP_Text>();
            enemyLabel.rectTransform.offsetMin=new Vector2(6,14);
            enemyLabel.rectTransform.offsetMax=new Vector2(-6,-2);
            enemyLabel.fontSizeMax=26;
            enemyFill=new GameObject("Health",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            var rect=enemyFill.rectTransform;
            rect.SetParent(enemyPanel,false);
            rect.anchorMin=new Vector2(0,0);
            rect.anchorMax=new Vector2(1,0);
            rect.pivot=new Vector2(0,0);
            rect.offsetMin=new Vector2(6,4);
            rect.offsetMax=new Vector2(-6,14);
            enemyFill.sprite=Sprite.Create(Texture2D.whiteTexture,new Rect(0,0,4,4),new Vector2(.5f,.5f));
            enemyFill.type=Image.Type.Filled;
            enemyFill.fillMethod=Image.FillMethod.Horizontal;
            enemyFill.raycastTarget=false;
            enemyBarFx=new AnimatedHealthBarEffect(enemyFill,null,enemyPanel,new Color(.9f,.18f,.14f),new Color(1f,.46f,.12f));
            enemyPanel.gameObject.SetActive(false);
        }

        void ShowEnemyHealth(Transform foe,float height,int hp,int max,float hit)
        {
            Vector3 point=lens.WorldToViewportPoint(foe.position+Up(height));
            var size=((RectTransform)enemyPanel.parent).rect.size;
            float half=enemyPanel.rect.width*.5f;
            enemyPanel.anchoredPosition=new Vector2(Mathf.Clamp(point.x*size.x,half,size.x-half),
                Mathf.Clamp(point.y*size.y,.22f*size.y,.9f*size.y-enemyPanel.rect.height));
            if(shownHp!=hp)
            {
                bool snap=shownHp==int.MinValue;
                shownHp=hp;
                enemyLabel.text=$"{foe.name}    {Mathf.Max(0,hp)} / {max} HP";
                enemyBarFx?.SetTarget(Mathf.Max(0,hp),Mathf.Max(1,max),snap);
            }
            enemyBarFx?.Tick(Time.unscaledDeltaTime);
        }

        void PrepareBattle()
        {
            PrepareEnemyBar();
            // A short descending drum note. The beat stops on the Shakti cut.
            var samples=new float[12000];
            for(int i=0;i<samples.Length;i++)
            {
                float t=i/24000f;
                samples[i]=Mathf.Sin(6.283185f*(72*t+2*(1-Mathf.Exp(-35*t))))*Mathf.Exp(-12*t);
            }
            drum=AudioClip.Create("Lanka drums",samples.Length,1,24000,false);
            drum.SetData(samples,0);
            float[] edges={0,.45f,.63f,.8f,1};
            for(int i=0;i<4;i++)
            {
                var panel=Instantiate(controls.transform.parent,controls.transform.parent.parent).GetComponent<RectTransform>();
                panel.anchorMin=new Vector2(edges[i]+.003f,.008f);
                panel.anchorMax=new Vector2(edges[i+1]-.003f,.112f);
                panel.offsetMin=panel.offsetMax=Vector2.zero;
                var label=buttons[i]=panel.GetComponentInChildren<TMP_Text>();
                label.rectTransform.offsetMin=new Vector2(4,0);
                label.rectTransform.offsetMax=new Vector2(-4,0);
                label.fontSizeMax=37;
                panel.gameObject.SetActive(false);
            }
            mobileHud=RoyalMobileBattleControls.Install(transform,controls!=null?controls.font:null);
        }

        void CombatMode(bool enabled)
        {
            enemyPanel.gameObject.SetActive(enabled);
            shownHp=int.MinValue;
            playing=enabled;
            finger=-1;
            bool mobile=enabled && Touchscreen.current!=null;
            if(abilityBar!=null) abilityBar.SetActive(enabled && !mobile);
            if(enabled && !mobile)
            {
                SetSlotName(attackSlot,active==0?"SHOOT":active==1?"SLASH":"GADA");
                SetSlotName(guardSlot,active==1?"PARRY":"DODGE");
                SetSlotName(specialSlot,active==0?"ASTRA":active==1?"LUNGE":"QUAKE");
            }
            controls.transform.parent.gameObject.SetActive(!mobile);
            foreach(var b in buttons) b.transform.parent.gameObject.SetActive(false);
            buttons[0].text="DRAG TO MOVE";
            buttons[1].text=active==1?"PARRY":"DODGE";
            buttons[2].text=active==0?"ASTRA":active==1?"LUNGE":"QUAKE";
            buttons[3].text=active==0?"SHOOT":active==1?"SLASH":"GADA";
            if(mobileHud!=null)
            {
                mobileHud.SetVisible(enabled);
                if(enabled)
                {
                    if(active==0) mobileHud.ConfigureSlots("SHOOT","icon_ch14_shoot","DODGE","icon_ch14_dodge","ASTRA","icon_ch12_astra",false);
                    else if(active==1) mobileHud.ConfigureSlots("SLASH","icon_ch12_slash","PARRY","icon_ch12_parry","LUNGE","icon_ch12_lunge",true);
                    else mobileHud.ConfigureSlots("GADA","icon_ch12_gada","DODGE","icon_ch14_dodge","QUAKE","icon_ch12_quake",false);
                    mobileHud.SetJoystickVisible(true);
                }
            }
        }

        static void SetSlotName(AbilitySlotUI slot,string label)
        {
            if(slot==null) return;
            var n=slot.transform.Find("Name");
            if(n!=null && n.TryGetComponent<TMP_Text>(out var t)) t.text=label;
        }

        void OnDestroy()
        {
            if(drum) Destroy(drum);
        }
        bool war,playing,attack,guard,power,aim,confirm,skip,held;
        Vector2 move,start;
        int finger=-1;
        Vector3 focus;
        Transform Hero=>heroes[active];
        static Vector3 P(float x,float z)=>new Vector3(x,.02f,z-135);
        static Vector3 Up(float h)=>Vector3.up*h;
        static float Dt=>Time.deltaTime;
        static Animator Anim(Transform t)=>t.GetComponentInChildren<Animator>(true);
        static void Face(Transform t,Vector3 goal)
        {
            var v=goal-t.position;
            v.y=0;
            if(v.sqrMagnitude>.001f) t.forward=v;
        }

        void ReadInput()
        {
            var k=Keyboard.current;
            var m=Mouse.current;
            move=k==null?Vector2.zero:new Vector2(k.dKey.ReadValue()-k.aKey.ReadValue(),k.wKey.ReadValue()-k.sKey.ReadValue());
            aim=m!=null && m.rightButton.isPressed;
            attack=m!=null && m.leftButton.wasPressedThisFrame || k!=null && k.jKey.wasPressedThisFrame;
            if(playing && active==0 && aim && m.leftButton.isPressed) attack=true;
            guard=k!=null && (k.spaceKey.wasPressedThisFrame || k.gKey.wasPressedThisFrame);
            power=k!=null && k.fKey.wasPressedThisFrame;
            confirm=k!=null && (k.eKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame);
            held=k!=null && k.eKey.isPressed;
            skip=k!=null && k.qKey.wasPressedThisFrame;
            if(mobileHud!=null) mobileHud.PollInput();
            if(Touchscreen.current!=null)
            {
                if(!playing)
                {
                    foreach(var touch in Touchscreen.current.touches)
                    {
                        Vector2 p=touch.position.ReadValue()/new Vector2(Mathf.Max(1f,Screen.width),Mathf.Max(1f,Screen.height));
                        if(touch.press.wasPressedThisFrame)
                        {
                            if(p.x>.78f && p.y<.28f) skip=true;
                            else confirm=attack=true;
                        }
                        if(touch.press.isPressed) held=true;
                    }
                }
                else if(mobileHud!=null)
                {
                    if(mobileHud.Move.sqrMagnitude>.001f) move=mobileHud.Move;
                    guard|=mobileHud.GuardPressed;
                    power|=mobileHud.SpecialPressed;
                    attack|=mobileHud.PrimaryPressed;
                    if(mobileHud.PrimaryHeld && active==0) { aim=true; attack=true; }
                }
            }
            move=Vector2.ClampMagnitude(move,1);
        }

        void Update()
        {
            ReadInput();
            swing-=Dt;
            evade-=Dt;
            cooldown-=Dt;
            if(shakeTimer>0) shakeTimer=Mathf.Max(0,shakeTimer-Time.unscaledDeltaTime);
            if(pulse>0)
            {
                pulse-=Dt;
                ring.localScale=Vector3.one*(1+(.36f-pulse)*8);
                if(pulse<=0) ring.gameObject.SetActive(false);
            }
            if(playing)
            {
                float maxSwing=active==1?.35f:active==2?.78f:.56f;
                if(attackSlot!=null) attackSlot.Display(true,false,Mathf.Max(0,swing),maxSwing);
                if(guardSlot!=null) guardSlot.Display(true,evade>0,Mathf.Max(0,evade+.5f),.88f,Mathf.Max(0,evade),.38f);
                if(specialSlot!=null) specialSlot.Display(true,false,Mathf.Max(0,cooldown),powerCooldown);
                if(mobileHud!=null)
                {
                    mobileHud.SetCooldown(0,Mathf.Max(0,swing),maxSwing);
                    mobileHud.SetCooldown(1,Mathf.Max(0,evade+.5f),.88f,evade>0);
                    mobileHud.SetCooldown(2,Mathf.Max(0,cooldown),powerCooldown);
                }
            }
            if(!war) return;
            timer+=Dt;
            beat-=Dt;
            if(beat<=0)
            {
                rhythm=(rhythm+1)%5;
                beat=(rhythm==1 || rhythm==2?.21f:.42f)*(active==1?.88f:1);
                // Real orchestral war-drum soundtrack (BGM_Boss: "Five Armies") replaces the legacy synthetic drum clip!
            }
            for(int i=0;i<allies.Length;i++)
            {
                float z=(i/2-2)*4;
                // Each pair fights over its own section of the line. A hit drives
                // the defender back and briefly interrupts its advance.
                var ally=allies[i];
                var raider=raiders[i];
                float x=ally.position.x;
                float front=z+pressure[i];
                stagger[i]-=Dt;
                flankAttack[i]-=Dt;
                float push=Mathf.Max(0,stagger[i])*3;
                March(ally,friends[i],P(x,front-1-(pressure[i]<0?push:0)));
                March(raider,enemies[i],P(x,front+1+(pressure[i]>0?push:0)));
                if(flankAttack[i]>0 || (ally.position-raider.position).sqrMagnitude>5) continue;
                bool win=Random.value<(pressure[i]<-2?.8f:pressure[i]>2?.2f:.5f);
                var attacker=win?friends[i]:enemies[i];
                if(attacker && attacker.runtimeAnimatorController) attacker.SetTrigger("Attack");
                BattleSpectacle.Spark(lens,(win ? raider : ally).position+Up(1),win ? LankaDuelParticles.Gold : LankaDuelParticles.Fire,.33f);
                if(!win && friends[i]) friends[i].SetTrigger("Hit");
                pressure[i]=Mathf.Clamp(pressure[i]+(win?.65f:-.65f),-3,3);
                stagger[i]=.48f;
                flankAttack[i]=Random.Range(.95f,2.1f);
            }
        }

        static void March(Transform body,Animator anim,Vector3 goal)
        {
            body.position=Vector3.MoveTowards(body.position,goal,4*Dt);
            if(anim && anim.runtimeAnimatorController)
                anim.SetFloat("MoveSpeed",Vector3.Distance(body.position,goal)>.2f?1:0);
        }

        void LateUpdate()
        {
            if(active==1 && swing>0)
                arm.localRotation*=Quaternion.Euler(0,110*Mathf.Sin(swing*8),-55);
        }

        void Impact(Vector3 at,float volume=.22f)
        {
            ring.position=at+Up(.12f);
            ring.gameObject.SetActive(true);
            pulse=.36f;
            if (GameAudioManager.Instance != null) GameAudioManager.Instance.PlayQuakeSlam(Mathf.Clamp01(volume * 1.4f));
            else sound.PlayOneShot(crash,volume);
            AddShake(Mathf.Lerp(.08f,.42f,Mathf.Clamp01(volume/.5f)),.24f);
        }

        void AddShake(float amplitude,float duration=.28f)
        {
            shakeAmp=Mathf.Max(shakeAmp*Mathf.Clamp01(shakeTimer/.28f),amplitude);
            shakeTimer=Mathf.Max(shakeTimer,duration);
        }

        void Shot(Vector3 eye,Vector3 target,float field=48)
        {
            if(shakeTimer>0)
            {
                float s=shakeAmp*Mathf.Clamp01(shakeTimer/.28f);
                eye+=Random.insideUnitSphere*s;
            }
            lens.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(target-eye));
            lens.fieldOfView=field;
        }

        IEnumerator Pan(string lineText,float seconds,Vector3 from,Vector3 to,Vector3 target,System.Action<float> pose=null)
        {
            caption.text=lineText;
            controls.text = Touchscreen.current != null ? "TAP     Skip shot" : "ENTER / TAP     Skip shot";
            for(float t=0;t<seconds;t+=Dt)
            {
                float u=Mathf.SmoothStep(0,1,t/seconds);
                pose?.Invoke(u);
                Shot(Vector3.Lerp(from,to,u),target);
                yield return null;
                if(confirm) break;
            }
            pose?.Invoke(1);
        }

        IEnumerator Switch(int next,string call)
        {
            while(swing>0) yield return null;
            if(next!=active)
            {
                GameAudioManager.Instance?.PlayShankha(0.65f);
                caption.text=call;
                var ally=heroes[next];
                Face(ally,ally.position+Vector3.back);
                Shot(ally.position+new Vector3(.5f,1.65f,-2.4f),ally.position+Up(1.4f));
                string prompt=ally.name.ToUpperInvariant()+"    •    YOUR TURN";
                controls.text="E / TAP     Take command of "+heroes[next].name;
                do
                {
                    header.text=prompt;
                    header.alpha=.76f+.24f*Mathf.Cos(Time.time*6);
                    yield return null;
                } while(!confirm);
                header.alpha=1;
                active=next;
            }

            var destination=P(0,-7);
            for(int i=0;i<3;i++) if(i!=active)
            {
                heroes[i].position=P((i+1)%3==active?-6:6,-11-i);
                heroes[i].rotation=Quaternion.identity;
            }
            Hero.position=destination;
            Hero.rotation=Quaternion.identity;
            var eye=lens.transform.position;
            var rotation=lens.transform.rotation;
            focus=P(0,-2);
            for(float t=0;t<.6f;t+=Dt)
            {
                float u=Mathf.SmoothStep(0,1,t/.6f);
                lens.transform.SetPositionAndRotation(Vector3.Lerp(eye,focus+new Vector3(0,9,-14),u),
                    Quaternion.Slerp(rotation,Quaternion.LookRotation(new Vector3(0,-9,14)),u));
                yield return null;
            }
            cooldown=0;
        }

        IEnumerator Prompt(string task,bool hold)
        {
            if(autoPrompts) yield break;
            float progress=0;
            caption.text=task;
            controls.text="Q / TAP LOWER RIGHT     Skip prompts for this chapter";
            do
            {
                header.text=hold?"HOLD E / PRESS AND HOLD     "+Mathf.RoundToInt(progress*100)+"%":"J / TAP     "+(int)progress+" / 3";
                yield return null;
                if(skip) { autoPrompts=true; break; }
                if(hold) progress=held?progress+Dt:0;
                else if(attack)
                {
                    progress++;
                    actors[2].SetTrigger("Attack");
                    Impact(Hero.position+Hero.forward*1.5f);
                }
            } while(progress<(hold?1:3));
            sound.PlayOneShot(bell);
        }


        IEnumerator Fight(int index,int max,string lesson)
        {
            var foe=foes[index];
            var anim=Anim(foe);
            bool giant=index==4,duel=index==2,storm=index==6;
            float radius=giant?5:storm?3:2.7f;
            float reach=active==0?30:active==1?3:5;
            var checkpoint=Hero.position;
            bool defending=index<2;
            bool waitingForShot=index==0;
            if(defending) line=100;
            int hp=max;
            float delay=1.6f,wind=0,open=0,flight=0,hit=0;
            Vector3 target=Vector3.zero,launch=Vector3.zero;
            int damage=0;
            foe.position=P(0,giant?9:storm?6:8);
            foe.gameObject.SetActive(true);
            CombatMode(true);
            float barHeight=giant?7.4f:storm?3.6f:duel?3.2f:2.6f;
            ShowEnemyHealth(foe,barHeight,hp,max,0);
            caption.text=lesson;
            controls.text = Touchscreen.current != null
                ? (active==0 ? "DRAG LEFT   Move     DODGE / ASTRA / SHOOT buttons"
                    : active==1 ? "DRAG LEFT   Move     PARRY / LUNGE / SLASH buttons"
                    : "DRAG LEFT   Move     DODGE / QUAKE / GADA buttons")
                : (active==0?"WASD / DRAG LEFT     SPACE Dodge     F Astra     RMB + LMB / TAP RIGHT Shoot":
                    active==1?"WASD / DRAG LEFT     G Parry     F Lunge     J / TAP RIGHT Slash":
                    "WASD / DRAG LEFT     SPACE Dodge     F Quake     J / TAP RIGHT Gada");
            float message=4;
            float uiRefresh=0;
            string readyText=null;
            while(hp>0)
            {
                yield return null;
                delay-=Dt;
                open-=Dt;
                hit-=Dt;
                message-=Dt;
                var player=actors[active];
                if(waitingForShot)
                {
                    if(!power && !(aim && attack))
                    {
                        header.text=readyText??=$"RAMA    •    COMMANDER {index+1} / 2    •    {foe.name}    {hp} / {max}";
                        Shot((Hero.position+foe.position)*.5f+new Vector3(0,10,-14),(Hero.position+foe.position)*.5f+Up(1),52);
                        ShowEnemyHealth(foe,barHeight,hp,max,0);
                        caption.text=Touchscreen.current!=null?"Hold SHOOT to open fire":"Hold right mouse to aim, then hold left mouse to fire. F unleashes an Astra.";
                        player.SetBool("IsAiming",aim);
                        continue;
                    }
                    waitingForShot=false;
                    delay=1.6f;
                }
                Vector3 dir=new Vector3(move.x,0,move.y);
                if(guard && evade<-.5f && swing<=0)
                {
                    evade=.38f;
                    if(active!=1 && dir.sqrMagnitude<.01f) dir=Hero.position.x>0?Vector3.left:Vector3.right;
                    if(active!=1)
                    {
                        DivineCombatVfxRuntime.Instance.SpawnGroundDustRing(Hero.position,2.4f,.36f);
                        Hero.position+=dir*3;
                        DivineCombatVfxRuntime.Instance.SpawnGroundDustRing(Hero.position,2.1f,.34f);
                    }
                    else
                    {
                        DivineCombatVfxRuntime.Instance.SpawnMandalaPulse(Hero.position+Up(.08f),new Color(1f,.86f,.32f,1f),2.1f,.36f,Hero);
                    }
                    Impact(Hero.position,.08f);
                }
                var pos=Hero.position+dir*(active==1?9:7)*Dt;
                pos.x=Mathf.Clamp(pos.x,-8,8);
                pos.z=Mathf.Clamp(pos.z,-147,-120);
                Hero.position=pos;
                Face(Hero,foe.position);
                player.SetFloat("MoveSpeed",move.magnitude);
                if(active==0) player.SetBool("IsAiming",aim || flight>0);
                float distance=Vector3.Distance(pos,foe.position);
                float stop=giant?3.8f:storm?6:1.8f;
                bool advance=wind<=0 && open<=0 && distance>stop;
                if(anim) anim.SetFloat("MoveSpeed",advance?1:0);
                if(wind<=0)
                {
                    Face(foe,pos);
                    if(advance)
                    {
                        foe.position=Vector3.MoveTowards(foe.position,pos,(giant?2.4f:4)*Dt);
                    }
                    if(delay<=0 && open<=0 && (distance<stop+.65f || storm || giant))
                    {
                        wind=giant?1.45f:storm?1.05f:.86f;
                        target=storm || giant?pos:foe.position;
                        warning.gameObject.SetActive(true);
                        warning.position=target+Up(.12f);
                        warning.localScale=Vector3.one*radius;
                        sound.PlayOneShot(bell,.35f);
                        if(giant || storm)
                        {
                            DivineCombatVfxRuntime.Instance.SpawnPerilDangerGlint(
                                foe.position+Up(giant?5.6f:2.6f),
                                "संकट",
                                giant?.72f:.56f);
                            DivineCombatVfxRuntime.Instance.SpawnSkyMoodShift(
                                storm?new Color(.22f,.04f,.14f,1f):new Color(.28f,.08f,.04f,1f),
                                .016f,.55f,.75f);
                        }
                        else if(duel)
                        {
                            DivineCombatVfxRuntime.Instance.SpawnPerilDangerGlint(
                                foe.position+Up(2.15f),
                                null,.38f);
                        }
                    }
                }
                else
                {
                    wind-=Dt;
                    warning.Rotate(0,0,130*Dt,Space.Self);
                    if(wind<=0)
                    {
                        if(anim) anim.SetTrigger("Attack");
                        warning.gameObject.SetActive(false);
                        BattleSpectacle.Spark(lens,target+Up(.6f),LankaDuelParticles.Fire,giant ? 1.2f : .65f);
                        Impact(target,giant?.48f:storm?.38f:.32f);
                        if(giant)
                        {
                            DivineCombatVfxRuntime.Instance.SpawnHeavyGroundSlam(target,radius*1.12f,new Color(1f,.42f,.10f,1f),true);
                            AddShake(.62f,.42f);
                        }
                        else if(storm)
                        {
                            DivineCombatVfxRuntime.Instance.SpawnBlueLightningCleave(
                                foe.position+Up(2.2f),target+Up(.4f),radius*1.1f,new Color(.75f,.32f,1f,1f));
                            DivineCombatVfxRuntime.Instance.SpawnDebrisBurst(target,10,radius*.6f,9f);
                            AddShake(.45f,.34f);
                        }
                        else
                        {
                            DivineCombatVfxRuntime.Instance.SpawnVolumetricFlameArc(
                                foe.position+Up(1.25f),foe.rotation,
                                new Color(1f,.85f,.35f,1f),new Color(1f,.26f,.08f,1f),2.6f,.26f,6);
                        }
                        if(Vector3.Distance(pos,target)<radius)
                        {
                            if(evade>0 && active==1)
                            {
                                Source.Quests.ChapterMastery.Observe(12, Source.Quests.ChapterMastery.First);
                                BattleSpectacle.Strike(lens,foe.position,Astra.Vayavya);
                                open=2; hp-=2; hit=.18f;
                                CombatHitVfxController.Instance.ConfirmStrike(StrikeKind.Counter,hp<=0,foe.position,true);
                                Vector3 clashPos=(Hero.position+foe.position)*.5f+Up(1.35f);
                                DivineCombatVfxRuntime.Instance.SpawnParryClash(clashPos,new Color(1f,.90f,.34f,1f),1.25f);
                                CombatHitVfxController.Instance.SpawnClashBannerFeedback(clashPos,"PARRY!",new Color(1f,.90f,.32f,1f));
                                CombatHitVfxController.Instance.TriggerHitStop(.075f,.06f);
                                AddShake(.38f,.26f);
                            }
                            else if(evade<=0)
                            {
                                CombatHitVfxController.Instance.BreakChain();
                                health-=Mathf.RoundToInt((giant?32:storm?24:16)*PunyaSkills.Incoming);
                                if(defending) line=Mathf.Max(0,line-15);
                                player.SetTrigger("Hit");
                                DivineCombatVfxRuntime.Instance.SpawnDirectionalSparkShower(
                                    Hero.position+Up(1.2f),Vector3.up,Color.white,new Color(1f,.28f,.12f,1f),20,12f,.36f);
                            }
                        }
                        delay=giant?1.8f:1.2f;
                    }
                }
                if(health<=0 || line<=0)
                {
                    CombatMode(false);
                    warning.gameObject.SetActive(false);
                    arrow.gameObject.SetActive(false);
                    player.SetFloat("MoveSpeed",0);
                    if(active==0) player.SetBool("IsAiming",false);
                    if(anim) anim.SetFloat("MoveSpeed",0);
                    header.text=line<=0?"THE LINE HAS BROKEN":Hero.name+"    •    DOWN";
                    caption.text=defending?$"{foe.name} has {hp} HP left. Rally and finish the fight.":"Rally and retry this encounter";
                    string combatControls=controls.text;
                    controls.text="E / TAP     Rally";
                    do { yield return null; } while(!confirm);
                    health=100;
                    line=100;
                    Hero.position=checkpoint;
                    foe.position=P(0,giant?9:storm?6:8);
                    if(!defending) hp=max;
                    waitingForShot=defending;
                    readyText=null;
                    wind=flight=open=swing=cooldown=evade=hit=uiRefresh=0;
                    controls.text=combatControls;
                    caption.text=lesson;
                    header.text=foe.name;
                    delay=2;
                    CombatMode(true);
                    ShowEnemyHealth(foe,barHeight,hp,max,0);
                    continue;
                }

                bool special=power && cooldown<=0;
                if(active==1 && (special || attack) && distance>(special?reach+5:reach))
                {
                    caption.text=special?"Too far to lunge. Move closer.":"Out of sword range. Move closer or lunge.";
                    message=1;
                    special=attack=false;
                }
                if(swing<=0 && flight<=0 && (special || attack && (active!=0 || aim)))
                {
                    if(special) cooldown=powerCooldown;
                    swing=active==1?.35f:active==2?.78f:.56f;
                    damage=special?5:active==2?3:2;
                    if(active==0)
                    {
                        GameAudioManager.Instance?.PlayEffect(special ? CombatSfx.AstraLaunch : CombatSfx.BowShot, .56f);
                        player.SetTrigger("Shoot");
                        launch=pos+Up(1.45f);
                        flight=.32f;
                        arrow.localScale=Vector3.one*(special?2:1);
                        arrow.gameObject.SetActive(true);
                        if(special)
                        {
                            DivineCombatVfxRuntime.Instance.SpawnDivineWingSurge(Hero,.56f,new Color(1f,.88f,.32f,.95f));
                            DivineCombatVfxRuntime.Instance.SpawnGroundDustRing(Hero.position,3.1f,.42f,new Color(.52f,.92f,1f,.78f));
                            DivineCombatVfxRuntime.Instance.SpawnBlueLightningCleave(launch,foe.position+Up(giant?4:1.3f),giant?4.4f:3.2f);
                            CombatHitVfxController.Instance.SpawnClashBannerFeedback(Hero.position+Up(1.4f),"ASTRA!",new Color(.55f,.94f,1f,1f));
                        }
                    }
                    else
                    {
                        GameAudioManager.Instance?.PlayEffect(active == 2 ? CombatSfx.GadaHit : CombatSfx.SwordSlash, .46f);
                        if(active==2) player.SetTrigger("Attack");
                        if(special && active==1)
                        {
                            DivineCombatVfxRuntime.Instance.SpawnGroundDustRing(Hero.position,2.5f,.36f);
                            Hero.position=Vector3.MoveTowards(pos,foe.position,Mathf.Min(5,Mathf.Max(0,distance-1)));
                            DivineCombatVfxRuntime.Instance.SpawnGroundDustRing(Hero.position,2.4f,.34f);
                        }
                        if(active==1)
                        {
                            DivineCombatVfxRuntime.Instance.SpawnVolumetricFlameArc(
                                Hero.position+Up(1.2f),Hero.rotation,
                                special?Color.white:new Color(1f,.94f,.65f,1f),
                                special?new Color(.42f,.88f,1f,1f):new Color(1f,.58f,.14f,1f),
                                special?3.1f:2.4f,.26f,special?8:5);
                        }
                        else if(active==2)
                        {
                            if(special)
                            {
                                DivineCombatVfxRuntime.Instance.SpawnHeavyGroundSlam(Hero.position+Hero.forward*1.6f,5.2f,new Color(1f,.72f,.18f,1f),true);
                                CombatHitVfxController.Instance.SpawnClashBannerFeedback(Hero.position+Up(1.6f),"QUAKE!",new Color(1f,.84f,.30f,1f));
                                AddShake(.58f,.38f);
                            }
                            else
                            {
                                DivineCombatVfxRuntime.Instance.SpawnVolumetricFlameArc(
                                    Hero.position+Up(1.25f),Hero.rotation,
                                    new Color(1f,.92f,.55f,1f),new Color(1f,.45f,.10f,1f),3.3f,.28f,7);
                            }
                        }
                        if(Vector3.Distance(Hero.position,foe.position)<=(special && active==2?10:reach))
                        {
                            if(active==1 && open>0) damage+=2;
                            hp-=damage;
                            BattleSpectacle.Strike(lens,foe.position,
                                special ? (active==2 ? Astra.Agneya : Astra.Vayavya) : Astra.None,hp<=0);
                            CombatHitVfxController.Instance.ConfirmStrike(special?StrikeKind.Divine:StrikeKind.Melee,hp<=0,foe.position,true);
                            hit=.18f;
                            Impact(foe.position,special?.38f:.24f);
                            Vector3 hitPos=foe.position+Up(giant?3.6f:1.35f);
                            DivineCombatVfxRuntime.Instance.SpawnDirectionalSparkShower(
                                hitPos,(foe.position-Hero.position).normalized+Vector3.up*.35f,
                                Color.white,special?new Color(1f,.88f,.34f,1f):new Color(1f,.56f,.14f,1f),
                                special?34:20,special?15.5f:12f,.42f);
                            if(special) CombatHitVfxController.Instance.TriggerHitStop(.065f,.07f);
                        }
                    }
                }
                if(flight>0)
                {
                    flight-=Dt;
                    var end=foe.position+Up(giant?4:1.3f);
                    arrow.position=Vector3.Lerp(launch,end,1-flight/.32f);
                    arrow.forward=end-launch;
                    if(flight<=0)
                    {
                        hp-=damage;
                        BattleSpectacle.Strike(lens,foe.position,damage>=5 ? Astra.Varuna : Astra.None,hp<=0,giant ? 4 : 1.3f);
                        CombatHitVfxController.Instance.ConfirmStrike(damage>=5?StrikeKind.Divine:StrikeKind.Arrow,hp<=0,end,true);
                        hit=.18f;
                        Impact(foe.position,damage>=5?.40f:.24f);
                        if(damage>=5)
                        {
                            DivineCombatVfxRuntime.Instance.SpawnHeavyGroundSlam(foe.position,giant?4.8f:3.4f,new Color(.42f,.88f,1f,1f),true);
                            CombatHitVfxController.Instance.TriggerHitStop(.068f,.06f);
                        }
                        else
                        {
                            DivineCombatVfxRuntime.Instance.SpawnDirectionalSparkShower(
                                end,Vector3.up,Color.white,new Color(1f,.84f,.32f,1f),20,12f,.36f);
                        }
                        arrow.gameObject.SetActive(false);
                    }
                }
                var center=(Hero.position+foe.position)*.5f;
                focus=Vector3.Lerp(focus,center,1-Mathf.Exp(-6*Dt));
                float zoom=Mathf.Max(1,distance/14);
                Shot(focus+new Vector3(0,10,-14)*zoom,focus+Up(giant?2:1),52);
                if(hit>0) lens.fieldOfView-=hit*10;
                ShowEnemyHealth(foe,barHeight,hp,max,hit);
                uiRefresh-=Dt;
                if(uiRefresh>0 && hp>0) continue;
                uiRefresh=.065f;
                string objective=defending?$"COMMANDER {index+1}/2   LINE {line}%":"";
                header.text=$"{Hero.name}   {health} HP     {objective}      |      {foe.name}   {Mathf.Max(0,hp)} / {max}     •     F  {(cooldown>0?cooldown.ToString("0.0"):"READY")}";
                if(Touchscreen.current!=null && wind<=0 && open<=0 && message<=0)
                    caption.text=distance>reach?"Close the distance":duel?"Tap SLASH to attack. Parry for bonus damage.":"Tap "+buttons[3].text+" to attack";
                else if(wind>0) caption.text=active==1 && wind<.38f?"<color=#FFE17A>PARRY NOW    G</color>":
                    $"<color=#FF9869>{(storm?"STORM":giant?"EARTHSHATTER":"STRIKE")}    {wind:0.0}</color>     {(active==1?"Wait for the counter":"Leave the red circle or dodge")}";
                else if(open>0) caption.text="Guard broken!   Strike now";
                else if(message<=0) caption.text=distance>reach?"Close the distance":lesson;
            }
            CombatMode(false);
            warning.gameObject.SetActive(false);
            actors[active].SetFloat("MoveSpeed",0);
            if(active==0) actors[0].SetBool("IsAiming",false);
            if(anim) { anim.SetFloat("MoveSpeed",0); if(!storm) anim.SetTrigger("Die"); }
            header.text=storm?"INDRAJIT    •    DRIVEN BACK":foe.name+"    •    DEFEATED";
            if(giant || duel)
            {
                if(anim) anim.speed=.3f;
                Vector3 at=foe.position;
                float size=giant?3:1;
                DivineCombatVfxRuntime.Instance.SpawnHeavyGroundSlam(at,giant?6.2f:3.8f,new Color(1f,.56f,.16f,1f),true);
                DivineCombatVfxRuntime.Instance.SpawnSkyMoodShift(new Color(.28f,.10f,.06f,1f),.014f,.85f,1.2f);
                yield return Pan(giant?"RAMA     The giant falls. Hold the gate!":"LAKSHMANA     Their formation breaks. Hanuman, the wounded!",
                    3,at+new Vector3(3,1,-4)*size,at+new Vector3(-4,2,-3)*size,at+Up(size));
                if(anim) anim.speed=1f;
                Impact(at,.44f);
            }
            else yield return new WaitForSeconds(.55f);
            foe.gameObject.SetActive(false);
            health=Mathf.Min(100,health+20);
        }

        IEnumerator Awaken()
        {
            header.text="LANKA     •     THE SLEEPING GIANT";
            var king=ravana.position;
            yield return Pan("RAVANA     My commanders have fallen. Sound the drums. Wake my brother!",3.8f,
                king+new Vector3(3,2,-4),king+new Vector3(.6f,1.8f,-2.7f),king+Up(1.6f));
            var giant=foes[4];
            giant.gameObject.SetActive(true);
            var bed=P(0,22);
            giant.position=bed;
            giant.rotation=Quaternion.Euler(-90,180,0);
            yield return Pan("The drums of Lanka shake the stone beneath him.",3,
                bed+new Vector3(6,6,6),bed+new Vector3(3,2,6),bed+Vector3.forward*4+Up(1));
            Impact(bed,.55f);
            DivineCombatVfxRuntime.Instance.SpawnHeavyGroundSlam(bed,6.5f,new Color(1f,.38f,.10f,1f),true);
            DivineCombatVfxRuntime.Instance.SpawnSkyMoodShift(new Color(.26f,.06f,.04f,1f),.018f,2.0f,1.4f);
            yield return Pan("KUMBHAKARNA     Brother… what have you brought upon Lanka?",4,
                bed+new Vector3(-7,2,-6),bed+new Vector3(-3,1,-9),bed+Up(4),
                u=>giant.rotation=Quaternion.Euler(-90*(1-u),180,0));
            ravana.gameObject.SetActive(false);
            var giantAnim=Anim(giant);
            if(giantAnim) giantAnim.SetFloat("MoveSpeed",.65f);
            yield return Pan("HANUMAN     Clear the road! Rama, bring him down!",4,P(6,9)+Up(1),P(2,-2)+Up(2),P(0,14)+Up(4),
                u=>giant.position=Vector3.Lerp(bed,P(0,9),u));
            if(giantAnim) giantAnim.SetFloat("MoveSpeed",0);
        }

        IEnumerator Ending()
        {
            war=false;
            foreach(var a in friends) if(a) a.SetFloat("MoveSpeed",0);
            foreach(var a in enemies) if(a) a.SetFloat("MoveSpeed",0);
            sound.Stop();
            header.text="XII     •     THE LAST WEAPON";
            var brother=heroes[1];
            var enemy=foes[6];
            var rama=heroes[0];
            var hanuman=heroes[2];
            brother.position=P(0,0);
            brother.rotation=Quaternion.identity;
            rama.position=P(-6,-3);
            hanuman.position=P(4,-2);
            enemy.position=P(0,9);
            enemy.rotation=Quaternion.Euler(0,180,0);
            if(Anim(enemy)) Anim(enemy).SetTrigger("Attack");
            var bolt=enemy.position+Up(2);
            arrow.gameObject.SetActive(true);
            arrow.localScale=Vector3.one*2;
            arrow.forward=Vector3.back;
            yield return Pan("INDRAJIT     You broke my ranks, prince. Can you stop the Shakti?",2.7f,
                P(-3,7)+Up(2),P(2,5)+Up(1),bolt,u=>arrow.position=bolt);
            yield return Pan("RAMA     Lakshmana!",1.6f,P(2,8)+Up(2),P(2,-1)+Up(1),brother.position+Up(1),
                u=>arrow.position=Vector3.Lerp(bolt,brother.position+Up(1.2f),u));
            arrow.gameObject.SetActive(false);
            enemy.gameObject.SetActive(false);
            GameAudioManager.Instance?.PlayEffect(CombatSfx.ShadowBolt, .64f);
            BattleSpectacle.Spark(lens,brother.position+Up(1.2f),new Color(.74f,.22f,1),1.35f);
            Impact(brother.position,.55f);
            actors[1].SetTrigger("Defeat");
            actors[0].SetFloat("MoveSpeed",1);
            Face(rama,brother.position);
            yield return Pan("RAMA     Brother, stay with me. Open your eyes.",3.8f,P(4,4)+Up(2),P(1,3)+Up(1),P(-1,0)+Up(.7f),
                u=>rama.position=Vector3.Lerp(P(-6,-3),P(-1,-.4f),u));
            actors[0].SetFloat("MoveSpeed",0);
            healer.gameObject.SetActive(true);
            healer.position=P(1,0);
            Face(healer,brother.position);
            Face(hanuman,healer.position);
            yield return Pan("SUSHENA     His breath is faint. Only Sanjeevani can save him. Look for the glowing herb on the northern mountain before dawn.",6,
                P(-3,3)+Up(1),P(3,4)+Up(2),P(0,0)+Up(.85f));
            var takeoff=hanuman.position;
            yield return Pan("HANUMAN     If I cannot find the herb, I shall bring the mountain itself.",4,
                takeoff+new Vector3(-3,1,2),takeoff+new Vector3(-2,1,1),takeoff+Up(1.5f));
            hanuman.rotation=Quaternion.Euler(0,180,0);
            Impact(takeoff,.5f);
            actors[2].SetTrigger("Jump");
            for(float t=0;t<5;t+=Dt)
            {
                float u=t/5;
                hanuman.position=takeoff+Up(29*u)+Vector3.back*(72*u*u);
                hanuman.rotation=Quaternion.Euler(70*Mathf.Clamp01(u*4),180,0);
                Shot(takeoff+new Vector3(5,2,6)+Up(23*u)+Vector3.back*(39*u*u),hanuman.position+Up(1));
                if(u>.5f) caption.text="The battle is not over. The search for Sanjeevani begins…";
                yield return null;
            }
            header.text="NEXT     •     THE SEARCH FOR SANJEEVANI";
            controls.text="E / TAP     Return to chapters";
            quest.CompleteObjective(SeekSanjeevani);
            if (JourneyRewards.ShowEnding(header)) yield break;
            do { yield return null; } while(!confirm);
            SceneManager.LoadScene("Menu");
        }

        IEnumerator Start()
        {
            powerCooldown = 4f * PunyaSkills.Recharge;
            PrepareBattle();
            ChapterHud.Install(header, caption, controls, "XII");
            foreach(var driver in gameObject.scene.GetRootGameObjects())
                foreach(var pose in driver.GetComponentsInChildren<Source.Player.HanumanAnimationDriver>(true)) pose.enabled=false;
            Cursor.visible=true;
            Cursor.lockState=CursorLockMode.None;
            shade.alpha=0;
            friends=new Animator[allies.Length];
            enemies=new Animator[raiders.Length];
            for(int i=0;i<friends.Length;i++) { friends[i]=Anim(allies[i]); enemies[i]=Anim(raiders[i]);
                if(friends[i]) friends[i].SetBool("IsGrounded",true); }
            for(int i=0;i<3;i++)
            {
                actors[i]=Anim(heroes[i]);
                actors[i].SetBool("IsGrounded",true);
            }
            header.text="XII     •     THE BATTLE FOR LANKA";
            yield return Pan("Across Ram Setu, two armies face each other at the gates of golden Lanka.",4.5f,
                P(-19,-29)+Up(17),P(9,-17)+Up(7),P(0,9)+Up(2));
            war=true;
            yield return Pan("RAMA     Protect the Vanaras. No one stands alone today!",3,P(4,-5)+Up(2),P(1,-6)+Up(1),Hero.position+Up(1.4f));
            GameAudioManager.Instance?.SetMood(MusicMood.Battle);
            yield return Switch(0,"");
            yield return Fight(0,10,"Hold both mouse buttons or hold SHOOT to fire. Defeat both commanders to switch to Lakshmana.");
            yield return Fight(1,14,Touchscreen.current!=null
                ? "Protect the line. Use DODGE and unleash an ASTRA!"
                : "Protect the line. Dodge with SPACE and unleash an Astra with F.");
            quest.CompleteObjective(HoldLankaLine);
            yield return Switch(1,"RAMA     Lakshmana! Draw the commander out of his guard.");
            yield return Fight(2,16,"J / left click to slash. F to lunge. Parry just before impact for bonus damage.");
            quest.CompleteObjective(BreakLankaGuard);
            beam.gameObject.SetActive(true);
            wounded.gameObject.SetActive(true);
            wounded.rotation=Quaternion.Euler(0,0,90);
            yield return Switch(2,"SCOUT     Hanuman! We’re pinned beneath the siege timbers!");
            yield return Fight(3,18,"Clear the siege guard with your gada. F sends out a shockwave.");
            Hero.position=P(0,2);
            Face(Hero,beam.position);
            Shot(P(6,-3)+Up(4),beam.position);
            yield return Prompt("Lift the timber and free the scout",true);
            actors[2].SetTrigger("Attack");
            var log=beam.position;
            yield return Pan("SCOUT     The way is clear!",1.5f,P(6,-3)+Up(4),P(5,1)+Up(3),log,
                u=>{beam.position=log+Up(6*Mathf.Sin(u*Mathf.PI))+Vector3.left*15*u; wounded.rotation=Quaternion.Euler(0,0,90*(1-u));});
            beam.gameObject.SetActive(false);
            wounded.gameObject.SetActive(false);
            quest.CompleteObjective(RescueVanaras);
            GameAudioManager.Instance?.SetMood(MusicMood.Boss);
            yield return Awaken();
            yield return Switch(0,"HANUMAN     Rama! Aim for the giant as he strikes.");
            yield return Fight(4,44,"Dodge the giant’s marked strikes. Aim and fire between impacts.");
            quest.CompleteObjective(FellKumbhakarna);
            yield return Switch(2,"VANARA CAPTAIN     The royal guard is charging our flank!");
            yield return Fight(5,21,"Drive back the royal guard. Use F for a heavy quake.");
            for(int i=0;i<3;i++)
            {
                foes[i].gameObject.SetActive(true);
                foes[i].position=Hero.position+Hero.forward*2+Hero.right*((i-1)*1.6f);
                Face(foes[i],Hero.position);
                Anim(foes[i]).Rebind();
                Anim(foes[i]).SetBool("IsDefending",true);
            }
            Shot(Hero.position-Hero.forward*5+Up(3),Hero.position+Hero.forward*2+Up(1));
            yield return Prompt("Break the last shield wall with three gada strikes",false);
            for(int i=0;i<3;i++) Anim(foes[i]).SetTrigger("Die");
            actors[2].SetTrigger("Attack");
            BattleSpectacle.Strike(lens,Hero.position+Hero.forward*2,Astra.Vayavya);
            Impact(Hero.position);
            yield return new WaitForSeconds(.8f);
            for(int i=0;i<3;i++) foes[i].gameObject.SetActive(false);
            yield return Switch(1,"HANUMAN     Indrajit has revealed himself! Close the gap, Lakshmana!");
            GameAudioManager.Instance?.SetMood(MusicMood.BossClimax);
            yield return Fight(6,30,"Keep moving through the storm. Lunge with F, then strike at close range.");
            quest.CompleteObjective(RepelIndrajit);
            GameAudioManager.Instance?.SetMood(MusicMood.Exploration);
            yield return Ending();
        }
    }
}
