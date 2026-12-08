using UnityEngine;
using UnityEngine.Events;

namespace Source.Quests
{
    public class CampaignProgressionManager : MonoBehaviour
    {
        private static CampaignDefinition _pendingCampaignDefinition;
        private static int _pendingChapterIndex = -1;

        public static event UnityAction<ChapterDefinition> OnChapterStarted;
        public static event UnityAction<QuestDefinition> OnCampaignQuestStarted;
        public static event UnityAction OnCampaignCompleted;

        public static void RaiseChapterStarted(ChapterDefinition chapterDefinition) => OnChapterStarted?.Invoke(chapterDefinition);
        public static void RaiseCampaignQuestStarted(QuestDefinition questDefinition) => OnCampaignQuestStarted?.Invoke(questDefinition);
        public static void RaiseCampaignCompleted() => OnCampaignCompleted?.Invoke();

        [SerializeField] private CampaignDefinition _campaignDefinition;
        [SerializeField] private QuestManager _questManagerComponent;
        [SerializeField] private bool _startCampaignOnEnable = true;

        public CampaignDefinition Campaign => _campaignDefinition;
        public ChapterDefinition CurrentChapter { get; private set; }
        public QuestDefinition CurrentQuest { get; private set; }
        public int CurrentChapterIndex { get; private set; } = -1;
        public int CurrentQuestIndex { get; private set; } = -1;
        public bool IsCampaignCompleted { get; private set; }

        private void Awake()
        {
            if (_questManagerComponent == null)
            {
                _questManagerComponent = FindAnyObjectByType<QuestManager>();
            }
        }

        private void OnEnable()
        {
            QuestManager.OnQuestCompleted += OnQuestCompleted;
        }

        private void OnDisable()
        {
            QuestManager.OnQuestCompleted -= OnQuestCompleted;
        }

        private void Start()
        {
            if (_startCampaignOnEnable)
            {
                if (_pendingCampaignDefinition == _campaignDefinition && _pendingChapterIndex >= 0)
                {
                    int chapterIndex = _pendingChapterIndex;
                    _pendingCampaignDefinition = null;
                    _pendingChapterIndex = -1;
                    StartChapter(chapterIndex);
                    return;
                }

                StartCampaign();
            }
        }

        public static void RequestChapterStart(CampaignDefinition campaignDefinition, int chapterIndex)
        {
            _pendingCampaignDefinition = campaignDefinition;
            _pendingChapterIndex = chapterIndex;
        }

        public void StartCampaign()
        {
            if (_campaignDefinition == null)
            {
                Debug.LogError("CampaignProgressionManager requires a CampaignDefinition asset.", this);
                return;
            }

            if (_questManagerComponent == null)
            {
                Debug.LogError("CampaignProgressionManager requires an active QuestManager in the scene.", this);
                return;
            }

            IsCampaignCompleted = false;
            CurrentChapterIndex = -1;
            CurrentQuestIndex = -1;
            StartNextMainQuest();
        }

        public void StartChapter(int chapterIndex)
        {
            if (_campaignDefinition == null) return;
            if (_questManagerComponent == null) return;

            ChapterDefinition[] chapters = _campaignDefinition.Chapters;
            if (chapters == null || chapterIndex < 0 || chapterIndex >= chapters.Length) return;

            ChapterDefinition chapter = chapters[chapterIndex];
            if (chapter == null || chapter.MainQuests == null || chapter.MainQuests.Length == 0) return;

            CurrentChapterIndex = chapterIndex;
            CurrentQuestIndex = 0;
            CurrentChapter = chapter;
            CurrentQuest = chapter.MainQuests[0];
            IsCampaignCompleted = false;
            ChapterProgressSave.UnlockChapter(chapter, chapterIndex);

            RaiseChapterStarted(CurrentChapter);
            _questManagerComponent.BeginQuest(CurrentQuest);
            RaiseCampaignQuestStarted(CurrentQuest);
        }

        private void OnQuestCompleted(QuestManager questManager)
        {
            if (questManager != _questManagerComponent) return;
            if (IsCampaignCompleted) return;

            StartNextMainQuest();
        }

        private void StartNextMainQuest()
        {
            ChapterDefinition[] chapters = _campaignDefinition.Chapters;
            if (chapters == null || chapters.Length == 0)
            {
                CompleteCampaign();
                return;
            }

            bool isFirstQuest = CurrentChapterIndex < 0;
            int nextChapterIndex = isFirstQuest ? 0 : CurrentChapterIndex;
            int nextQuestIndex = isFirstQuest ? 0 : CurrentQuestIndex + 1;

            while (nextChapterIndex < chapters.Length)
            {
                ChapterDefinition chapter = chapters[nextChapterIndex];
                if (chapter == null)
                {
                    nextChapterIndex++;
                    nextQuestIndex = 0;
                    continue;
                }

                QuestDefinition[] mainQuests = chapter.MainQuests;
                if (mainQuests != null && nextQuestIndex < mainQuests.Length)
                {
                    QuestDefinition nextQuest = mainQuests[nextQuestIndex];
                    if (nextQuest == null)
                    {
                        nextQuestIndex++;
                        continue;
                    }

                    bool chapterChanged = nextChapterIndex != CurrentChapterIndex;
                    if (chapterChanged)
                    {
                        if (CurrentChapterIndex >= 0 && CurrentChapter != null)
                        {
                            ChapterProgressSave.MarkChapterCompleted(CurrentChapter, CurrentChapterIndex);
                        }

                        ChapterProgressSave.UnlockChapter(chapter, nextChapterIndex);
                    }

                    CurrentChapterIndex = nextChapterIndex;
                    CurrentQuestIndex = nextQuestIndex;
                    CurrentChapter = chapter;
                    CurrentQuest = nextQuest;

                    if (chapterChanged)
                    {
                        RaiseChapterStarted(CurrentChapter);
                    }

                    _questManagerComponent.BeginQuest(CurrentQuest);
                    RaiseCampaignQuestStarted(CurrentQuest);
                    return;
                }

                nextChapterIndex++;
                nextQuestIndex = 0;
            }

            CompleteCampaign();
        }

        private void CompleteCampaign()
        {
            if (CurrentChapterIndex >= 0 && CurrentChapter != null)
            {
                ChapterProgressSave.MarkChapterCompleted(CurrentChapter, CurrentChapterIndex);
            }

            IsCampaignCompleted = true;
            CurrentChapter = null;
            CurrentQuest = null;
            RaiseCampaignCompleted();
            Debug.Log("Campaign completed: " + _campaignDefinition.Title, this);
        }
    }
}