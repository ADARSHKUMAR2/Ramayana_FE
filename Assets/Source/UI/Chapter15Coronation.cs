using System.Collections;
using Source.Quests;
using Source.Audio;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using static Source.Interaction.QuestObjectiveId;

namespace Source.UI
{
    public sealed class Chapter15Coronation : MonoBehaviour
    {
        public QuestManager quest;
        public Camera lens;
        public TMP_Text header, caption, controls;
        public CanvasGroup fade;
        public AudioSource sound;
        public AudioClip bell;
        public Transform lanka, palace, rama, sita, ship, marker, crown;
        public Transform[] gates, flames;
        Animator prince;
        LankaDuelParticles glow;
        Vector2 input;
        bool use, skip;
        static readonly Vector3 Up = Vector3.up;

        void Update()
        {
            var k = Keyboard.current;
            input = k == null ? Vector2.zero : new Vector2(k.dKey.ReadValue()-k.aKey.ReadValue(),
                k.wKey.ReadValue()-k.sKey.ReadValue());
            skip = k != null && k.enterKey.wasPressedThisFrame;
            use = k != null && k.eKey.wasPressedThisFrame;
            if (Touchscreen.current != null)
                foreach (var finger in Touchscreen.current.touches)
                {
                    if (!finger.press.isPressed) continue;
                    var start = finger.startPosition.ReadValue();
                    if (start.x < Screen.width*.55f)
                        input = (finger.position.ReadValue()-start)/(Screen.height*.11f);
                    else if (finger.press.wasPressedThisFrame) use = skip = true;
                }
            input = Vector2.ClampMagnitude(input,1);
        }

        void Look(Vector3 eye, Vector3 target)
        {
            lens.transform.position = eye;
            lens.transform.LookAt(target);
        }

        IEnumerator Shot(string line, float seconds, Vector3 from, Vector3 to, Vector3 target,
            System.Action<float> action = null)
        {
            caption.text = line;
            controls.text = Touchscreen.current != null ? "TAP RIGHT     Skip shot" : "ENTER   /   TAP RIGHT     Skip shot";
            for (float t=0; t<seconds; t+=Time.deltaTime)
            {
                float u = Mathf.SmoothStep(0,1,t/seconds);
                action?.Invoke(u);
                Look(Vector3.Lerp(from,to,u),target);
                yield return null;
                if (skip) break;
            }
            action?.Invoke(1);
            Look(to,target);
        }

        IEnumerator Fade(float opacity)
        {
            while (fade.alpha != opacity)
            {
                fade.alpha = Mathf.MoveTowards(fade.alpha,opacity,Time.deltaTime*2);
                yield return null;
            }
        }

        void Bless(Vector3 point)
        {
            if (GameAudioManager.Instance != null) GameAudioManager.Instance.PlayTempleBell(0.72f);
            else sound.PlayOneShot(bell,.65f);
            glow.Impact(point,LankaDuelParticles.Gold,.65f);
        }

        IEnumerator Walk(Vector3 origin, Vector3 goal, string prompt, bool garden)
        {
            controls.text = Touchscreen.current != null
                ? "DRAG LEFT     Walk          TAP RIGHT     Interact"
                : "WASD / DRAG LEFT     Walk          E / TAP RIGHT     Interact";
            marker.position = goal + Up*.06f;
            marker.gameObject.SetActive(true);
            int previous = -1;
            do
            {
                yield return null;
                var delta = new Vector3(input.x,0,input.y);
                var p = rama.position + delta*(Time.deltaTime*4);
                float half = garden ? 1.9f : 2.4f;
                p.x = Mathf.Clamp(p.x,origin.x-half,origin.x+half);
                p.z = Mathf.Clamp(p.z,origin.z,origin.z+(garden?13:15.2f));
                if (!garden)
                {
                    foreach (var flame in flames)
                    {
                        Vector3 away = p - flame.position;
                        away.y = 0;
                        if (away.sqrMagnitude < .36f)
                            p += (away.sqrMagnitude > .0001f ? away.normalized : Vector3.back)*.6f - away;
                    }
                }
                rama.position = p;
                if (delta.sqrMagnitude>.01f)
                    rama.rotation = Quaternion.RotateTowards(rama.rotation,Quaternion.LookRotation(delta),Time.deltaTime*540);
                prince.SetFloat("MoveSpeed",input.magnitude);
                Look(p+new Vector3(0,2.6f,-4.1f),p+new Vector3(0,1,1.5f));
                float range = Vector3.Distance(p,goal);
                int metres = range<=1.65f ? 0 : Mathf.CeilToInt(range);
                if (metres!=previous)
                {
                    caption.text = prompt + (metres==0 ? "     •     E / TAP RIGHT" : "     •     "+metres+" m");
                    previous = metres;
                }
                if (use && metres==0) break;
            } while (true);
            prince.SetFloat("MoveSpeed",0);
            marker.gameObject.SetActive(false);
        }

