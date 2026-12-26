using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Source.Quests;

namespace Source.UI
{
    public enum ChapterAccessState
    {
        Locked,
        Available,
        Current,
        Completed
    }

    public class ChapterSelectController : MonoBehaviour
    {
        public static event UnityAction<ChapterDefinition> OnChapterSelected;
        public static void RaiseChapterSelected(ChapterDefinition chapterDefinition) => OnChapterSelected?.Invoke(chapterDefinition);

        [Header("Campaign")]
        [SerializeField] private CampaignDefinition _campaignDefinition;
        [SerializeField] private CampaignProgressionManager _campaignProgressionManagerComponent;
        [SerializeField] private bool _showLockedChapters = true;

        [Header("UI")]
        [SerializeField] private Transform _chapterListRoot;
        [SerializeField] private Button _chapterButtonTemplate;
        [SerializeField] private TMP_Text _campaignTitleText;
        [SerializeField] private TMP_Text _chapterNumberText;
        [SerializeField] private TMP_Text _chapterTitleText;
        [SerializeField] private TMP_Text _chapterSynopsisText;
        [SerializeField] private TMP_Text _chapterStatusText;
        [SerializeField] private Button _continueButton;
        [SerializeField] private Button _backButton;

        [Header("Carousel UI")]
        [SerializeField] private Image _chapterPreviewImage;
        [SerializeField] private Image _lockOverlayImage;
        [SerializeField] private Button _previousChapterButton;
        [SerializeField] private Button _nextChapterButton;

        [Header("Navigation")]
        [SerializeField] private string _menuSceneName = "Menu";

        private readonly List<Button> _createdChapterButtons = new List<Button>();
        private readonly List<ChapterDefinition> _buttonChapters = new List<ChapterDefinition>();
        private ChapterDefinition _selectedChapter;
        private Sprite _defaultPreview;
        private MainMenuAtmosphereAnimator _menuAnimator;
        private GameObject _quitPopupGo;
        private bool _isLoadingScene;
        private static readonly string[] Numerals = { "", "I", "II", "III", "IV", "V", "VI", "VII", "VIII", "IX", "X", "XI", "XII", "XIII", "XIV", "XV" };

        internal CampaignDefinition Campaign => _campaignDefinition;

        private void Awake()
        {
            ResolveReferences();
            ConfigureNavigationButtons();
            if (_campaignDefinition && _campaignTitleText)
            {
                var map = CreatePopupButton("World Map", _campaignTitleText.transform.parent, _chapterTitleText,
                    "WORLD MAP",new Vector2(.018f,.919f),new Vector2(.173f,.981f),Color.white,false);
                map.onClick.AddListener(() => JourneyAtlas.Show(this,_chapterTitleText,map,_selectedChapter));
            }
            if (_chapterTitleText && _chapterTitleText.transform.parent.name == "ChapterDetailsPanel")
                RoyalFrame.Mount(_chapterTitleText.transform.parent.gameObject);
            RoyalFrame.Type(_chapterNumberText, RoyalFrame.Gold, 28);
            RoyalFrame.Type(_chapterTitleText, RoyalFrame.Ivory, 46);
            RoyalFrame.Type(_chapterStatusText, RoyalFrame.Gold, 21);
            RoyalFrame.Type(_chapterSynopsisText, RoyalFrame.Ivory, 25);
            if (_chapterSynopsisText) _chapterSynopsisText.lineSpacing = 6;
            if (_chapterPreviewImage)
            {
                _defaultPreview = _chapterPreviewImage.sprite;
                if (_chapterPreviewImage.transform.parent.name == "ChapterListPanel")
                    RoyalFrame.Mount(_chapterPreviewImage.transform.parent.gameObject);
            }
            StyleNavigation(_continueButton);
            StyleNavigation(_backButton);

            if (!TryGetComponent<MainMenuAtmosphereAnimator>(out _menuAnimator))
                _menuAnimator = gameObject.AddComponent<MainMenuAtmosphereAnimator>();
            AttachButtonJuice(_continueButton, isPrimaryCta: true, hoverScale: 1.075f);
            AttachButtonJuice(_backButton, isPrimaryCta: false, hoverScale: 1.065f);
            AttachButtonJuice(_previousChapterButton, isPrimaryCta: false, hoverScale: 1.12f);
            AttachButtonJuice(_nextChapterButton, isPrimaryCta: false, hoverScale: 1.12f);
        }

