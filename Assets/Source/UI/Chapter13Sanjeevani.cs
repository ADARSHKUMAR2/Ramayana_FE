using System.Collections;
using Source.Quests;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using static Source.Interaction.QuestObjectiveId;

namespace Source.UI
{
    public sealed class Chapter13Sanjeevani : MonoBehaviour
    {
        public QuestManager quest;
        public Transform hero, arm, elbow, hand, neck, summit, mountain, remedy;
        public Transform rama, lakshmana, sushena, ravana, healing;
        public Transform[] gates, storms, plants, troops;
        public Animator animator;
        public TrailRenderer trail;
        public Camera lens;
        public Light moon;
        public AudioSource sound;
        public AudioClip bell, thunder;
        public TMP_Text header, caption, controls;
        public CanvasGroup fade;
        [Min(5)] public float searchSeconds=35, returnSeconds=48;
        public static readonly Vector3 Camp=new Vector3(0,3,-135);
        public static readonly Vector3 Peak=new Vector3(0,36,-735);
        public static readonly Vector3 South=new Vector3(0,24,-165);
        public static readonly Vector3 North=new Vector3(0,42,-705);
        Vector2 origin,move;
        bool drag,press,skip,carry,air,loaded;
        float bank;
        static float Dt=>Time.deltaTime;
        static Vector3 Up(float height)=>Vector3.up*height;

        void Update()
        {
            var k=Keyboard.current;
            move=k==null?Vector2.zero:new Vector2(k.dKey.ReadValue()-k.aKey.ReadValue(),k.wKey.ReadValue()-k.sKey.ReadValue());
            press=k!=null && (k.eKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame);
            skip=k!=null && k.enterKey.wasPressedThisFrame;
            if(Touchscreen.current!=null)
            {
                Vector2 inv=new Vector2(1f/Mathf.Max(1f,Screen.width),1f/Mathf.Max(1f,Screen.height));
                foreach(var t in Touchscreen.current.touches)
                {
                    bool pressed=t.press.wasPressedThisFrame;
                    bool held=t.press.isPressed;
                    if(!pressed && !held) continue;
                    var pos=t.position.ReadValue();
                    var start=t.startPosition.ReadValue();
                    var point=new Vector2(pos.x*inv.x,pos.y*inv.y);
                    var startN=new Vector2(start.x*inv.x,start.y*inv.y);
                    if(pressed)
                    {
                        skip=true;
                        origin=point;
                        if(point.x>=.68f) press=true;
                    }
                    if(held && startN.x<.68f) move=(point-startN)*8;
                }
                move=Vector2.ClampMagnitude(move,1);
                return;
            }
            var p=Pointer.current;
            if(p!=null)
            {
                var point=p.position.ReadValue()/new Vector2(Mathf.Max(1f,Screen.width),Mathf.Max(1f,Screen.height));
                if(p.press.wasPressedThisFrame)
                {
                    skip=true;
                    origin=point;
                    drag=point.x<.68f;
                    press|=!drag;
                }
                if(drag && p.press.isPressed) move=(point-origin)*8;
            }
            move=Vector2.ClampMagnitude(move,1);
        }

        void LateUpdate()
        {
            if(air)
            {
                arm.localRotation=Quaternion.Euler(0,0,carry?-155:-112);
                elbow.localRotation=Quaternion.identity;
                neck.localRotation=Quaternion.Euler(-32,0,0);
            }
            if(!loaded) return;
            if(carry) mountain.position=hand.position+Up(1.95f);
            else remedy.position=hand.position;
        }

        void Frame(Vector3 eye,Vector3 look,float fov=51)
        {
            lens.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(look-eye));
            lens.fieldOfView=fov;
        }

        IEnumerator Shot(string line,float seconds,Vector3 from,Vector3 to,Vector3 focus,System.Action<float> animate=null)
        {
            controls.text = Touchscreen.current != null ? "TAP     Skip shot" : "ENTER   /   TAP     Skip shot";
            caption.text=line;
            for(float t=0;t<seconds;t+=Dt)
            {
                float u=Mathf.SmoothStep(0,1,t/seconds);
                animate?.Invoke(u);
                Frame(Vector3.Lerp(from,to,u),focus);
                yield return null;
                if(skip) break;
            }
            animate?.Invoke(1);
            Frame(to,focus);
        }

        IEnumerator Fade(float goal)
        {
            while(fade.alpha!=goal)
            {
                fade.alpha=Mathf.MoveTowards(fade.alpha,goal,Dt*2);
                yield return null;
            }
        }

