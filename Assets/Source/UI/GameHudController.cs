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
        private RoyalAimReticle _royalReticle;
        private bool _isDialogueOpen;
        private string _cachedPrompt = string.Empty;
        private string _cachedDescription = string.Empty;
        [Header("Combat abilities")]
        [SerializeField] private AbilitySlotUI _guard;
        [SerializeField] private AbilitySlotUI _astra;
        [SerializeField] private AbilitySlotUI _surya;

        private void Awake()
        {
            ResolveHudVisualReferences();
            RoyalFrame.Mount(_questPanel);
            RoyalFrame.Mount(_interactionPromptPanel);
            RoyalFrame.Type(_chapterTitleText, RoyalFrame.Gold, 16);
            RoyalFrame.Type(_questTitleText, RoyalFrame.Ivory, 23);
            RoyalFrame.Type(_objectiveText, RoyalFrame.Ivory, 23);
            RoyalFrame.Type(_interactionPromptText, RoyalFrame.Ivory, 26);
            RoyalFrame.Type(_interactionDescriptionText, RoyalFrame.Gold, 19);
            NormalizeQuestPanelLayout();
            ResolveSceneReferences();
            _healthBarAnimator = new AnimatedHealthBarEffect(
                _healthFillImage,
                _healthText,
                _healthPanel != null ? _healthPanel.transform : null,
                Color.white,
                new Color(1.0f, 0.55f, 0.50f, 1f));
            InitializeHud();

        }

        private void WireTopRightAbilityClicks()
        {
            void Hook(AbilitySlotUI slot, UnityEngine.Events.UnityAction action)
            {
                if (slot == null) return;
                if (!slot.TryGetComponent<Button>(out var btn))
                    btn = slot.gameObject.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(action);
                // Ensure the slot root graphic receives taps even if child icons have raycastTarget off
                if (!slot.TryGetComponent<Image>(out var hit))
                {
                    hit = slot.gameObject.AddComponent<Image>();
                    hit.color = new Color(1f, 1f, 1f, 0f);
                }
                hit.raycastTarget = true;
                btn.targetGraphic = hit;
            }
            if (_astra && _playerCombatComponent && _playerCombatComponent.HasStormArts)
            {
                if (_healthPanel)
                {
                    _herb = Instantiate(_astra, _healthPanel.transform);
                    _herb.SetStormArt(false, true);
                    var rect = (RectTransform)_herb.transform;
                    rect.anchorMin = rect.anchorMax = new Vector2(1,.5f);
                    rect.anchoredPosition = new Vector2(82,-9);
                    rect.localScale = Vector3.one * .81f;
                    Hook(_herb, _playerCombatComponent.TrySanjeevani);
                    _playerCombatComponent.RecoveryChime += _herb.PlayRecoveryChime;
                }
                var row = (RectTransform)_astra.transform.parent;
                _wind = Instantiate(_astra, row);
                _chain = Instantiate(_astra, row);
                _wind.SetStormArt(true);
                _chain.SetStormArt(false);
                var slots = new[] { _guard, _astra, _surya, _wind, _chain };
                for (int index = 0; index < slots.Length; ++index)
                    if (slots[index]) ((RectTransform)slots[index].transform).anchoredPosition = new Vector2((index - 2) * 172, 0);
                if (row.TryGetComponent<AbilityRowLayout>(out var layout)) layout.ExpandForStormArts();
                Hook(_wind, _playerCombatComponent.CastVayu);
                Hook(_chain, _playerCombatComponent.CastVajra);
            }
            Hook(_guard, () => _playerCombatComponent?.TryGuard());
            Hook(_astra, () => _playerCombatComponent?.TryTriggerDivineAstra());
            Hook(_surya, () =>
            {
                if (_playerCombatComponent != null && _playerCombatComponent.HasSpecialArrowUnlocked)
                    _playerCombatComponent.TryFireSpecialArrow();
            });
        }

        private AbilitySlotUI _wind, _chain, _herb;
        private bool _placedShrine;
        private float _nextShrineCheck;

        private void OnDestroy()
        {
            if (trail) Destroy(trail.gameObject);
            if (_playerCombatComponent && _herb != null)
                _playerCombatComponent.RecoveryChime -= _herb.PlayRecoveryChime;
        }

        private void TryPlaceShrine()
        {
            if (_placedShrine || !_questManagerComponent || Time.time < _nextShrineCheck || _isDialogueOpen) return;
            _nextShrineCheck = Time.time + .75f;
            var q = _questManagerComponent;
            if (q.CompletedObjectiveCount >= q.TotalObjectiveCount) return;
            var id = q.Objectives[q.CompletedObjectiveCount].Id;
            if (id != QuestObjectiveId.DefendAyodhyaRange && id != QuestObjectiveId.SurviveForestAmbush &&
                id != QuestObjectiveId.WinMithilaTrial && id != QuestObjectiveId.BreakExilePursuit &&
                id != QuestObjectiveId.DefendPanchavatiHermitage && id != QuestObjectiveId.PursueGoldenDeer &&
                !_playerCombatComponent.Wounded) return;
            var player = _playerCombatComponent.transform;
            if (!Source.Enemies.VanguardEncounter.FindOpening(player, -50, 8, out var spot, shrine: true)) return;
            SacredShrine.Place(spot, player);
            _placedShrine = true;
        }
        private Source.Enemies.VanguardEncounter _battle;
        private string _lastHint;

        RelicTrail trail;
        Source.Player.PlayerController explorer;
        private void Start()
        {
            WireTopRightAbilityClicks();
            CombatChainHud.Install(_chapterTitleText ? _chapterTitleText : _objectiveText);
            if (_astra && _playerCombatComponent) _astra.SetDivineArt(_playerCombatComponent.ActiveAstra);
            var player = _playerCombatComponent ? _playerCombatComponent.GetComponent<Source.Player.PlayerController>()
                : Object.FindAnyObjectByType<Source.Player.PlayerController>();
            explorer = player;
            trail = RelicTrail.Install(_playerCombatComponent, _chapterTitleText ? _chapterTitleText : _objectiveText);
            if (player)
                gameObject.AddComponent<AdventureTouchControls>().Initialize(player, _interactionPromptPanel, _interactionPromptText, _herb, _guard);
            if (_playerHealthComponent != null)
            {
                UpdateHealth(_playerHealthComponent.CurrentHealth, _playerHealthComponent.MaximumHealth, snapImmediately: true);
            }
        }

        private void Update()
        {
            _healthBarAnimator?.Tick(Time.deltaTime);
            if (trail) trail.Tick(explorer ? explorer.transform : null, explorer && explorer.isActiveAndEnabled &&
                !_isDialogueOpen && (!_playerHealthComponent || !_playerHealthComponent.IsDefeated), Time.deltaTime);
        }

        private void LateUpdate()
        {
            if (!_battle && _questManagerComponent && _questManagerComponent.RaiderPrefab)
                _battle = _questManagerComponent.GetComponent<Source.Enemies.VanguardEncounter>();
            if (_battle && _objectiveText && _battle.Hint != _lastHint)
            {
                _lastHint = _battle.Hint;
                _objectiveText.text = _lastHint ?? _questManagerComponent.GetCurrentObjectiveDescription();
            }
            var combat = _playerCombatComponent;
            bool available = combat && combat.isActiveAndEnabled && (!_playerHealthComponent || !_playerHealthComponent.IsDefeated);
            if (!available)
            {
                _herb?.ShowUnavailable();
                _wind?.ShowUnavailable();
                _chain?.ShowUnavailable();
                _guard?.ShowUnavailable();
                _astra?.ShowUnavailable();
                _surya?.ShowUnavailable();
                return;
            }

            if (_herb)
            {
                TryPlaceShrine();
                _herb.Display(combat.CanHeal, combat.Healing, combat.HerbRemaining, combat.HerbCooldown,
                    combat.ChannelRemaining, combat.HerbDuration);
            }
            _wind?.Display(combat.CanUseStormArts, combat.DrawingSky, combat.WindRemaining, combat.WindCooldown);
            _chain?.Display(combat.CanUseStormArts, false, combat.ChainRemaining, combat.ChainCooldown);
            bool guarding = combat.IsGuarding;
            bool casting = combat.IsExecutingAstra;
            bool drawing = combat.IsDrawingSpecialArrow;
            _guard?.Display(!combat.DrawingSky && !casting, guarding, combat.GuardCooldownRemaining, combat.GuardRecovery,
                combat.GuardRemaining, combat.GuardDuration);
            _astra?.Display(!combat.DrawingSky && !guarding && !drawing, casting, combat.AstraCooldownRemaining, combat.AstraCooldown);
            if (combat.HasSpecialArrowUnlocked)
                _surya?.Display(!combat.DrawingSky && !guarding && !casting, drawing, combat.SpecialArrowCooldownRemaining, combat.SpecialArrowCooldown);
            else
                _surya?.ShowUnavailable();
        }

        private void OnAstraStarted(Vector3 origin, Vector3 target)
        {
            if (_playerCombatComponent && _playerCombatComponent.IsExecutingAstra)
                _astra?.Activate();
        }

        private void OnSuryaStarted(float drawTime)
        {
            if (_playerCombatComponent && _playerCombatComponent.IsDrawingSpecialArrow)
                _surya?.Activate();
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
            PlayerCombat.OnDivineAstraTriggered += OnAstraStarted;
            PlayerCombat.OnSpecialArrowCharging += OnSuryaStarted;
            ChapterDialogueHudPanel.OnDialogueStateChanged += OnDialogueStateChanged;
        }

        private void OnDisable()
        {
            if (trail) trail.Tick(null, false, 0);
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
            PlayerCombat.OnDivineAstraTriggered -= OnAstraStarted;
            PlayerCombat.OnSpecialArrowCharging -= OnSuryaStarted;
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

        private void NormalizeQuestPanelLayout()
        {
            // Keep ChapterTitle, QuestTitle, and CurrentObjective crisply separated with zero overlap across Ch 1-6.
            if (_questPanel != null && _questPanel.transform is RectTransform qrt)
            {
                if (qrt.sizeDelta.y < 176f) qrt.sizeDelta = new Vector2(qrt.sizeDelta.x, 176f);
            }
            if (_chapterTitleText != null)
            {
                var rt = _chapterTitleText.rectTransform;
                rt.anchorMin = new Vector2(0f, 1f);
                rt.anchorMax = new Vector2(1f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(0f, -14f);
                rt.sizeDelta = new Vector2(-48f, 24f);
                _chapterTitleText.alignment = TextAlignmentOptions.MidlineLeft;
                _chapterTitleText.characterSpacing = 1.6f;
                _chapterTitleText.enableAutoSizing = true;
                _chapterTitleText.fontSizeMin = 12f;
                _chapterTitleText.fontSizeMax = 16f;
                _chapterTitleText.color = RoyalFrame.Gold;
            }
            if (_questTitleText != null)
            {
                var rt = _questTitleText.rectTransform;
                rt.anchorMin = new Vector2(0f, 1f);
                rt.anchorMax = new Vector2(1f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(0f, -42f);
                rt.sizeDelta = new Vector2(-48f, 34f);
                _questTitleText.alignment = TextAlignmentOptions.MidlineLeft;
                _questTitleText.enableAutoSizing = true;
                _questTitleText.fontSizeMin = 15f;
                _questTitleText.fontSizeMax = 23f;
                _questTitleText.color = RoyalFrame.Ivory;
            }
            if (_objectiveText != null)
            {
                var rt = _objectiveText.rectTransform;
                rt.anchorMin = new Vector2(0f, 0f);
                rt.anchorMax = new Vector2(1f, 1f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.offsetMin = new Vector2(24f, 14f);
                rt.offsetMax = new Vector2(-24f, -84f);
                _objectiveText.alignment = TextAlignmentOptions.TopLeft;
                _objectiveText.enableAutoSizing = true;
                _objectiveText.fontSizeMin = 14f;
                _objectiveText.fontSizeMax = 22f;
                _objectiveText.color = new Color(0.96f, 0.91f, 0.80f, 1f);
            }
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
            if (_playerCombatComponent && _aimReticle)
                _playerCombatComponent.SetAimReticle(_aimReticle.transform as RectTransform);
            if (_aimReticle != null && _playerCombatComponent != null)
            {
                _royalReticle = _aimReticle.GetComponent<RoyalAimReticle>() ?? _aimReticle.AddComponent<RoyalAimReticle>();
                _royalReticle.Initialize(_playerCombatComponent, _playerHealthComponent);
            }
        }

        private void InitializeHud()
        {
            if (_healthPanel != null) _healthPanel.SetActive(_playerHealthComponent != null);
            if (_questPanel != null) _questPanel.SetActive(_questManagerComponent != null);
            if (_interactionPromptPanel != null) _interactionPromptPanel.SetActive(false);
            if (_aimReticle != null) _aimReticle.SetActive(_playerCombatComponent != null);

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
            if (_aimReticle != null && _royalReticle == null) _aimReticle.SetActive(isAiming && !_isDialogueOpen);
        }

        private void OnDialogueStateChanged(bool isOpen)
        {
            _isDialogueOpen = isOpen;
            if (_royalReticle != null) _royalReticle.SetDialogueOpen(isOpen);
            if (isOpen)
            {
                if (_interactionPromptPanel != null) _interactionPromptPanel.SetActive(false);
                if (_aimReticle != null && _royalReticle == null) _aimReticle.SetActive(false);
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
                _interactionPromptText.text = hasPrompt ? "<color=#FFC767><b>[ " + inputHint + " ]</b></color>    " + prompt : string.Empty;
            }

            if (_interactionDescriptionText != null)
            {
                _interactionDescriptionText.text = hasPrompt ? description : string.Empty;
                _interactionDescriptionText.gameObject.SetActive(hasPrompt && !string.IsNullOrWhiteSpace(description));
            }
        }
    }
}
