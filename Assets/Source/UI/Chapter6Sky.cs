using Source.Audio;
using System.Collections;
using UnityEngine;
using Source.Player;

namespace Source.UI
{
    public partial class Chapter6DeceptionController
    {
        LankaAstraDisplay skyArt;
        LankaDuelParticles skySparks;

        void SkyImpact(Vector3 point, Color tint, float strength)
        {
            skySparks.Impact(point,tint,Source.Combat.CombatHitVfxController.ReducedImpacts ? strength*.45f : strength);
        }

        Transform skyBird, port, starboard, fan, claws;
        Quaternion portRest, starRest, fanRest, clawRest;
        LineRenderer seal, warning;
        readonly float[] ready = new float[4];
        Vector2 steer, lockPoint, weak;
        Vector3 skyOrigin, ship, sealPoint;
        float birdLife, shield, clock, dash, wind, lunge, dive, hit, exposed, attackAt;
        bool marked, sweep, vertical;
        int volley;
        Canvas groundCanvas;
        bool canvasState;

        void PrepareBird()
        {
            skyArt = new LankaAstraDisplay(cam);
            skySparks = new LankaDuelParticles(transform,cam);
            jatayu.gameObject.SetActive(false);
            skyBird = new GameObject("Jatayu in flight").transform;
            var model = Instantiate(Resources.Load<GameObject>("Deception/SkyKing"), skyBird, false).transform;
            model.localRotation = Quaternion.Euler(0, 180, 0) * model.localRotation;
            // The export preserves Blender shoulder pivots, including their axis correction.
            foreach (var joint in model.GetComponentsInChildren<Transform>())
                switch (joint.name)
                {
                    case "Port": port = joint; portRest = joint.localRotation; break;
                    case "Starboard": starboard = joint; starRest = joint.localRotation; break;
                    case "Fan": fan = joint; fanRest = joint.localRotation; break;
                    case "Claws": claws = joint; clawRest = joint.localRotation; break;
                }
            // Use the same URP materials as the wounded model.
            var plumage = jatayu.GetComponentsInChildren<MeshRenderer>(true);
            foreach (var part in model.GetComponentsInChildren<MeshRenderer>())
            {
                string suffix = part.name.Substring(part.name.IndexOf(' ') + 1).Replace(' ', '_');
                var match = System.Array.Find(plumage, r => r.name.EndsWith(suffix));
                if (match) part.sharedMaterial = match.sharedMaterial;
            }
            skyBird.localScale = Vector3.one * .67f;
            seal = SkyLine("Shield seal", Amber);
            warning = SkyLine("Warning", Color.red);
            var ui = FindAnyObjectByType<GameHudController>();
            if (ui) groundCanvas = ui.GetComponentInParent<Canvas>();
            if (groundCanvas && groundCanvas != caption.canvas)
            {
                canvasState = groundCanvas.enabled;
                groundCanvas.enabled = false;
            }
            else groundCanvas = null;
        }

        LineRenderer SkyLine(string name, Color color)
        {
            var line = Fx.CreateGlowingBeamLine(new GameObject(name), .15f, color, color);
            line.useWorldSpace = true;
            line.enabled = false;
            return line;
        }

        static void Ring(LineRenderer line, Vector3 center, float radius)
        {
            line.enabled = true;
            line.positionCount = 33;
            for (int i = 0; i <= 32; i++)
            {
                float a = i * Mathf.PI / 16;
                line.SetPosition(i, center + new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0) * radius);
            }
        }

        void ClearSky()
        {
            skyArt?.Dispose();
            skyArt=null;
            skySparks?.Dispose();
            skySparks=null;
            if (groundCanvas) groundCanvas.enabled = canvasState;
            if (skyBird) Destroy(skyBird.gameObject);
            if (seal) Destroy(seal.gameObject);
            if (warning) Destroy(warning.gameObject);
        }

        void AnimateBird(float pitch, float roll, float strike)
        {
            skyBird.rotation = Quaternion.Euler(pitch, 180, roll);
            float flap = 13 + Mathf.Sin(Time.time * (dash > clock ? 11 : 6)) * 18;
            if (dive > clock) flap = 32;
            port.localRotation = portRest * Quaternion.AngleAxis(-flap, Vector3.up);
            starboard.localRotation = starRest * Quaternion.AngleAxis(flap, Vector3.up);
            fan.localRotation = fanRest * Quaternion.AngleAxis(-pitch * .6f, Vector3.right);
            claws.localRotation = clawRest * Quaternion.AngleAxis(48 * strike, Vector3.right);
        }

