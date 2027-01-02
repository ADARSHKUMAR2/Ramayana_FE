using Source.Combat;
using UnityEngine;
using UnityEngine.UI;

namespace Source.UI
{
    /// <summary>
    /// Crisp, dynamic royal archery reticle mounted on the HUD center anchor.
    /// Visible during hip-fire (relaxed spread) and precision AIM (tight lotus focus),
    /// shifts to crimson-amber when locked onto a valid target under the center dot,
    /// kicks on shot recoil, and flashes a diagonal X hit-marker on confirmed hits.
    /// </summary>
    public sealed class RoyalAimReticle : MonoBehaviour
    {
        private static readonly Color GoldIdle = new Color(1f, 0.91f, 0.62f, 0.94f);
        private static readonly Color GoldAim = new Color(1f, 0.84f, 0.30f, 1f);
        private static readonly Color TargetLock = new Color(1f, 0.36f, 0.24f, 1f);
        private static readonly Color HitFlashColor = new Color(1f, 0.96f, 0.72f, 1f);
        private static readonly Color DarkOutline = new Color(0.06f, 0.03f, 0.03f, 0.86f);

        private PlayerCombat _combat;
        private Health _playerHealth;
        private bool _built;
        private bool _dialogueOpen;

        private RectTransform _container;
        private Image _centerDot;
        private RectTransform[] _ticks = new RectTransform[4];
        private Image[] _tickImages = new Image[4];
        private RectTransform _diamondRing;
        private Image _diamondImage;
        private RectTransform _hitGroup;
        private Image[] _hitImages = new Image[4];

        private float _currentGap = 18f;
        private float _recoil;
        private float _hitFlash;
        private float _lockBlend;
        private float _aimBlend;
        private bool _hasTarget;

        public void Initialize(PlayerCombat combat, Health playerHealth)
        {
            _combat = combat;
            _playerHealth = playerHealth;
            EnsureBuilt();
            UpdateVisibility();
        }

        public void SetDialogueOpen(bool open)
        {
            _dialogueOpen = open;
            UpdateVisibility();
        }

        private void OnEnable()
        {
            PlayerCombat.OnArrowFired += OnArrowFired;
            Health.OnDamageReceived += OnDamageReceived;
        }

        private void OnDisable()
        {
            PlayerCombat.OnArrowFired -= OnArrowFired;
            Health.OnDamageReceived -= OnDamageReceived;
        }

        private void OnArrowFired()
        {
            _recoil = 1f;
        }

        private void OnDamageReceived(Health victim, float amount)
        {
            if (victim == null || amount <= 0f || victim == _playerHealth || victim.CompareTag("Player")) return;
            _hitFlash = 1f;
        }

        private void EnsureBuilt()
        {
            if (_built) return;
            _built = true;

            // Hide the older static PNG image on this root object without disabling the RectTransform
            // so PlayerCombat.GetAimRay() continues sampling this exact center point.
            var oldImg = GetComponent<Image>();
            if (oldImg != null)
            {
                oldImg.enabled = false;
                oldImg.raycastTarget = false;
            }

            var rt = transform as RectTransform;
            if (rt != null)
            {
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = Vector2.zero;
                rt.sizeDelta = new Vector2(72f, 72f);
            }

            var containerGo = new GameObject("ReticleGraphics", typeof(RectTransform));
            containerGo.transform.SetParent(transform, false);
            _container = containerGo.GetComponent<RectTransform>();
            _container.anchorMin = _container.anchorMax = new Vector2(0.5f, 0.5f);
            _container.pivot = new Vector2(0.5f, 0.5f);
            _container.sizeDelta = new Vector2(72f, 72f);

            // Subtle outer diamond focus ring (frames the aim point when drawing the bow)
            _diamondRing = CreateBar("DiamondRing", _container, new Vector2(28f, 28f), new Color(1f, 0.85f, 0.35f, 0.25f), 45f, false, out _diamondImage);
            _diamondImage.color = new Color(0f, 0f, 0f, 0f);
            var diamondOutline = _diamondRing.gameObject.AddComponent<Outline>();
            diamondOutline.effectColor = new Color(1f, 0.86f, 0.36f, 0.28f);
            diamondOutline.effectDistance = new Vector2(1.5f, -1.5f);

            // 4 cardinal ticks (top, right, bottom, left)
            Vector2[] tickSizes =
            {
                new Vector2(3.2f, 12f), // top
                new Vector2(12f, 3.2f), // right
                new Vector2(3.2f, 12f), // bottom
                new Vector2(12f, 3.2f), // left
            };
            for (int i = 0; i < 4; i++)
            {
                _ticks[i] = CreateBar($"Tick_{i}", _container, tickSizes[i], GoldIdle, 0f, true, out _tickImages[i]);
            }

            // Razor-sharp center jewel dot (rotated 45 deg into a diamond)
            var dotRt = CreateBar("CenterDot", _container, new Vector2(5.5f, 5.5f), GoldIdle, 45f, true, out _centerDot);
            dotRt.anchoredPosition = Vector2.zero;

            // Diagonal X hit-marker flashed briefly when an enemy takes damage
            var hitGo = new GameObject("HitMarker", typeof(RectTransform));
            hitGo.transform.SetParent(_container, false);
            _hitGroup = hitGo.GetComponent<RectTransform>();
            _hitGroup.anchorMin = _hitGroup.anchorMax = new Vector2(0.5f, 0.5f);
            _hitGroup.pivot = new Vector2(0.5f, 0.5f);
            _hitGroup.sizeDelta = new Vector2(44f, 44f);
            float[] hitAngles = { 45f, -45f, 135f, -135f };
            Vector2[] hitOffsets =
            {
                new Vector2(-9f, 9f),
                new Vector2(9f, 9f),
                new Vector2(9f, -9f),
                new Vector2(-9f, -9f),
            };
            for (int i = 0; i < 4; i++)
            {
                var hrt = CreateBar($"Hit_{i}", _hitGroup, new Vector2(10f, 2.8f), new Color(1f, 1f, 1f, 0f), hitAngles[i], true, out _hitImages[i]);
                hrt.anchoredPosition = hitOffsets[i];
            }
        }

