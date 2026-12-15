using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Source.Combat;

namespace Source.Enemies
{
    public class EnemyWorldHealthBar : MonoBehaviour
    {
        [SerializeField] private Health _healthComponent;
        [SerializeField] private Image _fillImage;
        [SerializeField] private TMP_Text _valueText;
        [SerializeField] private GameObject _visualRoot;

        private Camera _mainCamera;
        private AnimatedHealthBarEffect _barAnimator;

        private void Awake()
        {
            if (_healthComponent == null)
            {
                _healthComponent = GetComponentInParent<Health>();
            }

            // A misplaced bar must never billboard, scale or hide the actor.
            if (GetComponent<Health>() != null)
            {
                enabled = false;
                return;
            }

            if (_visualRoot == null)
            {
                _visualRoot = gameObject;
            }

            Color normalColor = _fillImage != null ? _fillImage.color : new Color(0.86f, 0.22f, 0.16f, 1f);
            Color lowColor = new Color(1f, 0.28f, 0.18f, 1f);
            _barAnimator = new AnimatedHealthBarEffect(
                _fillImage,
                _valueText,
                _visualRoot != null ? _visualRoot.transform : transform,
                normalColor,
                lowColor);

            _mainCamera = Camera.main;
            if (_healthComponent != null)
            {
                float initHealth = _healthComponent.IsInitialized
                    ? _healthComponent.CurrentHealth
                    : _healthComponent.MaximumHealth;
                RefreshBar(initHealth, _healthComponent.MaximumHealth, snapImmediately: true);
            }
        }

        private void Start()
        {
            if (_healthComponent != null && !_healthComponent.IsDefeated)
            {
                RefreshBar(_healthComponent.CurrentHealth, _healthComponent.MaximumHealth, snapImmediately: true);
            }
        }

        private void OnEnable()
        {
            Health.OnHealthChanged += OnAnyHealthChanged;
            Health.OnDefeated += OnAnyDefeated;

            if (_healthComponent != null && !_healthComponent.IsDefeated)
            {
                if (_visualRoot != null) _visualRoot.SetActive(true);
                float initHealth = _healthComponent.IsInitialized
                    ? _healthComponent.CurrentHealth
                    : _healthComponent.MaximumHealth;
                RefreshBar(initHealth, _healthComponent.MaximumHealth, snapImmediately: true);
            }
        }

        private void OnDisable()
        {
            Health.OnHealthChanged -= OnAnyHealthChanged;
            Health.OnDefeated -= OnAnyDefeated;
        }

        private void LateUpdate()
        {
            _barAnimator?.Tick(Time.deltaTime);

            if (_mainCamera == null) _mainCamera = Camera.main;
            if (_mainCamera == null) return;

            transform.rotation = Quaternion.LookRotation(
                transform.position - _mainCamera.transform.position,
                Vector3.up);
        }

        private void OnAnyHealthChanged(Health health, float current, float max)
        {
            if (_healthComponent == null || health != _healthComponent) return;
            bool isInitialRestore = !_healthComponent.IsInitialized;
            RefreshBar(current, max, snapImmediately: isInitialRestore);
        }

        private void OnAnyDefeated(Health defeated)
        {
            if (_healthComponent == null || defeated != _healthComponent) return;
            if (_visualRoot != null) _visualRoot.SetActive(false);
        }

        private void RefreshBar(float current, float max, bool snapImmediately = false)
        {
            if (_barAnimator != null)
            {
                _barAnimator.SetTarget(current, max, snapImmediately);
                return;
            }

            float normalized = max > 0f ? Mathf.Clamp01(current / max) : 0f;
            if (_fillImage != null) _fillImage.fillAmount = normalized;
            if (_valueText != null) _valueText.text = Mathf.CeilToInt(current) + " / " + Mathf.CeilToInt(max);
        }
    }
}
