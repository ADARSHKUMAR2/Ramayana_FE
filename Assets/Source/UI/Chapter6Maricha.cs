using Source.Audio;
using System.Collections;
using UnityEngine;
using Source.Player;
using Source.Combat;
using Source.Enemies;
using Source.Interaction;

namespace Source.UI
{
    public partial class Chapter6DeceptionController
    {
        Health maricha;
        readonly Health[] mirrors = new Health[2];
        readonly Vector3[] storm = new Vector3[3];
        Vector3 destination;
        float nextCast;
        int cast, pattern;
        ProjectilePool pool;
        [SerializeField, Min(1)] float marichaHealth = 1250;

        Health BuildMaricha()
        {
            var body = Instantiate(quest.RaiderPrefab, deer.position, Quaternion.identity);
            body.name = "Maricha";
            body.GetComponent<RakshasaCombatAI>().enabled = false;
            foreach (var c in body.GetComponentsInChildren<Canvas>()) c.gameObject.SetActive(false);
            var kit = Instantiate(Resources.Load<GameObject>("Deception/Maricha"));
            var bones = body.GetComponentsInChildren<Transform>();
            foreach (var part in kit.GetComponentsInChildren<Transform>())
            {
                if (part.name != "Crown" && part.name != "Mantle") continue;
                var socket = System.Array.Find(bones, b => b.name == (part.name == "Crown" ? "Head" : "UpperChest"));
                part.SetParent(socket, true);
                part.localPosition = Vector3.zero;
                part.localRotation = Quaternion.AngleAxis(180, Vector3.up) * part.localRotation;
            }
            Destroy(kit);
            var skin = body.GetComponentInChildren<SkinnedMeshRenderer>();
            var paint = new MaterialPropertyBlock();
            foreach (var mesh in body.GetComponentsInChildren<Renderer>())
            {
                if (mesh is not SkinnedMeshRenderer && !mesh.name.StartsWith("Mantle") && !mesh.name.StartsWith("Crown")) continue;
                if (mesh is MeshRenderer && skin) mesh.sharedMaterial = skin.sharedMaterial;
                var tint = mesh.name.Contains("Gold") ? Amber : new Color(.35f, .17f, .46f);
                paint.SetColor("_BaseColor", tint);
                paint.SetColor("_Color", tint);
                mesh.SetPropertyBlock(paint);
            }
            body.transform.localScale *= 1.25f;
            return body.GetComponent<Health>();
        }

        IEnumerator Reveal()
        {
            hud.Hide();
            BeginFilm();
            GameAudioManager.Instance?.SetMood(MusicMood.Boss);
            pool = FindAnyObjectByType<ProjectilePool>();
            maricha = BuildMaricha();
            maricha.IsInvulnerable = true;
            var size = maricha.transform.localScale;
            var point = deer.position;
            FaceHorizontal(maricha.transform, rama.position - point);
            caption.text = "MARICHA\nYou followed my shadow, prince. Who guards your home?";
            Fx.SpawnSkyMoodShift(new Color(.22f, .08f, .32f), .035f, 2);
            GameAudioManager.Instance?.PlayEffect(CombatSfx.ShadowCharge, .55f);
            EffekseerEffectHelper.Play("AstralWaveBlast", point, tint: Violet);
            deer.gameObject.SetActive(false);
            for (float t = 0; t < 3; t += FilmStep)
            {
                maricha.transform.localScale = size * Mathf.SmoothStep(.05f, 1, t / 1.3f);
                FrameCamera(point + Vector3.up * Mathf.Lerp(.2f, 1.65f, t / 2), maricha.transform.forward * 4 + Vector3.up * .25f + maricha.transform.right * Mathf.Cos(t));
                yield return null;
            }
            maricha.transform.localScale = size;
            yield return BlendToRamaFollowView(.7f);
            EndFilm();
            act = Act.Duel;
            SavePoint();
            ResetDuel();
        }

        void ResetDuel()
        {
            cast = 0;
            maricha.InitializeSpawnHealth(marichaHealth);
            maricha.IsInvulnerable = false;
            maricha.transform.position = Clearing;
            foreach (var copy in mirrors) if (copy) copy.gameObject.SetActive(false);
            nextCast = Time.time + 2.4f;
            pattern = 0;
            for (int i = 0; i < tracks.Length; i++) tracks[i] = Clearing;
        }

