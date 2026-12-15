using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;
using Source.Combat;
using Source.Interaction;
using Source.Quests;

namespace Source.UI
{
    public class GameHudController : MonoBehaviour
    {
        [Header("Panels")]
        [SerializeField] private GameObject _healthPanel;
        [SerializeField] private GameObject _questPanel;
        [SerializeField] private GameObject _interactionPromptPanel;
        [SerializeField] private GameObject _aimReticle;

        [Header("Text")]
        [SerializeField] private TMP_Text _healthText;
        [SerializeField] private TMP_Text _questTitleText;
        [SerializeField] private TMP_Text _chapterTitleText;
        [SerializeField] private TMP_Text _objectiveText;
        [SerializeField] private TMP_Text _objectiveProgressText;
        [SerializeField] private TMP_Text _interactionPromptText;
        [SerializeField] private TMP_Text _interactionDescriptionText;

        [Header("Health Bar")]
        [SerializeField] private Image _healthFillImage;

        [Header("Scene References")]
        [SerializeField] private Health _playerHealthComponent;
        [SerializeField] private QuestManager _questManagerComponent;
        [SerializeField] private CampaignProgressionManager _campaignProgressionManagerComponent;
        [SerializeField] private InteractionController _interactionControllerComponent;
        [SerializeField] private PlayerCombat _playerCombatComponent;

        private AnimatedHealthBarEffect _healthBarAnimator;
        private bool _isDialogueOpen;
        private string _cachedPrompt = string.Empty;
        private string _cachedDescription = string.Empty;
        private RectTransform _guardPanel;
        private Image _guardFill;
        private TMP_Text _guardStatus;
        private RectTransform _astraPanel;
        private Image _astraFill;
        private TMP_Text _astraStatus;
        private RectTransform _specialArrowPanel;
        private Image _specialArrowFill;
        private TMP_Text _specialArrowStatus;

        private void Awake()
        {
            ResolveHudVisualReferences();
            ResolveSceneReferences();
            _healthBarAnimator = new AnimatedHealthBarEffect(
                _healthFillImage,
                _healthText,
                _healthPanel != null ? _healthPanel.transform : null,
                Color.white,
                new Color(1.0f, 0.55f, 0.50f, 1f));
            InitializeHud();
        }

        private void Start()
        {
            if (_playerHealthComponent != null)
            {
                UpdateHealth(_playerHealthComponent.CurrentHealth, _playerHealthComponent.MaximumHealth, snapImmediately: true);
            }
        }

        private void Update()
        {
            _healthBarAnimator?.Tick(Time.deltaTime);
            UpdateGuardIndicator();
            UpdateAstraIndicator();
            UpdateSpecialArrowIndicator();
        }

        private void UpdateGuardIndicator()
        {
            if (_playerCombatComponent == null)
            {
                if (_guardPanel != null) _guardPanel.gameObject.SetActive(false);
                return;
            }

            if (_guardPanel == null)
            {
                Transform panel = transform.Find("SafeArea/Guard Status");
                if (panel == null) return;
                _guardPanel = panel.GetComponent<RectTransform>();
                _guardStatus = panel.Find("Guard Text").GetComponent<TMP_Text>();
                _guardFill = panel.Find("Guard Track/Guard Fill").GetComponent<Image>();
            }

            _guardPanel.gameObject.SetActive(true);
            bool active = _playerCombatComponent.IsGuarding;
            float cooldown = _playerCombatComponent.GuardCooldownRemaining;
            bool recovering = !active && cooldown > 0f;
            _guardStatus.text = active
                ? $"GUARD ON  {_playerCombatComponent.GuardRemaining:0.0}s"
                : recovering ? $"GUARD  {cooldown:0.0}s" : "GUARD READY  [G]";
            Color gold = new Color(1f, .79f, .35f, 1f);
            _guardStatus.color = recovering ? new Color(.74f, .7f, .62f, 1f) : gold;
            _guardFill.color = recovering ? new Color(.65f, .52f, .3f, 1f) : gold;
            _guardFill.fillAmount = active
                ? Mathf.Clamp01(_playerCombatComponent.GuardRemaining / Mathf.Max(.01f, _playerCombatComponent.GuardDuration))
                : recovering ? 1f - Mathf.Clamp01(cooldown / Mathf.Max(.01f, _playerCombatComponent.GuardRecovery)) : 1f;
        }

