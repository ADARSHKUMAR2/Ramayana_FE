using Source.Audio;
using System.Collections;
using Source.Combat;
using UnityEngine;
using UnityEngine.InputSystem;
using static Source.Interaction.QuestObjectiveId;

namespace Source.UI
{
    public sealed partial class Chapter10Ashoka
    {
        [Header("Lanka Dahan")]
        public Transform ravana, vibhishana, bindings, rama, home, groveShield, homeShield;
        public GameObject district;
        Vector2 dahanMove;
        bool dahanUse,dahanTap;
        static readonly Vector3 Carpet=new Vector3(175,3.59f,42);

        IEnumerator Cut(string line, float length, Vector3 start, Vector3 end, Vector3 look,
            System.Action<float> motion=null)
        {
            caption.text=line;
            controls.text = Touchscreen.current != null ? "TAP TO SKIP SHOT" : "ENTER   /   TAP TO SKIP SHOT";
            for(float t=0;t<length;t+=Time.deltaTime)
            {
                float u=Mathf.SmoothStep(0,1,t/length);
                motion?.Invoke(u);
                Shot(Vector3.Lerp(start,end,u),look,45);
                yield return null;
                if(t>.25f && (dahanUse || dahanTap)) break;
            }
            motion?.Invoke(1);
            Shot(end,look,45);
        }

        void Escort(float approach)
        {
            for(int i=0;i<4;i++)
            {
                var g=guards[i];
                var side=Quaternion.Euler(0,65+i*76,0)*Vector3.forward;
                g.position=Body.position+side*Mathf.Lerp(6,1.9f,approach);
                g.LookAt(Body);
                g.GetComponent<Animator>().SetFloat("MoveSpeed",approach<1?.58f:0);
            }
        }