        private static void AttachButtonJuice(Button button, bool isPrimaryCta, float hoverScale = 1.07f)
        {
            if (button == null) return;
            if (!button.TryGetComponent<MenuUiButtonJuice>(out var juice))
                juice = button.gameObject.AddComponent<MenuUiButtonJuice>();
            juice.Configure(isPrimaryCta, hoverScale);
        }

        static void StyleNavigation(Button button)
        {
            if (!button) return;
            RoyalFrame.Type(button.GetComponentInChildren<TMP_Text>(true), RoyalFrame.Ivory, 28);
            var colors = button.colors;
            colors.highlightedColor = new Color(1.18f,1.10f,.94f);
            colors.pressedColor = new Color(.76f,.54f,.33f);
            colors.fadeDuration = .12f;
            button.colors = colors;
        }

        private void OnEnable()
        {
            if (CampaignPurchase.Instance) CampaignPurchase.Instance.Changed += RefreshAccess;
            CampaignProgressionManager.OnChapterStarted += OnChapterStarted;
            ResolveReferences();
            BuildChapterList();
        }

        private void OnDisable()
        {
            if (CampaignPurchase.Instance) CampaignPurchase.Instance.Changed -= RefreshAccess;
            CampaignProgressionManager.OnChapterStarted -= OnChapterStarted;
        }

        private void RefreshAccess()
        {
            if (_selectedChapter) SelectChapter(_selectedChapter);
            for (int i = 0; i < _createdChapterButtons.Count; i++)
            {
                var chapter = _buttonChapters[i];
                ConfigureChapterButton(_createdChapterButtons[i], chapter, GetAccessState(FindChapterIndex(chapter)));
            }
        }

        private void ResolveReferences()
        {
            if (_campaignProgressionManagerComponent == null)
            {
                _campaignProgressionManagerComponent = FindAnyObjectByType<CampaignProgressionManager>();
            }

            if (_campaignDefinition == null && _campaignProgressionManagerComponent != null)
            {
                _campaignDefinition = _campaignProgressionManagerComponent.Campaign;
            }

            if (_campaignTitleText != null && _campaignDefinition != null)
            {
                _campaignTitleText.text = _campaignDefinition.Title;
            }
        }

        private void ConfigureNavigationButtons()
        {
            if (_continueButton != null)
            {
                _continueButton.onClick.AddListener(OnContinueButtonPressed);
            }

            if (_backButton != null)
            {
                _backButton.onClick.AddListener(OnBackButtonPressed);
            }

            if (_previousChapterButton != null)
            {
                _previousChapterButton.onClick.AddListener(SelectPreviousChapter);
            }

            if (_nextChapterButton != null)
            {
                _nextChapterButton.onClick.AddListener(SelectNextChapter);
            }
        }

        private bool IsCarouselMode => _previousChapterButton != null || _nextChapterButton != null;

        private void BuildChapterList()
        {
            ClearChapterButtons();

            if (_campaignDefinition == null)
            {
                Debug.LogError("ChapterSelectController is missing its campaign.", this);
                return;
            }

            ChapterDefinition[] chapters = _campaignDefinition.Chapters;
            if (chapters == null) return;

            if (!IsCarouselMode)
            {
                if (_chapterListRoot == null || _chapterButtonTemplate == null)
                {
                    Debug.LogError("ChapterSelectController is missing its list root or chapter button template.", this);
                    return;
                }

                for (int index = 0; index < chapters.Length; index++)
                {
                    ChapterDefinition chapter = chapters[index];
                    if (chapter == null) continue;

                    ChapterAccessState accessState = GetAccessState(index);
                    if (!_showLockedChapters && accessState == ChapterAccessState.Locked) continue;

                    Button chapterButton = Instantiate(_chapterButtonTemplate, _chapterListRoot);
                    chapterButton.gameObject.SetActive(true);
                    chapterButton.name = "ChapterButton_" + chapter.ChapterNumber;
                    ConfigureChapterButton(chapterButton, chapter, accessState);
                    _createdChapterButtons.Add(chapterButton);
                    _buttonChapters.Add(chapter);
                }
            }

            int initialIndex = _campaignProgressionManagerComponent != null
                ? _campaignProgressionManagerComponent.CurrentChapterIndex
                : -1;
            if (initialIndex < 0 || chapters == null || initialIndex >= chapters.Length || chapters[initialIndex] == null)
            {
                initialIndex = FindFirstUnlockedChapterIndex(chapters);
            }

            if (chapters != null && initialIndex >= 0 && initialIndex < chapters.Length)
            {
                SelectChapter(chapters[initialIndex]);
            }
        }

