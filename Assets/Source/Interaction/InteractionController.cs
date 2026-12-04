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
        [SerializeField, Min(0f)] private float _targetExitBuffer = 0.35f;
        [SerializeField] private LayerMask _interactionLayers = ~0;
        [SerializeField] private InputActionAsset _inputActions;

        public Interactable CurrentTarget { get; private set; }

        private InputAction _interactAction;
        private bool _ownsInteractAction;

        private void Awake()
        {
            ResolveInteractAction();
        }

        private void OnEnable()
        {
            MobileInputController.OnInteractRequested += OnMobileInteractRequested;
            ResolveInteractAction();
            if (_interactAction == null)
            {
                // Debug.LogError("[InteractionController] Could not create or resolve the Interact input action.", this);
                return;
            }

            _interactAction.performed += OnInteractPerformed;
            _interactAction.Enable();
        }

        private void OnDisable()
        {
            MobileInputController.OnInteractRequested -= OnMobileInteractRequested;
            if (_interactAction != null)
            {
                _interactAction.performed -= OnInteractPerformed;
                if (_ownsInteractAction)
                {
                    _interactAction.Disable();
                    _interactAction.Dispose();
                    _interactAction = null;
                    _ownsInteractAction = false;
                }
            }
            SetCurrentTarget(null);
        }

        private void Update()
        {
            UpdateCurrentTarget();
        }

        private void UpdateCurrentTarget()
        {
            if (CurrentTarget != null && !CurrentTarget.CanInteract(gameObject))
            {
                SetCurrentTarget(null);
            }

            float detectionDistance = CurrentTarget != null
                ? _interactionDistance + _targetExitBuffer
                : _interactionDistance;

            Collider[] nearbyColliders = Physics.OverlapSphere(
                transform.position,
                detectionDistance,
                _interactionLayers,
                QueryTriggerInteraction.Collide);

            Interactable closestTarget = null;
            float closestDistanceSquared = float.MaxValue;

            for (int index = 0; index < nearbyColliders.Length; index++)
            {
                Interactable candidate = nearbyColliders[index].GetComponentInParent<Interactable>();
                if (candidate == null || !candidate.CanInteract(gameObject)) continue;

                Collider candidateCollider = nearbyColliders[index];
                Vector3 nearestPoint = candidateCollider.ClosestPoint(transform.position);
                float distanceSquared = (nearestPoint - transform.position).sqrMagnitude;

                if (candidate == CurrentTarget)
                {
                    closestTarget = candidate;
                    closestDistanceSquared = distanceSquared;
                    break;
                }

                if (distanceSquared > _interactionDistance * _interactionDistance) continue;
                if (distanceSquared >= closestDistanceSquared) continue;

                closestDistanceSquared = distanceSquared;
                closestTarget = candidate;
            }

            SetCurrentTarget(closestTarget);
        }

        private void ResolveInteractAction()
        {
            if (_interactAction != null) return;

            if (_inputActions != null)
            {
                InputActionMap playerMap = _inputActions.FindActionMap("Player", false);
                _interactAction = playerMap?.FindAction("Interact", false);
            }

            if (_interactAction != null) return;

            _interactAction = new InputAction("Interact", InputActionType.Button, "<Keyboard>/e");
            _ownsInteractAction = true;
            // Debug.LogWarning("[InteractionController] Player/Interact action was not assigned; using the E-key fallback action.", this);
        }

        private void OnInteractPerformed(InputAction.CallbackContext context)
        {
            // Debug.Log("[InteractionController] Interact input received from " + context.control.displayName + ".", this);
            InteractWithCurrentTarget();
        }

        private void OnMobileInteractRequested()
        {
            // Debug.Log("[InteractionController] Mobile interact input received.", this);
            InteractWithCurrentTarget();
        }

        private void InteractWithCurrentTarget()
        {
            if (CurrentTarget == null)
            {
                // Debug.LogWarning("[InteractionController] Interact pressed, but no interactable is currently in range.", this);
                return;
            }

            // Debug.Log("[InteractionController] Interacting with '" + CurrentTarget.name + "' (" + CurrentTarget.Type + ", objective " + CurrentTarget.ObjectiveId + ").", CurrentTarget);
            CurrentTarget.Interact(gameObject);
            UpdateCurrentTarget();
        }

        private void SetCurrentTarget(Interactable target)
        {
            if (CurrentTarget == target) return;

            CurrentTarget = target;
            // Debug.Log(target != null
            //     ? "[InteractionController] Target acquired: '" + target.name + "'. Prompt: " + target.Prompt
            //     : "[InteractionController] Target cleared; no interactable in range.", this);
            RaiseTargetChanged(target);
            RaisePromptChanged(target != null ? target.Prompt : string.Empty);
        }
    }
}