        IEnumerator LankaDahan()
        {
            PrepareFire();
            hero.enabled=false; // Scripted movement owns the animator until the end of the chapter.
            var garden=Body.position;
            header.text="LANKA DAHAN";
            alarmGuard.gameObject.SetActive(false);

            // Battle 1: Ashoka Vatika Stand against Ravana's Kinkaras & Akshakumara's Champion!
            var battle = GetComponent<Chapter10GardenBattle>();
            if (battle != null)
            {
                yield return battle.RunBattle(
                    "ASHOKA VATIKA  •  STAND YOUR GROUND",
                    Body, animator, lens,
                    new Vector3(-83.5f, 15.25f, -88.25f), 2.1f, 6.8f,
                    new Vector3(-1.4f, 5.2f, -6.8f),
                    false,
                    header, caption, controls, sound, bell, alarm,
                    new[]
                    {
                        ("WAVE 1 / 2  •  KINKARA PATROL", new[] { LankaEnemyType.Sentinel, LankaEnemyType.Sentinel }),
                        ("WAVE 2 / 2  •  AKSHAKUMARA'S CHAMPION", new[] { LankaEnemyType.Asura, LankaEnemyType.Mayavi }),
                    });
                garden = Body.position;
            }

            for(int i=0;i<4;i++)
            {
                guards[i].GetComponentInChildren<LineRenderer>(true).gameObject.SetActive(false);
                guards[i].gameObject.SetActive(true);
            }
            yield return Cut("HANUMAN     Take me to your king. I carry a message for him too.",3.5f,
                garden+new Vector3(5,6,-6),garden+new Vector3(3,2,-4),garden+Up,Escort);
            bindings.gameObject.SetActive(true);
            shade.alpha=1;
            Body.SetPositionAndRotation(Carpet,Quaternion.identity);
            for(int i=0;i<4;i++)
            {
                var g=guards[i];
                g.position=Carpet+new Vector3(i%2==0?-2:2,0,i<2?-1:1);
                g.LookAt(Body);
            }
            header.text="THE COURT OF LANKA";
            var king=ravana.position+Up*1.63f;
            var brother=vibhishana.position+Up*1.42f;
            yield return Cut("HANUMAN     Return Sita to Shri Rama. Lanka can still be spared this war.",4,
                Carpet+new Vector3(5,4,-6),Carpet+new Vector3(1,1.8f,-2),king-Up*.6f);
            yield return Cut("RAVANA     You enter my city in secret and speak of mercy to me?",3.6f,
                king+new Vector3(2,-.6f,-5),king+new Vector3(.5f,-.24f,-2.35f),king);
            yield return Cut("VIBHISHANA     Brother, he is a messenger. To take his life would dishonour this court.",4.7f,
                brother+new Vector3(3,.4f,2),brother+new Vector3(1.7f,.14f,1.6f),brother);
            yield return Cut("RAVANA     Then spare his life. Set his tail alight.",3.5f,
                king+new Vector3(-1,.2f,-2.7f),king+new Vector3(1.6f,-.5f,-4),king);

            var prayer=sita.GetComponentInChildren<Animator>();
            if(prayer) prayer.SetInteger("PoseState",1);
            var focus=sita.position+Up*1.37f;
            header.text="ASHOKA VATIKA";
            yield return Cut("SITA     O Agni, if my devotion has any worth, let your flame be cool to Hanuman.",5,
                focus+new Vector3(-2,.55f,-4),focus+new Vector3(.3f,0,-2.3f),focus);
            header.text="THE BLESSING OF AGNI";
            IgniteTail();
            var tip=tailTip.position;
            yield return Cut("The flame dances like a lamp. Hanuman feels only the cool of the evening breeze.",3.7f,
                tip+new Vector3(1,.3f,-1.6f),tip+new Vector3(2,1,-2.6f),tip+Up*.25f);
            yield return Cut("HANUMAN     By Mother Sita's grace, this fire will light my way.",3.6f,
                Carpet+new Vector3(-1,2,3),Carpet+new Vector3(1,1.5f,2.3f),Carpet+Up*1.45f);
            controls.text="HOLD   E   /   HOLD RIGHT SIDE";
            float strength=0;
            while(strength<1)
            {
                bool held=Keyboard.current?.eKey.isPressed==true ||
                    (Pointer.current?.press.isPressed==true && Pointer.current.position.ReadValue().x>Screen.width*.5f);
                strength=Mathf.MoveTowards(strength,held?1:0,Time.deltaTime*1.4f);
                caption.SetText("Break the bonds     {0}%",strength*100);
                yield return null;
            }
            bindings.gameObject.SetActive(false);
            hero.TriggerAttack();
            sound.PlayOneShot(alarm,.45f);
            DivineCombatVfxRuntime.Instance.SpawnMandalaPulse(Carpet+Up*.14f,Color.yellow,3.8f);
            foreach(var g in guards) g.gameObject.SetActive(false);

            // Battle 2: Blazing-tail Breakout inside Ravana's golden Throne Hall!
            if (battle != null)
            {
                yield return battle.RunBattle(
                    "COURT OF LANKA  •  BREAK FREE!",
                    Body, animator, lens,
                    new Vector3(175f, 3.59f, 36.5f), 9.0f, 6.2f,
                    new Vector3(0f, 6.8f, -10.5f),
                    true,
                    header, caption, controls, sound, bell, alarm,
                    new[]
                    {
                        ("THRONE HALL  •  BLAZING TAIL BREAKOUT", new[] { LankaEnemyType.Sentinel, LankaEnemyType.Mayavi, LankaEnemyType.Sentinel }),
                    });
            }

            quest.CompleteObjective(EscapeRavanasCourt);
            yield return Cut("HANUMAN     The watchtowers and war stores. Leave the homes untouched.",2.8f,
                Carpet+new Vector3(-4,3,-3),Carpet+new Vector3(-6,5,-5),Carpet+Up);
            district.SetActive(true);
            shade.alpha=1;
            Body.position=roofs[4].position;
            yield return Cut("Five military roofs. Open both blue sluices to keep the sparks from spreading.",4,
                Body.position+new Vector3(-35,25,-38),Body.position+new Vector3(0,24,-27),Body.position);
            GameAudioManager.Instance?.SetMood(MusicMood.Battle);
            yield return RooftopRun();
            GameAudioManager.Instance?.SetMood(MusicMood.Exploration);
            quest.CompleteObjective(SecureLankaRoofs);
            yield return AfterFire(garden);
        }

