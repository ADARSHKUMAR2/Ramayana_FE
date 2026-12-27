using Astra = Source.UI.LankaAstraDisplay.Astra;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using TMPro;
using Source.Audio;
using Source.Player;
using Source.Quests;

namespace Source.UI
{
    public sealed class Chapter8Kishkindha : MonoBehaviour
    {
        public QuestManager quest;
        public Camera lens;
        public Transform rama, lakshmana, sugriva, vali, halo, gate, signal;
        public HanumanAnimationDriver hero;
        public TrailRenderer wake;
        public Transform garland, arrow, leftArm, forearm, neck;
        public TMP_Text header, caption, controls, title;
        public CanvasGroup shade;
        public AudioSource sound;
        public AudioClip bell, thunder;
        public Vector3[] ascent, scouting;
        public float speed = 14;
        Transform Hero => hero.transform;
        static readonly Vector3 Up = Vector3.up;
        static readonly Vector3 Ridge = new Vector3(0,12,90);
        static readonly Vector3 City = new Vector3(0,18,180);
        bool skip, filming, finished;
        float flightPose;

        void LateUpdate()
        {
            // Pose the free arm after the idle animator while the gada stays in the other hand.
            flightPose=Mathf.MoveTowards(flightPose,wake.emitting?1:0,Time.deltaTime*4);
            if(flightPose<=0) return;
            leftArm.localRotation=Quaternion.Slerp(leftArm.localRotation,Quaternion.Euler(0,0,-112),flightPose);
            forearm.localRotation=Quaternion.Slerp(forearm.localRotation,Quaternion.identity,flightPose);
            neck.localRotation=Quaternion.Slerp(neck.localRotation,Quaternion.Euler(-32,0,0),flightPose);
        }
        int beat;
        Keyboard Keys => Keyboard.current;
        bool Tap => Pointer.current != null && Pointer.current.press.wasPressedThisFrame;
        Vector2 Point => Pointer.current.position.ReadValue() / new Vector2(Screen.width,Screen.height);

        void Update()
        {
            if (filming && ((Keys != null && Keys.enterKey.wasPressedThisFrame) || AdventureTouchControls.Tapped || (Tap && Point.y < .1f)))
                skip = true;
            if (!finished) return;
            if ((Keys != null && Keys.spaceKey.wasPressedThisFrame) || (Tap && Point.x < .5f))
                SceneManager.LoadScene(gameObject.scene.name);
            else if ((Keys != null && Keys.fKey.wasPressedThisFrame) || Tap)
                SceneManager.LoadScene("Menu");
        }

        void Frame(Vector3 eye, Vector3 focus, float fov)
        {
            lens.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(focus-eye));
            lens.fieldOfView = fov;
        }

        IEnumerator Fade(float alpha)
        {
            float from = shade.alpha;
            for(float t=0;t<1;t+=Time.deltaTime*2.5f)
            {
                shade.alpha = Mathf.SmoothStep(from,alpha,t);
                yield return null;
            }
            shade.alpha=alpha;
        }

        void Film(string name)
        {
            header.text=name;
            controls.text = Touchscreen.current != null ? "TAP HERE TO SKIP" : "ENTER   /   TAP HERE TO SKIP";
            filming=true;
            skip=false;
        }

        IEnumerator EndBeat()
        {
            filming=false;
            yield return Fade(1);
            quest.CompleteObjective(quest.Objectives[beat++].Id);
            title.text=caption.text="";
            skip=false;
        }

        IEnumerator Shot(Vector3 focus, Vector3 from, Vector3 to, string line, float duration=5)
        {
            if(skip) yield break;
            caption.text=line;
            Frame(focus+from,focus,48);
            if(shade.alpha>0) yield return Fade(0);
            for(float t=0;t<1 && !skip;t+=Time.deltaTime/duration)
            {
                float u=Mathf.SmoothStep(0,1,t);
                Frame(focus+Vector3.Lerp(from,to,u),focus,48-9*u);
                yield return null;
            }
        }