        private void UpdateAstraIndicator()
        {
            if (_playerCombatComponent == null)
            {
                if (_astraPanel != null) _astraPanel.gameObject.SetActive(false);
                return;
            }

            if (_astraPanel == null)
            {
                Transform panel = transform.Find("SafeArea/Astra Strike Status");
                if (panel != null)
                {
                    _astraPanel = panel.GetComponent<RectTransform>();
                    _astraStatus = panel.Find("Astra Text").GetComponent<TMP_Text>();
                    _astraFill = panel.Find("Astra Track/Astra Fill").GetComponent<Image>();
                }
                else if (_guardPanel != null)
                {
                    // Runtime fallback for scenes whose HUD prefab has not been regenerated yet.
                    GameObject clone = Instantiate(_guardPanel.gameObject, _guardPanel.parent);
                    clone.name = "Astra Strike Status";
                    _astraPanel = clone.GetComponent<RectTransform>();
                    _astraPanel.anchoredPosition = new Vector2(-28f, -110f);
                    Image bg = clone.GetComponent<Image>();
                    if (bg != null) bg.color = new Color(.04f, .08f, .12f, .88f);
                    _astraStatus = clone.transform.Find("Guard Text").GetComponent<TMP_Text>();
                    _astraStatus.fontSize = 17f;
                    _astraFill = clone.transform.Find("Guard Track/Guard Fill").GetComponent<Image>();
                }
                else
                {
                    return;
                }
            }

            if (!_astraPanel.gameObject.activeSelf) _astraPanel.gameObject.SetActive(true);

            bool casting = _playerCombatComponent.IsExecutingAstra;
            float cd = _playerCombatComponent.AstraCooldownRemaining;
            bool cooling = !casting && cd > 0f;

            _astraStatus.text = casting
                ? "DIVINE ASTRA..."
                : (cooling ? $"ASTRA STRIKE  {cd:0.0}s" : "ASTRA STRIKE READY  [F]");

            Color cyanReady = new Color(.45f, .92f, 1f, 1f);
            Color flashWhite = new Color(.85f, .98f, 1f, 1f);
            _astraStatus.color = casting ? flashWhite : (cooling ? new Color(.62f, .74f, .82f, 1f) : cyanReady);
            _astraFill.color = casting ? flashWhite : (cooling ? new Color(.30f, .52f, .68f, 1f) : cyanReady);
            _astraFill.fillAmount = casting
                ? 1f
                : (cooling ? 1f - Mathf.Clamp01(cd / Mathf.Max(.01f, _playerCombatComponent.AstraCooldown)) : 1f);
        }

        private void UpdateSpecialArrowIndicator()
        {
            if (_specialArrowPanel == null)
            {
                Transform panel = transform.Find("SafeArea/Special Arrow Status");
                if (panel == null) return;
                _specialArrowPanel = panel.GetComponent<RectTransform>();
                _specialArrowStatus = panel.Find("Special Arrow Text").GetComponent<TMP_Text>();
                _specialArrowFill = panel.Find("Special Arrow Track/Special Arrow Fill").GetComponent<Image>();
            }

            if (_playerCombatComponent == null || !_playerCombatComponent.HasSpecialArrowUnlocked)
            {
                if (_specialArrowPanel.gameObject.activeSelf) _specialArrowPanel.gameObject.SetActive(false);
                return;
            }

            if (!_specialArrowPanel.gameObject.activeSelf) _specialArrowPanel.gameObject.SetActive(true);

            bool drawing = _playerCombatComponent.IsDrawingSpecialArrow;
            float cd = _playerCombatComponent.SpecialArrowCooldownRemaining;
            bool cooling = !drawing && cd > 0f;

            _specialArrowStatus.text = drawing
                ? "DRAWING SURYA ARROW..."
                : (cooling ? $"SURYA ARROW  {cd:0.0}s" : "SURYA ARROW READY  [R]");

            Color emeraldReady = new Color(.48f, 1f, .62f, 1f);
            Color solarGold = new Color(1f, .86f, .32f, 1f);
            _specialArrowStatus.color = drawing ? solarGold : (cooling ? new Color(.62f, .76f, .65f, 1f) : emeraldReady);
            _specialArrowFill.color = drawing ? solarGold : (cooling ? new Color(.35f, .58f, .42f, 1f) : emeraldReady);
            _specialArrowFill.fillAmount = drawing
                ? 1f
                : (cooling ? 1f - Mathf.Clamp01(cd / Mathf.Max(.01f, _playerCombatComponent.SpecialArrowCooldown)) : 1f);
        }



