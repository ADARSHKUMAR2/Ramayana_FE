using System.Collections;
using Source.Audio;
using Source.Combat;
using Source.Quests;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static Source.Interaction.QuestObjectiveId;

namespace Source.UI
{
    public sealed partial class Chapter14FinalBattle : MonoBehaviour
    {
        public QuestManager quest;
        public Camera lens;
        public AudioSource sound;
        public AudioClip bell, thunder;
        public TMP_Text header, caption, controls;
        public CanvasGroup fade;
        public Image vitality, enemyHealth;
        public GameObject meters;
        public GameObject abilityBar;
        public AbilitySlotUI primarySlot, dodgeSlot, counterSlot;
        public Image volleyFill;
        public GameObject volleyBar;
        public TMP_Text[] touchButtons;
        public Transform rama, lakshmana, hanuman, ravana, vibhishana, agastya, chariot, bow;
        public Transform[] wheels, guards, allies, warnings, bolts;
        public Transform arrow, sun, pulse, ward;
        public TrailRenderer arrowTrail;
        [Header("Battle tuning")]
        [Range(1, 10)] public int hitsToFall = 5;
        [Range(0.45f, 1.2f)] public float shotInterval = .78f;
        [Range(1.2f, 3)] public float focusSeconds = 2;
        Animator prince, king, vanara;
        Source.Combat.AnimatedHealthBarEffect allyBarFx, enemyBarFx;
        RoyalMobileBattleControls mobileHud;
        Vector2 move;
        bool aim, fire, dodge, counter, confirm, skip;
        bool Touch => Touchscreen.current != null;
        static float Dt => Time.deltaTime;
        static Vector3 Up(float h) => Vector3.up * h;
        public static Vector3 P(float x, float z, float y = 0) => new Vector3(x, 3 + y, -135 + z);

        void SetupBattleHudFx()
        {
            if (vitality != null)
            {
                vitality.type = Image.Type.Filled;
                vitality.fillMethod = Image.FillMethod.Horizontal;
                allyBarFx = new Source.Combat.AnimatedHealthBarEffect(
                    vitality, null, vitality.transform.parent,
                    new Color(0.95f, 0.78f, 0.28f, 1f),
                    new Color(0.96f, 0.26f, 0.16f, 1f));
                if (vitality.transform.parent.Find("Gilt frame") == null)
                    RoyalFrame.Mount(vitality.transform.parent.gameObject);
            }
            if (enemyHealth != null)
            {
                enemyHealth.type = Image.Type.Filled;
                enemyHealth.fillMethod = Image.FillMethod.Horizontal;
                enemyBarFx = new Source.Combat.AnimatedHealthBarEffect(
                    enemyHealth, null, enemyHealth.transform.parent,
                    new Color(0.92f, 0.20f, 0.16f, 1f),
                    new Color(0.98f, 0.45f, 0.10f, 1f));
                if (enemyHealth.transform.parent.Find("Gilt frame") == null)
                    RoyalFrame.Mount(enemyHealth.transform.parent.gameObject);
            }
            if (volleyBar != null) volleyBar.SetActive(false);
        }

        void UpdateHudMeters(float allyNorm, float enemyNorm, bool snap = false)
        {
            if (allyBarFx != null) allyBarFx.SetTarget(allyNorm * 100f, 100f, snap);
            else if (vitality != null) vitality.fillAmount = allyNorm;
            if (enemyBarFx != null) enemyBarFx.SetTarget(enemyNorm * 100f, 100f, snap);
            else if (enemyHealth != null) enemyHealth.fillAmount = enemyNorm;
        }

        static void SetSlotLabel(AbilitySlotUI slot, string title, string key = null)
        {
            if (slot == null) return;
            Transform nameTr = slot.transform.Find("Name");
            if (nameTr != null && nameTr.TryGetComponent<TMP_Text>(out var nt)) nt.text = title;
            if (!string.IsNullOrEmpty(key))
            {
                Transform bindTr = slot.transform.Find("Medallion/Keycap/Binding");
                if (bindTr != null && bindTr.TryGetComponent<TMP_Text>(out var bt)) bt.text = key;
            }
        }