        IEnumerator Flight()
        {
            header.text = "The road home";
            ship.gameObject.SetActive(true);
            // Retain the FBX axis conversion when banking the passenger deck.
            Quaternion level = ship.rotation;
            void Board(Transform actor,string seat)
            {
                var mount = System.Array.Find(ship.GetComponentsInChildren<Transform>(true),t=>t.name.StartsWith(seat));
                actor.SetPositionAndRotation(mount.position,Quaternion.identity);
                actor.SetParent(ship,true);
            }
            Board(rama,"PassengerSeatRavana");
            Board(sita,"PassengerSeatSita");
            Vector3 start = ship.position;
            Look(start+new Vector3(0,11,-24),start+Up*3);
            yield return Fade(0);
            controls.text = "A / D    Steer       W / S    Rise or descend       /       DRAG LEFT";
            string[] memories = {
                "SITA     Look, the sea! Hanuman crossed it alone to bring me your ring.",
                "RAMA     Down there the first stones of the bridge still stand.",
                "SITA     And beyond the forests, the Sarayu. I remember every bend."
            };
            for (int i=0;i<gates.Length;i++)
            {
                var gate = gates[i];
                gate.gameObject.SetActive(true);
                header.text = "Fly through the sun seals     "+(i+1)+" / "+gates.Length;
                caption.text = memories[i];
                while (true)
                {
                    yield return null;
                    Vector3 p = ship.position;
                    p.x = Mathf.Clamp(p.x+input.x*18*Time.deltaTime,-34,34);
                    p.y = Mathf.Clamp(p.y+input.y*18*Time.deltaTime,27,66);
                    Vector3 d = gate.position-p;
                    bool aligned = d.x*d.x+d.y*d.y<=36;
                    p.z = Mathf.MoveTowards(p.z,gate.position.z,14*Time.deltaTime);
                    if (!aligned && d.z>9) p.z = Mathf.Min(p.z,gate.position.z-9);
                    else if (!aligned) p.z=ship.position.z;
                    ship.position=p;
                    ship.rotation=Quaternion.Slerp(ship.rotation,Quaternion.Euler(0,0,-input.x*8)*level,
                        1-Mathf.Exp(-6*Time.deltaTime));
                    Look(p+new Vector3(0,11,-24),p+Up*5+Vector3.forward*10);
                    if (aligned && p.z>=gate.position.z)
                    {
                        if (d.x*d.x+d.y*d.y<=9) Source.Quests.ChapterMastery.Observe(15, Source.Quests.ChapterMastery.First);
                        break;
                    }
                    if (!aligned && d.z<=9.01f) Source.Quests.ChapterMastery.Observe(15, Source.Quests.ChapterMastery.Second);
                    if (!aligned && d.z<=10)
                        caption.text = Mathf.Abs(d.x)>Mathf.Abs(d.y)
                            ? (d.x>0?"Steer right":"Steer left") : (d.y>0?"Rise toward the seal":"Descend toward the seal");
                }
                gate.gameObject.SetActive(false);
                Bless(ship.position+Up*4);
            }
            yield return Fade(1);
            rama.SetParent(null,true);
            sita.SetParent(null,true);
            ship.gameObject.SetActive(false);
        }

