using UnityEngine;

namespace Source.Quests
{
    [CreateAssetMenu(fileName = "QuestDefinition", menuName = "Project Ayodhya/Story/Quest Definition")]
    public class QuestDefinition : ScriptableObject
    {
        [SerializeField] private string _questId;
        [SerializeField] private string _title;
        [SerializeField, TextArea] private string _summary;
        [SerializeField] private string _sceneName;
        [SerializeField] private QuestObjectiveDefinition[] _objectives;
        [SerializeField] private QuestDefinition[] _prerequisiteQuests;

        [SerializeField] private GameObject _raiderPrefab;
        public GameObject RaiderPrefab => _raiderPrefab;

        public string QuestId => _questId;
        public string Title => _title;
        public string Summary => _summary;
        public string SceneName => _sceneName;
        public QuestObjectiveDefinition[] Objectives => _objectives;
        public QuestDefinition[] PrerequisiteQuests => _prerequisiteQuests;
    }
}