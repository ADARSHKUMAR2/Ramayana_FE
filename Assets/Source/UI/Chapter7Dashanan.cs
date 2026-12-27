using Astra = Source.UI.LankaAstraDisplay.Astra;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Source.Audio;
using Source.Combat;
using Source.Enemies;
using Source.Quests;
using TMPro;

namespace Source.UI
{
    public class Chapter7Dashanan : MonoBehaviour
    {
        public QuestManager quest;
        public Camera lens;
        public Transform lanka, ship, sita, gardenSita, brother, shiva, rama, sword, peak, arena, marker;
        public RavanaAnimationDriver hero;
        public Animator[] echoes;
        public TMP_Text header, caption, controls;
        public CanvasGroup shade;
        public AudioSource sound;
        public AudioClip bell, thunder;
        public float[] seconds = {60,120,120,60};
        Transform King => hero.transform;
        static readonly Vector3 Up = Vector3.up;
        static readonly Color Gold = new Color(1,.68f,.16f);
        static readonly Vector3 Court = new Vector3(175,3.6f,47);
        bool skip, film, finished;
        int beat;
        float cooldown;
        Vector2 stickOrigin;
        bool dragging;
        Keyboard Keys => Keyboard.current;
        bool Tap => Pointer.current != null && Pointer.current.press.wasPressedThisFrame;
        Vector2 Point => Pointer.current.position.ReadValue() / new Vector2(Screen.width, Screen.height);
        bool Primary => (Keys != null && Keys.spaceKey.wasPressedThisFrame) ||
            (Tap && Point.x >= .5f && Point.x < .78f);
        bool Secondary => (Keys != null && Keys.fKey.wasPressedThisFrame) || (Tap && Point.x >= .78f);
        void Update()
        {
            if (film && ((Keys != null && Keys.enterKey.wasPressedThisFrame) || AdventureTouchControls.Tapped || (Tap && Point.y < .18f)))
                skip = true;
            if (finished)
            {
                if (Primary) SceneManager.LoadScene(gameObject.scene.name);
                else if (Secondary) SceneManager.LoadScene("Menu");
            }
        }

        void Frame(Vector3 eye, Vector3 subject)
        {
            lens.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(subject-eye));
        }

        IEnumerator Fade(float target)
        {
            float start = shade.alpha;
            for(float t=0;t<1;t+=Time.deltaTime*2)
            {
                shade.alpha = Mathf.SmoothStep(start,target,t);
                yield return null;
            }
            shade.alpha = target;
        }

        void Begin(string title, bool cinematic)
        {
            header.text = title;
            film = cinematic;
            skip = false;
            controls.text = film ? (Touchscreen.current != null ? "TAP HERE TO SKIP" : "ENTER   /   TAP HERE TO SKIP") : "";
            caption.text = "";
        }

        IEnumerator Done()
        {
            film = false;
            yield return Fade(1);
            quest.CompleteObjective(quest.Objectives[beat++].Id);
        }

        IEnumerator Shot(Transform actor, Vector3 from, Vector3 to, float duration, string line, float height=1.48f)
        {
            if(skip) yield break;
            caption.text = line;
            for(float t=0;t<1 && !skip;t+=Time.deltaTime/duration)
            {
                Vector3 focus = actor.position + Up*height;
                Frame(focus+Vector3.Lerp(from,to,Mathf.SmoothStep(0,1,t)),focus);
                if(shade.alpha>0) yield return Fade(0);
                yield return null;
            }
        }