        void Update()
        {
            allyBarFx?.Tick(Time.unscaledDeltaTime);
            enemyBarFx?.Tick(Time.unscaledDeltaTime);
            var k = Keyboard.current;
            var mouse = Mouse.current;
            move = k == null ? Vector2.zero : new Vector2(k.dKey.ReadValue() - k.aKey.ReadValue(),
                k.wKey.ReadValue() - k.sKey.ReadValue());
            aim = mouse != null && mouse.rightButton.isPressed;
            fire = mouse != null && mouse.leftButton.isPressed;
            dodge = k != null && k.spaceKey.wasPressedThisFrame;
            counter = k != null && k.gKey.wasPressedThisFrame;
            skip = k != null && k.enterKey.wasPressedThisFrame;
            confirm = skip || (k != null && k.eKey.wasPressedThisFrame) ||
                (mouse != null && mouse.leftButton.wasPressedThisFrame);
            if (Touch && mobileHud != null)
            {
                mobileHud.PollInput();
                if (mobileHud.Move.sqrMagnitude > 0.001f) move = mobileHud.Move;
                dodge |= mobileHud.GuardPressed;
                counter |= mobileHud.SpecialPressed;
                if (mobileHud.PrimaryHeld || mobileHud.PrimaryPressed) aim = fire = true;
                confirm |= mobileHud.AnyTouchPressedThisFrame;
            }
            else if (mobileHud != null)
            {
                mobileHud.PollInput();
            }
            move = Vector2.ClampMagnitude(move, 1);
        }

        void Mode(string title, string keys = "", string action = "", bool defense = false)
        {
            header.text = title;
            bool playing = action.Length != 0;
            meters.SetActive(playing);
            if (abilityBar != null) abilityBar.SetActive(playing && !Touch);
            if (volleyBar != null && !defense) volleyBar.SetActive(false);
            if (playing && !Touch)
            {
                bool isDraw = action == "DRAW";
                SetSlotLabel(primarySlot, action, isDraw ? "LMB" : (defense ? "LMB" : "J"));
                if (dodgeSlot != null) dodgeSlot.gameObject.SetActive(defense);
                if (counterSlot != null) counterSlot.gameObject.SetActive(defense);
                if (dodgeSlot != null && !defense) dodgeSlot.ShowUnavailable();
                if (counterSlot != null && !defense) counterSlot.ShowUnavailable();
            }
            controls.transform.parent.gameObject.SetActive(!playing || !Touch);
            controls.text = playing ? keys : (Touch ? "" : "ENTER     Skip shot");
            // Legacy rectangular touch slabs stay hidden; RoyalMobileBattleControls renders ornate circular medallions
            for (int i = 0; i < touchButtons.Length; i++)
                if (touchButtons[i] != null && touchButtons[i].transform.parent != null)
                    touchButtons[i].transform.parent.gameObject.SetActive(false);
            if (mobileHud != null)
            {
                mobileHud.SetVisible(playing);
                if (playing)
                {
                    if (action == "GADA")
                    {
                        mobileHud.ConfigureSlots("GADA", "icon_ch12_gada", null, null, null, null, false);
                        mobileHud.SetJoystickVisible(true);
                    }
                    else if (action == "DRAW")
                    {
                        mobileHud.ConfigureSlots("HOLD DRAW", "icon_ch14_shoot", null, null, null, null, false);
                        mobileHud.SetJoystickVisible(false);
                    }
                    else
                    {
                        mobileHud.ConfigureSlots("SHOOT", "icon_ch14_shoot", "DODGE", "icon_ch14_dodge", "COUNTER", "icon_ch14_counter", true);
                        mobileHud.SetJoystickVisible(true);
                    }
                }
            }
        }

        void Frame(Vector3 eye, Vector3 target, float fov = 48)
        {
            lens.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(target - eye));
            lens.fieldOfView = fov;
        }

        IEnumerator Shot(string line, float seconds, Vector3 from, Vector3 to, Vector3 look,
            System.Action<float> animate = null)
        {
            caption.text = line;
            for (float t = 0; t < seconds; t += Dt)
            {
                float u = Mathf.SmoothStep(0, 1, t / seconds);
                animate?.Invoke(u);
                Frame(Vector3.Lerp(from, to, u), look);
                yield return null;
                if (skip) break;
            }
            animate?.Invoke(1);
            Frame(to, look);
        }

