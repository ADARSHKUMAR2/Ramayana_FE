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

        private void Awake()
        {
            if (_healthComponent == null)
            {
                _healthComponent = GetComponentInParent<Health>();
            }

            if (_visualRoot == null)
            {
                _visualRoot = gameObject;
            }

            _mainCamera = Camera.main;
            if (_healthComponent != null)
            {
                RefreshBar(_healthComponent.CurrentHealth, _healthComponent.MaximumHealth);
            }
        }

        private void OnEnable()
        {
            Health.OnHealthChanged += OnAnyHealthChanged;
            Health.OnDefeated += OnAnyDefeated;

            if (_healthComponent != null && !_healthComponent.IsDefeated)
            {
                if (_visualRoot != null) _visualRoot.SetActive(true);
                RefreshBar(_healthComponent.CurrentHealth, _healthComponent.MaximumHealth);
            }
        }

        private void OnDisable()
        {
            Health.OnHealthChanged -= OnAnyHealthChanged;
            Health.OnDefeated -= OnAnyDefeated;
        }

        private void LateUpdate()
        {
            if (_mainCamera == null) _mainCamera = Camera.main;
            if (_mainCamera == null) return;

            transform.rotation = Quaternion.LookRotation(
                transform.position - _mainCamera.transform.position,
                Vector3.up);
        }

        private void OnAnyHealthChanged(Health health, float current, float max)
        {
            if (_healthComponent == null || health != _healthComponent) return;
            RefreshBar(current, max);
        }

        private void OnAnyDefeated(Health defeated)
        {
            if (_healthComponent == null || defeated != _healthComponent) return;
            if (_visualRoot != null) _visualRoot.SetActive(false);
        }

        private void RefreshBar(float current, float max)
        {
            float normalized = max > 0f ? Mathf.Clamp01(current / max) : 0f;
            if (_fillImage != null) _fillImage.fillAmount = normalized;
            if (_valueText != null) _valueText.text = Mathf.CeilToInt(current) + " / " + Mathf.CeilToInt(max);
        }
    }
}