        IEnumerator Start()
        {
            ChapterHud.Install(header, caption, controls, "VII");
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            shade.alpha=1;
            yield return null;
            Begin("I    /    ARRIVAL IN LANKA",true);
            arena.gameObject.SetActive(false);
            gardenSita.gameObject.SetActive(false);
            brother.gameObject.SetActive(false);
            sword.gameObject.SetActive(true);
            Transform Seat(string id) => System.Array.Find(ship.GetComponentsInChildren<Transform>(true),x=>x.name.StartsWith(id));
            var throne=Seat("PassengerSeatRavana");
            var passenger=Seat("PassengerSeatSita");
            string[] arrival={
                "Beyond the southern sea, the Pushpak Vimaan carries Sita away from Panchavati.",
                "RAVANA    •    Look beyond the cliffs. Even the setting sun lingers on my city.",
                "Lanka rises from the ocean, its golden towers above the clouds.",
                "SITA    •    All that gold, and still you stole me away in Rama’s absence.",
                "RAVANA    •    The lords of heaven once trembled at my name.",
                "SITA    •    Then remember how you earned it."
            };
            for(float t=0;t<1 && !skip;t+=Time.deltaTime/seconds[0])
            {
                ship.position=Vector3.Lerp(new Vector3(-38,39,-170),new Vector3(0,55,-24),t);
                King.position=throne.position;
                sita.position=passenger.position;
                caption.text=arrival[(int)(t*6)];
                Vector3 p=ship.position+Up*2;
                if(t<.3f) Frame(p+Vector3.Lerp(new Vector3(5,2,9),new Vector3(14,6,14),t/.3f),p);
                else if(t<.68f) Frame(p+Vector3.Lerp(new Vector3(-9,4,-14),new Vector3(-38,33,-54),(t-.3f)/.38f),Vector3.Lerp(p,new Vector3(0,29,28),(t-.3f)/.38f));
                else Frame(p+Vector3.Lerp(new Vector3(10,3,11),new Vector3(2,1,6),(t-.68f)/.32f),p);
                if(shade.alpha>0) yield return Fade(0);
                yield return null;
            }
            yield return Done();
            ship.gameObject.SetActive(false);
            sita.gameObject.SetActive(false);
            lanka.gameObject.SetActive(false);
            arena.gameObject.SetActive(true);
            sword.gameObject.SetActive(false);
            shiva.gameObject.SetActive(false);
            marker.gameObject.SetActive(false);
            King.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
            Begin("II    /    THE ORIGINS OF DASHANAN",true);
            string[] origins={
                "Long before this journey, a child sat listening to the sage Vishrava, his father.",
                "He could recite a verse after a single hearing. What occupied him for days was its meaning.",
                "RAVANA    •    Father, where does the last note go when the string falls silent?",
                "In music and sacred learning he sought an answer. In time, kingdoms too became objects of his desire.",
                "He undertook years of penance. Seasons passed over him as he held to his vow.",
                "RAVANA    •    Let each of my voices offer praise to Mahadeva.",
                "Ten faces turned toward the heavens. The world would know him as Dashanan.",
                "Power followed austerity. With each victory, the king found it harder to hear a word of counsel.",
                "On a journey north, his flying palace came to a halt before Mount Kailash, the abode of Shiva.",
                "RAVANA    •    If the mountain bars my passage, I shall move the mountain."
            };
            for(int i=0;i<origins.Length && !skip;i++)
            {
                if(i==5) { hero.SetTenHeadsMode(true); Pulse(King.position,Gold); }
                if(i==8) hero.SetTenHeadsMode(false);
                float d=i%2==0 ? 1 : -1;
                if(i==8)
                    yield return Shot(peak,new Vector3(-23,16,-57),new Vector3(8,4,-45),seconds[1]/10,origins[i],24);
                else if(i==3 || i==4)
                    yield return Shot(King,new Vector3(9*d,8,1),new Vector3(4*d,1,6),seconds[1]/10,origins[i]);
                else
                    yield return Shot(King,new Vector3(5*d,2,7),new Vector3(-d,.35f,4),seconds[1]/10,origins[i]);
            }
            hero.SetTenHeadsMode(false);
            yield return Done();
            Begin("III    /    THE POWER OF RAVANA",false);
            yield return Kailash();
            yield return Done();
            Begin("IV    /    THE DIVINE SWORD",false);
            GameAudioManager.Instance?.SetMood(MusicMood.Battle);
            yield return Training();
            GameAudioManager.Instance?.SetMood(MusicMood.Exploration);
            yield return Done();

            arena.gameObject.SetActive(false);
            lanka.gameObject.SetActive(true);
            brother.gameObject.SetActive(true);
            King.SetPositionAndRotation(Court,Quaternion.Euler(0,180,0));
            Begin("V    /    THE WARNING",true);
            string[] counsel={
                "VIBHISHANA    •    Brother, the city celebrates your return. Why is the woman in the garden weeping?",
                "RAVANA    •    She mourns her life in exile. Give her time to see what Lanka offers.",
                "VIBHISHANA    •    She has asked for one thing. Let her return to Rama.",
                "RAVANA    •    And have every court hear that I yielded to a prince who lives among the trees?",
                "VIBHISHANA    •    I remember the day you bowed before Shiva. Did it make you less a king?",
                "RAVANA    •    Choose your next words carefully.",
                "VIBHISHANA    •    I have. I walked the length of the city choosing them.",
                "RAVANA    •    And what did you see on that walk?",
                "VIBHISHANA    •    Children asleep beside the gates. Sailors bringing grain to shore. Lives entrusted to you.",
                "RAVANA    •    Our walls will hold. No army can cross that sea.",
                "VIBHISHANA    •    Send Sita home in the same craft that brought her here. I will go with her.",
                "RAVANA    •    Enough. Sita stays in Lanka. Leave me."
            };
            for(int i=0;i<counsel.Length && !skip;i++)
            {
                int side=i%2==0 ? 1 : -1;
                yield return Shot(side==1?brother:King,new Vector3(2,.6f,side*4),new Vector3(1,.15f,side*2.6f),seconds[2]/12,counsel[i]);
            }
            yield return Done();
            Begin("VI    /    HOPE IN ASHOK VATIKA",true);
            gardenSita.gameObject.SetActive(true);
            var forward=gardenSita.forward;
            yield return Shot(gardenSita,forward*6+Up*2,forward*3,seconds[3]*.25f,"In Ashok Vatika, Sita watches the last light settle on the water.");
            yield return Shot(gardenSita,forward*3,forward*2,seconds[3]*.25f,"SITA    •    Rama, wherever you are tonight, this same sky stretches over us.");
            rama.gameObject.SetActive(true);
            for(float t=0;t<1 && !skip;t+=Time.deltaTime*2/seconds[3])
            {
                bool rise=t<.5f;
                float u=Mathf.SmoothStep(0,1,rise?t*2:2-2*t);
                var actor=rise?gardenSita:rama;
                Vector3 dir=rise?forward:Vector3.back;
                Vector3 eye=actor.position+Up*(1.48f+u*9)+dir*(rise?2:5);
                Frame(eye,eye-dir*(1-u)+Up*u);
                shade.alpha=Mathf.InverseLerp(.88f,1,u);
                caption.text=rise?"SITA    •    I will wait for you.":"Across the sea, Shri Ram continues toward Kishkindha.";
                yield return null;
            }
            yield return Done();
            Begin("COMPLETE",false);
            caption.text="Ravana – The Rise of Dashanan\nShri Ram’s search continues toward Kishkindha.";
            controls.text = Touchscreen.current != null
                ? "TAP LEFT   •   REPLAY                         TAP RIGHT   •   MENU"
                : "SPACE   •   REPLAY                         F   •   MENU";
            shade.alpha=0;
            finished=!JourneyRewards.ShowEnding(header);
        }