        IEnumerator Reveal()
        {
            Film("THE ALLIANCE OF KISHKINDHA");
            Hero.gameObject.SetActive(false);
            yield return Shot(new Vector3(0,1,-3),new Vector3(14,11,-18),new Vector3(3,2,-6),
                "At Lake Pampa, two princes follow the last trail left by Jatayu.",6);
            yield return Shot(rama.position+Up*1.55f,new Vector3(2,.2f,3),new Vector3(.6f,.1f,2),
                "RAMA     Lakshmana, listen. Even the wind has fallen still.",4);
            if(skip) yield break;
            Hero.gameObject.SetActive(true);
            wake.emitting=true;
            caption.text="";
            sound.PlayOneShot(thunder,.55f);
            GameAudioManager.Instance?.PlayWindDash(0.75f);
            for(float t=0;t<1 && !skip;t+=Time.deltaTime/4)
            {
                Hero.position=Vector3.Lerp(new Vector3(-8,18,30),Vector3.zero,t)+Up*(5*Mathf.Sin(t*Mathf.PI));
                Hero.rotation=Quaternion.Euler(42*(1-Mathf.SmoothStep(0,1,t)),180,0);
                Frame(new Vector3(2,.65f,-2.8f),Hero.position+Up,58-12*t);
                yield return null;
            }
            if(skip) yield break;
            Hero.SetPositionAndRotation(Vector3.zero,Quaternion.Euler(0,180,0));
            wake.emitting=false;
            halo.gameObject.SetActive(true);
            GameAudioManager.Instance?.PlayShankha(0.82f);
            sound.PlayOneShot(thunder);
            for(float t=0;t<1 && !skip;t+=Time.deltaTime/5)
            {
                float u=Mathf.SmoothStep(0,1,t);
                float a=Mathf.Lerp(1.05f,-.24f,u);
                halo.localScale=Vector3.one*Mathf.SmoothStep(.1f,1,Mathf.Min(1,t*4));
                halo.Rotate(0,0,12*Time.deltaTime);
                Frame(new Vector3(Mathf.Sin(a),0,-Mathf.Cos(a))*(3.3f-u)+Up*(.25f+u),
                    Up*(.35f+1.15f*Mathf.SmoothStep(0,1,t*1.6f)),47-10*u);
                if(t>.36f && title.text.Length==0)
                {
                    title.text="H A N U M A N\n<size=43%>S O N   O F   T H E   W I N D</size>";
                    if (GameAudioManager.Instance != null) GameAudioManager.Instance.PlayTempleBell(0.75f);
                    else sound.PlayOneShot(bell);
                }
                yield return null;
            }
            title.text="";
            halo.gameObject.SetActive(false);
            hero.SetNamastePose(true);
            yield return Shot(Up*1.25f,new Vector3(-1,.2f,-3),new Vector3(.2f,.2f,-2.6f),
                "HANUMAN     Shri Ram, I am Hanuman, minister to Sugriva. My lord too knows the pain of separation.",6);
            yield return Shot(rama.position+Up*1.45f,new Vector3(1,0,3),new Vector3(.5f,.1f,2),
                "RAMA     Take us to him, Hanuman. Perhaps we can help one another.");
        }

        IEnumerator Fly(Vector3 origin, Vector3[] route, string name)
        {
            header.text=name;
            controls.text = Touchscreen.current != null
                ? "HOLD TO FLY   •   DRAG TO STEER"
                : "WASD   MOVE      SPACE   RISE      SHIFT   DESCEND       /       HOLD TO FLY • DRAG TO STEER";
            Hero.gameObject.SetActive(true);
            hero.SetNamastePose(false);
            Hero.SetPositionAndRotation(origin,Quaternion.identity);
            halo.gameObject.SetActive(false);
            wake.Clear();
            wake.emitting=true;
            gate.gameObject.SetActive(true);
            gate.position=route[0];
            Vector3 offset=new Vector3(0,2.5f,-6);
            Frame(origin+offset,origin+Up,58);
            caption.text="Follow the golden rings. Hold W or touch the screen to take flight.";
            yield return Fade(0);
            float departure = Time.time;
            Vector3 velocity=Vector3.zero;
            Vector2 start=Vector2.zero;
            bool held=false;
            for(int i=0;i<route.Length;i++)
            {
                gate.position=route[i];
                caption.text=$"Wind passage   {i+1} / {route.Length}      •      Fly through the golden ring";
                while(Vector3.Distance(Hero.position+Up,gate.position)>2.65f)
                {
                    float dt=Time.deltaTime;
                    Vector3 delta=gate.position-Hero.position-Up;
                    Vector3 input=Vector3.zero;
                    if(Keys!=null)
                    {
                        input.x=Keys.dKey.ReadValue()-Keys.aKey.ReadValue();
                        input.y=Keys.spaceKey.ReadValue()-Keys.leftShiftKey.ReadValue();
                        input.z=Keys.wKey.ReadValue()-Keys.sKey.ReadValue();
                    }
                    if(Tap) { held=true; start=Point; }
                    if(Pointer.current==null || !Pointer.current.press.isPressed) held=false;
                    if(held)
                    {
                        var drag=Vector2.ClampMagnitude((Point-start)*6,1);
                        input=new Vector3(drag.x,drag.y,1);
                    }
                    // Assist altitude and lateral alignment on approach. Steering overrides either axis.
                    if(input.z>0)
                    {
                        if(input.x==0) input.x=Mathf.Clamp(delta.x/9,-.8f,.8f);
                        if(input.y==0) input.y=Mathf.Clamp(delta.y/9,-.8f,.8f);
                        input.z=Mathf.Clamp01(delta.z/5);
                    }
                    velocity=Vector3.Lerp(velocity,Vector3.ClampMagnitude(input,1)*speed,1-Mathf.Exp(-7*dt));
                    Vector3 p=Hero.position+velocity*dt;
                    p.x=Mathf.Clamp(p.x,-16,16);
                    p.z=Mathf.Clamp(p.z,origin.z,gate.position.z);
                    float floor=origin.y+Mathf.Clamp01((p.z-origin.z)/8)*3;
                    floor=Mathf.Lerp(floor,route[route.Length-1].y-3,Mathf.InverseLerp(origin.z+62,origin.z+75,p.z));
                    p.y=Mathf.Clamp(p.y,floor,36);
                    Hero.position=p;
                    Hero.rotation=Quaternion.Euler(velocity.magnitude*3.5f-velocity.y,velocity.x*2,-velocity.x*2);
                    gate.Rotate(0,0,30*dt);
                    var eye=Vector3.Lerp(lens.transform.position,p+offset,1-Mathf.Exp(-8*dt));
                    Frame(eye,p+Up*1.1f+Vector3.ClampMagnitude(delta,6)*.23f,58+velocity.magnitude*.6f);
                    yield return null;
                }
                sound.PlayOneShot(bell);
            }
            if (Time.time - departure <= 22f)
                Source.Quests.ChapterMastery.Observe(8, route == ascent ? Source.Quests.ChapterMastery.First : Source.Quests.ChapterMastery.Second);
            gate.gameObject.SetActive(false);
            wake.emitting=false;
            yield return EndBeat();
        }