        private void OnEnable()
        {
            Health.OnHealthChanged += OnHealthChanged;
            QuestManager.OnQuestStarted += OnQuestStarted;
            QuestManager.OnObjectiveCompleted += OnObjectiveCompleted;
            QuestManager.OnObjectiveProgressChanged += OnObjectiveProgressChanged;
            QuestManager.OnQuestCompleted += OnQuestCompleted;
            CampaignProgressionManager.OnChapterStarted += OnChapterStarted;
            CampaignProgressionManager.OnCampaignQuestStarted += OnCampaignQuestStarted;
            InteractionController.OnTargetChanged += OnInteractionTargetChanged;
            InteractionController.OnPromptChanged += OnInteractionPromptChanged;
            PlayerCombat.OnAimStateChanged += OnAimStateChanged;
            ChapterDialogueHudPanel.OnDialogueStateChanged += OnDialogueStateChanged;
        }

        private void OnDisable()
        {
            Health.OnHealthChanged -= OnHealthChanged;
            QuestManager.OnQuestStarted -= OnQuestStarted;
            QuestManager.OnObjectiveCompleted -= OnObjectiveCompleted;
            QuestManager.OnObjectiveProgressChanged -= OnObjectiveProgressChanged;
            QuestManager.OnQuestCompleted -= OnQuestCompleted;
            CampaignProgressionManager.OnChapterStarted -= OnChapterStarted;
            CampaignProgressionManager.OnCampaignQuestStarted -= OnCampaignQuestStarted;
            InteractionController.OnTargetChanged -= OnInteractionTargetChanged;
            InteractionController.OnPromptChanged -= OnInteractionPromptChanged;
            PlayerCombat.OnAimStateChanged -= OnAimStateChanged;
            ChapterDialogueHudPanel.OnDialogueStateChanged -= OnDialogueStateChanged;
        }

        private void ResolveHudVisualReferences()
        {
            if (_healthPanel == null) _healthPanel = FindChild("HealthPanel");
            if (_questPanel == null) _questPanel = FindChild("QuestPanel");
            if (_interactionPromptPanel == null) _interactionPromptPanel = FindChild("InteractionPrompt");
            if (_aimReticle == null) _aimReticle = FindChild("AimReticle");
            if (_healthText == null) _healthText = FindChildComponent<TMP_Text>("HealthValue");
            if (_questTitleText == null) _questTitleText = FindChildComponent<TMP_Text>("QuestTitle");
            if (_chapterTitleText == null) _chapterTitleText = FindChildComponent<TMP_Text>("ChapterTitle");
            if (_objectiveText == null) _objectiveText = FindChildComponent<TMP_Text>("CurrentObjective");
            if (_objectiveProgressText == null)
            {
                _objectiveProgressText = FindChildComponent<TMP_Text>("ObjectiveProgress")
                    ?? FindChildComponent<TMP_Text>("ObjectiveBadge/ObjectiveProgress");
            }
            if (_interactionPromptText == null) _interactionPromptText = FindChildComponent<TMP_Text>("PromptText");
            if (_interactionDescriptionText == null) _interactionDescriptionText = FindChildComponent<TMP_Text>("DescriptionText");
            if (_healthFillImage == null) _healthFillImage = FindChildComponent<Image>("HealthFill");
        }

        private GameObject FindChild(string childName)
        {
            Transform child = transform.Find("SafeArea/" + childName);
            return child != null ? child.gameObject : null;
        }

