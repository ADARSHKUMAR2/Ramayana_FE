using System.Collections;
using Source.Audio;
using Source.Combat;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Source.UI
{
    public sealed partial class Chapter14FinalBattle
    {
        static Vector3 BoundsOnField(Vector3 p, float minZ, float maxZ)
        {
            p.x = Mathf.Clamp(p.x, -10, 10);
            p.z = Mathf.Clamp(p.z, P(0,minZ).z, P(0,maxZ).z);
            return p;
        }

        IEnumerator Retry(string line)
        {
            particles.Clear();
            astras.Clear();
            Source.Quests.ChapterMastery.Observe(14, Source.Quests.ChapterMastery.Second);
            Mode("REGROUP");
            caption.text = line;
            controls.text = "E   /   TAP     Retry this phase";
            yield return new WaitForSeconds(.45f);
            do { yield return null; } while (!confirm);
        }

        IEnumerator Front()
        {
            var soldiers = new Animator[guards.Length];
            var hp = new int[guards.Length];
            var attack = new float[guards.Length];
            for (int i = 0; i < guards.Length; i++)
                soldiers[i] = guards[i].GetComponentInChildren<Animator>();
            while (true)
            {
                Mode("HANUMAN     /     PROTECT THE VANARAS",
                    Touch ? "Drag left to move     •     Tap GADA to swing"
                        : "WASD    Move         J or LEFT MOUSE    Swing the gada", "GADA");
                caption.text = "Close in and swing to strike every guard inside the golden circle.";
                hanuman.position = P(0,-5);
                for (int i = 0; i < guards.Length; i++)
                {
                    guards[i].gameObject.SetActive(true);
                    guards[i].position = P((i-1)*5, 5+Mathf.Abs(i-1)*2);
                    soldiers[i].Rebind();
                    hp[i] = 3;
                    attack[i] = 0;
                }
                float swing = 0;
                int line = 12, left = guards.Length * 3;
                pulse.gameObject.SetActive(true);
                while (line > 0 && left > 0)
                {
                    var dir = new Vector3(move.x,0,move.y);
                    hanuman.position = BoundsOnField(hanuman.position + dir*(Dt*8),-9,7);
                    vanara.SetFloat("MoveSpeed",move.magnitude);
                    swing -= Dt;
                    bool smash = swing <= 0 && (fire || Keyboard.current?.jKey.isPressed == true);
                    float closest = float.MaxValue;
                    int target = -1;
                    for (int i = 0; i < guards.Length; i++)
                    {
                        if (hp[i] <= 0) continue;
                        var guard = guards[i];
                        var ally = allies[i];
                        guard.LookAt(ally);
                        bool approach = Vector3.Distance(guard.position, ally.position) > 1.7f;
                        soldiers[i].SetFloat("MoveSpeed",approach ? .8f : 0);
                        if (approach) guard.position = Vector3.MoveTowards(guard.position, ally.position, Dt*1.85f);
                        else if ((attack[i] -= Dt) <= 0)
                        {
                            attack[i] = 1.65f;
                            soldiers[i].SetTrigger("Attack");
                            Burst("CombatHitSpark", ally.position + Up(1), .82f, Crimson);
                            line--;
                        }
                        float range = Vector3.Distance(hanuman.position,guard.position);
                        if (range < closest) { closest = range; target = i; }
                        if (!smash || range > 4) continue;
                        left--;
                        particles.Impact(guard.position+Up(1),LankaDuelParticles.Gold,.7f);
                        if (hp[i]==1)
                        {
                            astras.Begin(LankaAstraDisplay.Astra.Vayavya,guard.position-hanuman.position,.55f);
                            astras.Land(guard.position);
                        }
                        Burst(hp[i] == 1 ? "CombatDefeatBurst" : "CombatHitSpark", guard.position + Up(1), 1.1f, Solar);
                        if (hp[i] == 1) GameAudioManager.Instance?.PlayEnemyDefeat(0.78f);
                        else GameAudioManager.Instance?.PlayEnemyHit(0.65f);
                        CombatHitVfxController.Instance.ConfirmStrike(StrikeKind.Melee,hp[i]==1,guard.position,true);
                        if (--hp[i] == 0)
                        {
                            soldiers[i].SetFloat("MoveSpeed",0);
                            soldiers[i].SetTrigger("Die");
                        }
                        else guard.position += Vector3.forward*.48f;
                    }
                    if (target >= 0 && closest > .02f) hanuman.LookAt(guards[target]);
                    if (smash)
                    {
                        swing = .58f;
                        vanara.SetTrigger("Attack");
                        GameAudioManager.Instance?.PlayGadaHit(0.80f);
                        Effects.SpawnVolumetricFlameArc(hanuman.position + Up(1), hanuman.rotation, Color.white, Solar, 3.6f, .28f, 7);
                        Effects.SpawnGroundDustRing(hanuman.position, 3.0f, .36f, Solar);
                        if (closest <= 4)
                        {
                            Effects.SpawnDirectionalSparkShower(hanuman.position + hanuman.forward * 1.8f + Up(1.1f), hanuman.forward + Up(.3f), Color.white, Solar, 24, 13f, .4f);
                            sound.PlayOneShot(bell,.24f);
                        }
                    }
                    pulse.position = hanuman.position + Up(.11f);
                    pulse.localScale = Vector3.one * (4 - Mathf.Clamp01((swing-.35f)*4)*.85f);
                    if (primarySlot != null)
                        primarySlot.Display(true, false, Mathf.Max(0f, swing), .58f);
                    mobileHud?.SetCooldown(0, Mathf.Max(0f, swing), .58f);
                    UpdateHudMeters(line/12f, left/(guards.Length*3f));
                    header.SetText("VANARA LINE   {0}/12             ROYAL GUARD   {1}/9", (float)Mathf.Max(0,line), left);
                    if (target >= 0) caption.SetText("Guard {0}     {1}/3 HP      •      {2:1} m     /     Strike within 4 m",
                        target+1, hp[target], closest);
                    Frame(P(hanuman.position.x*.55f,-18,13),P(hanuman.position.x*.44f,-1),54);
                    yield return null;
                }
                pulse.gameObject.SetActive(false);
                vanara.SetFloat("MoveSpeed",0);
                if (left == 0) break;
                yield return Retry("Keep the guards away from the Vanaras. Move into range and hold the attack.");
            }
            foreach (var guard in guards) guard.gameObject.SetActive(false);
            for (int i=0; i<allies.Length; i++) allies[i].position = P(-12, -5 + 3*i);
        }

        void Launch(Transform projectile, Vector3 from, Vector3 to, bool divine = false, Color? tint = null)
        {
            projectile.SetPositionAndRotation(from, Quaternion.LookRotation(to - from));
            projectile.gameObject.SetActive(true);
            projectile.GetComponent<TrailRenderer>().Clear();
            bool friendly = projectile == arrow;
            Effects.PlayBurst(divine ? 3f : .7f, "ArrowTrail", from, projectile.rotation,
                divine ? 1.85f : 1f, tint ?? (friendly ? Solar : Crimson), projectile);
        }

        void ClearVolley()
        {
            for (int i = 0; i < bolts.Length; i++)
            {
                warnings[i].gameObject.SetActive(false);
                bolts[i].gameObject.SetActive(false);
            }
        }

        // Impact locations lock at the start of the tell, even when the player changes lanes.
        void MarkVolley(bool riding, int pattern)
        {
            var center = rama.position;
            center.y = P(0,0,.11f).y;
            for (int i=0; i<warnings.Length; i++)
            {
                int lane = i % 2 == 0 ? -1 : 1;
                Vector3 offset = pattern % 2 == 0 ? Vector3.right : Vector3.forward;
                if (i > 2) offset = new Vector3(offset.z,0,offset.x);
                warnings[i].position = center + (i == 0 ? Vector3.zero : offset*(lane*4.1f));
                warnings[i].localScale = Vector3.one*(riding ? 2.15f : 1.8f);
                warnings[i].gameObject.SetActive(i < 3 || riding);
            }
        }

        IEnumerator Duel(bool riding)
        {
            int floor = riding ? 5 : 55;
            float tell = riding ? .86f : 1.12f;
            float travel = riding ? .43f : .58f;
            int count = riding ? 5 : 3;
            Vector3 checkpoint = rama.position;
            Vector3 heroOffset = riding ? Up(.95f) : Vector3.zero;
            while (true)
            {
                Mode(riding ? "II     /     INDRA'S CHARIOT" : "I     /     THE ARCHER",
                    Touch ? "Drag left to move     •     Use DODGE, COUNTER & SHOOT buttons"
                        : "WASD    Move      SPACE    Dodge      G    Counter      Hold RIGHT + LEFT MOUSE    Shoot", "SHOOT", true);
                int health = hitsToFall, boss = riding ? 55 : 100, pattern = 0;
                int shots = 0;
                var element = LankaAstraDisplay.Astra.None;
                float nameTime = 0;
                string invocation = "";
                float clock = -1.1f, attack = 0, flight = 0, evade = 0, block = 0, feedback = 0, elapsed = 0;
                var origin = Vector3.zero;
                var dash = Vector3.zero;
                var source = Vector3.zero;
                bool marked = false, launched = false, started = false;
                string response = "";
                rama.position = checkpoint;
                if (riding) Ride(checkpoint - heroOffset);
                while (health > 0 && boss > floor)
                {
                    yield return null;
                    started |= aim && fire;
                    if (started) clock += Dt;
                    elapsed += Dt;
                    evade -= Dt;
                    block -= Dt;
                    attack -= Dt;
                    feedback -= Dt;
                    nameTime -= Dt;
                    Vector3 dir = new Vector3(move.x,0,move.y);
                    if (evade < -.55f && block < -.35f)
                    {
                        if (dodge)
                        {
                            evade = .32f;
                            dash = dir.sqrMagnitude > .04f ? dir.normalized :
                                (rama.position.x > 0 ? Vector3.left : Vector3.right);
                        }
                        else if (counter) block = .46f;
                        if (block > 0)
                            Effects.PlayBurst(.46f, "AstralChargeSigil", rama.position + Up(1.3f) + rama.forward,
                                rama.rotation, .7f, WardLight, rama);
                        else if (evade > 0)
                        {
                            GameAudioManager.Instance?.PlayWindDash(0.75f);
                            Effects.SpawnGroundDustRing(rama.position, 2.0f, .30f);
                        }
                    }
                    var velocity = evade > 0 ? dash*16 : dir * (riding ? 10 : 6);
                    var next = BoundsOnField(rama.position + velocity*Dt,-12,1);
                    if (riding) Ride(next - heroOffset);
                    else rama.position = next;
                    prince.SetFloat("MoveSpeed",riding ? 0 : dir.magnitude);
                    prince.SetBool("IsAiming",aim);
                    float strafe = riding ? Mathf.Sin(elapsed*1.25f)*6 : 0;
                    ravana.position = P(strafe,12);
                    king.SetFloat("MoveSpeed",riding ? .55f : 0);
                    rama.LookAt(ravana.position + Up(rama.position.y-ravana.position.y));
                    ravana.LookAt(rama.position - Up(rama.position.y-ravana.position.y));
                    ward.gameObject.SetActive(block > 0);
                    ward.SetPositionAndRotation(rama.position + Up(1.3f) + rama.forward, rama.rotation);
                    if (block > 0)
                    {
                        float pop = Mathf.SmoothStep(0.35f, 1f, Mathf.Clamp01((.46f - block) * 9f));
                        float pulseScale = pop * (1f + Mathf.Sin(elapsed * 22f) * 0.03f);
                        ward.localScale = Vector3.one * pulseScale;
                        var hexLayer = ward.Find("ShieldCore_Hex");
                        if (hexLayer != null) hexLayer.Rotate(0, 0, 55f * Dt, Space.Self);
                        var innerLayer = ward.Find("ShieldMandala_Inner");
                        if (innerLayer != null) innerLayer.Rotate(0, 0, -140f * Dt, Space.Self);
                    }
                    if (flight > 0)
                    {
                        flight -= Dt;
                        particles.Fly(arrow, Vector3.Lerp(origin, ravana.position + Up(1.5f), 1 - flight/.3f), AstraColor(element));
                        if (flight <= 0)
                        {
                            bool special = element != LankaAstraDisplay.Astra.None;
                            Burst("ArrowImpact", arrow.position, 1.4f, special ? AstraColor(element) : Solar);
                            GameAudioManager.Instance?.PlayEffect(CombatSfx.HitSpark, .44f);
                            particles.Impact(arrow.position, AstraColor(element));
                            if (special) AstraImpact(element);
                            arrow.gameObject.SetActive(false);
                            boss = Mathf.Max(floor, boss-3);
                            CombatHitVfxController.Instance.ConfirmStrike(StrikeKind.Arrow,false,ravana.position,true);
                            sound.PlayOneShot(bell,.16f);
                        }
                    }
                    if (aim && fire && attack <= 0 && evade <= 0 && block <= 0 && boss > floor)
                    {
                        prince.SetTrigger("Shoot");
                        GameAudioManager.Instance?.PlayBowShot(0.78f);
                        origin = rama.position + Up(1.45f) + rama.forward;
                        // Open with a divine shot, then leave two normal arrows between casts.
                        element = shots % 3 == 0
                            ? (LankaAstraDisplay.Astra)(1 + (shots/3 + (riding ? 2 : 0)) % 4)
                            : LankaAstraDisplay.Astra.None;
                        shots++;
                        Color tint = Solar;
                        if (element != LankaAstraDisplay.Astra.None)
                        {
                            GameAudioManager.Instance?.PlayEffect(CombatSfx.AstraLaunch, .48f);
                            astras.Begin(element, ravana.position - origin);
                            tint = AstraColor(element);
                            invocation = AstraNames[(int)element];
                            nameTime = 1.15f;
                        }
                        Burst("CombatHitSpark", origin, .55f, tint);
                        Launch(arrow,origin,ravana.position + Up(1.5f), tint: tint);
                        attack = shotInterval / PunyaSkills.ArrowPower;
                        flight = .3f;
                    }
                    if (!marked && clock >= 0)
                    {
                        GameAudioManager.Instance?.PlayEffect(CombatSfx.ShadowCharge, .46f);
                        MarkVolley(riding, pattern++);
                        Effects.PlayBurst(tell, "AstralChargeSigil", ravana.position + Up(1.4f) + ravana.forward,
                            ravana.rotation, riding ? 1.15f : .8f, Crimson, ravana);
                        marked = true;
                    }
                    if (marked && !launched && clock < tell)
                        particles.Charge(ravana.position + Up(1.65f) + ravana.forward * .75f,
                            clock / tell, LankaDuelParticles.Fire);
                    if (marked && !launched && clock >= tell)
                    {
                        king.SetTrigger("AttackMagic");
                        launched = true;
                        source = ravana.position + Up(1.65f) + ravana.forward * .75f;
                        GameAudioManager.Instance?.PlayEffect(CombatSfx.ShadowBolt, .66f);
                        particles.Impact(source, LankaDuelParticles.Fire, 1.1f);
                        Burst("CombatHitSpark", source, 1.35f, Crimson);
                        for (int i=0; i<count; i++) Launch(bolts[i],source,warnings[i].position);
                    }
                    if (launched)
                    {
                        float u = (clock-tell)/travel;
                        bool danger = false;
                        for (int i=0; i<count; i++)
                        {
                            var end = warnings[i].position;
                            particles.Fly(bolts[i], Vector3.Lerp(source,end,u), LankaDuelParticles.Fire);
                            end.y = rama.position.y;
                            danger |= Vector3.Distance(rama.position,end) <= warnings[i].localScale.x;
                        }
                        if (u >= 1)
                        {
                            for (int i=0; i<count; i++)
                            {
                                particles.Impact(warnings[i].position + Up(.15f), LankaDuelParticles.Fire, .72f);
                                Burst(i == 0 ? "RakshasaInfernoSlam" : "ArrowImpact",
                                    warnings[i].position, i == 0 ? .8f : 1.05f, Crimson);
                            }
                            GameAudioManager.Instance?.PlayEffect(CombatSfx.FireBurst, .48f);
                            if (block > 0 && danger)
                            {
                                Effects.SpawnParryClash(ward.position, WardLight, 1.35f);
                                Effects.SpawnBlueLightningCleave(ward.position, ravana.position + Up(1.5f), 3.1f, WardLight);
                                CombatHitVfxController.Instance.SpawnClashBannerFeedback(ward.position + Up(.8f), "COUNTER!", WardLight);
                                CombatHitVfxController.Instance.TriggerHitStop(.07f, .06f);
                                Source.Quests.ChapterMastery.Observe(14, Source.Quests.ChapterMastery.First);
                                boss = Mathf.Max(floor, boss-5);
                                CombatHitVfxController.Instance.ConfirmStrike(StrikeKind.Counter,false,ravana.position,true);
                                particles.Impact(ravana.position + Up(1.5f), WardLight);
                                king.SetTrigger("Hit");
                                GameAudioManager.Instance?.PlayParryClang(0.92f);
                                response = "COUNTER     Ravana takes 5 damage";
                            }
                            else if (danger && evade <= 0 && boss > floor)
                            {
                                Burst("CombatHitSpark", rama.position + Up(1.15f), 1, Crimson);
                                particles.Impact(rama.position + Up(1.15f), LankaDuelParticles.Fire);
                                CombatHitVfxController.Instance.BreakChain();
                                health--;
                                prince.SetTrigger("Hit");
                                GameAudioManager.Instance?.PlayHeroHit(0.80f);
                                response = "HIT     Move outside the red circles or counter at impact";
                            }
                            else response = "EVADED";
                            feedback = .72f;
                            clock = riding ? -.48f : -1;
                            marked = launched = false;
                            ClearVolley();
                        }
                    }
                    if (dodgeSlot != null)
                    {
                        float dodgeCd = Mathf.Max(0f, evade + .55f);
                        dodgeSlot.Display(true, evade > 0f, dodgeCd, .87f, Mathf.Max(0f, evade), .32f);
                    }
                    if (counterSlot != null)
                    {
                        float blockCd = Mathf.Max(0f, block + .35f);
                        counterSlot.Display(true, block > 0f, blockCd, .81f, Mathf.Max(0f, block), .46f);
                    }
                    if (primarySlot != null)
                        primarySlot.Display(true, false, Mathf.Max(0f, attack), shotInterval / PunyaSkills.ArrowPower);
                    if (mobileHud != null)
                    {
                        mobileHud.SetCooldown(0, Mathf.Max(0f, attack), shotInterval / PunyaSkills.ArrowPower);
                        mobileHud.SetCooldown(1, Mathf.Max(0f, evade + .55f), .87f, evade > 0f);
                        mobileHud.SetCooldown(2, Mathf.Max(0f, block + .35f), .81f, block > 0f);
                    }
                    if (volleyBar != null)
                    {
                        volleyBar.SetActive(marked);
                        if (marked && volleyFill != null)
                            volleyFill.fillAmount = Mathf.Clamp01(1f - clock / Mathf.Max(0.01f, tell + travel));
                    }
                    UpdateHudMeters(health/(float)hitsToFall, boss*.01f);
                    header.SetText(riding ? "RAMA   {0}/{1}       II   /   CHARIOT       RAVANA   {2}/100" :
                        "RAMA   {0}/{1}       I   /   ARCHER       RAVANA   {2}/100",health,hitsToFall,boss);
                    if (!started) caption.text = Touch ? "Hold SHOOT to begin. Drag on the left to steer." :
                        "Hold right mouse to aim, then hold left mouse to shoot.";
                    else if (block > 0) caption.text = "COUNTER READY";
                    else if (marked) caption.SetText("VOLLEY     {0:1} s     •     Leave the red circles or counter at impact", tell+travel-clock);
                    else if (feedback > 0) caption.text = response;
                    else if (nameTime > 0) caption.text = invocation;
                    else caption.text = riding ? "Steer diagonally between volleys. Keep firing!" : "Aim at Ravana and keep firing.";
                    Vector3 look = Vector3.Lerp(rama.position,ravana.position,.32f);
                    // Lower the archer's sightline, keeping the landing zones below his feet in view.
                    Vector3 cameraOffset = riding ? new Vector3(-rama.position.x*.35f,6,-9)
                        : new Vector3(-rama.position.x*.29f,4.35f,-7.6f);
                    Frame(rama.position + cameraOffset,look+Up(riding ? .65f : 1.05f),55);
                }
                ClearVolley();
                if (flight > 0) astras.Clear();
                arrow.gameObject.SetActive(false);
                ward.gameObject.SetActive(false);
                prince.SetBool("IsAiming",false);
                prince.SetFloat("MoveSpeed",0);
                king.SetFloat("MoveSpeed",0);
                if (boss <= floor) break;
                yield return Retry("Ravana broke through. Dodge as the arrows land or time a counter to turn them back.");
            }
            ravana.position = P(0,12);
        }
    }
}
