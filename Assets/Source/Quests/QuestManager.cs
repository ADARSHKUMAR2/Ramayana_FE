using System;
using UnityEngine;
using UnityEngine.Events;
using Source.Interaction;

namespace Source.Quests
{
    public enum ObjectiveStatus
    {
        Incomplete,
        Complete,
        Locked
    }

    [Serializable]
    public struct ObjectiveDefinition
    {
        [SerializeField] private QuestObjectiveId _id;
        [SerializeField] private string _description;
        [SerializeField] private ObjectiveStatus _status;

        public QuestObjectiveId Id => _id;
        public string Description => _description;
        public ObjectiveStatus Status => _status;

        public ObjectiveDefinition WithStatus(ObjectiveStatus status)
        {
            ObjectiveDefinition result = this;
            result._status = status;
            return result;
        }

        public static ObjectiveDefinition FromDefinition(QuestObjectiveDefinition definition)
        {
            return new ObjectiveDefinition
            {
                _id = definition.ObjectiveId,
                _description = definition.Description,
                _status = ObjectiveStatus.Locked
            };
        }
    }

    public class QuestManager : MonoBehaviour
    {
        public static event UnityAction<QuestManager> OnQuestStarted;
        public static event UnityAction<QuestManager, QuestObjectiveId> OnObjectiveCompleted;
        public static event UnityAction<QuestManager, int, int> OnObjectiveProgressChanged;
        public static event UnityAction<QuestManager> OnQuestCompleted;
        public static event UnityAction<int> OnCompletedQuestCountChanged;

        private static int _completedQuestCount;
        public static int CompletedQuestCount => _completedQuestCount;

        public static void RaiseQuestStarted(QuestManager questManager) => OnQuestStarted?.Invoke(questManager);
        public static void RaiseObjectiveCompleted(QuestManager questManager, QuestObjectiveId objectiveId) => OnObjectiveCompleted?.Invoke(questManager, objectiveId);
        public static void RaiseObjectiveProgressChanged(QuestManager questManager, int completedCount, int totalCount) => OnObjectiveProgressChanged?.Invoke(questManager, completedCount, totalCount);
        public static void RaiseQuestCompleted(QuestManager questManager) => OnQuestCompleted?.Invoke(questManager);
        public static void RaiseCompletedQuestCountChanged(int completedQuestCount) => OnCompletedQuestCountChanged?.Invoke(completedQuestCount);

        [Header("Data-Driven Quest (optional during migration)")]
        [SerializeField] private QuestDefinition _questDefinition;

        [Header("Quest Definition")]
        [SerializeField] private string _questTitle = "The Disturbance in the Forest";
        [SerializeField] private ObjectiveDefinition[] _objectives;

        public GameObject RaiderPrefab => _questDefinition ? _questDefinition.RaiderPrefab : null;
        public string QuestTitle => _questDefinition != null ? _questDefinition.Title : _questTitle;
        public ObjectiveDefinition[] Objectives => _objectives;
        public bool IsCompleted { get; private set; }
        public int CompletedObjectiveCount { get; private set; }
        public int TotalObjectiveCount => _objectives != null ? _objectives.Length : 0;
        private bool _hasCountedCompletion;

        private void Start()
        {
            BeginQuest();
        }

        private void OnEnable()
        {
            Interactable.OnInteracted += OnInteractableInteracted;
            DialogueSequenceInteractable.OnDialogueSequenceCompleted += OnDialogueSequenceCompleted;
            PinakaBowChallengeController.OnPinakaChallengeCompleted += CompleteObjective;
        }

        private void OnDisable()
        {
            Interactable.OnInteracted -= OnInteractableInteracted;
            DialogueSequenceInteractable.OnDialogueSequenceCompleted -= OnDialogueSequenceCompleted;
            PinakaBowChallengeController.OnPinakaChallengeCompleted -= CompleteObjective;
        }

        public void BeginQuest()
        {
            BeginQuest(_questDefinition);
        }

        public void BeginQuest(QuestDefinition questDefinition)
        {
            _questDefinition = questDefinition;
            SyncObjectivesFromDefinition();

            if (IsCompleted && _hasCountedCompletion)
            {
                _completedQuestCount = Mathf.Max(0, _completedQuestCount - 1);
                _hasCountedCompletion = false;
                RaiseCompletedQuestCountChanged(_completedQuestCount);
            }

            IsCompleted = false;
            CompletedObjectiveCount = 0;
            ResetObjectiveStatuses();
            RefreshInteractableAvailability();
            RaiseQuestStarted(this);
            RaiseObjectiveProgressChanged(this, CompletedObjectiveCount, TotalObjectiveCount);
        }

        public void SetQuestDefinition(QuestDefinition questDefinition)
        {
            _questDefinition = questDefinition;
        }