        IEnumerator AfterFire(Vector3 garden)
        {
            header.text="LANKA DAHAN";
            var center=roofs[4].position;
            yield return Cut("The signal towers fall silent. Beyond them, the lamps of Lanka still shine.",5,
                center+new Vector3(-37,14,-26),center+new Vector3(-71,50,-60),center+Vector3.right*17);
            yield return Cut("Water runs along the northern wall. Vibhishana's home stands untouched.",3.7f,
                home.position+new Vector3(-15,8,-14),home.position+new Vector3(-5,5,-11),home.position);
            yield return Cut("Behind the southern channel, the Ashoka trees are still green.",3.6f,
                garden+new Vector3(-13,8,-14),garden+new Vector3(-5,4,-7),garden+Up);
            Vector3 takeoff=Body.position, shore=new Vector3(-151,-6.95f,-14);
            Face(Body,shore);
            animator.SetTrigger("Jump");
            animator.SetBool("IsGrounded",false);
            caption.text="Hanuman turns west to the sea.";
            for(float t=0;t<2.35f;t+=Time.deltaTime)
            {
                float u=t/2.35f;
                Body.position=Vector3.Lerp(takeoff,shore,u)+Up*(u*(1-u)*27);
                Shot(Body.position+new Vector3(-4,2,-7),Body.position+Up,51);
                yield return null;
            }
            Body.position=shore-Up*.8f;
            animator.SetBool("IsGrounded",true);
            sound.PlayOneShot(bell);
            Quench();
            DivineCombatVfxRuntime.Instance.SpawnMandalaPulse(shore+Up*.1f,Color.cyan,3.8f);
            yield return Cut("The last flame goes out in the sea.",2.7f,shore+new Vector3(-5,2,-4),
                shore+new Vector3(-3,1,-2),shore+Up*.4f);
            shade.alpha=1;
            Body.SetPositionAndRotation(garden,Quaternion.LookRotation(-sita.forward));
            hero.SetNamastePose(true);
            yield return Cut("HANUMAN     Mother, are you safe?",2.6f,garden+new Vector3(3,2,-2),
                garden+new Vector3(3,1.5f,1),garden+Up*1.3f+Vector3.forward);
            yield return Cut("SITA     I am safe, Hanuman. Go now. Tell Rama I wait for him.",4.4f,
                sita.position+new Vector3(1,1.6f,-2),sita.position+new Vector3(.4f,1.5f,-1.6f),sita.position+Up*1.4f);
            hero.SetNamastePose(false);
            animator.SetTrigger("Jump");
            animator.SetBool("IsGrounded",false);
            var beach=rama.position;
            var landing=beach+Vector3.forward*3;
            Body.forward=Vector3.back;
            yield return Cut("Across the sea, Rama hears the call of his messenger.",4.4f,
                beach+new Vector3(-5,3,-4),beach+new Vector3(3,1.8f,-2),landing+Up*2,
                u=>Body.position=landing+new Vector3(0,16,40)*(1-u));
            animator.SetBool("IsGrounded",true);
            hero.SetNamastePose(true);
            yield return Cut("HANUMAN     My lord, I have seen Mother Sita. She sends you this message.",4,
                landing+new Vector3(-5,2,0),landing+new Vector3(-3,1.4f,-1.5f),landing+Up*1.3f-Vector3.forward);
            quest.CompleteObjective(LeaveLankaWithMessage);
            if (JourneyRewards.ShowEnding(header)) { enabled=false; yield break; }
            Begin(Stage.Complete);
            header.text="LANKA DAHAN    /    COMPLETE";
            caption.text="Sita is safe. Hanuman has brought her Chudamani across the sea. Ahead lies Ram Setu.";
            controls.text = Touchscreen.current != null
                ? "TAP LEFT   •   REPLAY                         TAP RIGHT   •   MENU"
                : "SPACE   /   TAP LEFT TO REPLAY                         F   /   TAP RIGHT FOR MENU";
        }

        static void Face(Transform actor,Vector3 point)
        {
            var direction=Vector3.ProjectOnPlane(point-actor.position,Up);
            if(direction.sqrMagnitude>.001f)actor.forward=direction;
        }
    }
}