        private void ConfigureChapterButton(Button chapterButton, ChapterDefinition chapter, ChapterAccessState accessState)
        {
            bool isLocked = accessState == ChapterAccessState.Locked;

            TMP_Text chapterLabel = chapterButton.GetComponentInChildren<TMP_Text>(true);
            if (chapterLabel != null)
            {
                string statusMark = CampaignPurchase.RequiresPurchase(FindChapterIndex(chapter))
                    ? "<color=#FFC767>PREMIUM</color>  "
                    : accessState == ChapterAccessState.Completed ? "✓  " : string.Empty;
                chapterLabel.text = statusMark + chapter.ChapterNumber.ToString("00") + "  ·  " + chapter.Title;
                chapterLabel.color = isLocked
                    ? new Color(0.55f, 0.55f, 0.52f, 1f)
                    : Color.white;
            }

            Transform lockTransform = chapterButton.transform.Find("LockImg");
            if (lockTransform != null)
            {
                lockTransform.gameObject.SetActive(isLocked);
                Image lockImage = lockTransform.GetComponent<Image>();
                if (lockImage != null)
                {
                    lockImage.enabled = isLocked;
                }
            }

            chapterButton.interactable = true;
            chapterButton.onClick.RemoveAllListeners();
            chapterButton.onClick.AddListener(() => SelectChapter(chapter));
            AttachButtonJuice(chapterButton, isPrimaryCta: false, hoverScale: 1.045f);
        }

        public ChapterAccessState GetAccessState(int chapterIndex)
        {
            if (CampaignPurchase.RequiresPurchase(chapterIndex)) return ChapterAccessState.Locked;
            if (chapterIndex < 0) return ChapterAccessState.Locked;

            ChapterDefinition[] chapters = _campaignDefinition != null ? _campaignDefinition.Chapters : null;
            ChapterDefinition chapter = (chapters != null && chapterIndex < chapters.Length)
                ? chapters[chapterIndex]
                : null;

            int currentIndex = _campaignProgressionManagerComponent != null
                ? _campaignProgressionManagerComponent.CurrentChapterIndex
                : -1;

            if (currentIndex >= 0)
            {
                if (chapterIndex == currentIndex) return ChapterAccessState.Current;
                if (chapterIndex < currentIndex) return ChapterAccessState.Completed;
                if (chapterIndex == currentIndex + 1) return ChapterAccessState.Available;
            }

            if (ChapterProgressSave.IsChapterCompleted(chapter, chapterIndex))
            {
                return ChapterAccessState.Completed;
            }

            // Existing saves may have finished the former last chapter before its successor shipped.
            if (ChapterProgressSave.IsChapterUnlocked(chapter, chapterIndex) ||
                (chapter != null && chapterIndex > 0 && chapters[chapterIndex - 1] != null &&
                 ChapterProgressSave.IsChapterCompleted(chapters[chapterIndex - 1], chapterIndex - 1)))
            {
                return ChapterAccessState.Available;
            }

            return ChapterAccessState.Locked;
        }

