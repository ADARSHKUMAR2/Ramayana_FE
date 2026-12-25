using System.Collections;
using UnityEngine;
using Source.Interaction;
using Source.Enemies;
using Source.Player;

namespace Source.UI
{
    public partial class Chapter6DeceptionController
    {
        Collider home;
        Transform trunk, feathers;

        void GateTestimony(Source.Quests.QuestManager source, QuestObjectiveId id)
        {
            if (source == quest && id == QuestObjectiveId.FollowAbductionTrail && testimony)
                testimony.SetQuestAvailability(featherFound);
        }

        void ScatterFeathers()
        {
            feathers = new GameObject("Broken flight feathers").transform;
            feathers.position = Vector3.Lerp(ornaments.position, jatayu.position, .56f);
            for (int i = 0; i < 6; i++)
            {
                var obj = new GameObject("Quill");
                obj.transform.SetParent(feathers, false);
                obj.transform.localPosition = new Vector3(Mathf.Sin(i * 3.8f), .11f, i * .48f - 1.3f);
                obj.transform.localRotation = Quaternion.Euler(0, i * 137, 0);
                var plume = Fx.CreateGlowingBeamLine(obj, .23f, new Color(.48f, .24f, .09f), Amber);
                plume.useWorldSpace = false;
                plume.positionCount = 5;
                plume.widthCurve = new AnimationCurve(new Keyframe(0, .08f), new Keyframe(.2f, .14f),
                    new Keyframe(.34f, .8f), new Keyframe(.62f, 1), new Keyframe(1, .02f));
                for (int j = 0; j < 5; j++) plume.SetPosition(j, new Vector3(.009f * j * j, 0, j * .18f));
            }
        }
        DialogueSequenceInteractable testimony;
        float pulse;
        bool featherFound;

        void StartReturn()
        {
            act = Act.Returning;
            SavePoint();
            home = GameObject.Find("Return_To_Hermitage").GetComponent<Collider>();
            home.enabled = false;
            if (!trunk)
            {
                var tree = GameObject.Find("LogTrunk_N");
                if (tree)
                {
                    trunk = Instantiate(tree.transform, new Vector3(4, .48f, 21), Quaternion.Euler(0, 18, 90));
                    trunk.localScale = new Vector3(.86f, 3.4f, .86f);
                    if (!trunk.GetComponent<Collider>()) trunk.gameObject.AddComponent<CapsuleCollider>();
                }
            }
            // Keep a clear gap even if Rama ended the duel right on the forest trail.
            float z = rama.position.z > 26 ? 22 : 29;
            Summon(new Vector3(1, .1f, z), RaiderRole.Ember, QuestObjectiveId.ReturnToEmptyHermitage);
            Summon(new Vector3(3, .1f, z), RaiderRole.Veil, QuestObjectiveId.ReturnToEmptyHermitage);
            Summon(new Vector3(5, .1f, z), RaiderRole.Ember, QuestObjectiveId.ReturnToEmptyHermitage);
        }

        void ReturnFight()
        {
            hud.Hint("Break the rearguard  •  Use Vayu against the group");
            foreach (var h in attackers) if (h && !h.IsDefeated) return;
            ClearShots();
            home.enabled = true;
            act = Act.Trail;
            nextVision = 0;
            ScatterFeathers();
            testimony = jatayu.GetComponent<DialogueSequenceInteractable>();
            testimony.BeforeCompletion = done => StartCoroutine(Farewell(done));
            if (home.bounds.Contains(rama.position + Vector3.up))
                quest.CompleteObjective(QuestObjectiveId.ReturnToEmptyHermitage);
        }

        void Trail()
        {
            bool returning = quest.IsObjectiveCurrentlyActive(QuestObjectiveId.ReturnToEmptyHermitage);
            bool last = quest.IsObjectiveCurrentlyActive(QuestObjectiveId.HearJatayuTestimony);
            Vector3 feather = feathers.position;
            if (last)
            {
                if (Vision && Vector3.Distance(rama.position, feather) < 8) featherFound = true;
                testimony.SetQuestAvailability(featherFound);
            }
            Vector3 goal = returning ? home.transform.position : last ? (featherFound ? jatayu.position : feather) : ornaments.position;
            hud.Hint(returning ? "Follow the path back to the hut" : !last ? "Inspect Sita’s ornaments south of the hut" :
                featherFound ? "Follow the feathers to Jatayu" : "Scan the broken feathers halfway to Jatayu");
            if (Vision)
            {
                for (int i = 0; i < tracks.Length; i++)
                {
                    var p = Vector3.Lerp(rama.position, goal, (i + 1f) / tracks.Length);
                    prints[i].transform.position = new Vector3(p.x, .18f, p.z);
                    prints[i].enabled = true;
                }
            }
            else foreach (var line in prints) line.enabled = false;
            if (Time.time < pulse) return;
            pulse = Time.time + 1.5f;
            Fx.SpawnMandalaPulse(goal, Amber, 2, 1.3f);
            if (last && !featherFound)
                EffekseerEffectHelper.Play("InteractableBurst", feather, tint: Amber);
        }

        IEnumerator Farewell(System.Action finish)
        {
            if (act == Act.Finished) yield break;
            act = Act.Finished;
            hud.Hide();
            foreach (var line in prints) line.enabled = false;
            BeginFilm();
            caption.text = "THE SOUTHERN HORIZON\nRama honours Jatayu. Beyond the forest, Lanka awaits.";
            FaceHorizontal(rama, jatayu.position - rama.position);
            for (float t = 0; t < 6; t += FilmStep)
            {
                float u = Mathf.SmoothStep(0, 1, t / 6);
                FrameCamera(Vector3.Lerp(rama.position + Vector3.up * 1.6f, jatayu.position + Vector3.back * 14 + Vector3.up * 4, u),
                    Vector3.Lerp(rama.forward * 2 + rama.right, new Vector3(0, 7, 20), u));
                yield return null;
            }
            EndFilm();
            finish();
        }
    }
}
