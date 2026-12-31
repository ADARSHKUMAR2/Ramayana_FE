using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Source.Audio;
using Source.Player;
using Source.Combat;
using Source.Enemies;
using Source.Interaction;
using Source.Quests;

namespace Source.UI
{
    public partial class Chapter6DeceptionController
    {
        enum Act { Waiting, Chase, Hunt, Duel, Returning, Trail, Finished }
        Act act;
        DeceptionHud hud;
        static readonly Color Violet = new(.67f, .27f, 1);
        static readonly Color Amber = new(1, .73f, .15f);
        static DivineCombatVfxRuntime Fx => DivineCombatVfxRuntime.Instance;
        readonly List<Health> attackers = new();
        readonly Health[] herd = new Health[7];
        readonly Transform[][] strides = new Transform[7][], lower = new Transform[7][];
        readonly Vector3[] tracks = new Vector3[12];
        readonly LineRenderer[] prints = new LineRenderer[12];
        int track, round, slot;
        long firstArrow;
        float startedRound, visionUntil, nextVision, nextPrint, nextMist;
        float huntFeedbackUntil, revealAt;
        string huntFeedbackText = "";
        int trueHits;
        bool retry, roundWon, revealStarted;
        Vector3 checkpoint;
        Quaternion checkpointRotation;
        Transform ornaments;
        bool Vision => Time.time < visionUntil;
        int Count => 3 + 2 * round;

        void SetupEncounters()
        {
            hud = new DeceptionHud(caption.font);
            herd[0] = deerHealth;
            strides[0] = legs;
            lower[0] = deerKnees;
            ornaments = GameObject.Find("Scattered_Ornaments").transform;
            playerHealth.TryCheckpointRetry = RetryGround;
            QuestManager.OnObjectiveCompleted += GateTestimony;
            for (int i = 0; i < prints.Length; i++)
            {
                var go = new GameObject("Hoofprint");
                go.transform.SetParent(transform);
                var line = prints[i] = Fx.CreateGlowingBeamLine(go, .055f, Amber, Color.white);
                line.useWorldSpace = false;
                line.positionCount = 5;
                for (int j = 0; j < 5; j++)
                {
                    float a = j * Mathf.PI / 4;
                    line.SetPosition(j, new Vector3(Mathf.Cos(a) * .11f, 0, -Mathf.Sin(a) * .17f));
                }
                line.enabled = false;
            }
        }

        void ReleaseEncounters()
        {
            QuestManager.OnObjectiveCompleted -= GateTestimony;
            if (playerHealth) playerHealth.TryCheckpointRetry = null;
            if (testimony) testimony.BeforeCompletion = null;
            if (trunk) Destroy(trunk.gameObject);
            if (feathers) Destroy(feathers.gameObject);
            hud?.Dispose();
            ClearAttackers();
            ClearSky();
            if (maricha) Destroy(maricha.gameObject);
            foreach (var copy in mirrors) if (copy) Destroy(copy.gameObject);
            for (int i = 1; i < herd.Length; i++) if (herd[i]) Destroy(herd[i].gameObject);
            foreach (var print in prints) if (print) Destroy(print.gameObject);
        }

        void SavePoint()
        {
            checkpoint = rama.position;
            checkpointRotation = rama.rotation;
        }

        bool RetryGround()
        {
            if (IsPlaying || act is not (Act.Hunt or Act.Duel or Act.Returning)) return false;
            retry = true;
            playerHealth.IsInvulnerable = true;
            return true;
        }

        void ClearAttackers()
        {
            foreach (var h in attackers) if (h) { h.gameObject.SetActive(false); Destroy(h.gameObject); }
            attackers.Clear();
        }

        void ClearShots()
        {
            foreach (var funnel in FindObjectsByType<StormFunnel>())
                if (funnel.gameObject.scene == gameObject.scene) Destroy(funnel.gameObject);
            foreach (var arrow in FindObjectsByType<Projectile>())
                if (arrow.gameObject.scene == gameObject.scene) arrow.CancelFlight();
        }

        void RestartGround()
        {
            retry = false;
            ClearAttackers();
            ClearShots();
            var cc = rama.GetComponent<CharacterController>();
            if (cc) cc.enabled = false;
            rama.SetPositionAndRotation(checkpoint, checkpointRotation);
            if (cc) cc.enabled = true;
            playerHealth.RestoreFullHealth();
            playerHealth.IsInvulnerable = false;
            var resume = combat.SuspendForStory();
            resume();
            nextVision = visionUntil = 0;
            if (act == Act.Hunt)
            {
                trueHits = round;
                huntFeedbackUntil = 0f;
                revealAt = 0f;
                revealStarted = false;
                BeginRound();
            }
            else if (act == Act.Duel) ResetDuel();
            else StartReturn();
            Fx.SpawnMandalaPulse(checkpoint, Amber);
        }

