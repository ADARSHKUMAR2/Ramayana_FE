using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using Source.Combat;
using Source.Player;
using Source.Quests;

namespace Source.UI
{
    public class ChapterEndScreenController : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private GameObject _chapterCompletePanel;
        [SerializeField] private TMP_Text _chapterBannerTitle;
        [SerializeField] private TMP_Text _chapterBannerSubtitle;
        [SerializeField] private TMP_Text _chapterBannerBody;
        [SerializeField] private Button _continueNextChapterButton;
        [SerializeField] private Button _mainMenuButton;

        [Header("Scene Navigation")]
        [SerializeField] private string _nextChapterSceneName = "Forest";
        [SerializeField] private int _nextChapterIndex = 1;
        [SerializeField] private string _menuSceneName = "Menu";

        private CampaignProgressionManager _campaignProgressionComponent;
        private QuestManager _questManagerComponent;
        private AyodhyaDepartureCutsceneController _departureCutsceneController;
        private bool _hasShown;

        private void Awake()
        {
            ResolveReferences();
            if (_chapterCompletePanel != null) _chapterCompletePanel.SetActive(false);

            if (_continueNextChapterButton != null)
            {
                _continueNextChapterButton.onClick.AddListener(OnContinuePressed);
            }

            if (_mainMenuButton != null)
            {
                _mainMenuButton.onClick.AddListener(OnMainMenuPressed);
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

        private void ResolveReferences()
        {
            if (_chapterCompletePanel == null)
            {
                Transform t = transform.Find("SafeArea/ChapterCompletePanel");
                if (t != null) _chapterCompletePanel = t.gameObject;
            }

            if (_chapterBannerTitle == null)
            {
                Transform t = transform.Find("SafeArea/ChapterCompletePanel/BannerHeading");
                if (t != null) _chapterBannerTitle = t.GetComponent<TMP_Text>();
            }

            if (_chapterBannerSubtitle == null)
            {
                Transform t = transform.Find("SafeArea/ChapterCompletePanel/ChapterName");
                if (t != null) _chapterBannerSubtitle = t.GetComponent<TMP_Text>();
            }

            if (_chapterBannerBody == null)
            {
                Transform t = transform.Find("SafeArea/ChapterCompletePanel/ClosingSummary");
                if (t != null) _chapterBannerBody = t.GetComponent<TMP_Text>();
            }

            if (_continueNextChapterButton == null)
            {
                Transform t = transform.Find("SafeArea/ChapterCompletePanel/ContinueButton");
                if (t != null) _continueNextChapterButton = t.GetComponent<Button>();
            }

            if (_mainMenuButton == null)
            {
                Transform t = transform.Find("SafeArea/ChapterCompletePanel/MenuButton");
                if (t != null) _mainMenuButton = t.GetComponent<Button>();
            }

            _campaignProgressionComponent = FindAnyObjectByType<CampaignProgressionManager>();
            _questManagerComponent = FindAnyObjectByType<QuestManager>();
            _departureCutsceneController = FindAnyObjectByType<AyodhyaDepartureCutsceneController>();
        }

        private void OnQuestCompleted(QuestManager questManager)
        {
            if (_hasShown) return;
            if (_questManagerComponent != null && questManager != _questManagerComponent) return;

            bool isChapterOneScene = SceneManager.GetActiveScene().name.StartsWith("Chapter1");
            bool isChapterOneActive = _campaignProgressionComponent != null
                && _campaignProgressionComponent.CurrentChapter != null
                && _campaignProgressionComponent.CurrentChapter.ChapterNumber == 1;

            if (!isChapterOneScene && !isChapterOneActive) return;

            _hasShown = true;
            if (_departureCutsceneController != null)
            {
                _departureCutsceneController.PlayDepartureCutscene(ShowChapterCompleteScreen);
                return;
            }

            ShowChapterCompleteScreen();
        }

        public void ShowChapterCompleteScreen()
        {
            _hasShown = true;

            CampaignDefinition campaign = _campaignProgressionComponent != null ? _campaignProgressionComponent.Campaign : null;
            int completedChapterIndex = Mathf.Max(0, _nextChapterIndex - 1);
            ChapterProgressSave.MarkChapterCompletedInCampaign(campaign, completedChapterIndex);

            if (_nextChapterIndex >= 0)
            {
                ChapterProgressSave.UnlockChapterInCampaign(campaign, _nextChapterIndex);
            }

            if (_chapterCompletePanel != null) _chapterCompletePanel.SetActive(true);

            if (_chapterBannerTitle != null) _chapterBannerTitle.text = "CHAPTER 1 COMPLETE";
            if (_chapterBannerSubtitle != null) _chapterBannerSubtitle.text = "THE PRINCE OF AYODHYA";
            if (_chapterBannerBody != null)
            {
                _chapterBannerBody.text =
                    "Having honored the royal court and proved his mastery of the Kodanda bow, Lord Rama accepts Sage Vishvamitra's call to depart Ayodhya.";
            }

            GameObject player = GameObject.FindWithTag("Player");
            if (player != null)
            {
                PlayerController pc = player.GetComponent<PlayerController>();
                PlayerCombat combat = player.GetComponent<PlayerCombat>();
                if (pc != null) pc.enabled = false;
                if (combat != null) combat.enabled = false;
            }

            CameraController cam = FindAnyObjectByType<CameraController>();
            if (cam != null) cam.enabled = false;

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void OnContinuePressed()
        {
            if (_campaignProgressionComponent != null && _campaignProgressionComponent.Campaign != null)
            {
                CampaignProgressionManager.RequestChapterStart(_campaignProgressionComponent.Campaign, _nextChapterIndex);
            }

            if (!string.IsNullOrWhiteSpace(_nextChapterSceneName))
            {
                SceneManager.LoadScene(_nextChapterSceneName);
            }
        }

        private void OnMainMenuPressed()
        {
            if (!string.IsNullOrWhiteSpace(_menuSceneName))
            {
                SceneManager.LoadScene(_menuSceneName);
            }
        }
    }
}