        void Duel()
        {
            if (maricha.IsDefeated) { StartCoroutine(Cry()); return; }
            var body = maricha.transform;
            float hp = maricha.CurrentHealth / maricha.MaximumHealth;
            FaceHorizontal(body, rama.position - body.position);
            Footprints(body.position);
            hud.Bar(hp > .7f ? "MARICHA   /   SHADOW STEP" : hp > .3f ? "MARICHA   /   MIRRORS" : "MARICHA   /   TEMPEST", hp);
            hud.Hint(cast == 3 ? "Leave the violet circles!" : cast == 2 ? "Guard the bolt or sidestep" : cast == 1 ? "Watch the teleport seal" :
                hp <= .7f && hp > .3f ? "Vision reveals the true Maricha" : "Strike while his guard is down");
            if (Time.time < nextCast) return;
            if (cast == 0)
            {
                float angle = pattern++ * 2.4f;
                destination = Clearing + new Vector3(Mathf.Cos(angle) * 5, 0, Mathf.Sin(angle) * 3);
                if (Vector3.Distance(destination, rama.position) < 4) destination = 2 * Clearing - destination;
                Fx.SpawnMandalaPulse(destination, Violet, 2.7f, 1);
                cast = 1;
                nextCast = Time.time + 1;
                return;
            }
            if (cast == 1)
            {
                EffekseerEffectHelper.Play("CombatDefeatBurst", body.position, tint: Violet);
                GameAudioManager.Instance?.PlayWindDash(.48f);
                body.position = destination;
                for (int i = 0; i < 2; i++)
                {
                    if (hp > .7f || hp <= .3f)
                    {
                        if (mirrors[i]) mirrors[i].gameObject.SetActive(false);
                        continue;
                    }
                    if (!mirrors[i]) mirrors[i] = BuildMaricha();
                    var copy = mirrors[i];
                    copy.IsInvulnerable = true;
                    copy.gameObject.SetActive(true);
                    copy.transform.position = Clearing + Quaternion.Euler(0, 120 * (i + 1), 0) * (destination - Clearing);
                    FaceHorizontal(copy.transform, rama.position - copy.transform.position);
                    copy.GetComponent<EnemyAnimationDriver>().PlayAttack();
                }
                body.GetComponent<RakshasaCombatSpectacle>().PlayPose(RakshasaCombatPose.CastBolt, 1);
                body.GetComponent<EnemyAnimationDriver>().PlayAttack();
                cast = hp <= .3f ? 3 : 2;
                nextCast = Time.time + 1.15f;
                if (cast == 3)
                {
                    for (int i = 0; i < 3; i++)
                    {
                        storm[i] = rama.position + Quaternion.Euler(0, pattern * 45, 0) * Vector3.right * ((i - 1) * 4);
                        Fx.SpawnMandalaPulse(storm[i], Violet, 4.6f, 1.25f);
                    }
                }
                else Fx.SpawnPerilDangerGlint(body.position + Vector3.up * 2.6f, "!", 1);
                return;
            }
            if (cast == 3)
            {
                GameAudioManager.Instance?.PlayThunderSlam(.56f);
                bool hit = false;
                foreach (var spot in storm)
                {
                    BattleSpectacle.Spark(cam,spot+Vector3.up*.4f,Violet);
                    Fx.SpawnLightningBeamStrike(spot + Vector3.up * 12, spot, Violet, Color.white, .22f, .34f, false, false);
                    hit |= Vector3.Distance(spot, rama.position) < 2.3f;
                }
                if (hit) playerHealth.TakeDamage(20);
            }
            else
            {
                Vector3 from = body.position + Vector3.up * 1.45f + body.forward;
                var direction = (rama.position + Vector3.up - from).normalized;
                GameAudioManager.Instance?.PlayEffect(CombatSfx.ShadowBolt, .54f);
                pool.Get(from, Quaternion.LookRotation(direction), body, 13, 12, true);
                EffekseerEffectHelper.Play("PerilDangerFlash", from, tint: Violet);
            }
            cast = 0;
            nextCast = Time.time + (hp < .3f ? 1.45f : 2.25f);
        }

        IEnumerator Cry()
        {
            BeginFilm();
            GameAudioManager.Instance?.SetMood(MusicMood.Exploration);
            ClearShots();
            hud.Hide();
            foreach (var copy in mirrors) if (copy) Destroy(copy.gameObject);
            foreach (var line in prints) line.enabled = false;
            yield return Shot(maricha.transform, "MARICHA  •  IN RAMA’S VOICE\nAh, Sita! Lakshmana! Help me!", new Vector3(2, 1, -3));
            Destroy(maricha.gameObject);
            EndFilm();
            act = Act.Waiting;
            quest.CompleteObjective(QuestObjectiveId.PursueGoldenDeer);
        }
    }
}