        IEnumerator Flight(bool home)
        {
            int sign=home?1:-1;
            var start=home?North:South;
            var end=home?South:North;
            var landing=healing.position;
            healing.position=end+Up(1);
            healing.rotation=Quaternion.identity;
            healing.localScale=Vector3.one*3.8f;
            healing.gameObject.SetActive(true);
            float pace=carry?14:19;
            float left=returnSeconds, dash=0, cooldown=0, notice=0;
            int index=0;
            Vector2 velocity=Vector2.zero;
            bool started=false;
            air=trail.emitting=true;
            animator.SetBool("IsGrounded",false);
            hero.position=start;
            trail.Clear();
            controls.text = Touchscreen.current != null
                ? "DRAG LEFT     Steer and climb                 TAP RIGHT     Surge"
                : "WASD / DRAG LEFT     Steer and climb                 SPACE / TAP RIGHT     Surge";
            caption.text="Steer through gold rings. Avoid red storms. Move or surge to begin.";
            header.text=home?"RETURN TO LANKA     •     BEFORE DAWN":"NORTHBOUND     •     FOLLOW THE GOLDEN WIND";
            while(true)
            {
                int slot=home?gates.Length-1-index:index;
                var gate=index<gates.Length?gates[slot]:null;
                var goal=gate?gate.position:end;
                if(gate && !gate.gameObject.activeSelf) gate.gameObject.SetActive(true);
                var p=hero.position;
                float remaining=(goal.z-p.z)*sign;
                float gust=started && remaining>13 && remaining<48?(slot%2==0?1:-1)*(carry?5:3.5f):0;
                if(started)
                {
                    if(home) left-=Dt;
                    notice-=Dt;
                    dash-=Dt;
                    cooldown-=Dt;
                    if(press && cooldown<=0)
                    {
                        dash=.7f;
                        cooldown=2.4f*Source.Combat.PunyaSkills.Recharge;
                        sound.PlayOneShot(bell,.5f);
                    }
                    velocity=Vector2.Lerp(velocity,move*(carry?10:14),1-Mathf.Exp(-9*Dt));
                    p.x=Mathf.Clamp(p.x+(velocity.x+gust)*sign*Dt,-18,18);
                    p.y=Mathf.Clamp(p.y+velocity.y*Dt,13,50);
                    p.z=Mathf.MoveTowards(p.z,goal.z,pace*(dash>0?1.65f:1)*Dt);
                    bank=velocity.x;
                    foreach(var storm in storms)
                    {
                        storm.Rotate(0,0,-85*Dt);
                        if((p-storm.position).sqrMagnitude>20) continue;
                        Source.Quests.ChapterMastery.Observe(13, Source.Quests.ChapterMastery.Second);
                        p.z=storm.position.z-sign*10;
                        p.y=Mathf.Min(50,storm.position.y+6);
                        velocity=Vector2.zero;
                        dash=0;
                        sound.PlayOneShot(thunder,.24f);
                        notice=1.5f;
                        caption.text="Caught in the storm! Steer above or around it.";
                        trail.Clear();
                    }
                    hero.position=p;
                    if(home && left<=0)
                    {
                        header.text="DAWN     •     RETURN FLIGHT";
                        caption.text="The remedy is safe. Ride the winds again.";
                        controls.text="E / TAP     Retry from the mountain";
                        trail.emitting=false;
                        do { yield return null; } while(!skip && !press);
                        if(gate) gate.gameObject.SetActive(false);
                        hero.position=start;
                        trail.Clear();
                        trail.emitting=true;
                        left=returnSeconds;
                        index=0;
                        dash=cooldown=notice=bank=0;
                        velocity=Vector2.zero;
                        controls.text = Touchscreen.current != null
                            ? "DRAG LEFT     Steer                 TAP RIGHT     Surge"
                            : "WASD / DRAG LEFT     Steer                 SPACE / TAP RIGHT     Surge";
                        continue;
                    }
                    var gap=goal-p;
                    if(gap.z==0 && gap.sqrMagnitude<17)
                    {
                        if(!gate) break;
                        gate.gameObject.SetActive(false);
                        index++;
                        sound.PlayOneShot(bell,.65f);
                        continue;
                    }
                    if(notice<=0)
                    {
                        if(remaining<12 && gap.sqrMagnitude>16)
                            caption.text=Mathf.Abs(gap.x)>Mathf.Abs(gap.y)?(gap.x*sign>0?"Steer RIGHT":"Steer LEFT"):(gap.y>0?"CLIMB":"DESCEND");
                        else caption.text=gust!=0?(gust>0?"Wind pushing RIGHT":"Wind pushing LEFT"):gate?"Follow the golden wind":home?"Descend to the camp":"Approach the summit";
                    }
                    header.SetText(home?"LANKA    •    {0} m     |     DAWN IN {1:0} s     |     SURGE {2:0} s":"MOUNTAIN    •    {0} m     |     WINDS {1:0} / 7     |     SURGE {2:0} s",
                        Mathf.Abs(end.z-p.z),home?Mathf.Ceil(left):index,Mathf.Max(0,Mathf.Ceil(cooldown)));
                }
                hero.rotation=Quaternion.Euler(carry?18:57-velocity.y,home?0:180,-bank*1.7f);
                Frame(p+new Vector3(carry?4:0,carry?4:2,-sign*(carry?11:7)),p+new Vector3(0,1,sign*4),60);
                yield return null;
                started|=move.sqrMagnitude>.01f || press;
            }
            healing.gameObject.SetActive(false);
            healing.position=landing;
            healing.rotation=Quaternion.Euler(90,0,0);
            air=trail.emitting=false;
            bank=0;
            animator.SetBool("IsGrounded",true);
        }

