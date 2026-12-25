using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Source.UI
{
    internal sealed class DeceptionHud
    {
        readonly RectTransform safe;
        readonly TMP_Text hint, boss, life, vision, stick;
        readonly TMP_Text[] keys = new TMP_Text[4];
        readonly int[] seconds = { -1, -1, -1, -1 };
        readonly bool[] pressed = new bool[4];
        readonly string[] names = { "DASH", "TALONS", "WIND", "DIVE" };
        readonly Image fill;
        readonly System.Collections.Generic.List<Image> markers = new();
        readonly Vector2[] centers = { new(.76f, .16f), new(.91f, .16f), new(.76f, .34f), new(.91f, .34f) };
        Rect area;
        int finger;
        Vector2 origin;
        public Vector2 Steering { get; private set; }
        public bool Action(int index) => pressed[index];
        public bool Scan { get; private set; }
        public static RectTransform VisionButton { get; private set; }

        public DeceptionHud(TMP_FontAsset font)
        {
            var host = new GameObject("Golden Deception HUD", typeof(Canvas), typeof(CanvasScaler));
            var canvas = host.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 190;
            var scaler = host.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            scaler.matchWidthOrHeight = .75f;
            safe = new GameObject("Safe", typeof(RectTransform)).GetComponent<RectTransform>();
            safe.SetParent(host.transform, false);
            TMP_Text Label(string name, float x, float y, float w, float h)
            {
                var box = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
                box.SetParent(safe, false);
                RoyalFrame.Fit(box, x - w / 2, y - h / 2, x + w / 2, y + h / 2);
                RoyalFrame.Mount(box.gameObject);
                var t = new GameObject("Text", typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
                t.transform.SetParent(box, false);
                RoyalFrame.Fit(t.rectTransform, .045f, .08f, .955f, .92f);
                t.font = font;
                t.alignment = TextAlignmentOptions.Center;
                t.raycastTarget = false;
                RoyalFrame.Type(t, RoyalFrame.Ivory, 25);
                return t;
            }
            hint = Label("Objective", .5f, .20f, .38f, .092f);
            boss = Label("Opponent", .5f, .855f, .345f, .074f);
            fill = new GameObject("Strength", typeof(Image)).GetComponent<Image>();
            fill.transform.SetParent(boss.transform.parent, false);
            fill.color = RoyalFrame.Gold;
            life = Label("Jatayu", .15f, .86f, .22f, .074f);
            foreach (float mark in new[] { .3f, .7f, .25f, .6f })
            {
                var tick = new GameObject("Phase", typeof(Image)).GetComponent<Image>();
                tick.transform.SetParent(boss.transform.parent, false);
                tick.raycastTarget = false;
                tick.color = new Color(.22f, .09f, .03f);
                float x = .045f + .91f * mark;
                RoyalFrame.Fit(tick.rectTransform, x - .003f, .045f, x + .003f, .15f);
                markers.Add(tick);
            }
            vision = Label("Divine Vision", .905f, .49f, .13f, .108f);
            VisionButton = (RectTransform)vision.transform.parent;
            stick = Label("Flight", .15f, .19f, .21f, .14f);
            stick.text = "DRAG TO STEER";
            for (int i = 0; i < 4; i++) keys[i] = Label(names[i], centers[i].x, centers[i].y, .135f, .15f);
            Hide();
        }
        public void Dispose()
        {
            VisionButton = null;
            if (safe) Object.Destroy(safe.parent.gameObject);
        }
        void Show(TMP_Text t, bool on) => t.transform.parent.gameObject.SetActive(on);
        public void Hide() { safe.gameObject.SetActive(false); finger = 0; }
        public void Read(bool flying, bool canScan, bool duel = false)
        {
            safe.gameObject.SetActive(true);
            area = Screen.safeArea;
#if UNITY_EDITOR
            var viewport=safe.GetComponentInParent<Canvas>().pixelRect;
            if(Mathf.Abs(viewport.width-Screen.width)>2 || Mathf.Abs(viewport.height-Screen.height)>2)
                area=viewport;
#endif
            if (area.width < 1 || area.height < 1) area = new Rect(0, 0, Screen.width, Screen.height);
            if (area.width > Screen.width || area.height > Screen.height) RoyalFrame.Fit(safe, 0, 0, 1, 1);
            else RoyalFrame.Fit(safe, area.xMin / Screen.width, area.yMin / Screen.height, area.xMax / Screen.width, area.yMax / Screen.height);
            Show(boss, flying || canScan && duel);
            for (int i = 0; i < markers.Count; i++) markers[i].enabled = flying == (i >= 2);
            Show(life, flying);
            Show(vision, canScan);
            var k = Keyboard.current;
            var m = Mouse.current;
            var touch = Touchscreen.current;
            Show(stick, flying && touch != null);
            Scan = canScan && k?.tKey.wasPressedThisFrame == true;
            pressed[0] = k?.spaceKey.wasPressedThisFrame == true;
            pressed[1] = m?.leftButton.wasPressedThisFrame == true;
            pressed[2] = m?.rightButton.wasPressedThisFrame == true;
            pressed[3] = k?.fKey.wasPressedThisFrame == true;
            Steering = k == null ? Vector2.zero : new Vector2(k.dKey.ReadValue() - k.aKey.ReadValue(), k.wKey.ReadValue() - k.sKey.ReadValue()).normalized;
            foreach (var key in keys) Show(key, flying);
            if (!flying) finger = 0;
            if (touch == null) return;
            bool held = false;
            foreach (var t in touch.touches)
            {
                if (!t.press.isPressed && !t.press.wasPressedThisFrame) continue;
                var point = t.position.ReadValue();
                var p = Rect.PointToNormalized(area, point);
                if (t.phase.ReadValue() == UnityEngine.InputSystem.TouchPhase.Began || t.press.wasPressedThisFrame)
                {
                    if (canScan && RectTransformUtility.RectangleContainsScreenPoint(VisionButton, point)) Scan = true;
                    if (!flying) continue;
                    if (p.x < .46f && finger == 0) { finger = t.touchId.ReadValue(); origin = point; }
                    for (int i = 0; i < 4; i++)
                        if (RectTransformUtility.RectangleContainsScreenPoint((RectTransform)keys[i].transform.parent, point)) pressed[i] = true;
                }
                if (finger != 0 && t.touchId.ReadValue() == finger)
                {
                    held = true;
                    Steering = Vector2.ClampMagnitude((point - origin) / (.105f * area.height), 1);
                }
            }
            if (!held) finger = 0;
        }
        public void Hint(string text) { if (hint.text != text) hint.text = text; }
        public void Vision(float remaining, bool active)
        {
            vision.color = active ? Color.white : RoyalFrame.Gold;
            if (remaining > 0) vision.SetText(active ? "VISION  {0:0}" : "RECHARGE  {0:0}", Mathf.Ceil(remaining));
            else vision.text = Touchscreen.current != null ? "DIVINE VISION" : "[T]  DIVINE VISION";
        }
        public void Bar(string title, float ratio)
        {

            boss.text = title;
            RoyalFrame.Fit(fill.rectTransform, .045f, .055f, .045f + .91f * Mathf.Clamp01(ratio), .13f);
        }
        public void Flight(float hp, float shield, float[] cooldown)
        {
            life.SetText("JATAYU   {0:0} / 100", hp);
            Bar(shield > 60 ? "RAVANA   /   INTERCEPT" : shield > 25 ? "RAVANA   /   COUNTER" : "RAVANA   /   FINAL SEAL", shield / 100);
            for (int i = 0; i < 4; i++)
            {
                int n = Mathf.Max(0, Mathf.CeilToInt(cooldown[i] - Time.time));
                if (seconds[i] == n) continue;
                seconds[i] = n;
                var key = i == 0 ? "Space" : i == 1 ? "LMB" : i == 2 ? "RMB" : "F";
                keys[i].text = names[i] + (n > 0 ? "\n" + n : Touchscreen.current == null ? "\n" + key : "");
                keys[i].color = n > 0 ? Color.gray : RoyalFrame.Gold;
            }
        }
    }
}
