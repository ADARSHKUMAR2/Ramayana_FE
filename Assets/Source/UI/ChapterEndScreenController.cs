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
        private bool _adPrepared, _adBreakPassed;
        private CampaignPurchase _purchase;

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
            _purchase = CampaignPurchase.Instance;
            if (_purchase)
            {
                _purchase.Changed += RefreshAd;
                RefreshAd();
            }
        }

        private void OnDisable()
        {
            CampaignProgressionManager.OnChapterCompleted -= OnChapterCompleted;
            if (_purchase) _purchase.Changed -= RefreshAd;
            if (_adPrepared) AdCommand("discard");
            _adPrepared = false;
        }

        private void RefreshAd()
        {
            bool eligible = !_adBreakPassed && _purchase && _purchase.CanShowChapterAds;
            if (eligible == _adPrepared) return;
            _adPrepared = eligible;
            AdCommand(eligible ? "prepare" : "discard");
        }

        private bool TakeAdBreak(int chapter)
        {
            if (_adBreakPassed) return false;
            _adBreakPassed = true;
            bool show = !JourneyRewards.ShowingTeaser && chapter > 0 && chapter <= CampaignPurchase.FreeChapters &&
                        _adPrepared && _purchase && _purchase.CanShowChapterAds;
            if (!show)
            {
                Debug.Log($"[AyodhyaAds] Chapter {chapter} ad skipped " +
                          $"(teaser={JourneyRewards.ShowingTeaser}, freeRange={chapter > 0 && chapter <= CampaignPurchase.FreeChapters}, " +
                          $"prepared={_adPrepared}, owned={(_purchase ? _purchase.Owned : false)}, canShow={(_purchase ? _purchase.CanShowChapterAds : false)})");
            }
            if (_adPrepared && !show) AdCommand("discard");
            _adPrepared = false;
            return show;
        }

        private static void AdCommand(string command)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                using var ads = new AndroidJavaClass("com.adarsh.ayodhya.ads.ChapterAds");
                ads.CallStatic(command, activity);
            }
            catch (AndroidJavaException error)
            {
                Debug.LogWarning("Skipping chapter ad: " + error.Message);
            }
#endif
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
            if (JourneyRewards.ShowEnding(_chapterBannerTitle))
            {
                if (_chapterCompletePanel) _chapterCompletePanel.SetActive(false);
            }
            else if (_chapterCompletePanel != null) _chapterCompletePanel.SetActive(true);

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
            // Progress has been saved and the closing cinematic has finished.
            // The completion UI works independently of every ad callback.
            if (TakeAdBreak(completedChapter.ChapterNumber)) AdCommand("show");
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