        void ResetSky()
        {
            skyArt.Clear();
            skySparks.Clear();
            birdLife = shield = 100;
            clock = dash = wind = lunge = dive = hit = exposed = 0;
            volley = 0;
            marked = sweep = false;
            attackAt = 4;
            steer = Vector2.zero;
            warning.enabled = false;
            System.Array.Clear(ready, 0, 4);
            hud.Hide();
        }

        IEnumerator SkyBattle()
        {
            GameAudioManager.Instance?.SetMood(MusicMood.Boss);
            skyOrigin = (pushpakVimana ? pushpakVimana.position : ravana.position) + Vector3.up * 16;
            ResetSky();
            var start = cam.transform.position;
            var rot = cam.transform.rotation;
            var initial = skyBird.position;
            var deck = pushpakVimana ? pushpakVimana.position : ravana.position;
            for (float t = 0; t < 1.6f; t += FilmStep)
            {
                float u = Mathf.SmoothStep(0, 1, t / 1.6f);
                FlyShip(Vector3.Lerp(deck, skyOrigin, u), 0);
                skyBird.position = Vector3.Lerp(initial, skyOrigin + new Vector3(0, 2, 15), u);
                AnimateBird(-8, 0, 0);
                cam.transform.position = Vector3.Lerp(start, skyOrigin + new Vector3(0, 6, 24), u);
                cam.transform.rotation = Quaternion.Slerp(rot, Quaternion.Euler(11, 180, 0), u);
                yield return null;
            }
            captionPanel.gameObject.SetActive(false);
            skipFilm = false;
            yield return null;
            while (shield > 0)
            {
                if (Time.timeScale > 0) SkyTick();
                if (birdLife <= 0)
                {
                    skyArt.Clear();
                    skySparks.Clear();
                    hud.Hide();
                    captionPanel.gameObject.SetActive(true);
                    caption.text = "JATAYU  •  RETRY\nCatch the wind. Intercept the Vimana again.";
                    yield return new WaitForSeconds(2);
                    captionPanel.gameObject.SetActive(false);
                    ResetSky();
                }
                yield return null;
            }
            hud.Hide();
            seal.enabled = warning.enabled = false;
            captionPanel.gameObject.SetActive(true);
            skipFilm = false;
            skyArt.Clear();
            yield return Sacrifice();
            GameAudioManager.Instance?.SetMood(MusicMood.Exploration);
            ClearSky();
        }

        void FlyShip(Vector3 point, float bank)
        {
            ship = point;
            if (pushpakVimana && ravanaSeat && sitaSeat)
            {
                pushpakVimana.SetPositionAndRotation(point, Quaternion.Euler(0, 0, bank) * vimanaFlightRotation);
                sita.position = sitaSeat.position;
                ravana.position = ravanaSeat.position;
            }
            else { ravana.position = point; sita.position = point + Vector3.right * 1.4f; }
            sita.rotation = ravana.rotation = Quaternion.Euler(0, 180, -bank);
        }

        static Vector3 Plane(Vector2 p) => new(-p.x, p.y, 0);

