using UnityEngine;
using Source.Combat;
using Source.Interaction;

namespace Source.Quests
{
    /// <summary>
    /// Unlocks Lord Rama's special Surya Arrow on collection during Chapter 5's
    /// Agastya Grove exploration objective and hides the world relic visual.
    /// </summary>
    public class SpecialArrowPickup : MonoBehaviour
    {
        [SerializeField] private Interactable _interactable;
        [SerializeField] private GameObject _pickupVisualRoot;
        [SerializeField] private Light _pickupGlowLight;

        private bool _collected;

        private void Awake()
        {
            if (_interactable == null) _interactable = GetComponent<Interactable>();
        }

        private void OnEnable()
        {
            Interactable.OnInteracted += HandleInteracted;
        }

        private void OnDisable()
        {
            Interactable.OnInteracted -= HandleInteracted;
        }

        private void HandleInteracted(Interactable interacted)
        {
            if (_collected || interacted == null) return;
            if (_interactable != null && interacted != _interactable) return;

            _collected = true;
            if (_pickupVisualRoot != null) _pickupVisualRoot.SetActive(false);
            if (_pickupGlowLight != null) _pickupGlowLight.enabled = false;

            PlayerCombat combat = FindAnyObjectByType<PlayerCombat>();
            if (combat != null)
            {
                combat.UnlockSpecialArrow();
            }
        }
    }
}