        IEnumerator Start()
        {
            ChapterHud.Install(header, caption, controls, "XIV");
            SetupBattleHudFx();
            mobileHud = RoyalMobileBattleControls.Install(transform, controls != null ? controls.font : null);
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
            fade.alpha = 0;
            prince = rama.GetComponentInChildren<Animator>();
            king = ravana.GetComponentInChildren<Animator>();
            vanara = hanuman.GetComponentInChildren<Animator>();
            prince.SetBool("IsGrounded", true);
            vanara.SetBool("IsGrounded", true);
            Mode("XIV     /     THE FINAL BATTLE OF LANKA");
            yield return Shot("LAKSHMANA     I can stand, brother. Let me hold the line beside you.", 4,
                P(-10,-18,6), P(-4,-8,1.7f), P(-2,-11,1.25f));
            GameAudioManager.Instance?.SetMood(MusicMood.Boss);
            GameAudioManager.Instance?.PlayThunderSlam(0.75f);
            GameAudioManager.Instance?.PlayShankha(0.78f);
            king.SetFloat("MoveSpeed", .7f);
            yield return Shot("RAVANA     You have come a long way, Rama. Here your road ends.", 4.6f,
                P(9,3,1), P(-1.6f,7,1.2f), P(0,12,1.55f),
                u => ravana.position = P(0, 19 - 7*u));
            king.SetFloat("MoveSpeed", 0);
            Effects.SpawnInfernoBurst(ravana.position, 3.4f, Crimson);
            yield return Front();
            quest.CompleteObjective(DefendVanaraFront);
            Mode("RAMA     /     THE ARCHER");
            hanuman.position = P(9,-10);
            rama.position = P(0,-7);
            yield return Shot("HANUMAN     The Vanaras are safe, my lord. The field is yours.", 3.2f,
                P(4,-4,1.6f), P(1,-3,1.4f), rama.position + Up(1.4f));
            yield return Duel(false);
            quest.CompleteObjective(BreakRavanaVolleys);
            yield return RevealDashanan();

            Mode("MATALI     /     INDRA'S CHARIOT");
            GameAudioManager.Instance?.SetMood(MusicMood.BossClimax);
            GameAudioManager.Instance?.PlayShankha(0.84f);
            sound.PlayOneShot(bell);
            chariot.gameObject.SetActive(true);
            Vector3 landing = rama.position - Up(.95f);
            chariot.position = landing + new Vector3(-11,10,-4);
            foreach (var wheel in wheels)
                Effects.PlayBurst(4.2f, "ArrowTrail", wheel.position, wheel.rotation, 1.4f, Solar, wheel);
            yield return Shot("MATALI     Indra sends you his chariot. Take the reins, Rama!", 4.2f,
                landing + new Vector3(7,3,7), landing + new Vector3(4,2,5), landing + Up(2),
                u => chariot.position = landing + new Vector3(-11,10,-4)*(1-u));
            yield return Shot("MATALI     Watch the ground. His next volley will cover a wider path.", 3.2f,
                landing + new Vector3(-5,3,3), landing + new Vector3(-4,3,-4), landing + Up(2),
                u => Ride(landing + Up(u*1.8f)));
            Burst("DivineAstraImpact", chariot.position + Up(.25f), .7f, Solar);
            yield return Duel(true);
            quest.CompleteObjective(RideIndrasChariot);
            yield return TurningPoint();
            quest.CompleteObjective(ReleaseDivineArrow);
            yield return Farewell();
            quest.CompleteObjective(EntrustLanka);
            if (JourneyRewards.ShowEnding(header)) yield break;
            controls.text = "E   /   TAP     Return to chapters";
            do { yield return null; } while (!confirm);
            SceneManager.LoadScene("Menu");
        }

        void Ride(Vector3 position)
        {
            chariot.position = position;
            rama.position = position + Up(.95f);
            foreach (var wheel in wheels) wheel.Rotate(Vector3.right, 210 * Dt, Space.Self);
        }