        IEnumerator Search()
        {
            hero.position=Peak+Vector3.back*5;
            hero.rotation=Quaternion.identity;
            Frame(Peak+new Vector3(0,14,-12),Peak,62);
            header.text="THE HEALING RIDGE";
            caption.text="SUSHENA     Seek three plants with green light and a crown of white petals.";
            controls.text = Touchscreen.current != null
                ? "DRAG LEFT     Move        TAP RIGHT     Gather        Move to begin"
                : "WASD / DRAG LEFT     Move        E / TAP RIGHT     Gather        Move to begin";
            yield return Fade(0);
            do { yield return null; } while(move.sqrMagnitude<.01f && !press);
            int found=0;
            float notice=0;
            for(float left=searchSeconds;left>0 && found<3;left-=Dt)
            {
                var dir=new Vector3(move.x,0,move.y);
                hero.position=Peak+Vector3.ClampMagnitude(hero.position-Peak+dir*6*Dt,8);
                if(dir.sqrMagnitude>.01f) hero.forward=dir;
                animator.SetFloat("MoveSpeed",move.magnitude);
                Transform near=null;
                float best=2.35f;
                foreach(var plant in plants)
                {
                    if(!plant.gameObject.activeSelf) continue;
                    float d=Vector3.Distance(hero.position,plant.position);
                    if(d<best) { best=d; near=plant; }
                }
                notice-=Dt;
                if(near && press)
                {
                    // The builder pairs each white flower with a decoy.
                    if(System.Array.IndexOf(plants,near)%2==0)
                    {
                        found++;
                        near.gameObject.SetActive(false);
                        sound.PlayOneShot(bell);
                        caption.text="The leaves are warm. This is the one.";
                    }
                    else caption.text="These petals are amber. Look for white blossoms in green light.";
                    notice=1.3f;
                }
                if(notice<=0) caption.text=near?"E / TAP RIGHT     Examine this flower":"Find white flowers glowing green. If time runs out, lift the summit.";
                header.SetText("SANJEEVANI     {0} / 3      •      {1} s",found,Mathf.Ceil(left));
                yield return null;
            }
            animator.SetFloat("MoveSpeed",0);
            carry=found<3;
            if (!carry) Source.Quests.ChapterMastery.Observe(13, Source.Quests.ChapterMastery.First);
            quest.CompleteObjective(GatherSanjeevani);
            hero.position=Peak;
            hero.rotation=Quaternion.Euler(0,180,0);
            if(carry)
            {
                sound.PlayOneShot(thunder,.5f);
                air=true;
                hero.position=Peak+Vector3.back*11;
                var liftStart=hero.position;
                var liftEnd=Peak+Vector3.back*7+Up(10);
                yield return Shot("HANUMAN     I gave Rama my word. Let the whole mountain come with me!",5,
                    Peak+new Vector3(18,7,-20),Peak+new Vector3(-7,8,-19),Peak+Up(7),
                    u=>{
                        hero.position=Vector3.Lerp(liftStart,liftEnd,u);
                        summit.position=Peak+Up(15*u)+Vector3.back*(7*u);
                        summit.localScale=Vector3.one*Mathf.Lerp(1,.26f,u);
                    });
                summit.gameObject.SetActive(false);
                mountain.gameObject.SetActive(true);
            }
            else
            {
                remedy.gameObject.SetActive(true);
                loaded=true;
                yield return Shot("HANUMAN     Their fragrance fills the valley. Hold on, Lakshmana.",3,
                    Peak+new Vector3(3,2,-4),Peak+new Vector3(1,1.6f,-3),Peak+Up(1.3f));
            }
            loaded=true;
        }

