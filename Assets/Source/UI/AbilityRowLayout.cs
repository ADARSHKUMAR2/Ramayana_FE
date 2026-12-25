using UnityEngine;

namespace Source.UI
{
    [RequireComponent(typeof(RectTransform))]
    public sealed class AbilityRowLayout : MonoBehaviour
    {
        [SerializeField] private Vector2 _inset = new Vector2(24, 105);
        [SerializeField] private float _leftPanelsWidth = 524;
        [SerializeField] private float _compactTop = 340;
        [SerializeField, Range(.5f,1.5f)] private float _scale = 1;

        private void OnEnable() => Fit();
        private void OnRectTransformDimensionsChange() => Fit();

        internal void ExpandForStormArts()
        {
            _scale = Mathf.Min(.87f, _scale);
            _leftPanelsWidth = Mathf.Max(616, _leftPanelsWidth);
            ((RectTransform)transform).SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 872);
            Fit();
        }

        private void Fit()
        {
            var row = (RectTransform)transform;
            if (!(row.parent is RectTransform safe) || row.rect.width <= 0 || safe.rect.width <= 0) return;
            float space = safe.rect.width - _leftPanelsWidth - _inset.x;
            bool compact = space < row.rect.width * _scale * .82f;
            float width = compact ? safe.rect.width - 2 * _inset.x : space;
            row.localScale = Vector3.one * Mathf.Clamp(width / row.rect.width, .1f, _scale);
            row.anchoredPosition = new Vector2(-_inset.x, compact ? _compactTop * -1 : -_inset.y);
        }
    }
}
