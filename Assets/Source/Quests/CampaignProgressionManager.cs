using Source.Combat;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

namespace Source.Quests
{
    public class CampaignProgressionManager : MonoBehaviour
    {
        private static CampaignDefinition _pendingCampaignDefinition;
        private static int _pendingChapterIndex = -1;

        public static event UnityAction<ChapterDefinition> OnChapterStarted;
        public static event UnityAction<ChapterDefinition, ChapterDefinition> OnChapterCompleted;
        public static event UnityAction<QuestDefinition> OnCampaignQuestStarted;
        public static event UnityAction OnCampaignCompleted;

        public static void RaiseChapterStarted(ChapterDefinition chapterDefinition)
        {
            ChapterMastery.Begin(chapterDefinition ? chapterDefinition.ChapterNumber : 0);
            OnChapterStarted?.Invoke(chapterDefinition);
        }
        public static void RaiseChapterCompleted(ChapterDefinition completedChapter, ChapterDefinition nextChapter) => OnChapterCompleted?.Invoke(completedChapter, nextChapter);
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
        public ChapterDefinition NextChapter { get; private set; }
        public int HostilesDefeated { get; private set; }
        private void RecordDefeat(Health target)
        {
            if (CurrentChapter && !IsWaitingForChapterContinue && target && target.gameObject.scene == gameObject.scene &&
                target.GetComponent<IRecoveryEnemy>() != null) HostilesDefeated++;
        }

        public int LastPunyaAward { get; private set; }
        public int RunSeals { get; private set; }
        public bool NewGold { get; private set; }
        public float ChapterStartedAt { get; private set; }
        public bool IsWaitingForChapterContinue { get; private set; }

        private void Awake()
        {
            DivineAstras.Equipped = AstraProgress.Selected(_campaignDefinition);
            if (_questManagerComponent == null)
            {
                _questManagerComponent = FindAnyObjectByType<QuestManager>();
            }
        }

        private void OnEnable()
        {
            Health.OnDefeated += RecordDefeat;
            QuestManager.OnQuestCompleted += OnQuestCompleted;
        }

        private void OnDisable()
        {
            Health.OnDefeated -= RecordDefeat;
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

                int sceneMatchIndex = FindChapterIndexForActiveScene();
                if (sceneMatchIndex >= 0)
                {
                    StartChapter(sceneMatchIndex);
                    return;
                }

                StartCampaign();
            }
        }

        public static void RequestChapterStart(CampaignDefinition campaignDefinition, int chapterIndex)
        {
            if (CampaignPurchase.RequiresPurchase(chapterIndex)) return;
            _pendingCampaignDefinition = campaignDefinition;
            _pendingChapterIndex = chapterIndex;
        }

        public void PrepareReplayCurrentChapter()
        {
            if (_campaignDefinition == null || CurrentChapterIndex < 0) return;

            RequestChapterStart(_campaignDefinition, CurrentChapterIndex);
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
            IsWaitingForChapterContinue = false;
            CurrentChapterIndex = -1;
            CurrentQuestIndex = -1;
            StartNextMainQuest();
        }

        public void StartChapter(int chapterIndex)
        {
            if (CampaignPurchase.RequiresPurchase(chapterIndex)) return;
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
            NextChapter = null;
            IsCampaignCompleted = false;
            IsWaitingForChapterContinue = false;
            ChapterProgressSave.UnlockChapter(chapter, chapterIndex);

            HostilesDefeated = 0;
            ChapterStartedAt = Time.time;
            LastPunyaAward = 0;
            RaiseChapterStarted(CurrentChapter);
            _questManagerComponent.BeginQuest(CurrentQuest);
            RaiseCampaignQuestStarted(CurrentQuest);
        }

        private void OnQuestCompleted(QuestManager questManager)
        {
            if (questManager != _questManagerComponent) return;
            if (IsCampaignCompleted) return;
            if (IsWaitingForChapterContinue) return;

            StartNextQuestInCurrentChapter();
        }

        private void StartNextQuestInCurrentChapter()
        {
            if (CurrentChapter == null)
            {
                StartNextMainQuest();
                return;
            }

            QuestDefinition[] mainQuests = CurrentChapter.MainQuests;
            int nextQuestIndex = CurrentQuestIndex + 1;
            while (mainQuests != null && nextQuestIndex < mainQuests.Length && mainQuests[nextQuestIndex] == null)
            {
                nextQuestIndex++;
            }

            if (mainQuests != null && nextQuestIndex < mainQuests.Length)
            {
                CurrentQuestIndex = nextQuestIndex;
                CurrentQuest = mainQuests[nextQuestIndex];
                _questManagerComponent.BeginQuest(CurrentQuest);
                RaiseCampaignQuestStarted(CurrentQuest);
                return;
            }

            CompleteCurrentChapter();
        }