        IEnumerator Duel(bool second)
        {
            if(skip) yield break;
            var king=vali.GetComponent<Animator>();
            var prince=sugriva.GetComponent<Animator>();
            var archer=rama.GetComponent<Animator>();
            caption.text="";
            prince.SetFloat("MoveSpeed",1);
            king.SetFloat("MoveSpeed",1);
            for(float t=0;t<1 && !skip;t+=Time.deltaTime/.65f)
            {
                vali.position=City+Vector3.forward*Mathf.Lerp(2,.84f,t);
                sugriva.position=City-Vector3.forward*Mathf.Lerp(2,.84f,t);
                Frame(City+new Vector3(5-t,1,-1),City+Up*1.2f,47);
                yield return null;
            }
            prince.SetFloat("MoveSpeed",0);
            king.SetFloat("MoveSpeed",0);
            if(skip) yield break;
            prince.SetTrigger("Attack");
            king.SetTrigger("Attack");
            BattleSpectacle.Strike(lens,City,Astra.Vayavya);
            sound.PlayOneShot(thunder,.42f);
            yield return Shot(City+Up*1.2f,new Vector3(4,1,1),new Vector3(3,.1f,0),"",1.5f);
            if(!second || skip) yield break;
            rama.LookAt(vali.position);
            archer.SetBool("IsAiming",true);
            yield return Shot(rama.position+Up*1.45f,new Vector3(-1,.35f,-1),new Vector3(-.7f,.2f,-.7f),"",1);
            archer.SetTrigger("Shoot");
            Vector3 from=rama.position+Up*1.38f+rama.forward*.65f;
            Vector3 to=vali.position+Up*1.38f;
            arrow.forward=(to-from).normalized;
            arrow.gameObject.SetActive(true);
            for(float t=0;t<1 && !skip;t+=Time.deltaTime/.68f)
            {
                arrow.position=Vector3.Lerp(from,to,t);
                Frame(arrow.position+new Vector3(1,.28f,-.8f),arrow.position,53);
                yield return null;
            }
            arrow.gameObject.SetActive(false);
            archer.SetBool("IsAiming",false);
            if(skip) yield break;
            BattleSpectacle.Strike(lens,vali.position,Astra.Garuda,true);
            king.SetTrigger("Defeat");
            sound.PlayOneShot(thunder,.6f);
            yield return Shot(vali.position+Up,new Vector3(3,0,-2),new Vector3(5,2,-3),"",2);
        }