        public void SelectChapter(ChapterDefinition chapter)
        {
            if (chapter == null) return;

            int chapterIndex = FindChapterIndex(chapter);
            if (chapterIndex < 0) return;

            ChapterAccessState accessState = GetAccessState(chapterIndex);
            bool isLocked = accessState == ChapterAccessState.Locked;
            _selectedChapter = chapter;
            if (_chapterNumberText != null)
            {
                int number = chapter.ChapterNumber;
                _chapterNumberText.text = "CHAPTER  " + (number > 0 && number < Numerals.Length ? Numerals[number] : number.ToString());
            }

            if (_chapterTitleText != null)
            {
                _chapterTitleText.text = chapter.Title;
            }

            if (_chapterSynopsisText != null) _chapterSynopsisText.text = chapter.Synopsis;
            bool premium = CampaignPurchase.RequiresPurchase(chapterIndex);
            if (_chapterStatusText != null)
            {
                int best = ChapterMastery.Best(_campaignDefinition, chapter.ChapterNumber);
                _chapterStatusText.text = premium ? "PREMIUM  ·  FULL GAME" : best == 0 ? GetStatusLabel(accessState) :
                    $"COMPLETED  •  {ChapterMastery.Rank(best)}  {ChapterMastery.Count(best)}/3  •  REPLAY";
            }
            if (_chapterPreviewImage != null)
            {
                _chapterPreviewImage.sprite = chapter.ChapterImage ? chapter.ChapterImage : _defaultPreview;
            }
            if (_lockOverlayImage != null)
            {
                _lockOverlayImage.gameObject.SetActive(isLocked);
                _lockOverlayImage.enabled = isLocked;
            }

            ChapterDefinition[] chapters = _campaignDefinition != null ? _campaignDefinition.Chapters : null;
            int totalChapters = chapters != null ? chapters.Length : 0;
            if (_previousChapterButton != null) _previousChapterButton.interactable = chapterIndex > 0;
            if (_nextChapterButton != null) _nextChapterButton.interactable = chapterIndex < totalChapters - 1;

            if (_continueButton != null)
            {
                bool hasPlayableQuest = chapter.MainQuests != null && chapter.MainQuests.Length > 0;
                _continueButton.interactable = premium || (!isLocked && hasPlayableQuest);
                var label = _continueButton.GetComponentInChildren<TMP_Text>(true);
                if (label) label.text = premium ? "UNLOCK FULL GAME" : "CONTINUE JOURNEY";
            }

            UpdateSelectionHighlights(chapter);
        }

        public void SelectPreviousChapter()
        {
            ChapterDefinition[] chapters = _campaignDefinition != null ? _campaignDefinition.Chapters : null;
            if (chapters == null || chapters.Length == 0) return;
            int current = FindChapterIndex(_selectedChapter);
            int target = Mathf.Max(0, current - 1);
            if (chapters[target] != null)
            {
                SelectChapter(chapters[target]);
                _menuAnimator?.PlayChapterTransition(-1);
            }
        }

        public void SelectNextChapter()
        {
            ChapterDefinition[] chapters = _campaignDefinition != null ? _campaignDefinition.Chapters : null;
            if (chapters == null || chapters.Length == 0) return;
            int current = FindChapterIndex(_selectedChapter);
            int target = Mathf.Min(chapters.Length - 1, current + 1);
            if (chapters[target] != null)
            {
                SelectChapter(chapters[target]);
                _menuAnimator?.PlayChapterTransition(1);
            }
        }

        private void UpdateSelectionHighlights(ChapterDefinition selectedChapter)
        {
            for (int i = 0; i < _createdChapterButtons.Count; i++)
            {
                Button btn = _createdChapterButtons[i];
                if (btn == null || btn.targetGraphic == null) continue;
                bool isSelected = i < _buttonChapters.Count && _buttonChapters[i] == selectedChapter;
                btn.targetGraphic.color = isSelected
                    ? new Color(1.0f, 0.90f, 0.62f, 1f)
                    : new Color(0.84f, 0.88f, 0.86f, 0.94f);
            }
        }

        public void ContinueSelectedChapter()
        {
            if (_selectedChapter == null) return;

            int chapterIndex = FindChapterIndex(_selectedChapter);
            if (CampaignPurchase.RequiresPurchase(chapterIndex))
            {
                PremiumDialog.Show(_continueButton, _chapterTitleText, () =>
                {
                    if (this && GetAccessState(chapterIndex) != ChapterAccessState.Locked)
                        ContinueSelectedChapter();
                });
                return;
            }
            if (chapterIndex < 0 || GetAccessState(chapterIndex) == ChapterAccessState.Locked) return;

            if (_selectedChapter.MainQuests == null || _selectedChapter.MainQuests.Length == 0) return;

            RaiseChapterSelected(_selectedChapter);
            CampaignProgressionManager.RequestChapterStart(_campaignDefinition, chapterIndex);

            string targetSceneName = _selectedChapter.MainQuests[0].SceneName;
            if (!string.IsNullOrWhiteSpace(targetSceneName) && SceneManager.GetActiveScene().name != targetSceneName)
            {
                SceneManager.LoadScene(targetSceneName);
                return;
            }

            if (_campaignProgressionManagerComponent == null)
            {
                Debug.LogWarning("Chapter selection requires a CampaignProgressionManager to start the selected quest in the active scene.", this);
                return;
            }

            _campaignProgressionManagerComponent.StartChapter(chapterIndex);
        }