        IEnumerator Reunion()
        {
            header.text="LANKA     •     BEFORE FIRST LIGHT";
            var c=Camp;
            hero.rotation=Quaternion.identity;
            hero.position=c+new Vector3(-4,5,-3);
            var landing=c+new Vector3(-3,0,-1);
            var start=hero.position;
            Frame(c+new Vector3(7,4,-8),c+Up(2));
            yield return Fade(0);
            yield return Shot(carry?"HANUMAN     Sushena! Take what you need from the mountain.":"HANUMAN     Sushena, the herbs!",
                3.6f,c+new Vector3(7,4,-8),c+new Vector3(4,2,-6),c+Up(1.4f),
                u=>hero.position=Vector3.Lerp(start,landing,u));
            loaded=false;
            if(carry) mountain.position=c+new Vector3(-7,1.6f,2);
            remedy.gameObject.SetActive(true);
            healing.gameObject.SetActive(true);
            yield return Shot("SUSHENA     Gently, Rama. Let him breathe in the fragrance.",5,
                c+new Vector3(2,2,-4),c+new Vector3(.5f,1,-2.5f),c+Up(.5f),
                u=>{
                    remedy.position=Vector3.Lerp(sushena.position+Up(1.2f),c+Up(.55f),u);
                    healing.localScale=Vector3.one*(.4f+1.4f*u);
                    moon.color=Color.Lerp(new Color(.58f,.7f,1),new Color(1,.81f,.55f),u);
                    lens.backgroundColor=RenderSettings.fogColor=Color.Lerp(new Color(.09f,.14f,.28f),new Color(.85f,.55f,.38f),u);
                });
            sound.PlayOneShot(bell,.4f);
            remedy.gameObject.SetActive(false);
            yield return Shot("RAMA     Lakshmana…",3,c+new Vector3(2,1,-3),c+new Vector3(1,1,-2),c+Up(.55f));
            healing.gameObject.SetActive(false);
            yield return Shot("LAKSHMANA     Brother… I heard you calling.",4.6f,
                c+new Vector3(1,1,-3),c+new Vector3(-2,1.7f,-4),c+Up(1.1f),
                u=>{
                    lakshmana.rotation=Quaternion.Euler(0,180,90*(1-u));
                    lakshmana.position=c+new Vector3(-.8f,.37f-.28f*u,0);
                });
            yield return Shot("RAMA     You brought my brother back to me, Hanuman.",4.6f,
                c+new Vector3(-4,2,-5),c+new Vector3(2,2,-5),c+Vector3.left+Up(1.35f));
            ravana.gameObject.SetActive(true);
            sound.PlayOneShot(thunder,.32f);
            header.text="NEXT     •     CHAPTER XIV     •     THE FINAL CONFRONTATION";
            rama.rotation=Quaternion.identity;
            lakshmana.rotation=Quaternion.identity;
            yield return Shot("The Vanaras close ranks. At the gates of Lanka, Ravana steps forward.",5,
                c+new Vector3(0,4,-4),c+new Vector3(1,1,9),c+new Vector3(0,1.6f,14),
                u=>{
                    ravana.position=c+Vector3.forward*(17-4*u);
                    for(int i=0;i<troops.Length;i++) troops[i].position=c+new Vector3((i%2==0?-1:1)*(7-3*u),0,i/2*2+2);
                });
            caption.text="RAMA     At sunrise, I will face him.";
            controls.text = Touchscreen.current != null ? "TAP     Return to chapters" : "ENTER / TAP     Return to chapters";
            quest.CompleteObjective(ReviveLakshmana);
            if (JourneyRewards.ShowEnding(header)) yield break;
            do { yield return null; } while(!skip);
            SceneManager.LoadScene("Menu");
        }

        IEnumerator Start()
        {
            ChapterHud.Install(header, caption, controls, "XIII");
            Cursor.visible=true;
            Cursor.lockState=CursorLockMode.None;
            fade.alpha=0;
            animator.SetBool("IsGrounded",true);
            header.text="THE SANJEEVANI MISSION";
            var start=hero.position;
            air=trail.emitting=true;
            yield return Shot("SUSHENA     Hanuman! Fly north. Bring Sanjeevani before the sun rises, or we lose Lakshmana.",5.5f,
                Camp+new Vector3(8,2,-6),Camp+new Vector3(6,15,1),Camp+new Vector3(0,9,-11),
                u=>{hero.position=Vector3.Lerp(start,South,u*u); hero.rotation=Quaternion.Euler(55*u,180,0);});
            yield return Flight(false);
            quest.CompleteObjective(ReachHealingPeak);
            yield return Fade(1);
            yield return Search();
            yield return Fade(1);
            hero.position=North;
            Frame(North+new Vector3(0,3,-9),North+Up(1));
            yield return Fade(0);
            yield return Flight(true);
            quest.CompleteObjective(ReturnBeforeDawn);
            yield return Fade(1);
            yield return Reunion();
        }
    }
}
