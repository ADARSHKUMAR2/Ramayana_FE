using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Source.Player
{
    public class MobileInputController : MonoBehaviour
    {
        public static event UnityAction<Vector2> OnMoveInputChanged;
        public static event UnityAction<Vector2> OnLookInputChanged;
        public static event UnityAction OnJumpRequested;
        public static event UnityAction<bool> OnSprintStateChanged;
        public static event UnityAction<bool> OnAimStateChanged;
        public static event UnityAction OnFireRequested;
        public static event UnityAction OnInteractRequested;

        public static void RaiseMoveInputChanged(Vector2 input) => OnMoveInputChanged?.Invoke(input);
        public static void RaiseLookInputChanged(Vector2 input) => OnLookInputChanged?.Invoke(input);
        public static void RaiseJumpRequested() => OnJumpRequested?.Invoke();
        public static void RaiseSprintStateChanged(bool isSprinting) => OnSprintStateChanged?.Invoke(isSprinting);
        public static void RaiseAimStateChanged(bool isAiming) => OnAimStateChanged?.Invoke(isAiming);
        public static void RaiseFireRequested() => OnFireRequested?.Invoke();
        public static void RaiseInteractRequested() => OnInteractRequested?.Invoke();

        [SerializeField, Min(20f)] private float _joystickRadius = 90f;
        [SerializeField, Min(0.01f)] private float _lookSensitivity = 0.18f;
        [SerializeField] private bool _hideWhenNoTouchscreen = true;

        private RectTransform _moveAreaRectTransform;
        private RectTransform _moveStickRectTransform;
        private int _movePointerId = int.MinValue;
        private int _lookPointerId = int.MinValue;
        private Vector2 _moveAreaCenter;
        private Vector2 _lastLookPosition;
        private Vector2 _moveInput;
        private bool _isTouchDevice;

        private void Awake()
        {
            _isTouchDevice = Touchscreen.current != null;
            if (_hideWhenNoTouchscreen && !_isTouchDevice)
            {
                gameObject.SetActive(false);
            }
        }

        public bool IsTouchDevice => _isTouchDevice;

        public void Configure(RectTransform moveAreaRectTransform, RectTransform moveStickRectTransform)
        {
            _moveAreaRectTransform = moveAreaRectTransform;
            _moveStickRectTransform = moveStickRectTransform;
        }

        public void ConfigureTouchVisibility(bool hideWhenNoTouchscreen)
        {
            _hideWhenNoTouchscreen = hideWhenNoTouchscreen;
        }

        public void OnMoveAreaPointerDown(PointerEventData eventData)
        {
            if (_moveAreaRectTransform == null || _moveStickRectTransform == null) return;
            if (_movePointerId != int.MinValue) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    _moveAreaRectTransform,
                    eventData.position,
                    eventData.pressEventCamera,
                    out _moveAreaCenter)) return;

            _movePointerId = eventData.pointerId;
            UpdateMoveStick(eventData.position, eventData.pressEventCamera);
        }

        public void OnMoveAreaDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != _movePointerId) return;
            UpdateMoveStick(eventData.position, eventData.pressEventCamera);
        }

        public void OnMoveAreaPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != _movePointerId) return;

            _movePointerId = int.MinValue;
            _moveInput = Vector2.zero;
            _moveStickRectTransform.anchoredPosition = Vector2.zero;
            RaiseMoveInputChanged(_moveInput);
        }

        public void OnLookAreaPointerDown(PointerEventData eventData)
        {
            if (_lookPointerId != int.MinValue) return;

            _lookPointerId = eventData.pointerId;
            _lastLookPosition = eventData.position;
        }

        public void OnLookAreaDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != _lookPointerId) return;

            Vector2 delta = eventData.position - _lastLookPosition;
            _lastLookPosition = eventData.position;
            RaiseLookInputChanged(delta * _lookSensitivity);
        }

        public void OnLookAreaPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != _lookPointerId) return;

            _lookPointerId = int.MinValue;
        }

        public void OnJumpButtonPressed() => RaiseJumpRequested();
        public void OnFireButtonPressed() => RaiseFireRequested();
        public void OnInteractButtonPressed() => RaiseInteractRequested();

        public void OnAimButtonPressed() => RaiseAimStateChanged(true);
        public void OnAimButtonReleased() => RaiseAimStateChanged(false);

        public void OnSprintButtonPressed() => RaiseSprintStateChanged(true);
        public void OnSprintButtonReleased() => RaiseSprintStateChanged(false);

        public void HandleAimPointerDown(PointerEventData eventData) => OnAimButtonPressed();
        public void HandleAimPointerUp(PointerEventData eventData) => OnAimButtonReleased();
        public void HandleSprintPointerDown(PointerEventData eventData) => OnSprintButtonPressed();
        public void HandleSprintPointerUp(PointerEventData eventData) => OnSprintButtonReleased();

        private void UpdateMoveStick(Vector2 screenPosition, Camera eventCamera)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    _moveAreaRectTransform,
                    screenPosition,
                    eventCamera,
                    out Vector2 localPosition)) return;

            Vector2 displacement = localPosition - _moveAreaCenter;
            displacement = Vector2.ClampMagnitude(displacement, _joystickRadius);
            _moveInput = displacement / _joystickRadius;
            _moveStickRectTransform.anchoredPosition = _moveAreaCenter + displacement;
            RaiseMoveInputChanged(_moveInput);
        }

        public void HandleMovePointerDown(PointerEventData eventData)
        {
            OnMoveAreaPointerDown(eventData);
        }

        public void HandleMoveDrag(PointerEventData eventData)
        {
            OnMoveAreaDrag(eventData);
        }

        public void HandleMovePointerUp(PointerEventData eventData)
        {
            OnMoveAreaPointerUp(eventData);
        }

        public void HandleLookPointerDown(PointerEventData eventData)
        {
            OnLookAreaPointerDown(eventData);
        }

        public void HandleLookDrag(PointerEventData eventData)
        {
            OnLookAreaDrag(eventData);
        }

        public void HandleLookPointerUp(PointerEventData eventData)
        {
            OnLookAreaPointerUp(eventData);
        }
    }
}