        private void OnChapterStarted(ChapterDefinition chapterDefinition)
        {
            BuildChapterList();
            if (chapterDefinition != null) SelectChapter(chapterDefinition);
        }

        private void OnContinueButtonPressed()
        {
            if (_isLoadingScene) return;
            if (_selectedChapter != null && _selectedChapter.MainQuests != null && _selectedChapter.MainQuests.Length > 0)
            {
                string targetSceneName = _selectedChapter.MainQuests[0].SceneName;
                if (!string.IsNullOrWhiteSpace(targetSceneName) && SceneManager.GetActiveScene().name != targetSceneName)
                {
                    StartCoroutine(DelayedActionRoutine(0.22f, ContinueSelectedChapter));
                    return;
                }
            }
            ContinueSelectedChapter();
        }

        private void OnBackButtonPressed()
        {
            if (_isLoadingScene) return;

            string activeScene = SceneManager.GetActiveScene().name;
            bool isOnMainMenu = string.IsNullOrWhiteSpace(_menuSceneName) ||
                                string.Equals(activeScene, _menuSceneName, System.StringComparison.OrdinalIgnoreCase) ||
                                string.Equals(activeScene, "Menu", System.StringComparison.OrdinalIgnoreCase) ||
                                !Application.CanStreamedLevelBeLoaded(_menuSceneName);

            if (isOnMainMenu)
            {
                ShowQuitConfirmationPopup();
                return;
            }

            StartCoroutine(DelayedActionRoutine(0.18f, () => SceneManager.LoadScene(_menuSceneName)));
        }

        private void ShowQuitConfirmationPopup()
        {
            if (_quitPopupGo == null)
            {
                BuildQuitConfirmationPopup();
            }

            if (_quitPopupGo != null)
            {
                _quitPopupGo.SetActive(true);
                _quitPopupGo.transform.SetAsLastSibling();
            }
        }

        private void HideQuitConfirmationPopup()
        {
            if (_quitPopupGo != null)
            {
                _quitPopupGo.SetActive(false);
            }
        }

        private static void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void BuildQuitConfirmationPopup()
        {
            Canvas parentCanvas = GetComponentInParent<Canvas>();
            Transform host = parentCanvas != null ? parentCanvas.transform : transform;

            _quitPopupGo = new GameObject("QuitConfirmationPopup", typeof(RectTransform), typeof(Image));
            _quitPopupGo.transform.SetParent(host, false);
            RectTransform overlayRt = _quitPopupGo.GetComponent<RectTransform>();
            RoyalFrame.Fit(overlayRt, 0f, 0f, 1f, 1f);
            Image dim = _quitPopupGo.GetComponent<Image>();
            dim.color = new Color(0.03f, 0.01f, 0.02f, 0.72f);
            dim.raycastTarget = true;

            GameObject card = new GameObject("DialogCard", typeof(RectTransform), typeof(Image));
            card.transform.SetParent(_quitPopupGo.transform, false);
            RectTransform cardRt = card.GetComponent<RectTransform>();
            cardRt.anchorMin = cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.pivot = new Vector2(0.5f, 0.5f);
            cardRt.sizeDelta = new Vector2(620f, 300f);
            card.GetComponent<Image>().color = new Color(0.11f, 0.05f, 0.06f, 0.96f);
            RoyalFrame.Mount(card, RoyalFrame.Kind.Panel);

            TMP_Text fontSource = _chapterTitleText != null ? _chapterTitleText : _chapterSynopsisText;

            TMP_Text title = CreatePopupText("Title", card.transform, fontSource, "QUIT GAME", RoyalFrame.Gold, 38f, FontStyles.Bold);
            title.rectTransform.anchorMin = new Vector2(0.08f, 0.64f);
            title.rectTransform.anchorMax = new Vector2(0.92f, 0.86f);
            title.rectTransform.offsetMin = title.rectTransform.offsetMax = Vector2.zero;

            TMP_Text message = CreatePopupText("Message", card.transform, fontSource,
                "Are you sure you want to quit the game?", RoyalFrame.Ivory, 24f, FontStyles.Normal);
            message.rectTransform.anchorMin = new Vector2(0.08f, 0.40f);
            message.rectTransform.anchorMax = new Vector2(0.92f, 0.62f);
            message.rectTransform.offsetMin = message.rectTransform.offsetMax = Vector2.zero;

            Button yesBtn = CreatePopupButton("YesButton", card.transform, fontSource, "YES",
                new Vector2(0.16f, 0.14f), new Vector2(0.46f, 0.32f),
                new Color(0.52f, 0.16f, 0.14f, 0.96f), isPrimary: true);
            yesBtn.onClick.AddListener(QuitGame);

            Button noBtn = CreatePopupButton("NoButton", card.transform, fontSource, "NO",
                new Vector2(0.54f, 0.14f), new Vector2(0.84f, 0.32f),
                new Color(0.20f, 0.11f, 0.12f, 0.96f), isPrimary: false);
            noBtn.onClick.AddListener(HideQuitConfirmationPopup);
        }

