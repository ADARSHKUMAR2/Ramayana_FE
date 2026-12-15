using UnityEngine;
using Source.Interaction;

namespace Source.Quests
{
    /// <summary>
    /// Reveals a character or prop's visual renderers only once its target quest objective becomes active (or afterward),
    /// while keeping the root Interactable component alive for QuestManager availability refreshes.
    /// </summary>
    public class ObjectiveVisibilityGate : MonoBehaviour
    {
        [SerializeField] private QuestManager _questManager;
        [SerializeField] private QuestObjectiveId _requiredObjectiveId = QuestObjectiveId.ConfrontSurpanakha;
        [SerializeField] private bool _stayVisibleAfterCompletion = true;

        private Renderer[] _cachedRenderers;
        private Light[] _cachedLights;
        private bool _hasUnlocked;

        private void Awake()
        {
            if (_questManager == null)
            {
                _questManager = FindAnyObjectByType<QuestManager>();
            }

            _cachedRenderers = GetComponentsInChildren<Renderer>(true);
            _cachedLights = GetComponentsInChildren<Light>(true);
        }

        private void OnEnable()
        {
            QuestManager.OnQuestStarted += HandleQuestEvent;
            QuestManager.OnObjectiveCompleted += HandleObjectiveCompleted;
            RefreshVisibility();
        }

        private void OnDisable()
        {
            QuestManager.OnQuestStarted -= HandleQuestEvent;
            QuestManager.OnObjectiveCompleted -= HandleObjectiveCompleted;
        }

        private void Start()
        {
            RefreshVisibility();
        }

        private void HandleQuestEvent(QuestManager qm)
        {
            RefreshVisibility();
        }

        private void HandleObjectiveCompleted(QuestManager qm, QuestObjectiveId objectiveId)
        {
            RefreshVisibility();
        }

        public void RefreshVisibility()
        {
            if (_questManager == null)
            {
                _questManager = FindAnyObjectByType<QuestManager>();
            }

            bool isActiveNow = _questManager != null && _questManager.IsObjectiveCurrentlyActive(_requiredObjectiveId);
            if (isActiveNow)
            {
                _hasUnlocked = true;
            }

            bool shouldShow = isActiveNow || (_stayVisibleAfterCompletion && _hasUnlocked);
            SetVisualsVisible(shouldShow);
        }

        private void SetVisualsVisible(bool visible)
        {
            if (_cachedRenderers != null)
            {
                for (int i = 0; i < _cachedRenderers.Length; i++)
                {
                    if (_cachedRenderers[i] != null)
                    {
                        _cachedRenderers[i].enabled = visible;
                    }
                }
            }

            if (_cachedLights != null)
            {
                for (int i = 0; i < _cachedLights.Length; i++)
                {
                    if (_cachedLights[i] != null)
                    {
                        _cachedLights[i].enabled = visible;
                    }
                }
            }
        }
    }
}