        private static RectTransform CreateBar(string name, Transform parent, Vector2 size, Color color, float rotZ, bool withOutline, out Image img)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.localRotation = Quaternion.Euler(0f, 0f, rotZ);

            img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;

            if (withOutline)
            {
                var outline = go.AddComponent<Outline>();
                outline.effectColor = DarkOutline;
                outline.effectDistance = new Vector2(1.1f, -1.1f);
            }
            return rt;
        }

        private void UpdateVisibility()
        {
            bool visible = _combat != null && _combat.isActiveAndEnabled &&
                           !_dialogueOpen &&
                           (_playerHealth == null || !_playerHealth.IsDefeated);
            if (_container != null && _container.gameObject.activeSelf != visible)
            {
                _container.gameObject.SetActive(visible);
            }
        }

        private void LateUpdate()
        {
            if (!_built) return;
            if (!gameObject.activeSelf) gameObject.SetActive(true);

            UpdateVisibility();
            if (_container == null || !_container.gameObject.activeSelf) return;

            float dt = Time.unscaledDeltaTime;
            bool paused = Time.timeScale <= 0f;
            _container.gameObject.SetActive(!paused);
            if (paused) return;

            bool aiming = _combat.IsAiming;
            _hasTarget = _combat.SampleAimLock(out _);

            _aimBlend = Mathf.MoveTowards(_aimBlend, aiming ? 1f : 0f, dt * 10f);
            _lockBlend = Mathf.MoveTowards(_lockBlend, _hasTarget ? 1f : 0f, dt * 12f);
            _recoil = Mathf.MoveTowards(_recoil, 0f, dt * 5.2f);
            _hitFlash = Mathf.MoveTowards(_hitFlash, 0f, dt * 5.4f);

            float targetGap = Mathf.Lerp(17.5f, 9.0f, _aimBlend) - (_lockBlend * 2.0f) + (_recoil * 11.5f);
            _currentGap = Mathf.Lerp(_currentGap, targetGap, Mathf.Clamp01(dt * 18f));

            Color baseTint = Color.Lerp(GoldIdle, GoldAim, _aimBlend);
            Color tint = Color.Lerp(baseTint, TargetLock, _lockBlend);

            float tickLen = Mathf.Lerp(11.5f, 13.5f, _aimBlend) + (_lockBlend * 1.5f);
            float tickThick = Mathf.Lerp(2.8f, 3.2f, _aimBlend) + (_lockBlend * 0.4f);

            Vector2[] dirs = { Vector2.up, Vector2.right, Vector2.down, Vector2.left };
            for (int i = 0; i < 4; i++)
            {
                _ticks[i].anchoredPosition = dirs[i] * _currentGap;
                _ticks[i].sizeDelta = (i % 2 == 0) ? new Vector2(tickThick, tickLen) : new Vector2(tickLen, tickThick);
                _tickImages[i].color = tint;
            }

            float dotSize = Mathf.Lerp(5.5f, 6.2f, _aimBlend) + (_lockBlend * 1.8f);
            _centerDot.rectTransform.sizeDelta = new Vector2(dotSize, dotSize);
            _centerDot.color = _hasTarget ? new Color(1f, 0.92f, 0.72f, 1f) : tint;

            // Gentle focus diamond appears when aiming or locked onto a target
            float ringAlpha = Mathf.Max(_aimBlend * 0.72f, _lockBlend * 0.85f);
            float ringSize = Mathf.Lerp(40f, 27f, _aimBlend) - (_lockBlend * 3f) + (_recoil * 9f);
            _diamondRing.sizeDelta = new Vector2(ringSize, ringSize);
            _diamondRing.localRotation = Quaternion.Euler(0f, 0f, 45f);
            var ringOutline = _diamondRing.GetComponent<Outline>();
            if (ringOutline != null)
            {
                Color rc = tint;
                rc.a = ringAlpha;
                ringOutline.effectColor = rc;
            }

            // Crisp X hit-marker burst
            if (_hitGroup != null)
            {
                float s = Mathf.Lerp(1.38f, 0.95f, _hitFlash);
                _hitGroup.localScale = Vector3.one * s;
                Color hc = HitFlashColor;
                hc.a = _hitFlash;
                for (int i = 0; i < 4; i++) _hitImages[i].color = hc;
            }
        }
    }
}