        IEnumerator TurningPoint()
        {
            Mode("III     /     ADITYA HRIDAYA");
            sound.Stop();
            var here = rama.position;
            Vector3 start = chariot.position;
            agastya.position = here + new Vector3(-3, -1.8f, 2);
            agastya.LookAt(here - Up(1.8f));
            agastya.gameObject.SetActive(true);
            sun.gameObject.SetActive(true);
            sun.position = agastya.position + Up(1.6f) - agastya.forward * .7f;
            sun.rotation = agastya.rotation;
            Effects.PlayBurst(4.5f, "AstralChargeSigil", agastya.position, Quaternion.identity, .8f, Solar, agastya);
            yield return Shot("AGASTYA     Rama, rest your mind. Remember the sun that rises over us all.", 5,
                here + new Vector3(1,1,5), here + new Vector3(-1,0,3), agastya.position + Up(1.45f),
                u => { Ride(start - Up(.85f*u)); sun.Rotate(0,0,Dt*12); });
            here = rama.position;
            yield return Shot("In the stillness, Rama offers the Aditya Hridaya. His breathing steadies.", 5,
                here + new Vector3(-4,1,4), here + new Vector3(-.7f,1.6f,2.2f), here + Up(1.45f));
            agastya.gameObject.SetActive(false);
            sun.gameObject.SetActive(false);
            yield return Shot("MATALI     Now, Rama. Draw the weapon of Brahma. Let your aim be steady.", 4,
                here + new Vector3(4,2,3), here + new Vector3(2,1.6f,3), here + new Vector3(.65f,1.3f,.3f));
            Mode("III     /     THE DIVINE ARROW",
                Touch ? "Hold DRAW to charge the weapon of Brahma" : "Hold RIGHT MOUSE to aim and LEFT MOUSE to draw",
                "DRAW");
            UpdateHudMeters(1f, 0.05f, snap: true);
            rama.LookAt(new Vector3(0,here.y,ravana.position.z));
            sun.position = here + Up(1.45f) + rama.forward * 1.45f;
            sun.rotation = rama.rotation;
            sun.gameObject.SetActive(true);
            Frame(here - rama.forward*3.7f + rama.right*.8f + Up(2), ravana.position + Up(1.55f), 36);
            // Require a new draw after the cut so a held attack cannot finish the chapter.
            while (fire) { caption.text = "Release the attack to steady your hand."; yield return null; }
            float charge = 0;
            while (charge < 1)
            {
                prince.SetBool("IsAiming", aim);
                charge = Mathf.MoveTowards(charge, aim && fire ? 1 : 0, Dt / focusSeconds);
                DrawLight(charge);
                if (primarySlot != null)
                {
                    if (charge > 0f)
                        primarySlot.Display(true, true, 0f, focusSeconds, charge * focusSeconds, focusSeconds);
                    else
                        primarySlot.Display(true, false, 0f, focusSeconds);
                }
                if (charge > 0) particles.Charge(sun.position, charge, LankaDuelParticles.Gold);
                caption.SetText("Draw the Brahmastra     {0}%", charge * 100);
                sun.localScale = Vector3.one * (.14f + .72f * charge);
                sun.Rotate(0,0,Dt*65);
                yield return null;
            }
            if (primarySlot != null) primarySlot.Display(true, false, 0f, focusSeconds);
            prince.SetTrigger("Shoot");
            StopDrawLight();
            Mode("THE BRAHMASTRA");
            caption.text = "";
            sun.gameObject.SetActive(false);
            sound.PlayOneShot(bell);
            Vector3 from = here + Up(1.46f) + rama.forward;
            Vector3 to = ravana.position + Up(1.45f);
            Burst("DivineAstraImpact", from, .65f, Solar);
            GameAudioManager.Instance?.PlayEffect(CombatSfx.AstraLaunch, .76f);
            astras.Begin(LankaAstraDisplay.Astra.Brahmastra, to-from);
            Launch(arrow, from, to, true);
            arrowTrail.time = .7f;
            prince.speed = king.speed = .25f;
            for (float t = 0; t < 2.7f; t += Dt)
            {
                float u = t / 2.7f;
                particles.Fly(arrow, Vector3.Lerp(from, to, u), LankaDuelParticles.Gold);
                Vector3 side = arrow.right * Mathf.Lerp(1.7f,.65f,u);
                Frame(arrow.position + side + Up(.32f) - arrow.forward*1.25f,
                    arrow.position + arrow.forward*.6f, 42);
                yield return null;
            }
            arrow.gameObject.SetActive(false);
            astras.Land(ravana.position);
            bool reduced = CombatHitVfxController.ReducedImpacts;
            if (!reduced)
            {
                Effects.SpawnSuryaArrowImpact(from, to, 4.7f);
                Effects.SpawnGroundDustRing(ravana.position, 10, 1.1f);
                Effects.SpawnDebrisBurst(ravana.position + Up(.25f), 20, 5f, 11);
                Effects.SpawnDirectionalSparkShower(to, Vector3.up, Color.white, Solar, 80, 17, 1.2f);
            }
            particles.Impact(to, LankaDuelParticles.Gold, 2.2f);
            bow.gameObject.SetActive(false);
            prince.SetBool("IsAiming", false);
            prince.speed = 1;
            king.speed = .46f;
            king.SetTrigger("Die");
            GameAudioManager.Instance?.PlayThunderSlam(.38f);
            GameAudioManager.Instance?.PlayVictoryGong(.72f);
            pulse.position = ravana.position + Up(.09f);
            pulse.gameObject.SetActive(true);
            caption.text = "The last echo rolls out across the sea.";
            // Catch the pressure wave from above, then ease back in as the embers cool.
            for (float t = 0; t < 5; t += Dt)
            {
                float pull = reduced ? 1 : Mathf.SmoothStep(0,1,t/1.05f);
                float settle = Mathf.SmoothStep(0,1,(t-1.4f)/3.6f);
                Vector3 eye = Vector3.Lerp(P(4,5,2), P(10,-6,12), pull);
                Frame(Vector3.Lerp(eye,P(7,6,3),settle),
                    ravana.position + Up(Mathf.Lerp(2.1f,.85f,settle)), 52);
                pulse.localScale = Vector3.one * (1 + 6*Mathf.SmoothStep(0,1,t/5));
                faceSpread = 1 - Mathf.Clamp01(t/.7f);
                yield return null;
                if (skip) break;
            }
            faceSpread = 0;
            astras.Clear();
            pulse.gameObject.SetActive(false);
            king.speed = 1;
        }