        void UpdateAdventure()
        {
            if (act == Act.Waiting && quest.IsObjectiveCurrentlyActive(QuestObjectiveId.PursueGoldenDeer))
                act = Act.Chase;
            if (act is Act.Waiting or Act.Finished) { hud.Hide(); return; }
            if (retry) RestartGround();
            bool scan = act is Act.Hunt or Act.Duel or Act.Trail;
            hud.Read(false, scan, act == Act.Duel, act == Act.Hunt);
            if (scan && hud.Scan && Time.time >= nextVision)
            {
                visionUntil = Time.time + 5;
                nextVision = Time.time + 15;
                Fx.SpawnShockwaveDome(rama.position, Amber, 10, .55f);
                EffekseerEffectHelper.Play("AstralChargeSigil", rama.position, tint: Amber);
            }
            hud.Vision((Vision ? visionUntil : nextVision) - Time.time, Vision);
            switch (act)
            {
                case Act.Chase:
                    hud.Hint("Behind the hut  •  Follow the deer north");
                    if (Vector3.Distance(rama.position, deer.position) > pursuitDistance) { RunLegs(legs, deerKnees, 0); break; }
                    if (waypoint >= route.Length) { BeginRound(); break; }
                    var goal = route[waypoint].position;
                    MoveDeer(0, goal, deerSpeed);
                    if (Vector3.Distance(deer.position, goal) < .2f) waypoint++;
                    break;
                case Act.Hunt: Hunt(); break;
                case Act.Duel: Duel(); break;
                case Act.Returning: ReturnFight(); break;
                case Act.Trail: Trail(); break;
            }
        }

        void MoveDeer(int i, Vector3 goal, float speed)
        {
            var t = herd[i].transform;
            Vector3 delta = goal - t.position;
            t.position = Vector3.MoveTowards(t.position, goal, speed * Time.deltaTime);
            delta.y = 0;
            if (delta.sqrMagnitude > .001f) t.rotation = Quaternion.Slerp(t.rotation, Quaternion.LookRotation(delta), Time.deltaTime * 9);
            RunLegs(strides[i], lower[i], Mathf.Clamp01(delta.magnitude * 9));
        }

        Vector3 Clearing => route[route.Length - 1].position;
        Vector3 Path(int i, float elapsed)
        {
            float a = (i + slot) * Mathf.PI * 2 / Count + elapsed * (.36f + .11f * round);
            return Clearing + new Vector3(Mathf.Sin(a) * 5.8f, 0, Mathf.Sin(a * (round == 0 ? 1 : 2) + .85f) * 3.2f);
        }

        void BeginRound()
        {
            act = Act.Hunt;
            SavePoint();
            roundWon = false;
            revealAt = 0f;
            revealStarted = false;
            nextVision = visionUntil = 0;
            firstArrow = Projectile.ReleaseCount + 1;
            slot = Random.Range(0, Count);
            startedRound = Time.time;
            nextPrint = nextMist = 0;
            for (int i = 0; i < Count; i++)
            {
                if (!herd[i])
                {
                    var clone = Instantiate(deer, transform);
                    herd[i] = clone.GetComponent<Health>();
                    var bones = clone.GetComponentsInChildren<Transform>(true);
                    strides[i] = System.Array.ConvertAll(legs, l => System.Array.Find(bones, b => b.name == l.name));
                    lower[i] = System.Array.ConvertAll(deerKnees, l => l ? System.Array.Find(bones, b => b.name == l.name) : null);
                }
                herd[i].IsInvulnerable = true;
                herd[i].gameObject.SetActive(true);
                herd[i].transform.position = Path(i, 0);
                Fx.SpawnMandalaPulse(Path(i, 0), Violet, 1.4f, .55f);
            }
            for (int i = 0; i < tracks.Length; i++) tracks[i] = Path(0, -i * .17f);
        }

        void Footprints(Vector3 pos)
        {
            if (Time.time >= nextPrint)
            {
                tracks[track] = pos;
                track = (track + 1) % tracks.Length;
                nextPrint = Time.time + .23f;
                if (Vision) Fx.SpawnMandalaPulse(pos, Amber, 1.25f, .48f);
            }
            for (int i = 0; i < prints.Length; i++)
            {
                prints[i].enabled = Vision;
                prints[i].transform.position = tracks[i] + new Vector3(i % 2 == 0 ? .14f : -.14f, .055f, 0);
            }
        }