        private TComponent FindChildComponent<TComponent>(string childName) where TComponent : Component
        {
            Transform child = transform.Find("SafeArea/" + childName);
            return child != null ? child.GetComponent<TComponent>() : null;
        }

        private void ResolveSceneReferences()
        {
            if (_playerHealthComponent == null)
            {
                GameObject player = GameObject.FindWithTag("Player");
                if (player != null) _playerHealthComponent = player.GetComponent<Health>();
            }

            if (_questManagerComponent == null) _questManagerComponent = Object.FindAnyObjectByType<QuestManager>();
            if (_campaignProgressionManagerComponent == null) _campaignProgressionManagerComponent = Object.FindAnyObjectByType<CampaignProgressionManager>();
            if (_interactionControllerComponent == null) _interactionControllerComponent = Object.FindAnyObjectByType<InteractionController>();
            if (_playerCombatComponent == null) _playerCombatComponent = Object.FindAnyObjectByType<PlayerCombat>();
        }

        private void InitializeHud()
        {
            if (_healthPanel != null) _healthPanel.SetActive(_playerHealthComponent != null);
            if (_questPanel != null) _questPanel.SetActive(_questManagerComponent != null);
            if (_interactionPromptPanel != null) _interactionPromptPanel.SetActive(false);
            if (_aimReticle != null) _aimReticle.SetActive(_playerCombatComponent != null && _playerCombatComponent.IsAiming);

            if (_playerHealthComponent != null)
            {
                float initHealth = _playerHealthComponent.IsInitialized
                    ? _playerHealthComponent.CurrentHealth
                    : _playerHealthComponent.MaximumHealth;
                UpdateHealth(initHealth, _playerHealthComponent.MaximumHealth, snapImmediately: true);
            }

            if (_questManagerComponent != null)
            {
                UpdateQuest(_questManagerComponent);
            }

            if (_campaignProgressionManagerComponent != null)
            {
                UpdateChapterTitle(_campaignProgressionManagerComponent.CurrentChapter);
                if (_campaignProgressionManagerComponent.CurrentQuest != null)
                {
                    UpdateQuestTitle(_campaignProgressionManagerComponent.CurrentQuest.Title);
                }
            }

            if (_questManagerComponent != null)
            {
                UpdateObjectiveProgress(_questManagerComponent.CompletedObjectiveCount, _questManagerComponent.TotalObjectiveCount);
            }

            if (_interactionControllerComponent != null && _interactionControllerComponent.CurrentTarget != null)
            {
                UpdateInteractionPrompt(
                    _interactionControllerComponent.CurrentTarget.Prompt,
                    _interactionControllerComponent.CurrentTarget.Description);
            }
        }

        private void OnHealthChanged(Health healthComponent, float currentHealth, float maximumHealth)
        {
            if (healthComponent != _playerHealthComponent) return;
            bool isInitialRestore = !_playerHealthComponent.IsInitialized;
            UpdateHealth(currentHealth, maximumHealth, snapImmediately: isInitialRestore);
        }

        private void OnQuestStarted(QuestManager questManager)
        {
            if (questManager != _questManagerComponent) return;
            UpdateQuest(questManager);
        }

        private void OnObjectiveCompleted(QuestManager questManager, QuestObjectiveId objectiveId)
        {
            if (questManager != _questManagerComponent) return;
            UpdateQuest(questManager);
        }

        private void OnQuestCompleted(QuestManager questManager)
        {
            if (questManager != _questManagerComponent) return;
            UpdateQuest(questManager);
        }

        private void OnChapterStarted(ChapterDefinition chapterDefinition)
        {
            UpdateChapterTitle(chapterDefinition);
        }

        private void OnCampaignQuestStarted(QuestDefinition questDefinition)
        {
            if (questDefinition == null) return;
            UpdateQuestTitle(questDefinition.Title);
        }

        private void OnObjectiveProgressChanged(QuestManager questManager, int completedCount, int totalCount)
        {
            if (questManager != _questManagerComponent) return;
            UpdateObjectiveProgress(completedCount, totalCount);
        }