        IEnumerator Farewell()
        {
            Mode("LANKA     /     AFTER THE BATTLE");
            GameAudioManager.Instance?.SetMood(MusicMood.Exploration);
            sound.Stop();
            chariot.gameObject.SetActive(false);
            vibhishana.position = P(-1.55f,11);
            vibhishana.LookAt(ravana);
            vibhishana.gameObject.SetActive(true);
            rama.position = P(-3,9);
            lakshmana.position = P(-4,8);
            hanuman.position = P(3,10);
            rama.LookAt(vibhishana);
            lakshmana.LookAt(ravana);
            hanuman.LookAt(ravana);
            for (int i=0; i<allies.Length; i++)
            {
                allies[i].position = P(5+i, 8+i);
                allies[i].LookAt(ravana);
            }
            yield return Shot("VIBHISHANA     I waited for him to turn back. Even today, I hoped he would.", 5.7f,
                P(5,6,3), P(2,9,1.5f), P(-1,11,1.2f));
            yield return Shot("RAMA     The fighting has ended. Honour your brother. We will stand with you.", 5,
                P(.5f,10,2), P(-1,10.4f,1.7f), P(-3,9,1.35f));
            vibhishana.LookAt(P(0,30));
            yield return Shot("VIBHISHANA     Tonight we mourn. At dawn I will open Lanka's gates and see our people home.", 5.5f,
                P(-5,6,2), P(4,-8,7), P(0,15,3));
            Mode("NEXT     /     THE ROAD TO AYODHYA");
            caption.text = "Lanka is in Vibhishana's care. Rama turns toward Ashoka Vatika, where Sita waits.";
        }
    }
}