        IEnumerator Start()
        {
            ChapterHud.Install(header, caption, controls, "VIII");
            Cursor.lockState=CursorLockMode.None;
            Cursor.visible=true;
            shade.alpha=1;
            yield return null;
            yield return Reveal();
            yield return EndBeat();
            yield return Fly(Vector3.zero,ascent,"RISHYAMUKHA     •     LEAD THE PRINCES");
            Film("RISHYAMUKHA     •     A VOW BEFORE FIRE");
            Hero.SetPositionAndRotation(Ridge+new Vector3(-2,0,0),Quaternion.Euler(0,90,0));
            rama.position=Ridge+new Vector3(0,0,-2);
            lakshmana.position=Ridge+new Vector3(2,0,-3);
            hero.SetNamastePose(true);
            yield return Shot(Ridge+Up,new Vector3(6,4,-4),new Vector3(4,1,-1),
                "SUGRIVA     My brother Vali drove me from Kishkindha. This mountain is my only refuge.");
            yield return Shot(rama.position+Up*1.45f,new Vector3(-2,.3f,3),new Vector3(-1,0,2),
                "RAMA     Before this fire, I pledge my friendship. I will stand beside you against Vali.");
            yield return Shot(sugriva.position+Up*1.4f,new Vector3(2,0,-3),new Vector3(1,.2f,-2.5f),
                "SUGRIVA     And my Vanaras will search every forest for Sita. Hanuman, scout the road to the city.",6);
            yield return EndBeat();
            yield return Fly(Ridge+Up*3,scouting,"KISHKINDHA     •     SCOUT THE EASTERN GATE");
            Film("KISHKINDHA     •     THE BROTHERS");
            Hero.SetPositionAndRotation(City+new Vector3(-4,0,-3),Quaternion.Euler(0,45,0));
            yield return Shot(vali.position+Up*1.55f,new Vector3(-4,-.6f,-5),new Vector3(-1,0,-3),
                "VALI     Who flies above my gates? Has my brother finally come to face me?");
            filming=false;
            skip=false;
            signal.gameObject.SetActive(true);
            Frame(City+new Vector3(4,3,-7),City+Up,50);
            caption.text="Vali has left the gate. Signal Sugriva from the ridge.";
            controls.text="F   /   TAP TO SOUND THE SIGNAL";
            yield return Fade(0);
            yield return new WaitUntil(()=>Tap || (Keys!=null && Keys.fKey.wasPressedThisFrame));
            sound.PlayOneShot(thunder);
            yield return EndBeat();
            signal.gameObject.SetActive(false);
            Film("KISHKINDHA     •     THE SEARCH BEGINS");
            sugriva.position=City+new Vector3(0,0,-2);
            sugriva.rotation=Quaternion.identity;
            rama.position=City+new Vector3(-2,0,-4);
            yield return Shot(City+Up*1.2f,new Vector3(6,1,-2),new Vector3(5,.4f,1),
                "SUGRIVA     Vali! I have come for the kingdom you took from me.");
            GameAudioManager.Instance?.SetMood(MusicMood.Battle);
            yield return Duel(false);
            GameAudioManager.Instance?.SetMood(MusicMood.Exploration);
            sugriva.position=City+new Vector3(0,0,-2);
            vali.position=City+new Vector3(0,0,2);
            yield return Shot(rama.position+Up*1.5f,new Vector3(1,.2f,3),new Vector3(.4f,0,2),
                "RAMA     In battle I could scarcely tell you apart. Wear this garland, my friend. I will know you by it.",6);
            garland.gameObject.SetActive(true);
            yield return Shot(sugriva.position+Up*1.42f,new Vector3(1,0,-2),new Vector3(2,.1f,1),"",1.8f);
            GameAudioManager.Instance?.SetMood(MusicMood.Boss);
            yield return Duel(true);
            GameAudioManager.Instance?.SetMood(MusicMood.Exploration);
            yield return Fade(1);
            vali.gameObject.SetActive(false);
            sugriva.rotation=Quaternion.Euler(0,180,0);
            yield return Shot(sugriva.position+Up*1.4f,new Vector3(3,1,-4),new Vector3(1,0,-3),
                "With Vali fallen, Sugriva takes the throne of Kishkindha and calls the Vanaras to honour his vow.",6);
            yield return Shot(Hero.position+Up*1.5f,new Vector3(3,.5f,2),new Vector3(1,0,2),
                "HANUMAN     I will take the southern path, my Lord. I will find Mother Sita.");
            yield return EndBeat();
            header.text="COMPLETE";
            caption.text="The Alliance of Kishkindha";
            controls.text = Touchscreen.current != null
                ? "TAP LEFT   •   REPLAY                              TAP RIGHT   •   MENU"
                : "SPACE   /   REPLAY                              F   /   MENU";
            Frame(City+new Vector3(7,5,-10),City,55);
            yield return Fade(0);
            finished=!JourneyRewards.ShowEnding(header);
        }
    }
}
