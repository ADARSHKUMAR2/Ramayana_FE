using Source.Audio;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Source.UI
{
    /// <summary>
    /// Reusable AAA royal mobile battle HUD shared by Chapters 12 and 14.
    /// Replaces legacy flat rectangular bottom slabs with a floating golden lotus
    /// joystick (bottom-left) and curved ergonomic action medallions (bottom-right)
    /// featuring press-bounce juice, radial cooldown sweeps, and true multi-touch.
    /// </summary>
    public sealed class RoyalMobileBattleControls : MonoBehaviour
    {
        private const string Dir = "UI/Mobile/";

        public sealed class SlotView
        {
            public RectTransform Rect;
            public Image Frame;
            public Image Icon;
            public Image Cooldown;
            public TMP_Text Countdown;
            public TMP_Text Label;
            public float PressScale = 1f;
            public int LastTenths = -1;
            public bool Visible = true;
            public bool Held;
            public bool PressedThisFrame;
        }

        public Vector2 Move { get; private set; }
        public bool PrimaryHeld => _slots[0] != null && _slots[0].Visible && _slots[0].Held;
        public bool PrimaryPressed => _slots[0] != null && _slots[0].Visible && _slots[0].PressedThisFrame;
        public bool GuardPressed => _slots[1] != null && _slots[1].Visible && _slots[1].PressedThisFrame;
        public bool SpecialPressed => _slots[2] != null && _slots[2].Visible && _slots[2].PressedThisFrame;
        public bool AnyTouchPressedThisFrame { get; private set; }
        public bool ForcePreview { get; set; }

        private GameObject _canvasGo;
        private RectTransform _safe;
        private RectTransform _joyRoot;
        private RectTransform _joyThumb;
        private CanvasGroup _joyGroup;
        private readonly Vector2 _joyHome = new Vector2(188f, 178f);
        private readonly SlotView[] _slots = new SlotView[3]; // 0=Primary, 1=Guard/Dodge, 2=Counter/Special
        private readonly int[] _slotTouchId = { -1, -1, -1 };
        private int _moveTouchId = -1;
        private Vector2 _moveOrigin;
        private bool _visible;
        private TMP_FontAsset _font;

        private Sprite _framePrimary, _frameSecondary, _frameCounter;

        public static RoyalMobileBattleControls Install(Transform host, TMP_FontAsset font)
        {
            var existing = host.GetComponent<RoyalMobileBattleControls>();
            if (existing != null) return existing;
            var ctrl = host.gameObject.AddComponent<RoyalMobileBattleControls>();
            ctrl._font = font;
            ctrl.Build();
            return ctrl;
        }

        public void SetVisible(bool visible)
        {
            _visible = visible;
            if (!visible)
            {
                Move = Vector2.zero;
                _moveTouchId = -1;
                for (int i = 0; i < 3; i++)
                {
                    _slotTouchId[i] = -1;
                    if (_slots[i] != null) { _slots[i].Held = false; _slots[i].PressedThisFrame = false; }
                }
            }
            ApplyActive();
        }

        /// <summary>
        /// Configure all 3 curved action medallions. Pass null/empty label to hide a secondary slot.
        /// </summary>
        public void ConfigureSlots(
            string primaryLabel, string primaryIcon,
            string leftLabel, string leftIcon,
            string topLabel, string topIcon,
            bool topIsCounterStyle = false)
        {
            SetSlot(0, primaryLabel, primaryIcon, _framePrimary);
            SetSlot(1, leftLabel, leftIcon, _frameSecondary);
            SetSlot(2, topLabel, topIcon, topIsCounterStyle ? _frameCounter : _frameSecondary);
            if (_joyRoot != null) _joyRoot.gameObject.SetActive(true);
        }

        public void SetJoystickVisible(bool show)
        {
            if (_joyRoot != null) _joyRoot.gameObject.SetActive(show);
        }

        public void SetCooldown(int slotIndex, float remaining, float maxDuration, bool isActive = false)
        {
            if (slotIndex < 0 || slotIndex >= 3) return;
            var s = _slots[slotIndex];
            if (s == null || !s.Visible) return;

            if (isActive)
            {
                s.Cooldown.fillAmount = 0f;
                s.Icon.color = new Color(1f, 0.98f, 0.85f, 1f);
                s.Frame.color = new Color(1f, 0.96f, 0.72f, 1f);
                s.Countdown.enabled = false;
                s.LastTenths = -1;
                return;
            }

            s.Frame.color = Color.white;
            if (remaining > 0.06f && maxDuration > 0.05f)
            {
                s.Cooldown.fillAmount = Mathf.Clamp01(remaining / maxDuration);
                s.Icon.color = new Color(0.62f, 0.62f, 0.62f, 0.78f);
                s.Countdown.enabled = true;
                int tenths = Mathf.CeilToInt(remaining * 10f);
                if (tenths != s.LastTenths)
                {
                    s.LastTenths = tenths;
                    s.Countdown.SetText("{0}.{1}", (float)(tenths / 10), (float)(tenths % 10));
                }
            }
            else
            {
                s.Cooldown.fillAmount = 0f;
                s.Icon.color = Color.white;
                s.Countdown.enabled = false;
                s.LastTenths = -1;
            }
        }

        public void PollInput()
        {
            AnyTouchPressedThisFrame = false;
            for (int i = 0; i < 3; i++)
                if (_slots[i] != null) { _slots[i].PressedThisFrame = false; _slots[i].Held = false; }

            ApplyActive();
            if (!_visible || (Touchscreen.current == null && !ForcePreview))
            {
                Move = Vector2.zero;
                return;
            }

            UpdateSafeArea();
            float udt = Time.unscaledDeltaTime;

            // Animate button press bounce
            for (int i = 0; i < 3; i++)
            {
                var s = _slots[i];
                if (s == null || !s.Visible) continue;
                s.PressScale = Mathf.MoveTowards(s.PressScale, s.Held ? 0.86f : 1f, udt * 6.5f);
                s.Rect.localScale = Vector3.one * s.PressScale;
            }

            if (Touchscreen.current == null) { Move = Vector2.zero; return; }

            bool moveActive = false;
            Vector2 moveVec = Vector2.zero;
            float w = Mathf.Max(1f, Screen.width);
            float h = Mathf.Max(1f, Screen.height);

            foreach (var t in Touchscreen.current.touches)
            {
                int id = t.touchId.ReadValue();
                bool down = t.press.wasPressedThisFrame;
                bool held = t.press.isPressed;
                if (!down && !held) continue;

                Vector2 p = t.position.ReadValue();
                if (down)
                {
                    AnyTouchPressedThisFrame = true;
                    int hit = FindHitSlot(p);
                    if (hit >= 0)
                    {
                        _slotTouchId[hit] = id;
                        _slots[hit].PressedThisFrame = true;
                        _slots[hit].Held = true;
                        _slots[hit].PressScale = 0.84f;
                        GameHaptics.Light();
                        continue;
                    }

                    // Otherwise: left 48% spawns/drives floating lotus joystick
                    if (p.x / w < 0.48f && _moveTouchId == -1)
                    {
                        _moveTouchId = id;
                        _moveOrigin = p;
                        if (_joyRoot != null && _joyRoot.gameObject.activeSelf)
                        {
                            RectTransformUtility.ScreenPointToLocalPointInRectangle(_safe, p, null, out var loc);
                            float rad = _joyRoot.sizeDelta.x * 0.5f;
                            _joyRoot.anchoredPosition = new Vector2(
                                Mathf.Clamp(loc.x + _safe.rect.width * 0.5f, rad, _safe.rect.width - rad),
                                Mathf.Clamp(loc.y + _safe.rect.height * 0.5f, rad, _safe.rect.height - rad));
                            if (_joyGroup != null) _joyGroup.alpha = 1f;
                        }
                    }
                }

                if (held)
                {
                    for (int i = 0; i < 3; i++)
                        if (_slotTouchId[i] == id && _slots[i] != null && _slots[i].Visible)
                            _slots[i].Held = true;

                    if (id == _moveTouchId)
                    {
                        moveActive = true;
                        float dragR = Mathf.Max(56f, 0.105f * h);
                        moveVec = Vector2.ClampMagnitude((p - _moveOrigin) / dragR, 1f);
                        if (_joyThumb != null)
                            _joyThumb.anchoredPosition = moveVec * (_joyRoot.sizeDelta.x * 0.34f);
                    }
                }
            }

            // Release any slot whose finger is no longer pressed
            for (int i = 0; i < 3; i++)
            {
                if (_slotTouchId[i] != -1 && (_slots[i] == null || !_slots[i].Held))
                    _slotTouchId[i] = -1;
            }

            // Update press-scale immediately for newly pressed slots
            for (int i = 0; i < 3; i++)
            {
                var s = _slots[i];
                if (s != null && s.Visible)
                    s.Rect.localScale = Vector3.one * s.PressScale;
            }

            if (!moveActive && _moveTouchId != -1)
            {
                _moveTouchId = -1;
                if (_joyThumb != null) _joyThumb.anchoredPosition = Vector2.zero;
                if (_joyRoot != null) _joyRoot.anchoredPosition = _joyHome;
                if (_joyGroup != null) _joyGroup.alpha = 0.80f;
            }
            Move = moveVec;
        }

        private int FindHitSlot(Vector2 screenPoint)
        {
            for (int i = 0; i < 3; i++)
            {
                var s = _slots[i];
                if (s == null || !s.Visible) continue;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(s.Rect, screenPoint, null, out var loc);
                // Generous circular thumb hitbox (1.22x visual radius)
                float r = s.Rect.rect.width * 0.61f;
                if (loc.sqrMagnitude <= r * r) return i;
            }
            return -1;
        }

        private void ApplyActive()
        {
            bool show = _visible && (Touchscreen.current != null || ForcePreview);
            if (_canvasGo != null && _canvasGo.activeSelf != show)
                _canvasGo.SetActive(show);
        }

        private void SetSlot(int idx, string label, string iconName, Sprite frame)
        {
            var s = _slots[idx];
            if (s == null) return;
            bool show = !string.IsNullOrEmpty(label);
            s.Visible = show;
            s.Rect.gameObject.SetActive(show);
            if (!show) return;
            s.Label.text = label;
            if (frame != null) s.Frame.sprite = frame;
            if (!string.IsNullOrEmpty(iconName))
            {
                var spr = Resources.Load<Sprite>(Dir + iconName);
                if (spr != null) s.Icon.sprite = spr;
            }
        }

        private void UpdateSafeArea()
        {
            if (_safe == null) return;
            var sa = Screen.safeArea;
            float w = Mathf.Max(1f, Screen.width);
            float h = Mathf.Max(1f, Screen.height);
            float x0 = Mathf.Clamp01(sa.xMin / w);
            float y0 = Mathf.Clamp01(sa.yMin / h);
            float x1 = Mathf.Clamp01(sa.xMax / w);
            float y1 = Mathf.Clamp01(sa.yMax / h);
            if (x1 - x0 < 0.25f || y1 - y0 < 0.25f) { x0 = 0f; y0 = 0f; x1 = 1f; y1 = 1f; }
            RoyalFrame.Fit(_safe, x0, y0, x1, y1);
        }

        private void Build()
        {
            _framePrimary = Resources.Load<Sprite>(Dir + "btn_battle_primary");
            _frameSecondary = Resources.Load<Sprite>(Dir + "btn_battle_secondary");
            _frameCounter = Resources.Load<Sprite>(Dir + "btn_battle_counter");

            _canvasGo = new GameObject("RoyalMobileBattleUI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            _canvasGo.transform.SetParent(transform, false);
            var canvas = _canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 150;
            var scaler = _canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            _safe = new GameObject("Safe", typeof(RectTransform)).GetComponent<RectTransform>();
            _safe.SetParent(_canvasGo.transform, false);
            RoyalFrame.Fit(_safe, 0f, 0f, 1f, 1f);

            // Floating Golden Lotus Joystick (bottom-left)
            var joyGo = new GameObject("MoveJoystick", typeof(RectTransform), typeof(CanvasGroup));
            joyGo.transform.SetParent(_safe, false);
            _joyRoot = joyGo.GetComponent<RectTransform>();
            _joyRoot.anchorMin = _joyRoot.anchorMax = Vector2.zero;
            _joyRoot.pivot = new Vector2(0.5f, 0.5f);
            _joyRoot.anchoredPosition = _joyHome;
            _joyRoot.sizeDelta = new Vector2(246f, 246f);
            _joyGroup = joyGo.GetComponent<CanvasGroup>();
            _joyGroup.alpha = 0.80f;
            var ring = MakeImg("Ring", _joyRoot, Resources.Load<Sprite>(Dir + "joy_battle_ring"), Color.white);
            RoyalFrame.Fit(ring.rectTransform, 0f, 0f, 1f, 1f);
            var thumb = MakeImg("Thumb", _joyRoot, Resources.Load<Sprite>(Dir + "joy_battle_thumb"), Color.white);
            _joyThumb = thumb.rectTransform;
            _joyThumb.anchorMin = _joyThumb.anchorMax = new Vector2(0.5f, 0.5f);
            _joyThumb.sizeDelta = new Vector2(98f, 98f);

            // Ergonomic Curved 3-Medallion Arc (bottom-right)
            Vector2 primaryPos = new Vector2(-178f, 178f);
            _slots[0] = MakeSlot("PrimaryMedallion", _framePrimary, 176f, primaryPos, true);
            _slots[1] = MakeSlot("LeftMedallion", _frameSecondary, 128f, primaryPos + Arc(176f, 206f), false);
            _slots[2] = MakeSlot("TopMedallion", _frameCounter, 134f, primaryPos + Arc(112f, 206f), false);

            _canvasGo.SetActive(false);
        }

        private static Vector2 Arc(float deg, float r) =>
            new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad) * r, Mathf.Sin(deg * Mathf.Deg2Rad) * r);

        private SlotView MakeSlot(string name, Sprite frameSpr, float size, Vector2 pos, bool primary)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(_safe, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(size, size);

            var frame = MakeImg("Frame", rt, frameSpr, Color.white);
            RoyalFrame.Fit(frame.rectTransform, 0f, 0f, 1f, 1f);

            // Radial 360 cooldown sweep overlay
            var cd = MakeImg("Cooldown", rt, frameSpr, new Color(0.03f, 0.01f, 0.02f, 0.72f));
            cd.type = Image.Type.Filled;
            cd.fillMethod = Image.FillMethod.Radial360;
            cd.fillOrigin = (int)Image.Origin360.Top;
            cd.fillClockwise = false;
            cd.fillAmount = 0f;
            RoyalFrame.Fit(cd.rectTransform, 0.08f, 0.08f, 0.92f, 0.92f);

            var icon = MakeImg("Icon", rt, null, Color.white);
            float pad = primary ? 0.16f : 0.18f;
            RoyalFrame.Fit(icon.rectTransform, pad, pad + 0.02f, 1f - pad, 1f - pad + 0.02f);

            var cdTxt = MakeTmp("Countdown", rt, "", Color.white, size * 0.28f);
            RoyalFrame.Fit(cdTxt.rectTransform, 0.1f, 0.2f, 0.9f, 0.8f);
            cdTxt.enabled = false;

            // Royal dark-gold pill label tucked cleanly underneath each medallion
            var pill = new GameObject("Pill", typeof(RectTransform), typeof(Image));
            pill.transform.SetParent(rt, false);
            var pr = pill.GetComponent<RectTransform>();
            pr.anchorMin = new Vector2(-0.08f, -0.22f);
            pr.anchorMax = new Vector2(1.08f, 0.04f);
            pr.offsetMin = pr.offsetMax = Vector2.zero;
            var pi = pill.GetComponent<Image>();
            pi.color = new Color(0.09f, 0.04f, 0.05f, 0.90f);
            pi.raycastTarget = false;
            var ol = pill.AddComponent<Outline>();
            ol.effectColor = new Color(1f, 0.80f, 0.40f, 0.85f);
            ol.effectDistance = new Vector2(1.2f, -1.2f);

            var lbl = MakeTmp("Label", pill.transform, "", new Color(1f, 0.94f, 0.78f, 1f), Mathf.Clamp(size * 0.145f, 13f, 21f));
            RoyalFrame.Fit(lbl.rectTransform, 0.05f, 0.06f, 0.95f, 0.94f);

            return new SlotView
            {
                Rect = rt,
                Frame = frame,
                Icon = icon,
                Cooldown = cd,
                Countdown = cdTxt,
                Label = lbl
            };
        }

        private static Image MakeImg(string name, Transform parent, Sprite spr, Color col)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = spr;
            img.color = col;
            img.preserveAspect = true;
            img.raycastTarget = false;
            return img;
        }

        private TMP_Text MakeTmp(string name, Transform parent, string text, Color col, float maxSize)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<TextMeshProUGUI>();
            if (_font != null) t.font = _font;
            t.text = text;
            t.color = col;
            t.fontStyle = FontStyles.Bold;
            t.alignment = TextAlignmentOptions.Center;
            t.enableAutoSizing = true;
            t.fontSizeMin = 10f;
            t.fontSizeMax = maxSize;
            t.raycastTarget = false;
            return t;
        }

        private void OnDestroy()
        {
            if (_canvasGo != null) Destroy(_canvasGo);
        }
    }
}