        private void CompleteCurrentChapter()
        {
            if (CurrentChapter == null)
            {
                CompleteCampaign();
                return;
            }

            int number = CurrentChapter.ChapterNumber;
            int previous = ChapterMastery.Best(_campaignDefinition, number);
            var feedback = CombatHitVfxController.Instance;
            RunSeals = ChapterMastery.Finish(number, feedback.BestChain, feedback.Finishers);
            NewGold = previous != 7 && (previous | RunSeals) == 7;
            LastPunyaAward = ChapterProgressSave.IsChapterCompleted(CurrentChapter, CurrentChapterIndex)
                ? 0 : ChapterProgressSave.FirstClearPunya;
            ChapterProgressSave.MarkChapterCompleted(CurrentChapter, CurrentChapterIndex);
            NextChapter = FindNextPlayableChapter(CurrentChapterIndex + 1);
            if (NextChapter != null)
            {
                ChapterProgressSave.UnlockChapter(NextChapter, FindChapterIndex(NextChapter));
            }

            IsWaitingForChapterContinue = true;
            RaiseChapterCompleted(CurrentChapter, NextChapter);
        }

        public void ContinueAfterChapterComplete()
        {
            if (!IsWaitingForChapterContinue) return;
            if (NextChapter != null && CampaignPurchase.RequiresPurchase(FindChapterIndex(NextChapter))) return;

            IsWaitingForChapterContinue = false;
            if (NextChapter == null)
            {
                CompleteCampaign();
                return;
            }

            int nextChapterIndex = FindChapterIndex(NextChapter);
            QuestDefinition nextQuest = GetFirstPlayableQuest(NextChapter);
            if (nextChapterIndex < 0 || nextQuest == null)
            {
                Debug.LogError("The next chapter has no playable main quest.", this);
                return;
            }

            string nextSceneName = nextQuest.SceneName;
            if (!string.IsNullOrWhiteSpace(nextSceneName) && SceneManager.GetActiveScene().name != nextSceneName)
            {
                RequestChapterStart(_campaignDefinition, nextChapterIndex);
                SceneManager.LoadScene(nextSceneName);
                return;
            }

            StartChapter(nextChapterIndex);
        }

        private ChapterDefinition FindNextPlayableChapter(int startIndex)
        {
            ChapterDefinition[] chapters = _campaignDefinition != null ? _campaignDefinition.Chapters : null;
            if (chapters == null) return null;

            for (int index = Mathf.Max(startIndex, 0); index < chapters.Length; index++)
            {
                ChapterDefinition chapter = chapters[index];
                if (GetFirstPlayableQuest(chapter) != null) return chapter;
            }

            return null;
        }

        private int FindChapterIndex(ChapterDefinition chapterDefinition)
        {
            ChapterDefinition[] chapters = _campaignDefinition != null ? _campaignDefinition.Chapters : null;
            if (chapters == null || chapterDefinition == null) return -1;

            for (int index = 0; index < chapters.Length; index++)
            {
                if (chapters[index] == chapterDefinition) return index;
            }

            return -1;
        }

        private static QuestDefinition GetFirstPlayableQuest(ChapterDefinition chapterDefinition)
        {
            QuestDefinition[] quests = chapterDefinition != null ? chapterDefinition.MainQuests : null;
            if (quests == null) return null;

            for (int index = 0; index < quests.Length; index++)
            {
                if (quests[index] != null) return quests[index];
            }

            return null;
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
                if (CampaignPurchase.RequiresPurchase(nextChapterIndex)) return;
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
                        HostilesDefeated = 0;
                        ChapterStartedAt = Time.time;
                        LastPunyaAward = 0;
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

        private int FindChapterIndexForActiveScene()
        {
            if (_campaignDefinition == null || _campaignDefinition.Chapters == null) return -1;
            string activeScene = SceneManager.GetActiveScene().name;
            if (string.IsNullOrWhiteSpace(activeScene)) return -1;

            ChapterDefinition[] chapters = _campaignDefinition.Chapters;
            for (int i = 0; i < chapters.Length; i++)
            {
                ChapterDefinition ch = chapters[i];
                if (ch == null || ch.MainQuests == null) continue;
                for (int q = 0; q < ch.MainQuests.Length; q++)
                {
                    QuestDefinition quest = ch.MainQuests[q];
                    if (quest != null && quest.SceneName == activeScene)
                    {
                        return i;
                    }
                }
            }

            return -1;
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
            NextChapter = null;
            IsWaitingForChapterContinue = false;
            RaiseCampaignCompleted();
            Debug.Log("Campaign completed: " + _campaignDefinition.Title, this);
        }
    }
}
