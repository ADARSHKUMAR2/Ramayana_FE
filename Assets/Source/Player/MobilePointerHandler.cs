using UnityEngine;
using UnityEngine.EventSystems;

namespace Source.Player
{
    public class MobilePointerHandler : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler
    {
        private MobileInputController _mobileInputControllerComponent;
        private string _pointerDownMethod;
        private string _pointerUpMethod;
        private string _dragMethod;

        public void Configure(
            MobileInputController mobileInputControllerComponent,
            string pointerDownMethod,
            string pointerUpMethod,
            string dragMethod)
        {
            _mobileInputControllerComponent = mobileInputControllerComponent;
            _pointerDownMethod = pointerDownMethod;
            _pointerUpMethod = pointerUpMethod;
            _dragMethod = dragMethod;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_mobileInputControllerComponent == null || string.IsNullOrEmpty(_pointerDownMethod)) return;

            InvokeConfiguredHandler(_pointerDownMethod, eventData);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (_mobileInputControllerComponent == null || string.IsNullOrEmpty(_pointerUpMethod)) return;

            InvokeConfiguredHandler(_pointerUpMethod, eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (_mobileInputControllerComponent == null || string.IsNullOrEmpty(_dragMethod)) return;

            InvokeConfiguredHandler(_dragMethod, eventData);
        }

        private void InvokeConfiguredHandler(string methodName, PointerEventData eventData)
        {
            switch (methodName)
            {
                case nameof(MobileInputController.HandleMovePointerDown):
                    _mobileInputControllerComponent.HandleMovePointerDown(eventData);
                    break;
                case nameof(MobileInputController.HandleMovePointerUp):
                    _mobileInputControllerComponent.HandleMovePointerUp(eventData);
                    break;
                case nameof(MobileInputController.HandleMoveDrag):
                    _mobileInputControllerComponent.HandleMoveDrag(eventData);
                    break;
                case nameof(MobileInputController.HandleLookPointerDown):
                    _mobileInputControllerComponent.HandleLookPointerDown(eventData);
                    break;
                case nameof(MobileInputController.HandleLookPointerUp):
                    _mobileInputControllerComponent.HandleLookPointerUp(eventData);
                    break;
                case nameof(MobileInputController.HandleLookDrag):
                    _mobileInputControllerComponent.HandleLookDrag(eventData);
                    break;
                case nameof(MobileInputController.HandleAimPointerDown):
                    _mobileInputControllerComponent.HandleAimPointerDown(eventData);
                    break;
                case nameof(MobileInputController.HandleAimPointerUp):
                    _mobileInputControllerComponent.HandleAimPointerUp(eventData);
                    break;
                case nameof(MobileInputController.HandleSprintPointerDown):
                    _mobileInputControllerComponent.HandleSprintPointerDown(eventData);
                    break;
                case nameof(MobileInputController.HandleSprintPointerUp):
                    _mobileInputControllerComponent.HandleSprintPointerUp(eventData);
                    break;
            }
        }
    }
}