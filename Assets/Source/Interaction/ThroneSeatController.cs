using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using Source.Player;

namespace Source.Interaction
{
    public enum ThroneSeatState
    {
        Vacant,
        Occupied
    }

    public class ThroneSeatController : MonoBehaviour
    {
        public static event UnityAction<ThroneSeatState> OnThroneSeatStateChanged;

        public static void RaiseThroneSeatStateChanged(ThroneSeatState state)
        {
            OnThroneSeatStateChanged?.Invoke(state);
        }

        private static readonly int MoveSpeedHash = Animator.StringToHash("MoveSpeed");

        [Header("Throne References")]
        [SerializeField] private Transform _sitAnchor;
        [SerializeField] private Transform _dismountPoint;
        [SerializeField] private InputActionAsset _inputActions;

        public ThroneSeatState CurrentState { get; private set; } = ThroneSeatState.Vacant;

        private GameObject _playerInRange;
        private GameObject _seatedCharacter;
        private CharacterController _seatedCharacterControllerComponent;
        private PlayerController _seatedPlayerControllerComponent;
        private Animator _seatedAnimatorComponent;
        private InputAction _interactAction;

        private void Awake()
        {
            if (_inputActions == null) return;

            InputActionMap playerMap = _inputActions.FindActionMap("Player", false);
            if (playerMap != null)
            {
                _interactAction = playerMap.FindAction("Interact", false);
            }
        }

        private void OnEnable()
        {
            if (_interactAction == null) return;

            _interactAction.performed += OnInteractPerformed;
            _interactAction.Enable();
        }

        private void OnDisable()
        {
            if (_interactAction == null) return;

            _interactAction.performed -= OnInteractPerformed;
            _interactAction.Disable();
        }

        public void SitOnThrone(GameObject character)
        {
            if (CurrentState == ThroneSeatState.Occupied || character == null || _sitAnchor == null) return;

            _seatedCharacter = character;
            _seatedCharacterControllerComponent = character.GetComponent<CharacterController>();
            _seatedPlayerControllerComponent = character.GetComponent<PlayerController>();
            _seatedAnimatorComponent = character.GetComponent<Animator>();

            if (_seatedPlayerControllerComponent != null)
            {
                _seatedPlayerControllerComponent.enabled = false;
            }

            if (_seatedCharacterControllerComponent != null)
            {
                _seatedCharacterControllerComponent.enabled = false;
            }

            character.transform.SetPositionAndRotation(_sitAnchor.position, _sitAnchor.rotation);

            if (_seatedAnimatorComponent != null)
            {
                _seatedAnimatorComponent.SetFloat(MoveSpeedHash, 0f);
            }

            CurrentState = ThroneSeatState.Occupied;
            RaiseThroneSeatStateChanged(CurrentState);
        }

        public void StandUpFromThrone()
        {
            if (CurrentState == ThroneSeatState.Vacant || _seatedCharacter == null) return;

            Vector3 exitPos = _dismountPoint != null ? _dismountPoint.position : (_sitAnchor.position + _sitAnchor.forward * 1.6f);
            Quaternion exitRot = _dismountPoint != null ? _dismountPoint.rotation : _sitAnchor.rotation;

            _seatedCharacter.transform.SetPositionAndRotation(exitPos, exitRot);

            if (_seatedCharacterControllerComponent != null)
            {
                _seatedCharacterControllerComponent.enabled = true;
            }

            if (_seatedPlayerControllerComponent != null)
            {
                _seatedPlayerControllerComponent.enabled = true;
            }

            _seatedCharacter = null;
            _seatedCharacterControllerComponent = null;
            _seatedPlayerControllerComponent = null;
            _seatedAnimatorComponent = null;

            CurrentState = ThroneSeatState.Vacant;
            RaiseThroneSeatStateChanged(CurrentState);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other == null || !other.CompareTag("Player")) return;
            _playerInRange = other.gameObject;
        }

        private void OnTriggerExit(Collider other)
        {
            if (other == null || other.gameObject != _playerInRange) return;
            _playerInRange = null;
        }

        private void OnInteractPerformed(InputAction.CallbackContext context)
        {
            if (CurrentState == ThroneSeatState.Occupied)
            {
                StandUpFromThrone();
                return;
            }

            if (_playerInRange == null) return;
            SitOnThrone(_playerInRange);
        }
    }
}
