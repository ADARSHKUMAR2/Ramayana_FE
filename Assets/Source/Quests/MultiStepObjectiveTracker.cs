using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using Source.Combat;
using Source.Interaction;

namespace Source.Quests
{
    public enum MultiStepSourceMode
    {
        DialogueSequence = 0,
        ArcheryTargets = 1
    }

    public class MultiStepObjectiveTracker : MonoBehaviour
    {
        public static event UnityAction<string> OnStatusNotification;
        public static void RaiseStatusNotification(string message) => OnStatusNotification?.Invoke(message);

        [Header("Objective Binding")]
        [SerializeField] private QuestManager _questManagerComponent;
        [SerializeField] private QuestObjectiveId _objectiveId = QuestObjectiveId.SpeakWithRoyalHousehold;
        [SerializeField] private MultiStepSourceMode _sourceMode = MultiStepSourceMode.DialogueSequence;
        [SerializeField, Min(1)] private int _requiredCount = 2;
        [SerializeField] private string _progressLabelFormat = "Royal Court Spoken: {0} / {1}";

        public int CompletedCount => _completedKeys.Count;
        public int RequiredCount => _requiredCount;

        private readonly HashSet<string> _completedKeys = new HashSet<string>();

        private void Awake()
        {
            if (_questManagerComponent == null)
            {
                _questManagerComponent = FindAnyObjectByType<QuestManager>();
            }
        }

        private void OnEnable()
        {
            DialogueSequenceInteractable.OnDialogueSequenceCompleted += OnDialogueSequenceCompleted;
            ArcheryTrainingTarget.OnTargetHit += OnArcheryTargetHit;
        }

        private void OnDisable()
        {
            DialogueSequenceInteractable.OnDialogueSequenceCompleted -= OnDialogueSequenceCompleted;
            ArcheryTrainingTarget.OnTargetHit -= OnArcheryTargetHit;
        }

        private void OnDialogueSequenceCompleted(DialogueSequenceInteractable dialogueInteractable)
        {
            if (dialogueInteractable == null) return;

            if (dialogueInteractable.ObjectiveId == _objectiveId && dialogueInteractable.CompleteObjectiveWhenFinished)
            {
                EnsureQuestManager();
                if (_questManagerComponent != null && _questManagerComponent.IsObjectiveCurrentlyActive(_objectiveId))
                {
                    _questManagerComponent.CompleteObjective(_objectiveId);
                }
                return;
            }

            if (_sourceMode != MultiStepSourceMode.DialogueSequence) return;
            if (dialogueInteractable.ObjectiveId != _objectiveId) return;

            string key = string.IsNullOrWhiteSpace(dialogueInteractable.StepId)
                ? dialogueInteractable.name
                : dialogueInteractable.StepId;
            RecordStep(key);
        }

        private void OnArcheryTargetHit(ArcheryTrainingTarget target)
        {
            if (_sourceMode != MultiStepSourceMode.ArcheryTargets || target == null) return;
            RecordStep(target.TargetId);
        }

        private void RecordStep(string stepKey)
        {
            EnsureQuestManager();
            if (_questManagerComponent == null || !_questManagerComponent.IsObjectiveCurrentlyActive(_objectiveId)) return;
            if (!_completedKeys.Add(stepKey)) return;

            int count = Mathf.Min(_completedKeys.Count, _requiredCount);
            if (!string.IsNullOrWhiteSpace(_progressLabelFormat))
            {
                RaiseStatusNotification(string.Format(_progressLabelFormat, count, _requiredCount));
            }

            if (_completedKeys.Count >= _requiredCount)
            {
                _questManagerComponent.CompleteObjective(_objectiveId);
            }
        }

        private void EnsureQuestManager()
        {
            if (_questManagerComponent == null)
            {
                _questManagerComponent = FindAnyObjectByType<QuestManager>();
            }
        }
    }
}
