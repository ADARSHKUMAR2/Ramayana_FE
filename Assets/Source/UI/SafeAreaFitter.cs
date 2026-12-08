using UnityEngine;

namespace Source.UI
{
    [RequireComponent(typeof(RectTransform))]
    public class SafeAreaFitter : MonoBehaviour
    {
        private RectTransform _rectTransform;
        private Rect _lastSafeArea;
        private Vector2Int _lastScreenSize;
        private Vector2 _baseOffsetMin;
        private Vector2 _baseOffsetMax;

        private void Awake()
        {
            _rectTransform = GetComponent<RectTransform>();
            _baseOffsetMin = _rectTransform.offsetMin;
            _baseOffsetMax = _rectTransform.offsetMax;
            ApplySafeArea();
        }

        private void Update()
        {
            Vector2Int screenSize = new Vector2Int(Screen.width, Screen.height);
            if (_lastSafeArea == Screen.safeArea && _lastScreenSize == screenSize) return;

            ApplySafeArea();
        }

        private void ApplySafeArea()
        {
            Rect safeArea = Screen.safeArea;
            _lastSafeArea = safeArea;
            _lastScreenSize = new Vector2Int(Screen.width, Screen.height);

            Vector2 anchorMin = safeArea.position;
            Vector2 anchorMax = safeArea.position + safeArea.size;
            anchorMin.x /= Screen.width;
            anchorMin.y /= Screen.height;
            anchorMax.x /= Screen.width;
            anchorMax.y /= Screen.height;

            _rectTransform.anchorMin = anchorMin;
            _rectTransform.anchorMax = anchorMax;
            _rectTransform.offsetMin = _baseOffsetMin;
            _rectTransform.offsetMax = _baseOffsetMax;
        }
    }
}