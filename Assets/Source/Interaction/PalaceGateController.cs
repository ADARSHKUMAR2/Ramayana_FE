using UnityEngine;
using UnityEngine.Events;

namespace Source.Interaction
{
    public enum PalaceGateState
    {
        Closed,
        Opening,
        Open,
        Closing
    }

    public class PalaceGateController : MonoBehaviour
    {
        public static event UnityAction<PalaceGateState> OnPalaceGateStateChanged;

        public static void RaisePalaceGateStateChanged(PalaceGateState state)
        {
            OnPalaceGateStateChanged?.Invoke(state);
        }

        [Header("Door Pivots")]
        [SerializeField] private Transform _leftDoorPivot;
        [SerializeField] private Transform _rightDoorPivot;

        [Header("Gate Motion")]
        [SerializeField] private float _openAngle = 95f;
        [SerializeField] private float _swingSpeed = 65f;
        [SerializeField] private bool _autoOpenOnPlayerProximity = true;

        public PalaceGateState CurrentState { get; private set; } = PalaceGateState.Closed;

        private float _currentAngle;
        private float _targetAngle;

        private void Update()
        {
            if (Mathf.Approximately(_currentAngle, _targetAngle)) return;

            _currentAngle = Mathf.MoveTowards(_currentAngle, _targetAngle, _swingSpeed * Time.deltaTime);
            ApplyDoorRotations(_currentAngle);

            if (!Mathf.Approximately(_currentAngle, _targetAngle)) return;

            SetState(_targetAngle > 0.1f ? PalaceGateState.Open : PalaceGateState.Closed);
        }

        public void OpenGate()
        {
            _targetAngle = _openAngle;
            SetState(PalaceGateState.Opening);
        }

        public void CloseGate()
        {
            _targetAngle = 0f;
            SetState(PalaceGateState.Closing);
        }

        public void ToggleGate()
        {
            if (CurrentState == PalaceGateState.Open || CurrentState == PalaceGateState.Opening)
            {
                CloseGate();
                return;
            }

            OpenGate();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!_autoOpenOnPlayerProximity || other == null) return;
            if (!other.CompareTag("Player")) return;

            OpenGate();
        }

        private void ApplyDoorRotations(float angle)
        {
            if (_leftDoorPivot != null)
            {
                _leftDoorPivot.localRotation = Quaternion.Euler(0f, -angle, 0f);
            }

            if (_rightDoorPivot != null)
            {
                _rightDoorPivot.localRotation = Quaternion.Euler(0f, angle, 0f);
            }
        }

        private void SetState(PalaceGateState newState)
        {
            if (CurrentState == newState) return;
            CurrentState = newState;
            RaisePalaceGateStateChanged(newState);
        }
    }
}
