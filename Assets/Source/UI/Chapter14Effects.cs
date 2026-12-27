using System.Collections;
using Effekseer;
using Source.Combat;
using Source.Player;
using UnityEngine;

namespace Source.UI
{
    public sealed partial class Chapter14FinalBattle
    {
        static readonly Color Solar = new Color(1f, .91f, .52f);
        static readonly Color Crimson = new Color(1f, .24f, .19f);
        static readonly Color WardLight = new Color(.4f, .91f, 1f);
        static DivineCombatVfxRuntime Effects => DivineCombatVfxRuntime.Instance;

        EffekseerHandle? drawLight;
        LankaDuelParticles particles;
        LankaAstraDisplay astras;
        static readonly Color Ocean = new(.04f,.68f,1f);
        static readonly Color Flame = new(1,.24f,.025f);
        static readonly string[] AstraNames = { "", "VARUNA", "VAYAVYA", "GARUDA", "AGNEYA" };

        static Color AstraColor(LankaAstraDisplay.Astra kind) => kind switch
        {
            LankaAstraDisplay.Astra.Varuna => Ocean,
            LankaAstraDisplay.Astra.Vayavya => WardLight,
            LankaAstraDisplay.Astra.Agneya => Flame,
            _ => LankaDuelParticles.Gold
        };

        void AstraImpact(LankaAstraDisplay.Astra kind)
        {
            astras.Land(ravana.position);
            var audioManager = Source.Audio.GameAudioManager.Instance;
            switch (kind)
            {
                case LankaAstraDisplay.Astra.Varuna:
                    audioManager?.PlayQuakeSlam(.42f);
                    break;
                case LankaAstraDisplay.Astra.Vayavya:
                    audioManager?.PlayWindDash(.78f);
                    break;
                case LankaAstraDisplay.Astra.Garuda:
                    audioManager?.PlayTempleBell(.54f);
                    break;
                case LankaAstraDisplay.Astra.Agneya:
                    audioManager?.PlayThunderSlam(.48f);
                    break;
            }
            if (CombatHitVfxController.ReducedImpacts) return;
            var color = AstraColor(kind);
            if (kind == LankaAstraDisplay.Astra.Garuda)
                Effects.SpawnMandalaPulse(ravana.position, Solar, 3.8f, .65f);
            else if (kind == LankaAstraDisplay.Astra.Agneya)
                Effects.SpawnDirectionalSparkShower(ravana.position + Up(.5f), Vector3.up, Solar, Flame, 34, 11, .65f);
            else
                Effects.SpawnGroundDustRing(ravana.position, 4.5f, .48f, color);
        }

        Transform head;
        readonly Transform[] faces = new Transform[9];
        readonly Vector3[] faceOffsets = new Vector3[9];
        float faceSpread;

        static void Burst(string effect, Vector3 at, float scale, Color tint)
        {
            Effects.PlayBurst(.95f, effect, at, uniformScale: scale, tint: tint);
        }

        void DrawLight(float charge)
        {
            if (charge <= 0)
            {
                StopDrawLight();
                return;
            }
            if (!EffekseerSystem.IsValid) return;
            if (drawLight is EffekseerHandle light && light.exists)
            {
                light.SetLocation(sun.position);
                light.SetScale(Vector3.one * (.25f + .68f * charge));
            }
            else if (EffekseerEffectHelper.TryPlay(out var handle, "AstralChargeSigil",
                sun.position, sun.rotation, .25f, Solar))
                drawLight = handle;
        }

        // The charge has a persistent core. StopRoot alone would leave it on the field.
        void StopDrawLight()
        {
            if (drawLight is EffekseerHandle light && EffekseerSystem.IsValid && light.exists)
                light.Stop();
            drawLight = null;
        }

        void OnDisable()
        {
            StopDrawLight();
            particles?.Clear();
            astras?.Clear();
        }

        void OnDestroy()
        {
            particles?.Dispose();
            astras?.Dispose();
        }

        void Awake()
        {
            particles = new LankaDuelParticles(transform, lens);
            astras = new LankaAstraDisplay(lens);
            // Capture the prefab's spread before the Animator collapses it for single-face idle.
            head = ravana.Find("Hips/Spine/Chest/UpperChest/Neck/Head");
            for (int i = 0; i < faces.Length; i++)
            {
                var name = i == 8 ? "Head_Rear" : (i % 2 == 0 ? "Head_L" : "Head_R") + (1 + i/2);
                var face = faces[i] = head.Find(name);
                // Raise the rear face into a second tier so it reads from Rama's viewpoint.
                faceOffsets[i] = i == 8 ? new Vector3(0, .39f, -.09f) : face.localPosition * 1.13f;
            }
        }

        void LateUpdate()
        {
            astras.Tick(arrow.position, Dt);
            // The magic and hit clips key opposite head counts. Keep the body animation
            // and apply only the extra face transforms after Animator evaluation.
            for (int i = 0; i < faces.Length; i++)
            {
                float delay = (i / 2) * .135f;
                float u = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(delay, delay + .46f, faceSpread));
                var face = faces[i];
                face.localScale = Vector3.one * Mathf.Lerp(.001f, 1, u);
                face.localPosition = faceOffsets[i] * u;
                if (i == 8) face.localRotation = Quaternion.identity;
            }
        }

        IEnumerator RevealDashanan()
        {
            Mode("RAVANA     /     DASHANAN");
            caption.text = "RAVANA     You have faced only one of me, Rama.";
            ravana.rotation = Quaternion.Euler(0, 180, 0);
            king.ResetTrigger("AttackMagic");
            king.ResetTrigger("Hit");
            king.SetBool("IsTenHeads", true);
            king.Play("Base Layer.SingleToTen", 0, 0);
            king.speed = .72f;
            Effects.PlayBurst(2.4f, "AstralChargeSigil", ravana.position, Quaternion.identity, 1.45f, Crimson);
            Effects.SpawnSkyMoodShift(new Color(.28f, .04f, .08f, 1f), .018f, 2.2f, 1.4f);
            Effects.SpawnPerilDangerGlint(head.position + Up(.7f), "संकट", .85f);
            sound.PlayOneShot(thunder, .58f);
            int pair = 0;
            for (float t = 0; t < 3.8f; t += Dt)
            {
                faceSpread = Mathf.InverseLerp(.45f, 2.65f, t);
                while (pair < 4 && faceSpread >= .22f + .135f * pair)
                {
                    for (int side = 0; side < 2; side++)
                    {
                        var offset = faceOffsets[2 * pair + side];
                        Burst("CombatHitSpark", head.TransformPoint(offset) - Up(.12f), .23f, Crimson);
                    }
                    pair++;
                }
                if (pair == 4 && faceSpread >= .9f)
                {
                    Effects.SpawnHeavyGroundSlam(ravana.position, 4.4f, Crimson, true);
                    pair++;
                }
                float pull = Mathf.SmoothStep(0, 1, t / 3.25f);
                Vector3 focus = head.position + Up(.08f);
                Vector3 eye = focus + Vector3.Lerp(new Vector3(.36f, -.09f, -1.1f),
                    new Vector3(-.16f, -.23f, -2.18f), pull);
                Frame(eye, focus, Mathf.Lerp(32, 37, pull));
                yield return null;
                if (skip) break;
            }
            faceSpread = 1;
            king.speed = 1;
            king.Play("Base Layer.Idle_TenHeads", 0, 0);
        }
    }
}
