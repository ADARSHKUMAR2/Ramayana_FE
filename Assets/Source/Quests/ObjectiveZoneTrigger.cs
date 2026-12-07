using UnityEngine;
using Source.Interaction;

namespace Source.Quests
{
    [RequireComponent(typeof(Collider))]
    public class ObjectiveZoneTrigger : MonoBehaviour
    {
        [SerializeField] private QuestManager _questManagerComponent;
        [SerializeField] private QuestObjectiveId _objectiveId = QuestObjectiveId.ExploreAyodhyaCourtyard;
        [SerializeField] private string _requiredTag = "Player";
        [SerializeField] private bool _triggerOnce = true;

        private bool _hasTriggered;

        private void Awake()
        {
            Collider triggerCollider = GetComponent<Collider>();
            if (triggerCollider != null)
            {
                triggerCollider.isTrigger = true;
            }

            if (_questManagerComponent == null)
            {
                _questManagerComponent = FindAnyObjectByType<QuestManager>();
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_triggerOnce && _hasTriggered) return;
            if (other == null || !other.CompareTag(_requiredTag)) return;

            if (_questManagerComponent == null)
            {
                _questManagerComponent = FindAnyObjectByType<QuestManager>();
            }

            if (_questManagerComponent == null || !_questManagerComponent.IsObjectiveCurrentlyActive(_objectiveId)) return;

            _hasTriggered = true;
            _questManagerComponent.CompleteObjective(_objectiveId);

            if (_triggerOnce)
            {
                Collider triggerCollider = GetComponent<Collider>();
                if (triggerCollider != null) triggerCollider.enabled = false;
            }
        }
    }
}
