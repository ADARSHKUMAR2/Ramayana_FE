using UnityEngine;

namespace Source.Quests
{
    [CreateAssetMenu(fileName = "ChapterDefinition", menuName = "Project Ayodhya/Story/Chapter Definition")]
    public class ChapterDefinition : ScriptableObject
    {
        [SerializeField] private string _chapterId;
        [SerializeField] private int _chapterNumber = 1;
        [SerializeField] private string _title;
        [SerializeField, TextArea] private string _synopsis;
        [SerializeField, TextArea] private string _completionSummary;
        [SerializeField] private Sprite _chapterImage;
        [SerializeField] private QuestDefinition[] _mainQuests;
        [SerializeField] private QuestDefinition[] _optionalQuests;

        public string ChapterId => _chapterId;
        public int ChapterNumber => _chapterNumber;
        public string Title => _title;
        public string Synopsis => _synopsis;
        public string CompletionSummary => string.IsNullOrWhiteSpace(_completionSummary)
            ? "Chapter complete. Your journey continues."
            : _completionSummary;
        public Sprite ChapterImage => _chapterImage;
        public QuestDefinition[] MainQuests => _mainQuests;
        public QuestDefinition[] OptionalQuests => _optionalQuests;
    }
}