        void Move(Vector3 destination)
        {
            Vector2 axis=Vector2.zero;
            if(Keys!=null) axis=new Vector2((Keys.dKey.isPressed?1:0)-(Keys.aKey.isPressed?1:0),
                (Keys.wKey.isPressed?1:0)-(Keys.sKey.isPressed?1:0));
            if(Tap && Point.x<.5f) { dragging=true; stickOrigin=Point; }
            if(Pointer.current==null || !Pointer.current.press.isPressed) dragging=false;
            if(dragging) axis=(Point-stickOrigin)*12;
            var delta=Vector3.ClampMagnitude(new Vector3(axis.x,0,axis.y),1);
            King.position=Vector3.ClampMagnitude(King.position+delta*(5*Time.deltaTime),14);
            hero.SetMoveSpeed(delta.magnitude);
            if(delta.sqrMagnitude>.01f) King.forward=delta.normalized;
            // Keep both ends of each approach in view, including the far side of the circle.
            Vector3 midpoint=(King.position+destination)*.5f;
            float span=Vector3.Distance(King.position,destination);
            float zoom=Mathf.Max(1, (span*.5f+2f)/(6f*Mathf.Min(1,lens.aspect)));
            Frame(midpoint+new Vector3(0,13,-9)*zoom,midpoint+Up);
        }

        void Pulse(Vector3 p,Color color)
        {
            DivineCombatVfxRuntime.Instance.SpawnMandalaPulse(p+Up*.08f,color,3,.7f);
            if (GameAudioManager.Instance != null) GameAudioManager.Instance.PlayTempleBell(0.62f);
            else sound.PlayOneShot(bell,.55f);
        }

