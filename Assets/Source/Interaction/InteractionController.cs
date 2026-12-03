using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using Source.Player;

namespace Source.Interaction
{
    public class InteractionController : MonoBehaviour
    {
        public static event UnityAction<Interactable> OnTargetChanged;
        public static event UnityAction<string> OnPromptChanged;
        public static void RaiseTargetChanged(Interactable interactable) => OnTargetChanged?.Invoke(interactable);
        public static void RaisePromptChanged(string prompt) => OnPromptChanged?.Invoke(prompt);

        [Header("Detection")]
        [SerializeField, Min(0.5f)] private float _interactionDistance = 3f;
        [SerializeField] private LayerMask _interactionLayers = ~0;
        [SerializeField] private InputActionAsset _inputActions;

        public Interactable CurrentTarget { get; private set; }

        private InputAction _interactAction;

        private void Awake()
        {
            if (_inputActions == null) return;

            InputActionMap playerMap = _inputActions.FindActionMap("Player", false);
            _interactAction = playerMap?.FindAction("Interact", false);
        }

        private void OnEnable()
        {
            MobileInputController.OnInteractRequested += OnMobileInteractRequested;
            if (_interactAction == null) return;

            _interactAction.performed += OnInteractPerformed;
            _interactAction.Enable();
        }

        private void OnDisable()
        {
            MobileInputController.OnInteractRequested -= OnMobileInteractRequested;
            if (_interactAction != null)
            {
                _interactAction.performed -= OnInteractPerformed;
                _interactAction.Disable();
            }
            SetCurrentTarget(null);
        }

        private void Update()
        {
            UpdateCurrentTarget();
        }

        private void UpdateCurrentTarget()
        {
            Collider[] nearbyColliders = Physics.OverlapSphere(
                transform.position,
                _interactionDistance,
                _interactionLayers,
                QueryTriggerInteraction.Collide);

            Interactable closestTarget = null;
            float closestDistanceSquared = float.MaxValue;

            for (int index = 0; index < nearbyColliders.Length; index++)
            {
                Interactable candidate = nearbyColliders[index].GetComponentInParent<Interactable>();
                if (candidate == null || !candidate.CanInteract(gameObject)) continue;

                float distanceSquared = (candidate.transform.position - transform.position).sqrMagnitude;
                if (distanceSquared >= closestDistanceSquared) continue;

                closestDistanceSquared = distanceSquared;
                closestTarget = candidate;
            }

            SetCurrentTarget(closestTarget);
        }

        private void OnInteractPerformed(InputAction.CallbackContext context)
        {
            InteractWithCurrentTarget();
        }

        private void OnMobileInteractRequested()
        {
            InteractWithCurrentTarget();
        }

        private void InteractWithCurrentTarget()
        {
            if (CurrentTarget == null) return;
            CurrentTarget.Interact(gameObject);
            UpdateCurrentTarget();
        }

        private void SetCurrentTarget(Interactable target)
        {
            if (CurrentTarget == target) return;

            CurrentTarget = target;
            RaiseTargetChanged(target);
            RaisePromptChanged(target != null ? target.Prompt : string.Empty);
        }
    }
}