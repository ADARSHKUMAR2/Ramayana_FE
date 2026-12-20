using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Source.UI
{
    /// <summary>
    /// Adds non-moving atmospheric effects to the Ayodhya Main Menu / Chapter Select UI:
    /// fade-in reveal, floating golden temple embers & saffron petals, radiant breathing aura
    /// behind the crest, diagonal golden sheen sweep across the Lord Rama portrait, and smooth
    /// chapter cross-fade transitions — keeping the palace frame, text, and buttons pixel-locked.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MainMenuAtmosphereAnimator : MonoBehaviour
    {
        private struct FloatingMote
        {
            public RectTransform Rect;
            public Image Image;
            public Vector2 Position;
            public float SpeedY;
            public float DriftAmp;
            public float DriftFreq;
            public float Phase;
            public float BaseAlpha;
            public float SpinSpeed;
        }

        private RectTransform _canvasRect;
        private RectTransform _portraitRect;
        private RectTransform _crestRect;
        private RectTransform _bannerRect;
        private RectTransform _detailsPanelRect;
        private RectTransform _chapterListPanelRect;
        private CanvasGroup _detailsGroup;
        private Image _crestHalo;
        private Image _portraitSheen;
        private RectTransform _fxEmbersLayer;

        private readonly List<FloatingMote> _motes = new List<FloatingMote>();
        private Sprite _emberSprite;
        private Sprite _glowSprite;

        private bool _built;
        private float _nextPortraitSheenTime;
        private Coroutine _transitionCoroutine;

        private void Awake()
        {
            Initialize();
        }

        private void OnEnable()
        {
            Initialize();
            PlayEntranceChoreography();
        }

        public void Initialize()
        {
            if (_built) return;
            _built = true;

            _canvasRect = GetComponent<RectTransform>();
            _emberSprite = LoadSprite("VFX/Effekseer/Textures/fx_ember_petal");
            _glowSprite = LoadSprite("VFX/Effekseer/Textures/fx_soft_glow");

            Transform safe = transform.Find("SafeArea");
            if (safe != null)
            {
                _chapterListPanelRect = safe.Find("ChapterListPanel") as RectTransform;
                if (_chapterListPanelRect != null)
                {
                    Transform portrait = _chapterListPanelRect.Find("LordRama_BG");
                    if (portrait != null)
                    {
                        _portraitRect = portrait as RectTransform;
                        BuildPortraitSheen();
                    }
                }

                _detailsPanelRect = safe.Find("ChapterDetailsPanel") as RectTransform;
                if (_detailsPanelRect != null)
                {
                    if (!_detailsPanelRect.TryGetComponent<CanvasGroup>(out _detailsGroup))
                        _detailsGroup = _detailsPanelRect.gameObject.AddComponent<CanvasGroup>();
                }

                Transform crest = safe.Find("Image");
                if (crest != null)
                {
                    _crestRect = crest as RectTransform;
                    BuildCrestHalo();
                }

                _bannerRect = safe.Find("RedBannerChapterText") as RectTransform;
            }

            BuildFloatingEmbersLayer();
            _nextPortraitSheenTime = Time.unscaledTime + 2.4f;
        }

        private void BuildCrestHalo()
        {
            if (_crestRect == null || _glowSprite == null) return;
            var haloGo = new GameObject("SacredCrestHalo", typeof(RectTransform), typeof(Image));
            haloGo.transform.SetParent(_crestRect.parent, false);
            int idx = _crestRect.GetSiblingIndex();
            haloGo.transform.SetSiblingIndex(idx);
            var rt = haloGo.GetComponent<RectTransform>();
            rt.anchorMin = _crestRect.anchorMin;
            rt.anchorMax = _crestRect.anchorMax;
            rt.anchoredPosition = _crestRect.anchoredPosition;
            rt.sizeDelta = new Vector2(360f, 250f);
            _crestHalo = haloGo.GetComponent<Image>();
            _crestHalo.sprite = _glowSprite;
            _crestHalo.color = new Color(1.0f, 0.84f, 0.36f, 0.42f);
            _crestHalo.raycastTarget = false;
        }

        private void BuildPortraitSheen()
        {
            if (_portraitRect == null || _glowSprite == null) return;
            var maskGo = new GameObject("PortraitSheenMask", typeof(RectTransform), typeof(RectMask2D));
            maskGo.transform.SetParent(_portraitRect, false);
            var maskRt = maskGo.GetComponent<RectTransform>();
            maskRt.anchorMin = Vector2.zero;
            maskRt.anchorMax = Vector2.one;
            maskRt.offsetMin = Vector2.zero;
            maskRt.offsetMax = Vector2.zero;

            var sheenGo = new GameObject("PortraitGoldSheen", typeof(RectTransform), typeof(Image));
            sheenGo.transform.SetParent(maskGo.transform, false);
            var sr = sheenGo.GetComponent<RectTransform>();
            sr.anchorMin = new Vector2(0.5f, 0.5f);
            sr.anchorMax = new Vector2(0.5f, 0.5f);
            sr.sizeDelta = new Vector2(140f, 920f);
            sr.localRotation = Quaternion.Euler(0f, 0f, -22f);
            sr.anchoredPosition = new Vector2(-460f, 0f);
            _portraitSheen = sheenGo.GetComponent<Image>();
            _portraitSheen.sprite = _glowSprite;
            _portraitSheen.color = new Color(1f, 0.94f, 0.72f, 0f);
            _portraitSheen.raycastTarget = false;
        }

        private void BuildFloatingEmbersLayer()
        {
            if (_fxEmbersLayer != null) return;
            Sprite sp = _emberSprite != null ? _emberSprite : _glowSprite;
            if (sp == null) return;

            var layerGo = new GameObject("AmbientGoldenEmbers", typeof(RectTransform));
            layerGo.transform.SetParent(transform, false);
            // Put right after Backdrop so embers glow across the palace spires & border without blocking buttons
            layerGo.transform.SetSiblingIndex(Mathf.Min(1, transform.childCount - 1));
            _fxEmbersLayer = layerGo.GetComponent<RectTransform>();
            _fxEmbersLayer.anchorMin = Vector2.zero;
            _fxEmbersLayer.anchorMax = Vector2.one;
            _fxEmbersLayer.offsetMin = Vector2.zero;
            _fxEmbersLayer.offsetMax = Vector2.zero;

            // Foreground subtle sparse layer sitting above panels for true parallax depth
            var fgGo = new GameObject("ForegroundGoldenMotes", typeof(RectTransform));
            fgGo.transform.SetParent(transform, false);
            fgGo.transform.SetAsLastSibling();
            var fgLayer = fgGo.GetComponent<RectTransform>();
            fgLayer.anchorMin = Vector2.zero;
            fgLayer.anchorMax = Vector2.one;
            fgLayer.offsetMin = Vector2.zero;
            fgLayer.offsetMax = Vector2.zero;

            float width = _canvasRect != null && _canvasRect.rect.width > 100f ? _canvasRect.rect.width : 1920f;
            float height = _canvasRect != null && _canvasRect.rect.height > 100f ? _canvasRect.rect.height : 1080f;

            const int totalMotes = 28;
            for (int i = 0; i < totalMotes; i++)
            {
                bool foreground = i >= 18;
                var moteGo = new GameObject("GoldMote_" + i, typeof(RectTransform), typeof(Image));
                moteGo.transform.SetParent(foreground ? fgLayer : _fxEmbersLayer, false);
                var rt = moteGo.GetComponent<RectTransform>();
                float sz = foreground ? Random.Range(10f, 22f) : Random.Range(16f, 34f);
                rt.sizeDelta = new Vector2(sz, sz);

                Vector2 startPos = new Vector2(
                    Random.Range(-width * 0.52f, width * 0.52f),
                    Random.Range(-height * 0.52f, height * 0.52f));
                rt.anchoredPosition = startPos;

                var img = moteGo.GetComponent<Image>();
                img.sprite = (i % 3 == 0 && _glowSprite != null) ? _glowSprite : sp;
                img.raycastTarget = false;
                float baseAlpha = foreground ? Random.Range(0.28f, 0.52f) : Random.Range(0.35f, 0.72f);
                Color tint = i % 4 == 0
                    ? new Color(1.0f, 0.76f, 0.30f, baseAlpha)
                    : new Color(1.0f, 0.90f, 0.52f, baseAlpha);
                img.color = tint;

                _motes.Add(new FloatingMote
                {
                    Rect = rt,
                    Image = img,
                    Position = startPos,
                    SpeedY = foreground ? Random.Range(28f, 52f) : Random.Range(18f, 38f),
                    DriftAmp = Random.Range(18f, 46f),
                    DriftFreq = Random.Range(0.6f, 1.35f),
                    Phase = Random.Range(0f, Mathf.PI * 2f),
                    BaseAlpha = baseAlpha,
                    SpinSpeed = Random.Range(-38f, 38f)
                });
            }
        }

        private void Update()
        {
            float t = Time.unscaledTime;
            float dt = Time.unscaledDeltaTime;

            // 1. Pulsing golden halo behind the stationary "Jai Shree Ram" crest
            if (_crestHalo != null)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(t * 1.9f);
                _crestHalo.color = new Color(1.0f, 0.85f, 0.36f, Mathf.Lerp(0.24f, 0.52f, pulse));
                float hs = Mathf.Lerp(0.94f, 1.12f, pulse);
                _crestHalo.rectTransform.localScale = Vector3.one * hs;
            }

            // 2. Periodic golden sheen sweep across Lord Rama portrait (no positional movement)
            if (_portraitSheen != null && t >= _nextPortraitSheenTime)
            {
                _nextPortraitSheenTime = t + Random.Range(5.0f, 7.5f);
                StartCoroutine(SweepPortraitSheenRoutine());
            }

            // 3. Drifting golden temple embers & saffron motes
            float halfW = (_canvasRect != null && _canvasRect.rect.width > 100f ? _canvasRect.rect.width : 1920f) * 0.54f;
            float halfH = (_canvasRect != null && _canvasRect.rect.height > 100f ? _canvasRect.rect.height : 1080f) * 0.55f;
            for (int i = 0; i < _motes.Count; i++)
            {
                var m = _motes[i];
                if (m.Rect == null) continue;
                m.Position.y += m.SpeedY * dt;
                float swayX = Mathf.Sin(t * m.DriftFreq + m.Phase) * m.DriftAmp;
                if (m.Position.y > halfH)
                {
                    m.Position.y = -halfH;
                    m.Position.x = Random.Range(-halfW, halfW);
                }
                m.Rect.anchoredPosition = new Vector2(m.Position.x + swayX, m.Position.y);
                m.Rect.Rotate(0f, 0f, m.SpinSpeed * dt);

                float twinkle = 0.55f + 0.45f * Mathf.Sin(t * (1.8f + m.DriftFreq) + m.Phase * 1.7f);
                float edgeFade = Mathf.Clamp01(1f - Mathf.Abs(m.Position.y) / halfH);
                Color c = m.Image.color;
                c.a = m.BaseAlpha * twinkle * Mathf.Clamp01(edgeFade * 2.2f);
                m.Image.color = c;
                _motes[i] = m;
            }
        }

        public void PlayEntranceChoreography()
        {
            if (_chapterListPanelRect != null) StartCoroutine(FadeInPanelRoutine(_chapterListPanelRect, 0.04f, 0.42f));
            if (_detailsPanelRect != null) StartCoroutine(FadeInPanelRoutine(_detailsPanelRect, 0.12f, 0.46f));
            if (_bannerRect != null) StartCoroutine(FadeInPanelRoutine(_bannerRect, 0.16f, 0.38f));
            if (_crestRect != null) StartCoroutine(FadeInPanelRoutine(_crestRect, 0.14f, 0.40f));
        }

        public void PlayChapterTransition(int direction)
        {
            if (!isActiveAndEnabled) return;
            if (_transitionCoroutine != null) StopCoroutine(_transitionCoroutine);
            _transitionCoroutine = StartCoroutine(ChapterTransitionRoutine());
        }

        private IEnumerator ChapterTransitionRoutine()
        {
            StartCoroutine(SweepPortraitSheenRoutine());

            if (_bannerRect != null)
            {
                StartCoroutine(FadeInPanelRoutine(_bannerRect, 0f, 0.24f, 0.45f));
            }

            if (_detailsGroup != null)
            {
                const float dur = 0.24f;
                float elapsed = 0f;
                while (elapsed < dur)
                {
                    elapsed += Time.unscaledDeltaTime;
                    float u = Mathf.Clamp01(elapsed / dur);
                    float ease = 1f - Mathf.Pow(1f - u, 2.5f);
                    _detailsGroup.alpha = Mathf.Lerp(0.35f, 1f, ease);
                    yield return null;
                }
                _detailsGroup.alpha = 1f;
            }
            _transitionCoroutine = null;
        }

        private static IEnumerator FadeInPanelRoutine(RectTransform target, float delay, float duration, float startAlpha = 0f)
        {
            if (!target.TryGetComponent<CanvasGroup>(out var cg))
                cg = target.gameObject.AddComponent<CanvasGroup>();

            cg.alpha = startAlpha;
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);

            float elapsed = 0f;
            while (elapsed < duration && target != null)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));
                float ease = 1f - Mathf.Pow(1f - u, 2.6f);
                cg.alpha = Mathf.Lerp(startAlpha, 1f, ease);
                yield return null;
            }

            if (target != null) cg.alpha = 1f;
        }

        private IEnumerator SweepPortraitSheenRoutine()
        {
            if (_portraitSheen == null) yield break;
            RectTransform sr = _portraitSheen.rectTransform;
            const float duration = 0.85f;
            float elapsed = 0f;
            while (elapsed < duration && _portraitSheen != null)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / duration);
                sr.anchoredPosition = new Vector2(Mathf.Lerp(-480f, 480f, u), 0f);
                _portraitSheen.color = new Color(1f, 0.94f, 0.72f, Mathf.Sin(u * Mathf.PI) * 0.36f);
                yield return null;
            }
            if (_portraitSheen != null)
            {
                _portraitSheen.color = new Color(1f, 0.94f, 0.72f, 0f);
            }
        }

        private static Sprite LoadSprite(string resourcePath)
        {
            Texture2D tex = Resources.Load<Texture2D>(resourcePath);
            if (tex == null) return null;
            return Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
