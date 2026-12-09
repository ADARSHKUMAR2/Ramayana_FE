using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Source.Combat
{
    /// <summary>
    /// Shared smooth health-bar animator supporting foreground fill glide, a delayed
    /// trailing damage bar, a brief scale punch on hit, and smooth HP text interpolation.
    /// </summary>
    public sealed class AnimatedHealthBarEffect
    {
        private readonly Image _fillImage;
        private readonly TMP_Text _valueText;
        private readonly Transform _punchTransform;
        private readonly Color _normalFillColor;
        private readonly Color _lowFillColor;
        private readonly Color _flashFillColor = new Color(1f, 0.92f, 0.80f, 1f);
        private readonly Color _trailColor = new Color(1f, 0.84f, 0.38f, 0.92f);

        private Image _damageTrailImage;
        private Vector3 _basePunchScale = Vector3.one;

        private float _targetFill = 1f;
        private float _displayedFill = 1f;
        private float _trailFill = 1f;
        private float _trailHoldTimer;
        private float _targetValue;
        private float _displayedValue;
        private float _maxValue;
        private float _hitFlashTimer;
        private bool _hasInitialized;

        private const float FillSpeed = 1.25f;
        private const float TrailHoldDuration = 0.28f;
        private const float TrailCatchupSpeed = 0.70f;
        private const float HitFlashDuration = 0.22f;
        private const float PunchAmount = 0.08f;

        public float DisplayedFill => _displayedFill;
        public float TrailFill => _trailFill;
        public float TargetFill => _targetFill;

        public AnimatedHealthBarEffect(
            Image fillImage,
            TMP_Text valueText,
            Transform punchTransform,
            Color normalFillColor,
            Color lowFillColor)
        {
            _fillImage = fillImage;
            _valueText = valueText;
            _punchTransform = punchTransform;
            _normalFillColor = normalFillColor;
            _lowFillColor = lowFillColor;

            if (_punchTransform != null)
            {
                _basePunchScale = _punchTransform.localScale;
            }

            EnsureDamageTrailImage();
        }

        public void SetTarget(float currentHealth, float maximumHealth, bool snapImmediately = false)
        {
            float normalized = maximumHealth > 0f ? Mathf.Clamp01(currentHealth / maximumHealth) : 0f;
            bool tookDamage = _hasInitialized && !snapImmediately && normalized < _targetFill - 0.0001f;

            _maxValue = maximumHealth;
            _targetValue = Mathf.Max(0f, currentHealth);
            _targetFill = normalized;

            if (!_hasInitialized || snapImmediately)
            {
                _hasInitialized = true;
                _displayedFill = normalized;
                _trailFill = normalized;
                _displayedValue = _targetValue;
                _trailHoldTimer = 0f;
                _hitFlashTimer = 0f;
                ApplyVisuals();
                return;
            }

            if (tookDamage)
            {
                _trailFill = Mathf.Max(_trailFill, _displayedFill);
                _trailHoldTimer = TrailHoldDuration;
                _hitFlashTimer = HitFlashDuration;
            }
            else if (normalized > _trailFill)
            {
                _trailFill = normalized;
                _trailHoldTimer = 0f;
            }
        }

        public void Tick(float deltaTime)
        {
            if (!_hasInitialized || deltaTime <= 0f) return;

            if (!Mathf.Approximately(_displayedFill, _targetFill))
            {
                float step = Mathf.Max(FillSpeed * deltaTime, Mathf.Abs(_targetFill - _displayedFill) * Mathf.Clamp01(deltaTime * 5.5f));
                _displayedFill = Mathf.MoveTowards(_displayedFill, _targetFill, step);
            }

            if (_trailHoldTimer > 0f)
            {
                _trailHoldTimer -= deltaTime;
            }
            else if (_trailFill > _displayedFill)
            {
                float trailStep = Mathf.Max(TrailCatchupSpeed * deltaTime, (_trailFill - _displayedFill) * Mathf.Clamp01(deltaTime * 3.0f));
                _trailFill = Mathf.MoveTowards(_trailFill, _displayedFill, trailStep);
            }
            else if (_trailFill < _displayedFill)
            {
                _trailFill = _displayedFill;
            }

            if (!Mathf.Approximately(_displayedValue, _targetValue))
            {
                float valSpeed = Mathf.Max(_maxValue * 1.4f, 15f) * deltaTime;
                _displayedValue = Mathf.MoveTowards(_displayedValue, _targetValue, valSpeed);
            }

            if (_hitFlashTimer > 0f)
            {
                _hitFlashTimer = Mathf.Max(0f, _hitFlashTimer - deltaTime);
            }

            ApplyVisuals();
        }

        private void ApplyVisuals()
        {
            float flashWeight = _hitFlashTimer > 0f ? (_hitFlashTimer / HitFlashDuration) : 0f;

            if (_fillImage != null)
            {
                _fillImage.fillAmount = _displayedFill;
                Color baseCol = _targetFill > 0.30f ? _normalFillColor : _lowFillColor;
                _fillImage.color = Color.Lerp(baseCol, _flashFillColor, flashWeight * 0.8f);
            }

            if (_damageTrailImage != null)
            {
                _damageTrailImage.fillAmount = _trailFill;
                _damageTrailImage.enabled = _trailFill > _displayedFill + 0.002f;
            }

            if (_punchTransform != null)
            {
                _punchTransform.localScale = _basePunchScale * (1f + PunchAmount * flashWeight);
            }

            if (_valueText != null)
            {
                int disp = Mathf.Max(0, Mathf.CeilToInt(_displayedValue));
                int maxInt = Mathf.Max(1, Mathf.CeilToInt(_maxValue));
                if (_targetValue <= 0f && _displayedValue <= 0.05f) disp = 0;
                _valueText.text = disp + " / " + maxInt;
            }
        }

        private void EnsureDamageTrailImage()
        {
            if (_fillImage == null || _damageTrailImage != null) return;

            Transform parent = _fillImage.transform.parent;
            if (parent == null) return;

            Transform existing = parent.Find("DamageTrailFill");
            if (existing != null)
            {
                _damageTrailImage = existing.GetComponent<Image>();
                return;
            }

            GameObject trailGo = Object.Instantiate(_fillImage.gameObject, parent);
            trailGo.name = "DamageTrailFill";
            trailGo.transform.SetSiblingIndex(_fillImage.transform.GetSiblingIndex());

            _damageTrailImage = trailGo.GetComponent<Image>();
            if (_damageTrailImage != null)
            {
                _damageTrailImage.color = _trailColor;
                _damageTrailImage.raycastTarget = false;
                _damageTrailImage.fillAmount = _trailFill;
                _damageTrailImage.enabled = false;
            }
        }
    }
}
