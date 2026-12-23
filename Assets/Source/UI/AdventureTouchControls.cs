using Source.Combat;
using Source.Player;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Source.UI
{
    /// <summary>
    /// Royal circular mobile touch controls for Chapters I-VI (PlayerController + PlayerCombat).
    /// Features a floating lotus compass joystick with auto-sprint threshold, a dedicated Sprint
    /// toggle medallion, and a curved thumb action arc (Fire Bow, Aim, Jump, Interact, Guard,
    /// Astra Strike, and Surya Arrow) with live radial cooldown sweeps and tactile press bounce.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public sealed class AdventureTouchControls : MonoBehaviour
    {
        private const string IconDir = "UI/Mobile/";
        private const float AutoSprintThreshold = 0.86f;

        private PlayerController _player;
        private PlayerCombat _combat;
        private GameObject _prompt;
        private TMP_Text _sample;

        private RectTransform _root;
        private RectTransform _pad;
        private Image _padRingImg;
        private RectTransform _thumb;
        private CanvasGroup _padGroup;

        private TouchBtn _fire;
        private TouchBtn _aim;
        private TouchBtn _jump;
        private TouchBtn _interact;
        private TouchBtn _sprint;
        private TouchBtn _guard;
        private TouchBtn _astra;
        private TouchBtn _surya;

        private int _moveId;
        private int _lookId;
        private int _aimId;
        private Vector2 _origin;
        private Rect _safe;
        private int _width;
        private int _height;

        private bool _sprintToggle;
        private bool _autoSprinting;
        private bool _aimToggle;
        private bool _forcePreview;
        private bool _initializedSprites;
        private int _guardTenths = -1;
        private int _astraTenths = -1;
        private int _suryaTenths = -1;

        private Sprite _sprJoyRing;
        private Sprite _sprJoyThumb;
        private Sprite _sprBtnBase;
        private Sprite _sprBtnFire;

        private sealed class TouchBtn
        {
            public RectTransform Rect;
            public Image Frame;
            public Image Icon;
            public Image CooldownFill;
            public Image ActiveGlow;
            public TMP_Text Label;
            public TMP_Text Countdown;
            public float PressScale = 1f;
            public float TargetScale = 1f;
            public Color BaseAccent;
        }

        public static bool Tapped => Touchscreen.current != null &&
            Touchscreen.current.primaryTouch.press.wasPressedThisFrame;

        public void Initialize(PlayerController owner, GameObject panel, TMP_Text fontSource)
        {
            _player = owner;
            _combat = owner != null ? owner.GetComponent<PlayerCombat>() : FindAnyObjectByType<PlayerCombat>();
            _prompt = panel;
            _sample = fontSource;
        }

        public void SetForceShowForPreview(bool show) => _forcePreview = show;

        private void LoadSprites()
        {
            if (_initializedSprites) return;
            _initializedSprites = true;
            _sprJoyRing = Resources.Load<Sprite>(IconDir + "joy_ring");
            _sprJoyThumb = Resources.Load<Sprite>(IconDir + "joy_thumb");
            _sprBtnBase = Resources.Load<Sprite>(IconDir + "btn_base");
            _sprBtnFire = Resources.Load<Sprite>(IconDir + "btn_fire");
        }

        private Image MakeImage(string name, Transform parent, Sprite sprite, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            img.preserveAspect = true;
            return img;
        }

        private TMP_Text MakeText(string name, Transform parent, string text, Color color, float maxFont)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<TextMeshProUGUI>();
            if (_sample != null) t.font = _sample.font;
            t.raycastTarget = false;
            t.alignment = TextAlignmentOptions.Center;
            t.color = color;
            t.text = text;
            t.enableAutoSizing = true;
            t.fontSizeMin = 9f;
            t.fontSizeMax = maxFont;
            t.characterSpacing = 1.2f;
            t.outlineWidth = 0.30f;
            t.outlineColor = new Color32(12, 6, 6, 255);
            return t;
        }

        private TouchBtn CreateButton(string name, string label, string iconName, float size, Color accent, bool primary = false)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(_root, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(size, size);

            // Soft active halo behind button
            var glow = MakeImage("Glow", rt, primary ? _sprBtnFire : _sprBtnBase, new Color(accent.r, accent.g, accent.b, 0f));
            RoyalFrame.Fit(glow.rectTransform, -0.14f, -0.14f, 1.14f, 1.14f);

            // Deep smoked obsidian-bronze glass fill (high contrast even over bright sunlit marble!)
            var bg = MakeImage("Frame", rt, primary ? _sprBtnFire : _sprBtnBase, Color.white);
            RoyalFrame.Fit(bg.rectTransform, 0f, 0f, 1f, 1f);

            // Radial cooldown sweep overlay (only shown while cooling / active duration)
            var cd = MakeImage("Cooldown", rt, _sprBtnBase, new Color(0.04f, 0.02f, 0.03f, 0.72f));
            cd.type = Image.Type.Filled;
            cd.fillMethod = Image.FillMethod.Radial360;
            cd.fillOrigin = (int)Image.Origin360.Top;
            cd.fillClockwise = false;
            cd.fillAmount = 0f;
            RoyalFrame.Fit(cd.rectTransform, 0.06f, 0.06f, 0.94f, 0.94f);

            // Crisp custom vector-style icon
            var iconSpr = Resources.Load<Sprite>(IconDir + iconName);
            var icon = MakeImage("Icon", rt, iconSpr, Color.white);
            float pad = primary ? 0.16f : 0.19f;
            RoyalFrame.Fit(icon.rectTransform, pad, pad + 0.03f, 1f - pad, 1f - pad + 0.03f);

            // Countdown text (centered during cooldown)
            var cdText = MakeText("Countdown", rt, string.Empty, Color.white, size * 0.28f);
            cdText.fontStyle = FontStyles.Bold;
            RoyalFrame.Fit(cdText.rectTransform, 0.1f, 0.2f, 0.9f, 0.8f);
            cdText.enabled = false;

            // Compact readable label pill tucked neatly at bottom rim (legible over bright marble & dark stone)
            var pillGo = new GameObject("LabelPill", typeof(RectTransform), typeof(Image));
            pillGo.transform.SetParent(rt, false);
            var pillRt = pillGo.GetComponent<RectTransform>();
            pillRt.anchorMin = new Vector2(-0.08f, -0.22f);
            pillRt.anchorMax = new Vector2(1.08f, 0.05f);
            pillRt.offsetMin = pillRt.offsetMax = Vector2.zero;
            var pillImg = pillGo.GetComponent<Image>();
            pillImg.color = new Color(0.10f, 0.05f, 0.06f, 0.86f);
            pillImg.raycastTarget = false;
            var pillOutline = pillGo.AddComponent<Outline>();
            pillOutline.effectColor = new Color(1f, 0.80f, 0.40f, 0.75f);
            pillOutline.effectDistance = new Vector2(1.2f, -1.2f);

            var lbl = MakeText("Label", pillRt, label, new Color(1f, 0.94f, 0.78f, 1f), Mathf.Clamp(size * 0.16f, 12f, 17f));
            lbl.fontStyle = FontStyles.Bold;
            RoyalFrame.Fit(lbl.rectTransform, 0.06f, 0.05f, 0.94f, 0.95f);

            return new TouchBtn
            {
                Rect = rt,
                Frame = bg,
                Icon = icon,
                CooldownFill = cd,
                ActiveGlow = glow,
                Label = lbl,
                Countdown = cdText,
                BaseAccent = accent
            };
        }

        private void Create()
        {
            LoadSprites();

            // Disable older unbound MobileControlsCanvas in legacy scenes like Forest.unity
            var old = FindAnyObjectByType<MobileInputController>();
            if (old && old.name == "MobileControlsCanvas") old.gameObject.SetActive(false);

            _root = new GameObject("Touch controls", typeof(RectTransform)).GetComponent<RectTransform>();
            _root.SetParent(transform, false);
            RoyalFrame.Fit(_root, 0f, 0f, 1f, 1f);

            // Floating Royal Lotus Joystick (bottom-left)
            var padGo = new GameObject("MoveJoystick", typeof(RectTransform), typeof(CanvasGroup));
            padGo.transform.SetParent(_root, false);
            _pad = padGo.GetComponent<RectTransform>();
            _pad.anchorMin = _pad.anchorMax = Vector2.zero;
            _pad.pivot = new Vector2(0.5f, 0.5f);
            _padGroup = padGo.GetComponent<CanvasGroup>();
            _padGroup.alpha = 0.78f;

            _padRingImg = MakeImage("Ring", _pad, _sprJoyRing, Color.white);
            RoyalFrame.Fit(_padRingImg.rectTransform, 0f, 0f, 1f, 1f);

            var movePillGo = new GameObject("MoveLabelPill", typeof(RectTransform), typeof(Image));
            movePillGo.transform.SetParent(_pad, false);
            var movePillRt = movePillGo.GetComponent<RectTransform>();
            movePillRt.anchorMin = new Vector2(0.24f, -0.14f);
            movePillRt.anchorMax = new Vector2(0.76f, 0.02f);
            movePillRt.offsetMin = movePillRt.offsetMax = Vector2.zero;
            var movePillImg = movePillGo.GetComponent<Image>();
            movePillImg.color = new Color(0.10f, 0.05f, 0.06f, 0.86f);
            movePillImg.raycastTarget = false;
            var movePillOutline = movePillGo.AddComponent<Outline>();
            movePillOutline.effectColor = new Color(1f, 0.80f, 0.40f, 0.75f);
            movePillOutline.effectDistance = new Vector2(1.2f, -1.2f);

            var moveLbl = MakeText("MoveLabel", movePillRt, "MOVE", new Color(1f, 0.94f, 0.78f, 1f), 14f);
            moveLbl.fontStyle = FontStyles.Bold;
            RoyalFrame.Fit(moveLbl.rectTransform, 0.08f, 0.05f, 0.92f, 0.95f);

            var thumbImg = MakeImage("Thumb", _pad, _sprJoyThumb, Color.white);
            _thumb = thumbImg.rectTransform;
            _thumb.anchorMin = _thumb.anchorMax = new Vector2(0.5f, 0.5f);
            _thumb.pivot = new Vector2(0.5f, 0.5f);

            // Dedicated Sprint Toggle medallion (bottom-left, anchored next to joystick)
            _sprint = CreateButton("SprintBtn", "SPRINT", "icon_sprint", 90f, new Color(1f, 0.82f, 0.30f));
            _sprint.Rect.anchorMin = _sprint.Rect.anchorMax = Vector2.zero;

            // Curved Bottom-Right Action Arc around primary FIRE medallion!
            _fire = CreateButton("FireBtn", "FIRE", "icon_bow", 156f, new Color(1f, 0.62f, 0.22f), primary: true);
            _use_init();

            LayoutControls();
            ResetStick();
        }

        private void _use_init()
        {
            _interact = CreateButton("UseBtn", "USE", "icon_use", 104f, new Color(1f, 0.86f, 0.34f));
            _aim = CreateButton("AimBtn", "AIM", "icon_aim", 104f, new Color(1f, 0.82f, 0.34f));
            _jump = CreateButton("JumpBtn", "JUMP", "icon_jump", 104f, new Color(0.95f, 0.86f, 0.62f));

            // Combat Abilities Arc — directly playable by thumb on mobile!
            _guard = CreateButton("GuardBtn", "GUARD", "icon_guard", 92f, new Color(1f, 0.78f, 0.24f));
            _astra = CreateButton("AstraBtn", "ASTRA", "icon_astra", 92f, new Color(0.42f, 0.88f, 1.0f));
            _surya = CreateButton("SuryaBtn", "SURYA", "icon_surya", 92f, new Color(1f, 0.60f, 0.18f));
        }

        private void LayoutControls()
        {
            if (!_root) return;
            float h = Mathf.Max(480f, _root.rect.height);
            // Scale smoothly for phones & tablets relative to 1080p reference height
            float k = Mathf.Clamp(h / 1080f, 0.58f, 1.25f);

            // Joystick bottom-left
            float joySize = 236f * k;
            _pad.sizeDelta = Vector2.one * joySize;
            _thumb.sizeDelta = Vector2.one * (joySize * 0.40f);
            _sprint.Rect.sizeDelta = Vector2.one * (88f * k);
            _sprint.Rect.anchoredPosition = new Vector2(332f * k, 128f * k);

            // Primary FIRE medallion anchored comfortably in bottom-right thumb sweet spot
            Vector2 fireCenter = new Vector2(-152f * k, 142f * k);
            _fire.Rect.sizeDelta = Vector2.one * (158f * k);
            _fire.Rect.anchoredPosition = fireCenter;

            // Inner ergonomic arc (USE, AIM, JUMP) around FIRE
            float innerR = 164f * k;
            PlaceArc(_interact, fireCenter, innerR, 178f, 102f * k); // Left of FIRE
            PlaceArc(_aim,      fireCenter, innerR, 134f, 102f * k); // Up-Left diagonal
            PlaceArc(_jump,     fireCenter, innerR,  90f, 102f * k); // Directly above FIRE

            // Outer Combat Ability arc (GUARD, ASTRA, SURYA) — easy thumb reach above/left of inner arc!
            float outerR = 292f * k;
            PlaceArc(_guard, fireCenter, outerR, 168f, 92f * k);
            PlaceArc(_astra, fireCenter, outerR, 134f, 92f * k);
            PlaceArc(_surya, fireCenter, outerR,  99f, 92f * k);
        }

        private static void PlaceArc(TouchBtn btn, Vector2 origin, float radius, float angleDeg, float size)
        {
            if (btn == null) return;
            float rad = angleDeg * Mathf.Deg2Rad;
            btn.Rect.sizeDelta = Vector2.one * size;
            btn.Rect.anchoredPosition = origin + new Vector2(Mathf.Cos(rad) * radius, Mathf.Sin(rad) * radius);
        }

        private void ResetStick()
        {
            _moveId = 0;
            _autoSprinting = false;
            MobileInputController.RaiseMoveInputChanged(Vector2.zero);
            UpdateSprintState();
            if (!_pad) return;
            float k = Mathf.Clamp(_root.rect.height / 1080f, 0.58f, 1.25f);
            _pad.anchoredPosition = new Vector2(158f * k, 152f * k);
            _thumb.anchoredPosition = Vector2.zero;
            if (_padGroup) _padGroup.alpha = 0.78f;
            if (_padRingImg) _padRingImg.color = Color.white;
        }

        private void UpdateSprintState()
        {
            MobileInputController.RaiseSprintStateChanged(_sprintToggle || _autoSprinting);
        }

        private void ResetInputs()
        {
            if (_moveId != 0) ResetStick();
            if (_aimId != 0 || _aimToggle)
            {
                _aimToggle = false;
                MobileInputController.RaiseAimStateChanged(false);
            }
            _sprintToggle = false;
            _autoSprinting = false;
            MobileInputController.RaiseSprintStateChanged(false);
            _aimId = _lookId = 0;
        }

        private void OnDisable() => ResetInputs();
        private void OnApplicationFocus(bool focused) { if (!focused) ResetInputs(); }

        private static bool Hit(TouchBtn btn, Vector2 p)
        {
            if (btn == null || !btn.Rect.gameObject.activeInHierarchy) return false;
            // Generous forgiving circular hit zone (60% of rect size -> slight margin outside visual rim!)
            RectTransformUtility.ScreenPointToLocalPointInRectangle(btn.Rect, p, null, out var local);
            float maxR = btn.Rect.rect.width * 0.56f;
            return local.sqrMagnitude <= maxR * maxR;
        }

        private void PulseBtn(TouchBtn btn)
        {
            if (btn != null) btn.PressScale = 0.86f;
        }

        private void Update()
        {
            var screen = Touchscreen.current;
            bool shouldShow = _forcePreview || (screen != null && _player && _player.isActiveAndEnabled && Time.timeScale > 0f);
            if (!shouldShow)
            {
                ResetInputs();
                if (_root && _root.gameObject.activeSelf) _root.gameObject.SetActive(false);
                return;
            }
            if (!_root) Create();
            if (!_root.gameObject.activeSelf) _root.gameObject.SetActive(true);
            if (!_combat && _player) _combat = _player.GetComponent<PlayerCombat>();

            if (_width != Screen.width || _height != Screen.height || _safe != Screen.safeArea)
            {
                _width = Mathf.Max(1, Screen.width);
                _height = Mathf.Max(1, Screen.height);
                _safe = Screen.safeArea;
                // Guard against invalid/oversized Screen.safeArea values on multi-monitor/Editor windows
                float x0 = Mathf.Clamp01(_safe.xMin / _width);
                float y0 = Mathf.Clamp01(_safe.yMin / _height);
                float x1 = Mathf.Clamp01(_safe.xMax / _width);
                float y1 = Mathf.Clamp01(_safe.yMax / _height);
                if (x1 - x0 < 0.25f || y1 - y0 < 0.25f) { x0 = 0f; y0 = 0f; x1 = 1f; y1 = 1f; }
                RoyalFrame.Fit(_root, x0, y0, x1, y1);
                LayoutControls();
                ResetStick();
            }

            if (screen != null && !_forcePreview)
                ProcessTouches(screen);

            UpdateButtonVisuals(Time.unscaledDeltaTime);
        }

        private void ProcessTouches(Touchscreen screen)
        {
            bool moving = false;
            bool looking = false;
            bool aimingHold = false;

            foreach (var touch in screen.touches)
            {
                int id = touch.touchId.ReadValue();
                if (id == 0 || (!touch.press.isPressed && !touch.press.wasPressedThisFrame)) continue;
                Vector2 p = touch.position.ReadValue();

                if (touch.press.wasPressedThisFrame)
                {
                    if (Hit(_fire, p))
                    {
                        PulseBtn(_fire);
                        MobileInputController.RaiseFireRequested();
                    }
                    else if (Hit(_guard, p))
                    {
                        PulseBtn(_guard);
                        _combat?.TryGuard();
                    }
                    else if (Hit(_astra, p))
                    {
                        PulseBtn(_astra);
                        _combat?.TryTriggerDivineAstra();
                    }
                    else if (Hit(_surya, p))
                    {
                        PulseBtn(_surya);
                        if (_combat != null && _combat.HasSpecialArrowUnlocked)
                            _combat.TryFireSpecialArrow();
                    }
                    else if (Hit(_jump, p))
                    {
                        PulseBtn(_jump);
                        MobileInputController.RaiseJumpRequested();
                    }
                    else if (Hit(_interact, p) || (_prompt && _prompt.activeInHierarchy &&
                             RectTransformUtility.RectangleContainsScreenPoint((RectTransform)_prompt.transform, p, null)))
                    {
                        PulseBtn(_interact);
                        MobileInputController.RaiseInteractRequested();
                    }
                    else if (Hit(_sprint, p))
                    {
                        PulseBtn(_sprint);
                        _sprintToggle = !_sprintToggle;
                        UpdateSprintState();
                    }
                    else if (Hit(_aim, p))
                    {
                        PulseBtn(_aim);
                        _aimId = id;
                        _aimToggle = !_aimToggle;
                        MobileInputController.RaiseAimStateChanged(_aimToggle);
                    }
                    else if (p.y < _safe.yMin + _safe.height * 0.72f && p.x < _width * 0.48f && _moveId == 0)
                    {
                        _moveId = id;
                        _origin = p;
                        RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, p, null, out var local);
                        float radius = _pad.sizeDelta.x * 0.5f;
                        Vector2 clamped = new Vector2(
                            Mathf.Clamp(local.x + _root.rect.width * 0.5f, radius, _root.rect.width - radius),
                            Mathf.Clamp(local.y + _root.rect.height * 0.5f, radius, _root.rect.height - radius));
                        _pad.anchoredPosition = clamped;
                        if (_padGroup) _padGroup.alpha = 1f;
                    }
                    else if (p.y < _safe.yMin + _safe.height * 0.72f && p.x >= _width * 0.48f && _lookId == 0)
                    {
                        _lookId = id;
                    }
                }

                if (!touch.press.isPressed) continue;

                if (id == _moveId)
                {
                    moving = true;
                    float dragR = Mathf.Max(48f, _pad.sizeDelta.x * 0.42f);
                    Vector2 stick = Vector2.ClampMagnitude((p - _origin) / dragR, 1f);
                    _thumb.anchoredPosition = stick * (_pad.sizeDelta.x * 0.34f);
                    MobileInputController.RaiseMoveInputChanged(stick);

                    // Auto-sprint smoothly when pushed firmly toward the rim!
                    bool wantAuto = stick.magnitude >= AutoSprintThreshold;
                    if (wantAuto != _autoSprinting)
                    {
                        _autoSprinting = wantAuto;
                        UpdateSprintState();
                    }
                    if (_padRingImg)
                        _padRingImg.color = (_sprintToggle || _autoSprinting)
                            ? new Color(1f, 0.88f, 0.46f, 1f)
                            : Color.white;
                }

                if (id == _lookId || id == _aimId)
                {
                    looking |= id == _lookId;
                    aimingHold |= id == _aimId;
                    MobileInputController.RaiseLookInputChanged(touch.delta.ReadValue() * (165f / Mathf.Max(1f, _safe.height)));
                }
            }

            if (!moving && _moveId != 0) ResetStick();
            if (!looking) _lookId = 0;
            if (!aimingHold && _aimId != 0) _aimId = 0;
        }

        private void UpdateButtonVisuals(float dt)
        {
            float t = Time.unscaledTime;
            float breath = 0.5f + 0.5f * Mathf.Sin(t * 3.0f);

            // Spring button press bounce back to 1.0
            foreach (var b in new[] { _fire, _aim, _jump, _interact, _sprint, _guard, _astra, _surya })
            {
                if (b == null) continue;
                b.PressScale = Mathf.MoveTowards(b.PressScale, b.TargetScale, dt * 4.5f);
                b.Rect.localScale = Vector3.one * b.PressScale;
            }

            // Sprint glow feedback
            bool sprinting = _sprintToggle || _autoSprinting;
            SetGlow(_sprint, sprinting ? 0.82f : 0f, sprinting ? new Color(1f, 0.86f, 0.30f) : Color.white);
            if (_sprint != null) _sprint.Icon.color = sprinting ? new Color(1f, 0.90f, 0.36f) : Color.white;

            // Aim glow feedback
            bool aiming = _aimToggle || (_combat != null && _combat.IsAiming);
            SetGlow(_aim, aiming ? 0.85f : 0f, new Color(1f, 0.82f, 0.32f));
            if (_aim != null) _aim.Icon.color = aiming ? new Color(1f, 0.88f, 0.36f) : Color.white;

            // Interact button pulses bright golden whenever an interactable prompt is visible!
            bool canUse = _prompt != null && _prompt.activeInHierarchy;
            SetGlow(_interact, canUse ? Mathf.Lerp(0.40f, 0.90f, breath) : 0f, new Color(1f, 0.86f, 0.32f));
            if (_interact != null)
                _interact.Icon.color = canUse ? new Color(1f, 0.96f, 0.65f) : new Color(0.88f, 0.84f, 0.76f, 0.85f);

            // Live combat ability cooldown radial sweeps
            if (_combat != null)
            {
                UpdateAbilityBtn(_guard, true, _combat.IsGuarding, _combat.GuardCooldownRemaining, _combat.GuardRecovery,
                    _combat.GuardRemaining, _combat.GuardDuration, ref _guardTenths, breath);
                UpdateAbilityBtn(_astra, !_combat.IsGuarding, _combat.IsExecutingAstra, _combat.AstraCooldownRemaining, _combat.AstraCooldown,
                    0f, 0f, ref _astraTenths, breath);
                UpdateAbilityBtn(_surya, _combat.HasSpecialArrowUnlocked, _combat.IsDrawingSpecialArrow, _combat.SpecialArrowCooldownRemaining,
                    _combat.SpecialArrowCooldown, 0f, 0f, ref _suryaTenths, breath);
            }
        }

        private static void SetGlow(TouchBtn btn, float alpha, Color color)
        {
            if (btn == null || btn.ActiveGlow == null) return;
            color.a = alpha;
            btn.ActiveGlow.color = color;
        }

        private static void UpdateAbilityBtn(
            TouchBtn btn, bool unlocked, bool active, float cdRemaining, float cdTotal,
            float activeRemaining, float activeTotal, ref int cachedTenths, float breath)
        {
            if (btn == null) return;
            if (!unlocked)
            {
                btn.Icon.color = new Color(0.55f, 0.55f, 0.58f, 0.58f);
                btn.Frame.color = new Color(0.78f, 0.75f, 0.75f, 0.88f);
                btn.CooldownFill.fillAmount = 0f;
                btn.Countdown.enabled = false;
                SetGlow(btn, 0f, btn.BaseAccent);
                cachedTenths = -1;
                return;
            }

            btn.Frame.color = Color.white;
            bool cooling = !active && cdRemaining > 0.01f;
            if (active && activeTotal > 0f)
            {
                btn.Icon.color = Color.white;
                btn.CooldownFill.fillAmount = Mathf.Clamp01(activeRemaining / activeTotal);
                btn.Countdown.enabled = true;
                int tenths = Mathf.Max(1, Mathf.CeilToInt(activeRemaining * 10f));
                if (tenths != cachedTenths)
                {
                    cachedTenths = tenths;
                    btn.Countdown.SetText("{0}.{1}", (float)(tenths / 10), (float)(tenths % 10));
                }
                SetGlow(btn, 0.90f, btn.BaseAccent);
            }
            else if (cooling)
            {
                btn.Icon.color = new Color(0.55f, 0.55f, 0.55f, 0.70f);
                btn.CooldownFill.fillAmount = Mathf.Clamp01(cdRemaining / Mathf.Max(0.01f, cdTotal));
                btn.Countdown.enabled = true;
                int tenths = Mathf.Max(1, Mathf.CeilToInt(cdRemaining * 10f));
                if (tenths != cachedTenths)
                {
                    cachedTenths = tenths;
                    btn.Countdown.SetText("{0}.{1}", (float)(tenths / 10), (float)(tenths % 10));
                }
                SetGlow(btn, 0f, btn.BaseAccent);
            }
            else
            {
                btn.Icon.color = Color.white;
                btn.CooldownFill.fillAmount = 0f;
                btn.Countdown.enabled = false;
                cachedTenths = -1;
                SetGlow(btn, active ? 0.95f : Mathf.Lerp(0.18f, 0.52f, breath), btn.BaseAccent);
            }
        }
    }
}
