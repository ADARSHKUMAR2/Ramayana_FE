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
        [SerializeField] private string _menuSceneName = "Menu";

        private CampaignProgressionManager _campaignProgressionComponent;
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
            CampaignProgressionManager.OnChapterCompleted += OnChapterCompleted;
        }

        private void OnDisable()
        {
            CampaignProgressionManager.OnChapterCompleted -= OnChapterCompleted;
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
            _departureCutsceneController = FindAnyObjectByType<AyodhyaDepartureCutsceneController>();
        }

        private void OnChapterCompleted(ChapterDefinition completedChapter, ChapterDefinition nextChapter)
        {
            if (_hasShown) return;
            if (completedChapter == null) return;

            _hasShown = true;
            if (completedChapter.ChapterNumber == 1 && _departureCutsceneController != null)
            {
                _departureCutsceneController.PlayDepartureCutscene(() => ShowChapterCompleteScreen(completedChapter, nextChapter));
                return;
            }

            if (completedChapter.ChapterNumber == 3)
            {
                MithilaWeddingCutsceneController wedding = FindAnyObjectByType<MithilaWeddingCutsceneController>();
                if (wedding != null)
                {
                    wedding.PlayWeddingCutscene(() => ShowChapterCompleteScreen(completedChapter, nextChapter));
                    return;
                }
            }

            if (completedChapter.ChapterNumber == 4)
            {
                Chapter4ExileCutsceneController exileFinale = FindAnyObjectByType<Chapter4ExileCutsceneController>();
                if (exileFinale != null)
                {
                    exileFinale.PlayExileFinaleCutscene(() => ShowChapterCompleteScreen(completedChapter, nextChapter));
                    return;
                }
            }

            if (completedChapter.ChapterNumber == 5)
            {
                Chapter5ForestCutsceneController ch5Finale = FindAnyObjectByType<Chapter5ForestCutsceneController>();
                if (ch5Finale != null)
                {
                    ch5Finale.PlaySurpanakhaFinaleCutscene(() => ShowChapterCompleteScreen(completedChapter, nextChapter));
                    return;
                }
            }

            ShowChapterCompleteScreen(completedChapter, nextChapter);
        }

        public void ShowChapterCompleteScreen(ChapterDefinition completedChapter, ChapterDefinition nextChapter)
        {
            if (completedChapter == null) return;

            _hasShown = true;
            if (_chapterCompletePanel != null) _chapterCompletePanel.SetActive(true);

            if (_chapterBannerTitle != null)
            {
                _chapterBannerTitle.text = "CHAPTER " + completedChapter.ChapterNumber.ToString("00") + " COMPLETE";
            }

            if (_chapterBannerSubtitle != null)
            {
                _chapterBannerSubtitle.text = completedChapter.Title.ToUpperInvariant();
            }

            if (_chapterBannerBody != null)
            {
                _chapterBannerBody.text = completedChapter.CompletionSummary;
                _chapterBannerBody.textWrappingMode = TextWrappingModes.Normal;
                _chapterBannerBody.overflowMode = TextOverflowModes.Ellipsis;
                _chapterBannerBody.maxVisibleLines = 3;
            }

            if (_continueNextChapterButton != null)
            {
                _continueNextChapterButton.interactable = nextChapter != null;
                TMP_Text continueLabel = _continueNextChapterButton.GetComponentInChildren<TMP_Text>(true);
                if (continueLabel != null)
                {
                    continueLabel.text = nextChapter && CampaignPurchase.RequiresPurchase(nextChapter.ChapterNumber - 1)
                        ? "UNLOCK FULL GAME"
                        : nextChapter != null
                        ? "CONTINUE TO CHAPTER " + nextChapter.ChapterNumber.ToString("00")
                        : "CAMPAIGN COMPLETE";
                }
            }

            GameObject player = GameObject.FindWithTag("Player");
            if (player != null)
            {
                PlayerController playerControllerComponent = player.GetComponent<PlayerController>();
                PlayerCombat playerCombatComponent = player.GetComponent<PlayerCombat>();
                if (playerControllerComponent != null) playerControllerComponent.enabled = false;
                if (playerCombatComponent != null) playerCombatComponent.enabled = false;
            }

            CameraController cameraControllerComponent = FindAnyObjectByType<CameraController>();
            if (cameraControllerComponent != null) cameraControllerComponent.enabled = false;

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void OnContinuePressed()
        {
            if (_campaignProgressionComponent != null)
            {
                var next = _campaignProgressionComponent.NextChapter;
                if (next && CampaignPurchase.RequiresPurchase(next.ChapterNumber - 1))
                {
                    PremiumDialog.Show(_continueNextChapterButton, _chapterBannerTitle,
                        _campaignProgressionComponent.ContinueAfterChapterComplete);
                    return;
                }
                _campaignProgressionComponent.ContinueAfterChapterComplete();
                return;
            }

            Debug.LogWarning("Chapter completion has no CampaignProgressionManager to continue the campaign.", this);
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
