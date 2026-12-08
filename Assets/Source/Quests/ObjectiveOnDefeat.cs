using UnityEngine;
using Source.Combat;
using Source.Interaction;

namespace Source.Quests
{
    public class ObjectiveOnDefeat : MonoBehaviour
    {
        [SerializeField] private Health _healthComponent;
        [SerializeField] private QuestManager _questManagerComponent;
        [SerializeField] private QuestObjectiveId _objectiveId = QuestObjectiveId.DefeatForestHostile;

        private bool _hasTriggered;

        private void Awake()
        {
            if (_healthComponent == null) _healthComponent = GetComponent<Health>();
            if (_questManagerComponent == null) _questManagerComponent = FindAnyObjectByType<QuestManager>();
        }

        private void OnEnable()
        {
            Health.OnDefeated += HandleHealthDefeated;
            QuestManager.OnObjectiveProgressChanged += HandleObjectiveProgressChanged;
        }

        private void OnDisable()
        {
            Health.OnDefeated -= HandleHealthDefeated;
            QuestManager.OnObjectiveProgressChanged -= HandleObjectiveProgressChanged;
        }

        private void HandleHealthDefeated(Health defeatedHealth)
        {
            if (_hasTriggered || defeatedHealth == null) return;
            if (_healthComponent != null && defeatedHealth != _healthComponent) return;

            TryCompleteObjective();
        }

        private void HandleObjectiveProgressChanged(QuestManager questManager, int completedCount, int totalCount)
        {
            if (_hasTriggered || _healthComponent == null || !_healthComponent.IsDefeated) return;
            if (_questManagerComponent != null && questManager != _questManagerComponent) return;

            TryCompleteObjective();
        }

        private void TryCompleteObjective()
        {
            if (_hasTriggered) return;
            if (_questManagerComponent == null) _questManagerComponent = FindAnyObjectByType<QuestManager>();
            if (_questManagerComponent == null || !_questManagerComponent.IsObjectiveCurrentlyActive(_objectiveId)) return;

            _hasTriggered = true;
            _questManagerComponent.CompleteObjective(_objectiveId);
        }
    }
}