        void Hunt()
        {
            if (roundWon)
            {
                ClearAttackers();
                ClearShots();
                foreach (var h in herd) if (h && h != deerHealth) h.gameObject.SetActive(false);
                foreach (var line in prints) line.enabled = false;
                if (round == 2)
                {
                    hud.Bar($"GOLDEN DEER   •   HITS   {trueHits} / 3", 1f);
                    hud.Hint(huntFeedbackText);
                    if (!revealStarted && Time.time >= revealAt)
                    {
                        revealStarted = true;
                        StartCoroutine(Reveal());
                    }
                    return;
                }
                round++;
                BeginRound();
                return;
            }
            hud.Bar($"GOLDEN DEER   •   HITS   {trueHits} / 3", trueHits / 3f);
            if (Time.time < huntFeedbackUntil && !string.IsNullOrEmpty(huntFeedbackText))
            {
                hud.Hint(huntFeedbackText);
            }
            else
            {
                string visionKey = Touchscreen.current != null ? "Tap VISION" : "Press T (VISION)";
                int left = Mathf.Max(0, 3 - trueHits);
                hud.Hint(round == 0
                    ? $"Hit the TRUE deer {left} times  •  {visionKey} to see golden tracks"
                    : round == 1
                        ? $"Paths cross! ({left} hits left)  •  {visionKey} for golden prints"
                        : "FINAL HIT!  •  Spot green disturbed leaves around the real deer");
            }
            float t = Mathf.Max(0, Time.time - startedRound - (round == 0 ? 3 : 1));
            for (int i = 0; i < Count; i++) if (herd[i].gameObject.activeSelf) MoveDeer(i, Path(i, t), deerSpeed);
            Footprints(deer.position);
            if (round == 2 && Time.time >= nextMist)
            {
                Fx.SpawnGroundDustRing(deer.position, .85f, .65f, new Color(.45f, .72f, .22f));
                Fx.SpawnGroundDustRing(Path(Random.Range(0, Count), t), 3, 1.65f, Violet);
                nextMist = Time.time + 1.35f;
            }
        }

        void OnArrow(Projectile shot, Health target)
        {
            if (!started || IsPlaying || shot.Owner != rama || retry) return;
            if (act == Act.Duel)
            {
                foreach (var mirror in mirrors) if (target == mirror) Dissolve(target);
                return;
            }
            if (act != Act.Hunt || roundWon || shot.ReleaseId < firstArrow) return;
            if (target == deerHealth)
            {
                roundWon = true;
                trueHits = Mathf.Min(3, round + 1);
                int remaining = Mathf.Max(0, 3 - trueHits);
                huntFeedbackText = remaining > 0
                    ? $"<color=#FFE066>✓  TRUE DEER HIT!   ({trueHits} / 3)  •  {remaining} more hit{(remaining == 1 ? "" : "s")}</color>"
                    : "<color=#FFE066>✓  TRUE DEER HIT!   (3 / 3)  •  Illusion broken!</color>";
                huntFeedbackUntil = Time.time + 2.6f;
                if (remaining == 0) revealAt = Time.time + 0.95f;
                hud.Bar($"GOLDEN DEER   •   HITS   {trueHits} / 3", trueHits / 3f);
                if (remaining == 0) GameAudioManager.Instance?.PlayVictoryGong(0.75f);
                else GameAudioManager.Instance?.PlayTempleBell(0.72f);
                Fx.SpawnMandalaPulse(deer.position, Amber, 2.2f, 0.65f);
                EffekseerEffectHelper.Play("InteractableBurst", deer.position, tint: Amber);
                return;
            }
            int i = System.Array.IndexOf(herd, target);
            if (i < 1 || i >= Count || !target.gameObject.activeSelf) return;
            Dissolve(target);
            string vHint = Touchscreen.current != null ? "tap VISION" : "press T";
            huntFeedbackText = $"<color=#FF7E5F>✗  DECOY! Wrong deer  •  {vHint} & follow golden tracks</color>";
            huntFeedbackUntil = Time.time + 2.5f;
            GameAudioManager.Instance?.PlayHeroHit(0.45f);
            attackers.RemoveAll(h => !h || h.IsDefeated);
            if (attackers.Count < 2) Summon(target.transform.position, RaiderRole.Veil, QuestObjectiveId.PursueGoldenDeer);
        }

        void Dissolve(Health h)
        {
            Fx.SpawnGroundDustRing(h.transform.position, 1.8f, .8f, Violet);
            EffekseerEffectHelper.Play("CombatDefeatBurst", h.transform.position + Vector3.up, tint: Violet);
            h.gameObject.SetActive(false);
        }

        void Summon(Vector3 pos, RaiderRole role, QuestObjectiveId id)
        {
            var enemy = Instantiate(quest.RaiderPrefab, pos, Quaternion.identity);
            enemy.GetComponent<RakshasaCombatAI>().SetRole(role, id, false);
            attackers.Add(enemy.GetComponent<Health>());
        }
    }
}