        void SkyTick()
        {
            hud.Read(true, false, false);
            clock += Time.deltaTime;
            var center = skyOrigin + new Vector3(6 * Mathf.Sin(clock * .19f), 2 + Mathf.Sin(clock * .35f), -16 * Mathf.Sin(clock * .31f));
            weak = new Vector2(4 * Mathf.Sin(clock * .54f), 2.5f * Mathf.Sin(clock * .76f));
            FlyShip(center + Plane(weak) - Vector3.up * 2, 5 * Mathf.Sin(clock * .54f));
            sealPoint = center + Plane(weak) + Vector3.forward * 5;
            Ring(seal, sealPoint, clock < exposed ? 2.4f : 1.65f);
            steer += hud.Steering * (Time.deltaTime * (clock < dash ? 15 : 8));
            steer.x = Mathf.Clamp(steer.x, -8, 8);
            steer.y = Mathf.Clamp(steer.y, -4, 5);
            bool near = Vector2.Distance(weak, steer) < 3.4f;
            if (Use(0, 4))
            {
                GameAudioManager.Instance?.PlayWindDash(.5f);
                SkyImpact(skyBird.position,Amber,.82f);
                dash = clock + 1.8f;
                Fx.SpawnDivineWingSurge(skyBird, .55f, Amber);
            }
            if (Use(2, 4))
            {
                GameAudioManager.Instance?.PlayEffect(CombatSfx.Cyclone, .62f);
                SkyImpact(skyBird.position,Color.cyan,1.1f);
                wind = clock + 1;
                Fx.SpawnShockwaveDome(skyBird.position, Color.cyan, 4, .5f);
                EffekseerEffectHelper.Play("AstralWaveBlast", skyBird.position, tint: Color.cyan);
            }
            if (near && clock < dash && shield > 25 && (shield > 60 || clock < exposed) && Use(1, 1.1f))
            {
                GameAudioManager.Instance?.PlaySwordSlash(.65f);
                SkyImpact(sealPoint,Amber,1.32f);
                lunge = clock + .5f;
                shield = Mathf.Max(shield > 60 ? 60 : 25, shield - 4);
                Fx.SpawnSlashArc(sealPoint, skyBird.rotation, Amber);
                Fx.SpawnParryClash(sealPoint);
            }
            if (shield <= 25 && near && clock < exposed && Use(3, 5))
            {
                GameAudioManager.Instance?.PlayEffect(CombatSfx.EagleCry, .72f);
                SkyImpact(sealPoint,Amber,1.65f);
                dive = clock + .9f;
                shield = Mathf.Max(0, shield - 9);
                Fx.SpawnLightningBeamStrike(skyBird.position, sealPoint, Amber, Color.white, .24f, .45f, false, false);
            }
            float strike = Mathf.Clamp01((lunge - clock) * 2);
            float rush = Mathf.Max(strike, Mathf.Clamp01((dive - clock) * 1.25f));
            float reach = Mathf.Clamp01((dash - clock) * 3);
            skyBird.position = center + Plane(steer) + Vector3.forward * (15 - 6 * reach - 3 * rush) - Vector3.up;
            AnimateBird(-hud.Steering.y * 12 + 30 * rush, -hud.Steering.x * 25 + (hit > clock ? 16 : 0), strike);
            var eye = center + Plane(steer) * .58f + new Vector3(0, 4, 25);
            cam.transform.position = Vector3.Lerp(cam.transform.position, eye, 1 - Mathf.Exp(-7 * Time.deltaTime));
            cam.transform.LookAt(center + Plane(steer) * .28f + Vector3.forward * 6);
            if (shield > 0) Volley(center);
            skyArt.Sky(Time.deltaTime,skyBird.position,sealPoint,center+Plane(lockPoint)+Vector3.forward*14,
                dash-clock,wind-clock,lunge-clock,dive-clock,
                marked ? Mathf.Clamp01(1-(attackAt-clock)/1.4f) : 0,sweep,vertical);
            hud.Flight(birdLife, shield, ready);
            hud.Hint(marked && sweep ? "Cross the red line to safety" : marked && shield <= 60 && shield > 25 ? "Wind Blast as the bolt arrives!" :
                marked ? "Evade the red ring or dash" : shield <= 25 && clock >= exposed ? "Avoid the sweep to open a dive window" :
                shield <= 60 && shield > 25 && clock >= exposed ? "Reflect the next bolt with Wind Blast" :
                !near ? "Steer toward the golden seal" : shield <= 25 ? "Divine Dive now!" : clock >= dash ? "Wing Dash to close the gap" : "Talon Strike now!");
        }

        bool Use(int i, float cooldown)
        {
            if (!hud.Action(i) || Time.time < ready[i]) return false;
            ready[i] = Time.time + cooldown * Source.Combat.PunyaSkills.Recharge;
            return true;
        }