        internal static TMP_Text CreatePopupText(
            string name, Transform parent, TMP_Text fontSource, string text, Color color, float maxSize, FontStyles style)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
            if (fontSource != null) tmp.font = fontSource.font;
            tmp.text = text;
            tmp.color = color;
            tmp.fontStyle = style;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 14f;
            tmp.fontSizeMax = maxSize;
            tmp.raycastTarget = false;
            return tmp;
        }

        internal static Button CreatePopupButton(
            string name, Transform parent, TMP_Text fontSource, string label,
            Vector2 anchorMin, Vector2 anchorMax, Color bgColor, bool isPrimary)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = rt.offsetMax = Vector2.zero;

            Image img = go.GetComponent<Image>();
            img.color = bgColor;
            RoyalFrame.Mount(go, RoyalFrame.Kind.Key);

            Button btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            StyleNavigation(btn);
            AttachButtonJuice(btn, isPrimaryCta: isPrimary, hoverScale: 1.07f);

            TMP_Text txt = CreatePopupText("Label", go.transform, fontSource, label, RoyalFrame.Ivory, 26f, FontStyles.Bold);
            RoyalFrame.Fit(txt.rectTransform, 0.08f, 0.08f, 0.92f, 0.92f);

            return btn;
        }

        private System.Collections.IEnumerator DelayedActionRoutine(float delay, UnityAction action)
        {
            _isLoadingScene = true;
            yield return new WaitForSecondsRealtime(delay);
            _isLoadingScene = false;
            action?.Invoke();
        }

        private int FindFirstUnlockedChapterIndex(ChapterDefinition[] chapters)
        {
            if (chapters == null) return -1;

            for (int index = chapters.Length - 1; index >= 0; index--)
            {
                if (chapters[index] == null) continue;
                if (GetAccessState(index) != ChapterAccessState.Locked) return index;
            }

            return -1;
        }

        private int FindChapterIndex(ChapterDefinition chapter)
        {
            ChapterDefinition[] chapters = _campaignDefinition != null ? _campaignDefinition.Chapters : null;
            if (chapters == null) return -1;

            for (int index = 0; index < chapters.Length; index++)
            {
                if (chapters[index] == chapter) return index;
            }

            return -1;
        }

        private string GetStatusLabel(ChapterAccessState accessState)
        {
            switch (accessState)
            {
                case ChapterAccessState.Completed: return "COMPLETED · REPLAY AVAILABLE";
                case ChapterAccessState.Current: return "CURRENT CHAPTER";
                case ChapterAccessState.Available: return "AVAILABLE";
                default: return "LOCKED";
            }
        }

        private void ClearChapterButtons()
        {
            for (int index = 0; index < _createdChapterButtons.Count; index++)
            {
                if (_createdChapterButtons[index] != null) Destroy(_createdChapterButtons[index].gameObject);
            }

            _createdChapterButtons.Clear();
            _buttonChapters.Clear();
        }
    }
}