        private void OnInteractionTargetChanged(Interactable interactable)
        {
            UpdateInteractionPrompt(
                interactable != null ? interactable.Prompt : string.Empty,
                interactable != null ? interactable.Description : string.Empty);
        }

        private void OnInteractionPromptChanged(string prompt)
        {
            if (string.IsNullOrWhiteSpace(prompt))
            {
                UpdateInteractionPrompt(string.Empty, string.Empty);
                return;
            }

            string description = _interactionControllerComponent != null && _interactionControllerComponent.CurrentTarget != null
                ? _interactionControllerComponent.CurrentTarget.Description
                : string.Empty;
            UpdateInteractionPrompt(prompt, description);
        }

        private void OnAimStateChanged(bool isAiming)
        {
            if (_aimReticle != null) _aimReticle.SetActive(isAiming && !_isDialogueOpen);
        }

        private void OnDialogueStateChanged(bool isOpen)
        {
            _isDialogueOpen = isOpen;
            if (isOpen)
            {
                if (_interactionPromptPanel != null) _interactionPromptPanel.SetActive(false);
                if (_aimReticle != null) _aimReticle.SetActive(false);
            }
            else
            {
                UpdateInteractionPrompt(_cachedPrompt, _cachedDescription);
            }
        }

        private void UpdateHealth(float currentHealth, float maximumHealth, bool snapImmediately = false)
        {
            if (_healthBarAnimator != null)
            {
                _healthBarAnimator.SetTarget(currentHealth, maximumHealth, snapImmediately);
                return;
            }

            float normalizedHealth = maximumHealth > 0f ? Mathf.Clamp01(currentHealth / maximumHealth) : 0f;
            if (_healthFillImage != null)
            {
                _healthFillImage.fillAmount = normalizedHealth;
                _healthFillImage.color = normalizedHealth > 0.30f
                    ? Color.white
                    : new Color(1.0f, 0.55f, 0.50f, 1f);
            }
            if (_healthText != null) _healthText.text = Mathf.CeilToInt(currentHealth) + " / " + Mathf.CeilToInt(maximumHealth);
        }

        private void UpdateQuest(QuestManager questManager)
        {
            if (_campaignProgressionManagerComponent == null || _campaignProgressionManagerComponent.CurrentQuest == null)
            {
                UpdateQuestTitle(questManager.QuestTitle);
            }

            if (_objectiveText != null) _objectiveText.text = questManager.GetCurrentObjectiveDescription();
        }

        private void UpdateChapterTitle(ChapterDefinition chapterDefinition)
        {
            if (_chapterTitleText != null)
            {
                _chapterTitleText.text = chapterDefinition != null
                    ? "CHAPTER " + chapterDefinition.ChapterNumber.ToString("00") + "  ·  ROYAL CHRONICLE"
                    : string.Empty;
            }
        }

        private void UpdateQuestTitle(string questTitle)
        {
            if (_questTitleText != null) _questTitleText.text = questTitle;
        }

        private void UpdateObjectiveProgress(int completedCount, int totalCount)
        {
            if (_objectiveProgressText != null)
            {
                _objectiveProgressText.text = "OBJECTIVES  " + completedCount + " / " + totalCount;
            }
        }

        private void UpdateInteractionPrompt(string prompt, string description)
        {
            _cachedPrompt = prompt ?? string.Empty;
            _cachedDescription = description ?? string.Empty;

            bool hasPrompt = !_isDialogueOpen && !string.IsNullOrWhiteSpace(prompt);
            if (_interactionPromptPanel != null) _interactionPromptPanel.SetActive(hasPrompt);
            if (_interactionPromptText != null)
            {
                string inputHint = Touchscreen.current != null ? "USE" : "E";
                _interactionPromptText.text = hasPrompt ? inputHint + "  ·  " + prompt : string.Empty;
            }

            if (_interactionDescriptionText != null)
            {
                _interactionDescriptionText.text = hasPrompt ? description : string.Empty;
                _interactionDescriptionText.gameObject.SetActive(hasPrompt && !string.IsNullOrWhiteSpace(description));
            }
        }
    }
}