        void Volley(Vector3 center)
        {
            if (!marked && clock >= attackAt - 1.4f)
            {
                GameAudioManager.Instance?.PlayEffect(CombatSfx.ShadowCharge, .54f);
                marked = true;
                sweep = shield <= 25;
                vertical = ++volley % 2 == 0;
                lockPoint = steer;
                EffekseerEffectHelper.Play("PerilDangerFlash", sealPoint, tint: Violet);
            }
            if (!marked) return;
            var spot = center + Plane(lockPoint) + Vector3.forward * 14;
            warning.widthMultiplier = .16f + .19f * Mathf.Clamp01(1 - (attackAt - clock) / 1.4f);
            if (sweep)
            {
                var axis = vertical ? Vector3.up : Vector3.right;
                warning.enabled = true;
                warning.positionCount = 2;
                warning.SetPosition(0, spot - axis * 12);
                warning.SetPosition(1, spot + axis * 12);
            }
            else Ring(warning, spot, 2.35f);
            if (clock < attackAt) return;
            marked = false;
            warning.enabled = false;
            var diff = steer - lockPoint;
            bool danger = sweep ? Mathf.Abs(vertical ? diff.x : diff.y) < 1.9f : diff.magnitude < 2.35f;
            bool reflect = !sweep && wind > clock;
            GameAudioManager.Instance?.PlayEffect(reflect ? CombatSfx.ParryClang : CombatSfx.ShadowBolt, .72f);
            skyArt.SkyBolt(reflect ? skyBird.position : sealPoint,reflect ? sealPoint : spot,reflect);
            SkyImpact(reflect ? sealPoint : spot,reflect ? Color.cyan : Violet,1.2f);
            Fx.SpawnLightningBeamStrike(reflect ? skyBird.position : sealPoint, reflect ? sealPoint : spot,
                reflect ? Color.cyan : Violet, Color.white, .33f, .38f, false, false);
            if (reflect || sweep && (!danger || clock < dash))
            {
                exposed = clock + 3.8f;
                Fx.SpawnParryClash(sealPoint, Amber);
            }
            else if (danger && clock >= dash)
            {
                GameAudioManager.Instance?.PlayHeroHit(.54f);
                birdLife -= 14 * Source.Combat.PunyaSkills.Incoming;
                SkyImpact(skyBird.position,Violet,.94f);
                hit = clock + .32f;
                Fx.SpawnParryClash(skyBird.position, Violet);
            }
            attackAt = clock + (sweep ? 5.5f : 5);
        }

        IEnumerator Sacrifice()
        {
            caption.text = "THE SHIELD BREAKS\nSita casts her ornaments down to mark the southern trail.";
            GameAudioManager.Instance?.PlayEffect(CombatSfx.DivineImpact, .76f);
            SkyImpact(sealPoint,Amber,1.85f);
            EffekseerEffectHelper.Play("DivineAstraImpact", sealPoint, tint: Amber);
            var jewel = Instantiate(ornaments.GetChild(0), sita.position, Quaternion.identity);
            jewel.localScale = Vector3.one * .27f;
            for (float t = 0; t < 3; t += FilmStep)
            {
                jewel.position = sita.position + new Vector3(1 + t, .9f - t * t, 2 * t);
                FrameCamera(jewel.position, new Vector3(2, 1, 3));
                yield return null;
            }
            Destroy(jewel.gameObject);
            caption.text = "CHANDRAHASA\nRavana draws his sword. Jatayu makes one last stand.";
            Vector3 from = skyBird.position;
            var to = ravana.position + Vector3.forward * 3;
            for (float t = 0; t < 1.5f; t += FilmStep)
            {
                skyBird.position = Vector3.Lerp(from, to, t / 1.5f);
                FrameCamera((ravana.position + skyBird.position) * .5f, new Vector3(8, 3, 3));
                AnimateBird(10, 10, 1);
                yield return null;
            }
            ravana.GetComponentInChildren<Source.Enemies.RavanaAnimationDriver>(true)?.PlaySwordAttack();
            GameAudioManager.Instance?.PlaySwordSlash(.75f);
            SkyImpact(to,Violet,1.55f);
            Fx.SpawnSlashArc(to, Quaternion.identity, Violet, 3, .5f);
            var departure = ship;
            for (float t = 0; t < 4; t += FilmStep)
            {
                float u = t / 4;
                FlyShip(departure + Vector3.back * 35 * u, 0);
                skyBird.position = Vector3.Lerp(to, jatayu.position, u * u);
                AnimateBird(30, 55 * u, 0);
                FrameCamera(skyBird.position, new Vector3(7, 3, 6));
                yield return null;
            }
        }
    }
}