        IEnumerator Start()
        {
            ChapterHud.Install(header,caption,controls,"XV");
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            glow = new LankaDuelParticles(transform,lens);
            prince = rama.GetComponentInChildren<Animator>();
            prince.SetBool("IsGrounded",true);
            fade.alpha=0;
            header.text="Ashoka Vatika";
            var garden = sita.position;
            yield return Shot("HANUMAN     Mother, the gates are open. Shri Ram has come.",4.5f,
                garden+new Vector3(4,6,-10),garden+new Vector3(2,2,-4),garden+Up);
            yield return Walk(rama.position,garden-Vector3.forward*1.4f,"Rejoin Sita beneath the Ashoka trees",true);
            rama.LookAt(sita);
            sita.LookAt(rama);
            var middle = (rama.position+sita.position)*.5f+Up*1.35f;
            yield return Shot("SITA     I kept your ring in my hand. Whenever I closed my fingers, I was home.",6,
                middle+new Vector3(4,1,-1),middle+new Vector3(2,0,-1),middle);
            yield return Shot("RAMA     Then let us go home together, Sita. Bharata has waited long enough.",5,
                middle+new Vector3(-2,0,1),middle+new Vector3(-4,1,1),middle);
            quest.CompleteObjective(ReuniteInAshoka);
            yield return Fade(1);
            yield return Flight();
            quest.CompleteObjective(GuidePushpakHome);
            lanka.gameObject.SetActive(false);
            palace.gameObject.SetActive(true);
            RenderSettings.fog=false;
            Vector3 entry = new Vector3(0,1.2f,4);
            rama.SetPositionAndRotation(entry,Quaternion.identity);
            sita.SetPositionAndRotation(new Vector3(1,1.95f,22),Quaternion.Euler(0,180,0));
            header.text="Ayodhya";
            caption.text="Fourteen years after the exile, the gates of Ayodhya open once more.";
            controls.text="";
            Look(entry+new Vector3(0,4,-5),sita.position+Up);
            yield return Fade(0);
            yield return Shot(caption.text,4,lens.transform.position,entry+new Vector3(0,2.6f,-4.1f),sita.position+Up);
            string[] vows = { "For those who waited", "For those who stood beside us", "For those who did not return" };
            for (int i=0;i<flames.Length;i++)
            {
                header.text="Light the lamps     "+(i+1)+" / "+flames.Length;
                var flame=flames[i];
                yield return Walk(entry,flame.position-Up*.86f,vows[i],false);
                flame.gameObject.SetActive(true);
                Bless(flame.position);
            }
            quest.CompleteObjective(LightAyodhyaLamps);
            header.text="The coronation";
            yield return Walk(entry,new Vector3(0,1.2f,19),"Approach Guru Vashishtha",false);
            Vector3 feet=rama.position;
            prince.SetFloat("MoveSpeed",.55f);
            rama.rotation=Quaternion.identity;
            var dais=new Vector3(-.35f,1.95f,22);
            yield return Shot("VASHISHTHA     Rama, the people have kept this seat for you. What will you keep for them?",6,
                new Vector3(4,4,18),new Vector3(2,3,19),dais+Up,
                u=>rama.position=Vector3.Lerp(feet,dais,u));
            prince.SetFloat("MoveSpeed",0);
            rama.rotation=Quaternion.Euler(0,180,0);
            crown.gameObject.SetActive(true);
            yield return Shot("RAMA     My door will be open to the last voice in the hall as surely as to the first.",6,
                new Vector3(-2,3,19),new Vector3(0,3.6f,19),dais+Up*1.5f,
                u=>crown.localPosition=Up*(.16f+.7f*(1-Mathf.Min(1,u*2))));
            Bless(crown.position);
            yield return Shot("SITA     Let every lamp lit tonight be a promise that no home will be forgotten.",6,
                lens.transform.position,new Vector3(0,4.5f,13),new Vector3(0,3,22));
            quest.CompleteObjective(AcceptTheCrown);
            var campaign = GetComponent<CampaignProgressionManager>();
            yield return Chapter15FinaleCinematic.Play(
                this, lens, header, caption, controls, fade, sound, bell, rama, sita, crown, dais);
            JourneyRewards.ShowEnding(header);
            if (campaign.IsWaitingForChapterContinue && !campaign.NextChapter)
                campaign.ContinueAfterChapterComplete();
        }

        void OnDestroy() => glow?.Dispose();
    }
}
