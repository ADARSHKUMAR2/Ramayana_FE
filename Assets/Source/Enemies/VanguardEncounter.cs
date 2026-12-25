using System.Collections;
using System.Collections.Generic;
using Source.Combat;
using Source.Interaction;
using Source.Quests;
using UnityEngine;
using static Source.Enemies.RaiderRole;

namespace Source.Enemies
{
    public enum RaiderRole { None, Ember, Veil, Bastion }

    // Owned by the quest so HUD changes and cutscene toggles cannot restart a wave.
    public sealed class VanguardEncounter : MonoBehaviour
    {
        private QuestManager _quest;
        private PlayerCombat _rama;
        private readonly List<Health> _wave = new();
        private QuestObjectiveId _active;
        private bool _introduced;
        public string Hint { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            QuestManager.OnQuestStarted -= Begin;
            QuestManager.OnQuestStarted += Begin;
        }

        private static void Begin(QuestManager quest)
        {
            if (!quest.TryGetComponent(out VanguardEncounter director))
            {
                if (!quest.RaiderPrefab) return;
                director = quest.gameObject.AddComponent<VanguardEncounter>();
            }
            director.StopAllCoroutines();
            foreach (var h in director._wave) if (h) Destroy(h.gameObject);
            director._wave.Clear();
            director.Hint = null;
            director._introduced = false;
            director._active = QuestObjectiveId.None;
            director._quest = quest;
        }

        private void Update()
        {
            if (!_quest || !_quest.RaiderPrefab || _quest.IsCompleted || _active != QuestObjectiveId.None) return;
            var index = _quest.CompletedObjectiveCount;
            if (index >= _quest.TotalObjectiveCount) return;
            var id = _quest.Objectives[index].Id;
            if (id < QuestObjectiveId.DefendAyodhyaRange || id > QuestObjectiveId.BreakExilePursuit) return;
            if (!_rama) _rama = FindAnyObjectByType<PlayerCombat>();
            if (!_rama || !_rama.isActiveAndEnabled || Time.timeScale <= 0) return;
            _active = id;
            StartCoroutine(Fight(id));
        }

        private IEnumerator Fight(QuestObjectiveId id)
        {
            switch (id)
            {
                case QuestObjectiveId.DefendAyodhyaRange:
                    yield return Wave("The range is under attack!   •   Call Vayu", Ember, Ember);
                    yield return Wave("A shadow slips past the gates   •   Watch the violet seal", Veil);
                    break;
                case QuestObjectiveId.SurviveForestAmbush:
                    yield return Wave("Ambush!   •   Guard against firebolts", Veil, Ember);
                    yield return Wave("Flankers   •   Link them with Vajra", Veil, Veil);
                    break;
                case QuestObjectiveId.WinMithilaTrial:
                    yield return Wave("Trial of strength   •   Leave the green circle", Bastion);
                    yield return Wave("Trial of perception   •   Strike when they reappear", Veil, Ember, Veil);
                    break;
                case QuestObjectiveId.BreakExilePursuit:
                    yield return Wave("The pursuit   •   Break their formation", Ember, Ember, Veil);
                    yield return Wave("Last stand   •   Guard the crossing", Bastion, Veil);
                    break;
            }
            Hint = null;
            _active = QuestObjectiveId.None;
            _quest.CompleteObjective(id);
        }

        private IEnumerator Wave(string hint, params RaiderRole[] roles)
        {
            Hint = hint;
            yield return new WaitForSeconds(1.1f);
            var player = _rama.transform;
            var vfx = DivineCombatVfxRuntime.Instance;
            for (int i = 0; i < roles.Length; i++)
            {
                float angle = (i - (roles.Length - 1) * .5f) * (_active == QuestObjectiveId.SurviveForestAmbush ? 82 : _active == QuestObjectiveId.DefendAyodhyaRange ? 22 : 36);
                Vector3 spot;
                int tries = 0;
                while (!FindOpening(player, angle, _active == QuestObjectiveId.DefendAyodhyaRange ? 9 : 11, out spot))
                {
                    if (++tries >= 10) Hint = "Move into open ground to confront the raiders";
                    yield return new WaitForSeconds(.3f);
                }
                vfx.SpawnMandalaPulse(spot, RakshasaCombatAI.Tint(roles[i]), 2.6f, .85f);
                yield return new WaitForSeconds(.45f);
                var enemy = Instantiate(_quest.RaiderPrefab, spot, Quaternion.LookRotation(Vector3.ProjectOnPlane(player.position - spot, Vector3.up)));
                enemy.GetComponent<RakshasaCombatAI>().SetRole(roles[i], _active, !_introduced);
                _introduced = true;
                _wave.Add(enemy.GetComponent<Health>());
                vfx.SpawnGroundDustRing(spot, 1.8f);
            }

            int previous = 0;
            while (true)
            {
                _wave.RemoveAll(h => !h || h.IsDefeated);
                if (_wave.Count == 0) break;
                if (_wave.Count != previous)
                {
                    previous = _wave.Count;
                    Hint = hint + "   •   " + previous + " left";
                }
                yield return null;
            }
            yield return new WaitForSeconds(.7f);
        }

        // Probe multiple bearings and shorter radii before placing anyone near walls or trees.
        public static bool FindOpening(Transform player, float bearing, float range, out Vector3 spot, bool shrine = false)
        {
            Vector3 from = player.position;
            for (int ring = 0; ring < 3; ring++)
            for (int n = 0; n < 16; n++)
            {
                float offset = n % 2 == 0 ? n * 11.25f : -(n+1) * 11.25f;
                var dir = Quaternion.Euler(0, bearing + offset, 0) * player.forward;
                Vector3 point = from + dir * (range * (1 - ring * .31f));
                if (!Physics.Raycast(point + Vector3.up * 2, Vector3.down, out var hit, 4, ~0, QueryTriggerInteraction.Ignore)
                    || hit.normal.y < .82f || hit.collider.GetComponentInParent<Health>()) continue;
                if (shrine)
                {
                    if (Mathf.Abs(hit.point.y - from.y) > .7f || hit.normal.y < .96f ||
                        (hit.point - from).sqrMagnitude < 16) continue;
                    if (Physics.CheckBox(hit.point + Vector3.up * 1.35f, new Vector3(1,1.16f,1),
                        Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)) continue;
                    bool supported = true;
                    for (int edge = 0; edge < 8; edge++)
                    {
                        Vector3 test = hit.point + Quaternion.Euler(0,45*edge,0)*Vector3.forward*.92f;
                        if (Physics.Raycast(test + Vector3.up*.18f,Vector3.down,.34f,~0,QueryTriggerInteraction.Ignore)) continue;
                        supported = false;
                        break;
                    }
                    if (!supported) continue;
                }
                spot = hit.point + Vector3.up * (shrine ? .005f : .06f);
                if (Physics.CheckCapsule(spot + Vector3.up * .6f, spot + Vector3.up * 2.15f, .51f, ~0, QueryTriggerInteraction.Ignore)) continue;
                if (!Physics.Linecast(from + Vector3.up, spot + Vector3.up, ~0, QueryTriggerInteraction.Ignore)) return true;
            }
            spot = default;
            return false;
        }
    }
}