        public void CompleteObjective(QuestObjectiveId objectiveId)
        {
            if (IsCompleted) return;
            if (_objectives == null || _objectives.Length == 0) return;
            if (objectiveId == QuestObjectiveId.None) return;

            int index = FindObjectiveIndex(objectiveId);
            if (index < 0) return;

            ObjectiveDefinition current = _objectives[index];
            if (current.Status != ObjectiveStatus.Incomplete) return;

            _objectives[index] = current.WithStatus(ObjectiveStatus.Complete);
            CompletedObjectiveCount++;

            UnlockNextObjective(index);
            RefreshInteractableAvailability();

            RaiseObjectiveCompleted(this, objectiveId);
            RaiseObjectiveProgressChanged(this, CompletedObjectiveCount, TotalObjectiveCount);
            TryCompleteQuest();
        }

        public string GetCurrentObjectiveDescription()
        {
            if (IsCompleted) return "Quest complete";

            for (int i = 0; i < _objectives.Length; i++)
            {
                if (_objectives[i].Status == ObjectiveStatus.Incomplete) return _objectives[i].Description;
            }

            return "Find the next objective";
        }

        public bool IsObjectiveCurrentlyActive(QuestObjectiveId objectiveId)
        {
            return !IsCompleted && IsObjectiveActive(objectiveId);
        }

        public float GetCompletionProgress()
        {
            if (_objectives == null || _objectives.Length == 0) return 0f;
            return (float)CompletedObjectiveCount / _objectives.Length;
        }

        private void TryCompleteQuest()
        {
            if (_objectives == null || _objectives.Length == 0) return;

            for (int i = 0; i < _objectives.Length; i++)
            {
                if (_objectives[i].Status != ObjectiveStatus.Complete) return;
            }

            IsCompleted = true;
            RefreshInteractableAvailability();
            if (!_hasCountedCompletion)
            {
                _hasCountedCompletion = true;
                _completedQuestCount++;
                RaiseCompletedQuestCountChanged(_completedQuestCount);
            }

            RaiseQuestCompleted(this);
        }

        private void UnlockNextObjective(int completedIndex)
        {
            int nextIndex = completedIndex + 1;
            if (nextIndex >= _objectives.Length) return;
            if (_objectives[nextIndex].Status != ObjectiveStatus.Locked) return;

            _objectives[nextIndex] = _objectives[nextIndex].WithStatus(ObjectiveStatus.Incomplete);
        }

        private void OnInteractableInteracted(Interactable interactable)
        {
            if (interactable == null || !interactable.AutoCompleteObjectiveOnInteract) return;
            CompleteObjective(interactable.ObjectiveId);
        }

        private void OnDialogueSequenceCompleted(DialogueSequenceInteractable dialogueInteractable)
        {
            if (dialogueInteractable == null || !dialogueInteractable.CompleteObjectiveWhenFinished) return;
            CompleteObjective(dialogueInteractable.ObjectiveId);
        }

        private void RefreshInteractableAvailability()
        {
            Interactable[] interactables = FindObjectsByType<Interactable>(FindObjectsSortMode.None);

            for (int index = 0; index < interactables.Length; index++)
            {
                Interactable interactable = interactables[index];
                if (interactable.Availability == InteractionAvailability.AlwaysAvailable) continue;

                bool objectiveIsActive = !IsCompleted && IsObjectiveActive(interactable.ObjectiveId);
                interactable.SetQuestAvailability(objectiveIsActive);
            }
        }

        private bool IsObjectiveActive(QuestObjectiveId objectiveId)
        {
            if (objectiveId == QuestObjectiveId.None || _objectives == null) return false;

            int objectiveIndex = FindObjectiveIndex(objectiveId);
            return objectiveIndex >= 0 && _objectives[objectiveIndex].Status == ObjectiveStatus.Incomplete;
        }

        private int FindObjectiveIndex(QuestObjectiveId objectiveId)
        {
            if (_objectives == null) return -1;

            for (int i = 0; i < _objectives.Length; i++)
            {
                if (_objectives[i].Id == objectiveId) return i;
            }

            return -1;
        }

        private void ResetObjectiveStatuses()
        {
            if (_objectives == null) return;

            for (int i = 0; i < _objectives.Length; i++)
            {
                ObjectiveStatus initialStatus = i == 0 ? ObjectiveStatus.Incomplete : ObjectiveStatus.Locked;
                _objectives[i] = _objectives[i].WithStatus(initialStatus);
            }
        }

        private void SyncObjectivesFromDefinition()
        {
            if (_questDefinition == null || _questDefinition.Objectives == null) return;

            QuestObjectiveDefinition[] definitions = _questDefinition.Objectives;
            _objectives = new ObjectiveDefinition[definitions.Length];

            for (int index = 0; index < definitions.Length; index++)
            {
                _objectives[index] = ObjectiveDefinition.FromDefinition(definitions[index]);
            }
        }

        private void OnValidate()
        {
            if (_objectives == null) return;

            for (int i = 0; i < _objectives.Length; i++)
            {
                ObjectiveDefinition objective = _objectives[i];
                if (objective.Status == ObjectiveStatus.Locked)
                {
                    _objectives[i] = objective.WithStatus(i == 0 ? ObjectiveStatus.Incomplete : ObjectiveStatus.Locked);
                }
            }
        }
    }
}