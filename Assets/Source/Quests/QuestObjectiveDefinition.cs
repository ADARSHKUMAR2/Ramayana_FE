using System;
using UnityEngine;
using Source.Interaction;

namespace Source.Quests
{
    [Serializable]
    public class QuestObjectiveDefinition
    {
        [SerializeField] private QuestObjectiveId _objectiveId;
        [SerializeField, TextArea] private string _description;
        [SerializeField] private ObjectiveCompletionType _completionType;

        public QuestObjectiveId ObjectiveId => _objectiveId;
        public string Description => _description;
        public ObjectiveCompletionType CompletionType => _completionType;
    }

    public enum ObjectiveCompletionType
    {
        Interact,
        DefeatTarget,
        EnterLocation,
        CompletePuzzle,
        StoryEvent
    }
}