        IEnumerator Kailash()
        {
            marker.gameObject.SetActive(true);
            controls.text = Touchscreen.current != null
                ? "DRAG LEFT SIDE   •   MOVE     •     TAP RIGHT   •   CALL"
                : "WASD / DRAG LEFT SIDE     •     SPACE / TAP RIGHT TO CALL";
            var basePos=peak.position;
            yield return Fade(0);
            const int sealCount=2;
            const float totalLift=4.8f;
            for(int i=0;i<sealCount;i++)
            {
                float angle=i*2.4f;
                marker.position=new Vector3(Mathf.Cos(angle)*10,.08f,Mathf.Sin(angle)*10);
                caption.text=$"Reach the golden seal and call upon your strength    {i+1} / {sealCount}";
                while(true)
                {
                    Move(marker.position);
                    if(Vector3.Distance(King.position,marker.position)<2 && (Primary||Secondary)) break;
                    yield return null;
                }
                hero.SetMoveSpeed(0);
                King.LookAt(new Vector3(0,0,24));
                hero.GetComponent<Animator>().SetTrigger("AttackMagic");
                Pulse(marker.position,Gold);
                var origin=peak.position;
                for(float t=0;t<1;t+=Time.deltaTime/3)
                {
                    peak.position=origin+Up*Mathf.SmoothStep(0,totalLift/sealCount,t);
                    Frame(King.position+new Vector3(3,2,-6),Vector3.Lerp(King.position+Up,peak.position+Up*10,t*.55f));
                    yield return null;
                }
                peak.position=basePos+Up*(totalLift*(i+1)/sealCount);
            }
            marker.gameObject.SetActive(false);
            if (GameAudioManager.Instance != null) GameAudioManager.Instance.PlayThunderSlam(0.90f);
            else sound.PlayOneShot(thunder);
            peak.position=basePos;
            King.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
            hero.SetTenHeadsMode(true);
            controls.text="";
            yield return Shot(King,new Vector3(4,2,6),new Vector3(1,1,5),9,"Shiva rests a toe upon Kailash. The mountain settles, trapping Ravana beneath its weight.");
            yield return Shot(King,new Vector3(-4,1,5),new Vector3(-2,0,4),8,"RAVANA    •    My strength has failed me. Let my voices serve you instead.");
            string[] hymn={"Lord of the silent peaks","Keeper of the crescent moon","You who bear the rushing Ganga","You whose dance sets time in motion","Hear these voices as one","Mahadeva, I bow to you"};
            // The hymn is a short cinematic. Missing an input can never block the encounter.
            film=true;
            controls.text = Touchscreen.current != null
                ? "TAP HERE TO SKIP HYMN"
                : "ENTER   /   TAP HERE TO SKIP HYMN";
            Frame(new Vector3(0,4,7),Up);
            for(int i=0;i<hymn.Length && !skip;i++)
            {
                caption.text=hymn[i];
                Pulse(King.position,Gold);
                for(float t=0;t<2f && !skip;t+=Time.deltaTime) yield return null;
            }
            film=false;
            skip=false;
            hero.SetTenHeadsMode(false);
            shiva.gameObject.SetActive(true);
            Pulse(shiva.position,Color.cyan);
            controls.text="";
            yield return Shot(shiva,new Vector3(4,2,-6),new Vector3(1,0,-3),10,"SHIVA    •    Your hymn has reached me, Ravana. Rise and go freely.");
        }

