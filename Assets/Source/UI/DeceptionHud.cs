using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Source.UI
{
    /// <summary>
    /// Royal mobile-first HUD for Chapter 6 (The Golden Deception / Jatayu sky battle).
    /// Features a floating lotus compass joystick for steering Jatayu, a curved bottom-right
    /// arc of ornate circular action medallions (TALONS, DASH, WIND, DIVE) with live radial
    /// cooldown sweeps and press bounce, and a royal Divine Vision medallion.
    /// </summary>
    internal sealed class DeceptionHud
    {
        private const string IconDir = "UI/Mobile/";

        private readonly RectTransform safe;
        private readonly TMP_Text hint, boss, life;
        private readonly Image fill;
        private readonly System.Collections.Generic.List<Image> markers = new();

        private readonly RectTransform joyRoot, joyThumb;
        private readonly CanvasGroup joyGroup;

        private sealed class MedallionBtn
        {
            public RectTransform Rect;
            public Image Frame;
            public Image Icon;
            public Image CooldownFill;
            public TMP_Text Countdown;
            public TMP_Text Label;
            public string ActionName;
            public string DesktopKey;
            public float PressScale = 1f;
            public int LastSeconds = -1;
            public float CooldownDuration = 1f;
        }

        private readonly MedallionBtn[] actionBtns = new MedallionBtn[4];
        private readonly MedallionBtn visionBtn;
        private readonly bool[] pressed = new bool[4];
        private readonly string[] names = { "DASH", "TALONS", "WIND", "DIVE" };
        private readonly string[] desktopKeys = { "SPACE", "LMB", "RMB", "F" };
        private readonly string[] iconNames = { "icon_sprint", "icon_talons", "icon_wind", "icon_dive" };
        private readonly float[] maxCooldowns = { 2.5f, 0.8f, 3.5f, 5.0f };

        private readonly Sprite sprBase, sprFire;
        private readonly RectTransform hintBox;
        private Source.Player.PlayerController _playerCtrl;
        private GameObject _interactPromptGo;
        private Rect area;
        private int finger;
        private Vector2 origin;
        private readonly Vector2 joyHome = new Vector2(180f, 175f);

        public Vector2 Steering { get; private set; }
        public bool Action(int index) => pressed[index];
        public bool Scan { get; private set; }
        public static RectTransform VisionButton { get; private set; }

        public DeceptionHud(TMP_FontAsset font)
        {
            sprBase = Resources.Load<Sprite>(IconDir + "btn_base");
            sprFire = Resources.Load<Sprite>(IconDir + "btn_fire");

            var host = new GameObject("Golden Deception HUD", typeof(Canvas), typeof(CanvasScaler));
            var canvas = host.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 190;
            var scaler = host.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            safe = new GameObject("Safe", typeof(RectTransform)).GetComponent<RectTransform>();
            safe.SetParent(host.transform, false);
            RoyalFrame.Fit(safe, 0f, 0f, 1f, 1f);

            TMP_Text PanelLabel(string name, float x, float y, float w, float h, float maxFont = 26f)
            {
                var box = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
                box.SetParent(safe, false);
                RoyalFrame.Fit(box, x - w / 2f, y - h / 2f, x + w / 2f, y + h / 2f);
                RoyalFrame.Mount(box.gameObject);
                var t = new GameObject("Text", typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
                t.transform.SetParent(box, false);
                RoyalFrame.Fit(t.rectTransform, 0.045f, 0.08f, 0.955f, 0.92f);
                t.font = font;
                t.alignment = TextAlignmentOptions.Center;
                t.raycastTarget = false;
                RoyalFrame.Type(t, RoyalFrame.Ivory, maxFont);
                return t;
            }

            // Sleek status plates cleanly positioned away from top-right Pause button
            hint = PanelLabel("Objective", 0.5f, 0.145f, 0.36f, 0.082f, 24f);
            hintBox = (RectTransform)hint.transform.parent;
            boss = PanelLabel("Opponent", 0.5f, 0.885f, 0.34f, 0.072f, 24f);
            fill = new GameObject("Strength", typeof(Image)).GetComponent<Image>();
            fill.transform.SetParent(boss.transform.parent, false);
            fill.color = RoyalFrame.Gold;
            life = PanelLabel("Jatayu", 0.145f, 0.885f, 0.21f, 0.072f, 24f);

            foreach (float mark in new[] { 0.3f, 0.7f, 0.25f, 0.6f, 0.333f, 0.667f })
            {
                var tick = new GameObject("Phase", typeof(Image)).GetComponent<Image>();
                tick.transform.SetParent(boss.transform.parent, false);
                tick.raycastTarget = false;
                tick.color = new Color(0.22f, 0.09f, 0.03f);
                float x = 0.045f + 0.91f * mark;
                RoyalFrame.Fit(tick.rectTransform, x - 0.003f, 0.045f, x + 0.003f, 0.15f);
                markers.Add(tick);
            }

            // Ornate Floating Lotus Compass Joystick (bottom-left)
            var joyGo = new GameObject("FlightJoystick", typeof(RectTransform), typeof(CanvasGroup));
            joyGo.transform.SetParent(safe, false);
            joyRoot = joyGo.GetComponent<RectTransform>();
            joyRoot.anchorMin = joyRoot.anchorMax = Vector2.zero;
            joyRoot.pivot = new Vector2(0.5f, 0.5f);
            joyRoot.anchoredPosition = joyHome;
            joyRoot.sizeDelta = new Vector2(236f, 236f);
            joyGroup = joyGo.GetComponent<CanvasGroup>();
            joyGroup.alpha = 0.82f;

            var ringImg = MakeImage("Ring", joyRoot, Resources.Load<Sprite>(IconDir + "joy_ring"), Color.white);
            RoyalFrame.Fit(ringImg.rectTransform, 0f, 0f, 1f, 1f);

            var movePill = MakeLabelPill("SteerPill", joyRoot, font, "STEER", 15f,
                new Vector2(0.22f, -0.14f), new Vector2(0.78f, 0.03f));

            var thumbImg = MakeImage("Thumb", joyRoot, Resources.Load<Sprite>(IconDir + "joy_thumb"), Color.white);
            joyThumb = thumbImg.rectTransform;
            joyThumb.anchorMin = joyThumb.anchorMax = new Vector2(0.5f, 0.5f);
            joyThumb.pivot = new Vector2(0.5f, 0.5f);
            joyThumb.sizeDelta = new Vector2(96f, 96f);

            // Curved Bottom-Right Royal Action Medallions around primary TALONS (index 1)!
            // 0 = DASH (left-lower), 1 = TALONS (primary big crimson-gold), 2 = WIND (upper-left), 3 = DIVE (directly above)
            Vector2 talonsCenter = new Vector2(-175f, 155f);
            actionBtns[1] = CreateMedallion("TalonsBtn", font, names[1], desktopKeys[1], iconNames[1], 164f, true, talonsCenter);
            actionBtns[0] = CreateMedallion("DashBtn",   font, names[0], desktopKeys[0], iconNames[0], 112f, false, talonsCenter + ArcOffset(175f, 176f));
            actionBtns[2] = CreateMedallion("WindBtn",   font, names[2], desktopKeys[2], iconNames[2], 112f, false, talonsCenter + ArcOffset(132f, 176f));
            actionBtns[3] = CreateMedallion("DiveBtn",   font, names[3], desktopKeys[3], iconNames[3], 116f, false, talonsCenter + ArcOffset(90f, 176f));

            // Sleek royal Divine Vision medallion on right-center edge
            visionBtn = CreateMedallion("DivineVisionBtn", font, "VISION", "T", "icon_aim", 112f, false, new Vector2(-130f, 520f));
            VisionButton = visionBtn.Rect;

            Hide();
        }

        private static Vector2 ArcOffset(float angleDeg, float radius)
        {
            float rad = angleDeg * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(rad) * radius, Mathf.Sin(rad) * radius);
        }

        private static Image MakeImage(string name, Transform parent, Sprite sprite, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.preserveAspect = true;
            img.raycastTarget = false;
            return img;
        }

        private static TMP_Text MakeLabelPill(
            string name, Transform parent, TMP_FontAsset font, string text, float maxFont, Vector2 aMin, Vector2 aMax)
        {
            var pillGo = new GameObject(name, typeof(RectTransform), typeof(Image));
            pillGo.transform.SetParent(parent, false);
            var pr = pillGo.GetComponent<RectTransform>();
            pr.anchorMin = aMin;
            pr.anchorMax = aMax;
            pr.offsetMin = pr.offsetMax = Vector2.zero;
            var pi = pillGo.GetComponent<Image>();
            pi.color = new Color(0.10f, 0.05f, 0.06f, 0.88f);
            pi.raycastTarget = false;
            var ol = pillGo.AddComponent<Outline>();
            ol.effectColor = new Color(1f, 0.80f, 0.40f, 0.82f);
            ol.effectDistance = new Vector2(1.2f, -1.2f);

            var lblGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            lblGo.transform.SetParent(pr, false);
            RoyalFrame.Fit(lblGo.GetComponent<RectTransform>(), 0.05f, 0.05f, 0.95f, 0.95f);
            var t = lblGo.GetComponent<TextMeshProUGUI>();
            if (font != null) t.font = font;
            t.text = text;
            t.color = new Color(1f, 0.94f, 0.78f, 1f);
            t.fontStyle = FontStyles.Bold;
            t.alignment = TextAlignmentOptions.Center;
            t.enableAutoSizing = true;
            t.fontSizeMin = 10f;
            t.fontSizeMax = maxFont;
            t.raycastTarget = false;
            return t;
        }

        private MedallionBtn CreateMedallion(
            string objName, TMP_FontAsset font, string actionName, string desktopKey,
            string iconName, float size, bool primary, Vector2 anchoredPos)
        {
            var go = new GameObject(objName, typeof(RectTransform));
            go.transform.SetParent(safe, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = new Vector2(size, size);

            var frame = MakeImage("Frame", rt, primary ? sprFire : sprBase, Color.white);
            RoyalFrame.Fit(frame.rectTransform, 0f, 0f, 1f, 1f);

            var cd = MakeImage("Cooldown", rt, sprBase, new Color(0.04f, 0.02f, 0.03f, 0.74f));
            cd.type = Image.Type.Filled;
            cd.fillMethod = Image.FillMethod.Radial360;
            cd.fillOrigin = (int)Image.Origin360.Top;
            cd.fillClockwise = false;
            cd.fillAmount = 0f;
            RoyalFrame.Fit(cd.rectTransform, 0.06f, 0.06f, 0.94f, 0.94f);

            var icon = MakeImage("Icon", rt, Resources.Load<Sprite>(IconDir + iconName), Color.white);
            float pad = primary ? 0.16f : 0.19f;
            RoyalFrame.Fit(icon.rectTransform, pad, pad + 0.03f, 1f - pad, 1f - pad + 0.03f);

            var cdGo = new GameObject("Countdown", typeof(RectTransform), typeof(TextMeshProUGUI));
            cdGo.transform.SetParent(rt, false);
            RoyalFrame.Fit(cdGo.GetComponent<RectTransform>(), 0.1f, 0.2f, 0.9f, 0.8f);
            var cdTxt = cdGo.GetComponent<TextMeshProUGUI>();
            if (font != null) cdTxt.font = font;
            cdTxt.fontStyle = FontStyles.Bold;
            cdTxt.color = Color.white;
            cdTxt.alignment = TextAlignmentOptions.Center;
            cdTxt.enableAutoSizing = true;
            cdTxt.fontSizeMin = 12f;
            cdTxt.fontSizeMax = size * 0.30f;
            cdTxt.raycastTarget = false;
            cdTxt.enabled = false;

            var lbl = MakeLabelPill("LabelPill", rt, font, actionName,
                Mathf.Clamp(size * 0.15f, 12f, 18f),
                new Vector2(-0.10f, -0.22f), new Vector2(1.10f, 0.05f));

            return new MedallionBtn
            {
                Rect = rt,
                Frame = frame,
                Icon = icon,
                CooldownFill = cd,
                Countdown = cdTxt,
                Label = lbl,
                ActionName = actionName,
                DesktopKey = desktopKey
            };
        }

        public void Dispose()
        {
            VisionButton = null;
            if (safe) Object.Destroy(safe.parent.gameObject);
        }

        void Show(TMP_Text t, bool on) => t.transform.parent.gameObject.SetActive(on);

        public void Hide()
        {
            safe.gameObject.SetActive(false);
            finger = 0;
        }

        public void Read(bool flying, bool canScan, bool duel = false, bool showBar = false)
        {
            safe.gameObject.SetActive(true);
            area = Screen.safeArea;
            float w = Mathf.Max(1f, Screen.width);
            float h = Mathf.Max(1f, Screen.height);
            float x0 = Mathf.Clamp01(area.xMin / w);
            float y0 = Mathf.Clamp01(area.yMin / h);
            float x1 = Mathf.Clamp01(area.xMax / w);
            float y1 = Mathf.Clamp01(area.yMax / h);
            if (x1 - x0 < 0.25f || y1 - y0 < 0.25f) { x0 = 0f; y0 = 0f; x1 = 1f; y1 = 1f; }
            RoyalFrame.Fit(safe, x0, y0, x1, y1);

            bool barVisible = flying || (canScan && (duel || showBar));
            Show(boss, barVisible);
            for (int i = 0; i < markers.Count; i++)
            {
                bool on = flying ? (i == 2 || i == 3) : (duel ? (i == 0 || i == 1) : (showBar && (i == 4 || i == 5)));
                markers[i].enabled = on;
            }
            Show(life, flying);
            if (visionBtn != null) visionBtn.Rect.gameObject.SetActive(canScan);

            // Prevent Objective hint box from ever overlapping the Dialogue panel, [E] Interact prompt, or top boss/progress bar!
            if (_playerCtrl == null) _playerCtrl = Object.FindAnyObjectByType<Source.Player.PlayerController>();
            if (_interactPromptGo == null)
            {
                var hud = Object.FindAnyObjectByType<GameHudController>();
                if (hud != null)
                {
                    var pr = hud.transform.Find("SafeArea/InteractionPrompt");
                    if (pr != null) _interactPromptGo = pr.gameObject;
                }
            }
            bool dialogueOrPromptBlocking = !flying && (
                (_playerCtrl != null && !_playerCtrl.isActiveAndEnabled) ||
                (_interactPromptGo != null && _interactPromptGo.activeInHierarchy));
            bool showHint = !dialogueOrPromptBlocking && !string.IsNullOrEmpty(hint.text);
            hintBox.gameObject.SetActive(showHint);
            if (showHint)
            {
                float hy = flying ? 0.145f : 0.095f;
                float hw = flying ? 0.38f : (barVisible ? 0.46f : 0.40f);
                RoyalFrame.Fit(hintBox, 0.5f - hw * 0.5f, hy - 0.037f, 0.5f + hw * 0.5f, hy + 0.037f);
            }

            var k = Keyboard.current;
            var m = Mouse.current;
            var touch = Touchscreen.current;
            bool isTouch = touch != null;

            joyRoot.gameObject.SetActive(flying && isTouch);
            foreach (var b in actionBtns)
            {
                if (b == null) continue;
                b.Rect.gameObject.SetActive(flying);
                b.PressScale = Mathf.MoveTowards(b.PressScale, 1f, Time.unscaledDeltaTime * 4.5f);
                b.Rect.localScale = Vector3.one * b.PressScale;
                b.Label.text = isTouch ? b.ActionName : $"{b.ActionName} [{b.DesktopKey}]";
            }
            if (visionBtn != null)
            {
                visionBtn.PressScale = Mathf.MoveTowards(visionBtn.PressScale, 1f, Time.unscaledDeltaTime * 4.5f);
                visionBtn.Rect.localScale = Vector3.one * visionBtn.PressScale;
            }

            Scan = canScan && k?.tKey.wasPressedThisFrame == true;
            pressed[0] = k?.spaceKey.wasPressedThisFrame == true;
            pressed[1] = m?.leftButton.wasPressedThisFrame == true;
            pressed[2] = m?.rightButton.wasPressedThisFrame == true;
            pressed[3] = k?.fKey.wasPressedThisFrame == true;
            Steering = k == null ? Vector2.zero : new Vector2(k.dKey.ReadValue() - k.aKey.ReadValue(), k.wKey.ReadValue() - k.sKey.ReadValue()).normalized;

            if (!flying)
            {
                finger = 0;
                joyThumb.anchoredPosition = Vector2.zero;
                joyRoot.anchoredPosition = joyHome;
            }

            if (touch == null) return;

            bool held = false;
            foreach (var t in touch.touches)
            {
                int id = t.touchId.ReadValue();
                if (!t.press.isPressed && !t.press.wasPressedThisFrame) continue;
                var point = t.position.ReadValue();
                var pNorm = new Vector2(point.x / w, point.y / h);

                if (t.phase.ReadValue() == UnityEngine.InputSystem.TouchPhase.Began || t.press.wasPressedThisFrame)
                {
                    if (canScan && visionBtn != null && HitCircle(visionBtn.Rect, point))
                    {
                        Scan = true;
                        visionBtn.PressScale = 0.86f;
                    }
                    if (!flying) continue;

                    bool hitAnyBtn = false;
                    for (int i = 0; i < 4; i++)
                    {
                        if (actionBtns[i] != null && HitCircle(actionBtns[i].Rect, point))
                        {
                            pressed[i] = true;
                            actionBtns[i].PressScale = 0.86f;
                            hitAnyBtn = true;
                        }
                    }

                    if (!hitAnyBtn && pNorm.x < 0.46f && finger == 0)
                    {
                        finger = id;
                        origin = point;
                        RectTransformUtility.ScreenPointToLocalPointInRectangle(safe, point, null, out var local);
                        float rad = joyRoot.sizeDelta.x * 0.5f;
                        joyRoot.anchoredPosition = new Vector2(
                            Mathf.Clamp(local.x + safe.rect.width * 0.5f, rad, safe.rect.width - rad),
                            Mathf.Clamp(local.y + safe.rect.height * 0.5f, rad, safe.rect.height - rad));
                        joyGroup.alpha = 1f;
                    }
                }

                if (finger != 0 && id == finger && t.press.isPressed)
                {
                    held = true;
                    float dragR = Mathf.Max(56f, 0.10f * h);
                    Vector2 stick = Vector2.ClampMagnitude((point - origin) / dragR, 1f);
                    Steering = stick;
                    joyThumb.anchoredPosition = stick * (joyRoot.sizeDelta.x * 0.34f);
                }
            }

            if (!held && finger != 0)
            {
                finger = 0;
                joyThumb.anchoredPosition = Vector2.zero;
                joyRoot.anchoredPosition = joyHome;
                joyGroup.alpha = 0.82f;
            }
        }

        private static bool HitCircle(RectTransform rt, Vector2 screenPoint)
        {
            if (rt == null || !rt.gameObject.activeInHierarchy) return false;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, screenPoint, null, out var local);
            float maxR = rt.rect.width * 0.58f;
            return local.sqrMagnitude <= maxR * maxR;
        }

        public void Hint(string text) { if (hint.text != text) hint.text = text; }

        public void Vision(float remaining, bool active)
        {
            if (visionBtn == null) return;
            bool isTouch = Touchscreen.current != null;
            if (remaining > 0f)
            {
                visionBtn.Countdown.enabled = true;
                visionBtn.Countdown.SetText("{0:0}", Mathf.Ceil(remaining));
                visionBtn.CooldownFill.fillAmount = Mathf.Clamp01(remaining / 6f);
                visionBtn.Icon.color = active ? Color.white : new Color(0.6f, 0.6f, 0.6f, 0.72f);
                visionBtn.Label.text = active ? "ACTIVE" : "RECHARGE";
            }
            else
            {
                visionBtn.Countdown.enabled = false;
                visionBtn.CooldownFill.fillAmount = 0f;
                visionBtn.Icon.color = Color.white;
                visionBtn.Label.text = isTouch ? "VISION" : "VISION [T]";
            }
        }

        public void Bar(string title, float ratio)
        {
            boss.text = title;
            RoyalFrame.Fit(fill.rectTransform, 0.045f, 0.055f, 0.045f + 0.91f * Mathf.Clamp01(ratio), 0.13f);
        }

        public void Flight(float hp, float shield, float[] cooldown)
        {
            life.SetText("JATAYU   {0:0} / 100", hp);
            Bar(shield > 60 ? "RAVANA   /   INTERCEPT" : shield > 25 ? "RAVANA   /   COUNTER" : "RAVANA   /   FINAL SEAL", shield / 100f);

            for (int i = 0; i < 4; i++)
            {
                var b = actionBtns[i];
                if (b == null) continue;
                float rem = Mathf.Max(0f, cooldown[i] - Time.time);
                int n = Mathf.Max(0, Mathf.CeilToInt(rem));
                if (rem > 0.02f)
                {
                    b.CooldownFill.fillAmount = Mathf.Clamp01(rem / Mathf.Max(0.1f, maxCooldowns[i]));
                    b.Icon.color = new Color(0.52f, 0.52f, 0.52f, 0.68f);
                    b.Countdown.enabled = true;
                    if (b.LastSeconds != n) { b.LastSeconds = n; b.Countdown.SetText("{0}", n); }
                }
                else
                {
                    b.CooldownFill.fillAmount = 0f;
                    b.Icon.color = Color.white;
                    b.Countdown.enabled = false;
                    b.LastSeconds = -1;
                }
            }
        }
    }
}
