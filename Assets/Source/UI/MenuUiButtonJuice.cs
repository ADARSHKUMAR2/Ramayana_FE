using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Source.UI
{
    /// <summary>
    /// Adds tactile Royal-gold hover, press, idle pulse, shimmer sweep, expanding ripple ring,
    /// radial spark burst, and soft synthesized bell chime to any UI Button (works in unscaled time).
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public sealed class MenuUiButtonJuice : MonoBehaviour,
        IPointerEnterHandler, IPointerExitHandler,
        IPointerDownHandler, IPointerUpHandler,
        IPointerClickHandler
    {
        private static AudioClip _tapChimeClip;
        private static AudioClip _hoverTickClip;
        private static AudioClip _lockedThudClip;
        private static AudioSource _sharedAudioSource;

        private static Sprite _ringSprite;
        private static Sprite _glowSprite;
        private static Sprite _sparkSprite;

        [SerializeField] private bool _isPrimaryCta;
        [SerializeField] private float _hoverScale = 1.07f;
        [SerializeField] private float _pressScale = 0.92f;
        [SerializeField] private float _idlePulseAmount = 0.028f;
        [SerializeField] private Color _accentColor = new Color(1.0f, 0.86f, 0.42f, 1f);

        private RectTransform _rect;
        private Button _button;
        private Canvas _rootCanvas;
        private RectTransform _fxLayer;
        private Image _targetImage;
        private Color _baseGraphicColor = Color.white;
        private Vector3 _baseScale = Vector3.one;
        private Vector2 _baseAnchoredPos;
        private bool _initialized;
        private bool _isHovered;
        private bool _isPressed;
        private float _punchTimer;
        private float _shakeTimer;
        private float _nextSheenTime;
        private Image _sheenOverlay;
        private Image _hoverGlowOverlay;

        public void Configure(bool isPrimaryCta, float hoverScale = 1.07f, Color? accent = null)
        {
            _isPrimaryCta = isPrimaryCta;
            _hoverScale = hoverScale;
            if (accent.HasValue) _accentColor = accent.Value;
            if (_isPrimaryCta) _nextSheenTime = Time.unscaledTime + Random.Range(1.2f, 2.4f);
        }

        private void Awake()
        {
            EnsureInitialized();
        }

        private void OnEnable()
        {
            EnsureInitialized();
            _isHovered = false;
            _isPressed = false;
            _punchTimer = 0f;
            _shakeTimer = 0f;
            if (_rect != null)
            {
                _rect.localScale = _baseScale;
            }
            if (_isPrimaryCta)
            {
                _nextSheenTime = Time.unscaledTime + Random.Range(1.4f, 2.6f);
            }
        }

        private void EnsureInitialized()
        {
            if (_initialized) return;
            _initialized = true;

            _rect = GetComponent<RectTransform>();
            _button = GetComponent<Button>();
            _targetImage = GetComponent<Image>();
            _baseScale = _rect.localScale == Vector3.zero ? Vector3.one : _rect.localScale;
            _baseAnchoredPos = _rect.anchoredPosition;
            if (_targetImage != null) _baseGraphicColor = _targetImage.color;

            _rootCanvas = GetComponentInParent<Canvas>();
            if (_rootCanvas != null) _rootCanvas = _rootCanvas.rootCanvas;
            EnsureSharedAssets();
            EnsureOverlayGraphics();
        }

        private void EnsureOverlayGraphics()
        {
            if (_targetImage == null) return;

            // Soft additive hover glow sitting just behind/around button content
            if (_hoverGlowOverlay == null && _glowSprite != null)
            {
                var glowGo = new GameObject("HoverGlow", typeof(RectTransform), typeof(Image));
                glowGo.transform.SetParent(transform, false);
                glowGo.transform.SetAsFirstSibling();
                var glowRect = glowGo.GetComponent<RectTransform>();
                glowRect.anchorMin = Vector2.zero;
                glowRect.anchorMax = Vector2.one;
                glowRect.offsetMin = new Vector2(-24f, -18f);
                glowRect.offsetMax = new Vector2(24f, 18f);
                _hoverGlowOverlay = glowGo.GetComponent<Image>();
                _hoverGlowOverlay.sprite = _glowSprite;
                _hoverGlowOverlay.color = new Color(_accentColor.r, _accentColor.g, _accentColor.b, 0f);
                _hoverGlowOverlay.raycastTarget = false;
            }

            // Diagonal sheen bar clipped to button bounds for CTA shimmer & tap sweep
            if (_sheenOverlay == null)
            {
                var maskGo = new GameObject("SheenContainer", typeof(RectTransform), typeof(RectMask2D));
                maskGo.transform.SetParent(transform, false);
                var maskRect = maskGo.GetComponent<RectTransform>();
                maskRect.anchorMin = Vector2.zero;
                maskRect.anchorMax = Vector2.one;
                maskRect.offsetMin = Vector2.zero;
                maskRect.offsetMax = Vector2.zero;

                var sheenGo = new GameObject("GoldSheen", typeof(RectTransform), typeof(Image));
                sheenGo.transform.SetParent(maskGo.transform, false);
                var sheenRect = sheenGo.GetComponent<RectTransform>();
                sheenRect.anchorMin = new Vector2(0.5f, 0f);
                sheenRect.anchorMax = new Vector2(0.5f, 1f);
                sheenRect.sizeDelta = new Vector2(56f, 80f);
                sheenRect.localRotation = Quaternion.Euler(0f, 0f, -24f);
                sheenRect.anchoredPosition = new Vector2(-420f, 0f);

                _sheenOverlay = sheenGo.GetComponent<Image>();
                _sheenOverlay.sprite = _glowSprite;
                _sheenOverlay.color = new Color(1f, 0.96f, 0.78f, 0f);
                _sheenOverlay.raycastTarget = false;
            }
        }

        private RectTransform GetFxLayer()
        {
            if (_fxLayer != null) return _fxLayer;
            if (_rootCanvas == null)
            {
                _rootCanvas = GetComponentInParent<Canvas>();
                if (_rootCanvas != null) _rootCanvas = _rootCanvas.rootCanvas;
            }
            if (_rootCanvas == null) return null;

            Transform existing = _rootCanvas.transform.Find("MenuTapFxOverlay");
            if (existing != null)
            {
                _fxLayer = existing as RectTransform;
                return _fxLayer;
            }

            var go = new GameObject("MenuTapFxOverlay", typeof(RectTransform));
            go.transform.SetParent(_rootCanvas.transform, false);
            go.transform.SetAsLastSibling();
            _fxLayer = go.GetComponent<RectTransform>();
            _fxLayer.anchorMin = Vector2.zero;
            _fxLayer.anchorMax = Vector2.one;
            _fxLayer.offsetMin = Vector2.zero;
            _fxLayer.offsetMax = Vector2.zero;
            return _fxLayer;
        }

        private void Update()
        {
            if (!_initialized || _rect == null) return;
            float dt = Time.unscaledDeltaTime;
            bool interactable = _button == null || _button.IsInteractable();

            float targetMult = 1f;
            if (!interactable)
            {
                targetMult = 0.98f;
            }
            else if (_isPressed)
            {
                targetMult = _pressScale;
            }
            else if (_isHovered)
            {
                targetMult = _hoverScale;
            }
            else if (_isPrimaryCta)
            {
                targetMult = 1f + (Mathf.Sin(Time.unscaledTime * 2.6f) * 0.5f + 0.5f) * _idlePulseAmount;
            }

            if (_punchTimer > 0f)
            {
                _punchTimer = Mathf.Max(0f, _punchTimer - dt);
                float u = 1f - (_punchTimer / 0.28f);
                float elastic = Mathf.Sin(u * Mathf.PI * 2.2f) * Mathf.Exp(-u * 4.5f) * 0.14f;
                targetMult += elastic;
            }

            Vector3 desiredScale = _baseScale * targetMult;
            _rect.localScale = Vector3.Lerp(_rect.localScale, desiredScale, 1f - Mathf.Exp(-18f * dt));

            if (_shakeTimer > 0f)
            {
                _shakeTimer = Mathf.Max(0f, _shakeTimer - dt);
                float s = Mathf.Sin(_shakeTimer * 68f) * 7f * (_shakeTimer / 0.26f);
                _rect.anchoredPosition = _baseAnchoredPos + new Vector2(s, 0f);
                if (_shakeTimer <= 0f) _rect.anchoredPosition = _baseAnchoredPos;
            }

            if (_hoverGlowOverlay != null)
            {
                float targetAlpha = !interactable ? 0f
                    : (_isPressed ? 0.45f : (_isHovered ? 0.30f : (_isPrimaryCta ? 0.10f + (Mathf.Sin(Time.unscaledTime * 2.6f) * 0.5f + 0.5f) * 0.10f : 0f)));
                Color c = _hoverGlowOverlay.color;
                c.a = Mathf.Lerp(c.a, targetAlpha, 1f - Mathf.Exp(-12f * dt));
                _hoverGlowOverlay.color = c;
            }

            if (_isPrimaryCta && interactable && Time.unscaledTime >= _nextSheenTime)
            {
                _nextSheenTime = Time.unscaledTime + Random.Range(3.2f, 4.6f);
                TriggerSheenSweep(0.68f, 0.52f);
            }
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!IsInteractable()) return;
            _isHovered = true;
            PlaySound(_hoverTickClip, 0.12f);
            TriggerSheenSweep(0.45f, 0.48f);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _isHovered = false;
            _isPressed = false;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!IsInteractable())
            {
                TriggerLockedFeedback();
                return;
            }
            _isPressed = true;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _isPressed = false;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            // Button.onClick can close the panel earlier in this same event dispatch.
            if (!this || !isActiveAndEnabled) return;
            if (!IsInteractable())
            {
                TriggerLockedFeedback();
                return;
            }
            TriggerTapEffect(eventData != null ? (Vector2?)eventData.position : null);
        }

        public void TriggerTapEffect(Vector2? screenPosition = null)
        {
            if (!this || !isActiveAndEnabled) return;
            EnsureInitialized();
            _punchTimer = 0.28f;
            TriggerSheenSweep(0.36f, 0.78f);
            PlaySound(_tapChimeClip, _isPrimaryCta ? 0.34f : 0.22f);

            RectTransform layer = GetFxLayer();
            if (layer == null) return;

            Vector2 localPoint;
            if (screenPosition.HasValue)
            {
                Camera uiCam = _rootCanvas != null && _rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay
                    ? _rootCanvas.worldCamera
                    : null;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(layer, screenPosition.Value, uiCam, out localPoint);
            }
            else
            {
                Vector2 screenCenter = RectTransformUtility.WorldToScreenPoint(
                    _rootCanvas != null && _rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? _rootCanvas.worldCamera : null,
                    _rect.position);
                Camera uiCam = _rootCanvas != null && _rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay
                    ? _rootCanvas.worldCamera
                    : null;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(layer, screenCenter, uiCam, out localPoint);
            }

            StartCoroutine(SpawnTapRippleRoutine(layer, localPoint, _isPrimaryCta ? 240f : 150f));
            StartCoroutine(SpawnTapFlashRoutine(layer, localPoint, _isPrimaryCta ? 165f : 110f));
            int sparkCount = _isPrimaryCta ? 18 : 11;
            for (int i = 0; i < sparkCount; i++)
            {
                float angle = (i / (float)sparkCount) * Mathf.PI * 2f + Random.Range(-0.22f, 0.22f);
                float speed = Random.Range(_isPrimaryCta ? 160f : 110f, _isPrimaryCta ? 330f : 230f);
                float size = Random.Range(14f, _isPrimaryCta ? 30f : 22f);
                float life = Random.Range(0.34f, 0.56f);
                StartCoroutine(SpawnTapSparkRoutine(layer, localPoint, new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed, size, life));
            }
        }

        private void TriggerLockedFeedback()
        {
            _baseAnchoredPos = _rect.anchoredPosition;
            _shakeTimer = 0.26f;
            PlaySound(_lockedThudClip, 0.18f);
        }

        private void TriggerSheenSweep(float duration, float alpha)
        {
            if (_sheenOverlay == null || !gameObject.activeInHierarchy) return;
            StartCoroutine(SheenSweepRoutine(duration, alpha));
        }

        private IEnumerator SheenSweepRoutine(float duration, float peakAlpha)
        {
            RectTransform sheenRect = _sheenOverlay.rectTransform;
            float halfW = _rect != null ? Mathf.Max(140f, _rect.rect.width * 0.72f) : 220f;
            float elapsed = 0f;
            while (elapsed < duration && _sheenOverlay != null)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));
                sheenRect.anchoredPosition = new Vector2(Mathf.Lerp(-halfW, halfW, u), 0f);
                float a = Mathf.Sin(u * Mathf.PI) * peakAlpha;
                _sheenOverlay.color = new Color(1f, 0.96f, 0.80f, a);
                yield return null;
            }
            if (_sheenOverlay != null)
            {
                _sheenOverlay.color = new Color(1f, 0.96f, 0.80f, 0f);
            }
        }

        private IEnumerator SpawnTapRippleRoutine(RectTransform parent, Vector2 pos, float maxSize)
        {
            if (_ringSprite == null) yield break;
            var go = new GameObject("UiTapRipple", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = Vector2.one * 24f;
            var img = go.GetComponent<Image>();
            img.sprite = _ringSprite;
            img.raycastTarget = false;

            const float duration = 0.44f;
            float elapsed = 0f;
            while (elapsed < duration && go != null)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / duration);
                float ease = 1f - Mathf.Pow(1f - u, 2.4f);
                rt.sizeDelta = Vector2.one * Mathf.Lerp(24f, maxSize, ease);
                img.color = new Color(_accentColor.r, _accentColor.g, _accentColor.b, (1f - u) * 0.92f);
                yield return null;
            }
            if (go != null) Destroy(go);
        }

        private IEnumerator SpawnTapFlashRoutine(RectTransform parent, Vector2 pos, float maxSize)
        {
            if (_glowSprite == null) yield break;
            var go = new GameObject("UiTapFlash", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = Vector2.one * 30f;
            var img = go.GetComponent<Image>();
            img.sprite = _glowSprite;
            img.raycastTarget = false;

            const float duration = 0.24f;
            float elapsed = 0f;
            while (elapsed < duration && go != null)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / duration);
                rt.sizeDelta = Vector2.one * Mathf.Lerp(32f, maxSize, 1f - Mathf.Pow(1f - u, 2f));
                img.color = new Color(1f, 0.95f, 0.72f, (1f - u) * 0.85f);
                yield return null;
            }
            if (go != null) Destroy(go);
        }

        private IEnumerator SpawnTapSparkRoutine(RectTransform parent, Vector2 startPos, Vector2 velocity, float size, float duration)
        {
            Sprite sp = _sparkSprite != null ? _sparkSprite : _glowSprite;
            if (sp == null) yield break;

            var go = new GameObject("UiTapSpark", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = startPos;
            rt.sizeDelta = new Vector2(size * 0.55f, size * 1.45f);
            float angle = Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg - 90f;
            rt.localRotation = Quaternion.Euler(0f, 0f, angle);

            var img = go.GetComponent<Image>();
            img.sprite = sp;
            img.raycastTarget = false;
            Color sparkTint = Random.value > 0.35f ? _accentColor : new Color(1f, 0.98f, 0.85f, 1f);

            float elapsed = 0f;
            Vector2 pos = startPos;
            while (elapsed < duration && go != null)
            {
                float dt = Time.unscaledDeltaTime;
                elapsed += dt;
                float u = Mathf.Clamp01(elapsed / duration);
                velocity.y -= 280f * dt;
                velocity *= 1f - dt * 2.2f;
                pos += velocity * dt;
                rt.anchoredPosition = pos;
                float sc = Mathf.Lerp(1f, 0.25f, u);
                rt.localScale = Vector3.one * sc;
                img.color = new Color(sparkTint.r, sparkTint.g, sparkTint.b, (1f - u * u));
                yield return null;
            }
            if (go != null) Destroy(go);
        }

        private bool IsInteractable() => _button == null || _button.IsInteractable();

        private static void PlaySound(AudioClip clip, float volume)
        {
            if (clip == null) return;
            if (_sharedAudioSource == null)
            {
                var audioGo = new GameObject("MenuUiAudio");
                DontDestroyOnLoad(audioGo);
                _sharedAudioSource = audioGo.AddComponent<AudioSource>();
                _sharedAudioSource.playOnAwake = false;
                _sharedAudioSource.spatialBlend = 0f;
            }
            _sharedAudioSource.PlayOneShot(clip, volume);
        }

        private static void EnsureSharedAssets()
        {
            if (_ringSprite == null) _ringSprite = LoadSprite("VFX/Effekseer/Textures/fx_shockwave_ring");
            if (_glowSprite == null) _glowSprite = LoadSprite("VFX/Effekseer/Textures/fx_soft_glow");
            if (_sparkSprite == null) _sparkSprite = LoadSprite("VFX/Effekseer/Textures/fx_spark_needle");

            if (_tapChimeClip == null) _tapChimeClip = CreateBellClip("MenuTapChime", 587.33f, 880f, 0.36f, 6.5f);
            if (_hoverTickClip == null) _hoverTickClip = CreateBellClip("MenuHoverTick", 1046.5f, 1318.5f, 0.09f, 24f);
            if (_lockedThudClip == null) _lockedThudClip = CreateBellClip("MenuLockedThud", 140f, 95f, 0.16f, 14f);
        }

        private static Sprite LoadSprite(string resourcePath)
        {
            Texture2D tex = Resources.Load<Texture2D>(resourcePath);
            if (tex == null) return null;
            return Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        }

        private static AudioClip CreateBellClip(string clipName, float f0, float f1, float seconds, float decay)
        {
            const int sampleRate = 24000;
            int samples = Mathf.Max(128, Mathf.RoundToInt(sampleRate * seconds));
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)sampleRate;
                float env = Mathf.Exp(-t * decay) * Mathf.Clamp01(t * 220f);
                float tone = Mathf.Sin(Mathf.PI * 2f * f0 * t) * 0.65f
                           + Mathf.Sin(Mathf.PI * 2f * f1 * t) * 0.35f;
                data[i] = tone * env;
            }
            AudioClip clip = AudioClip.Create(clipName, samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