        IEnumerator Training()
        {
            sword.gameObject.SetActive(true);
            Pulse(King.position,Gold);
            yield return Shot(King,new Vector3(3,1,4),new Vector3(1,0,3),9,"SHIVA    •    Receive Chandrahasa. Honour this gift, and remember the limits of your strength.");
            shiva.gameObject.SetActive(false);
            yield return Shot(King,new Vector3(-3,1,5),new Vector3(-4,2,6),5,"A vision of training    •    Face the echoes of your own ambition.");
            const int enemyCount=4;
            int defeated=0, resolve=5;
            float ready=0;
            King.position=Vector3.zero;
            while(defeated<enemyCount)
            {
                var foe=echoes[defeated%echoes.Length];
                var target=foe.transform;
                target.position=Quaternion.Euler(0,defeated*137,0)*Vector3.forward*11;
                foe.gameObject.SetActive(true);
                foe.Rebind();
                int health=3;
                float windup=0;
                while(health>0 && resolve>0)
                {
                    Move(target.position);
                    var dir=King.position-target.position;
                    float distance=dir.magnitude;
                    if(distance>.01f) target.forward=dir.normalized;
                    bool approach=distance>2.2f && windup==0;
                    foe.SetFloat("MoveSpeed",approach?.55f:0);
                    if(approach) target.position=Vector3.MoveTowards(target.position,King.position,Time.deltaTime*2.8f);
                    else
                    {
                        if(windup==0) foe.SetTrigger("Attack");
                        windup+=Time.deltaTime;
                        marker.gameObject.SetActive(true);
                        marker.position=target.position+Up*.08f;
                        marker.localScale=Vector3.one*1.7f;
                        var ring=marker.GetComponent<LineRenderer>();
                        ring.startColor=ring.endColor=Color.red;
                        if(windup>1.35f)
                        {
                            if(distance<2.7f) { Source.Quests.ChapterMastery.Observe(7, Source.Quests.ChapterMastery.Second); resolve--; BattleSpectacle.Spark(lens,King.position+Up,LankaDuelParticles.Fire); sound.PlayOneShot(thunder,.3f); }
                            windup=0;
                            marker.gameObject.SetActive(false);
                        }
                    }
                    bool magic=Secondary && defeated>0 && Time.time>=ready;
                    if(Time.time>=cooldown && (Primary||magic))
                    {
                        if(distance>.01f) King.forward=-dir.normalized;
                        cooldown=Time.time+.72f*Source.Combat.PunyaSkills.Recharge;
                        if(magic)
                        {
                            ready=Time.time+5;
                            hero.GetComponent<Animator>().SetTrigger("AttackMagic");
                            GameAudioManager.Instance?.PlayEffect(CombatSfx.AstraLaunch, .58f);
                            DivineCombatVfxRuntime.Instance.SpawnLightningBeamStrike(King.position+Up,target.position+Up,Color.cyan,Gold);
                            Source.Quests.ChapterMastery.Observe(7, Source.Quests.ChapterMastery.First);
                            health-=2;
                            BattleSpectacle.Strike(lens,target.position,Astra.Vayavya,health<=0);
                        }
                        else
                        {
                            GameAudioManager.Instance?.PlaySwordSlash(.6f);
                            hero.PlaySwordAttack();
                            if(distance<3.6f)
                            {
                                health--;
                                BattleSpectacle.Strike(lens,target.position,health==0 ? Astra.Agneya : Astra.None,health==0);
                            }
                        }
                    }
                    if(Time.frameCount%6==0 && health>0)
                    {
                        caption.text=$"Enemies defeated   {defeated}/{enemyCount}    •    Target {health}    •    Resolve {resolve}/5\nLeave the red circle before the echo strikes.";
                        controls.text = Touchscreen.current != null
                            ? "DRAG LEFT   |   CENTRE   SLASH" + (defeated==0?"":Time.time>=ready?"   |   RIGHT   STORM":$"   |   STORM {ready-Time.time:0.0}")
                            : "WASD / DRAG LEFT     |     SPACE / CENTRE   SLASH"+(defeated==0?"":Time.time>=ready?"     |     F / RIGHT   STORM":$"     |     STORM {ready-Time.time:0.0}");
                    }
                    yield return null;
                }
                marker.gameObject.SetActive(false);
                hero.SetMoveSpeed(0);
                if(health<=0)
                {
                    defeated++;
                    foe.SetTrigger("Die");
                    Pulse(target.position,Gold);
                    controls.text="";
                    caption.text=$"Enemies defeated   {defeated}/{enemyCount}"+(defeated==1?"    •    Storm unlocked":"");
                    yield return new WaitForSeconds(1.25f);
                }
                foe.gameObject.SetActive(false);
                if(resolve<=0 && defeated<enemyCount)
                {
                    caption.text="Resolve restored. Continue from your last victory.";
                    yield return new WaitForSeconds(1.5f);
                    King.position=Vector3.zero;
                    resolve=5;
                    ready=0;
                }
            }
        }
    }
}
