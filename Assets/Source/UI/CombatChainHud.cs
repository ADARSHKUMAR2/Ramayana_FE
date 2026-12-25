using Source.Combat;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Source.UI
{
    // A single non-interactive ribbon, reused for every hit in this scene.
    public sealed class CombatChainHud : MonoBehaviour
    {
        CombatHitVfxController source;
        RectTransform fuse;
        CanvasGroup fade;
        TMP_Text title, count;
        float finishUntil;
        bool finishing;

        public static void Install(TMP_Text font)
        {
            if (!font || !font.canvas) return;
            var canvas = font.canvas.rootCanvas;
            if (canvas.GetComponentInChildren<CombatChainHud>(true)) return;
            var box = Box(canvas.transform, "Battle chain", .055f, .566f, .185f, .608f);
            var hud = box.gameObject.AddComponent<CombatChainHud>();
            hud.fade = box.gameObject.AddComponent<CanvasGroup>();
            hud.fade.blocksRaycasts = hud.fade.interactable = false;
            hud.fade.alpha = 0;
            hud.title = Label(box, font, 0, .75f, 19);
            hud.count = Label(box, font, .76f, 1, 22);
            hud.count.color = RoyalFrame.Gold;
            var rule = Box(box, "Time", .02f, .07f, .98f, .11f);
            hud.fuse = Box(rule, "Remaining", 0, 0, 1, 1);
            hud.fuse.pivot = new Vector2(0,.5f);
            var bar = hud.fuse.gameObject.AddComponent<Image>();
            bar.color = RoyalFrame.Gold;
            bar.raycastTarget = false;
        }

        static RectTransform Box(Transform parent, string name, float l, float b, float r, float t)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            RoyalFrame.Fit(rect,l,b,r,t);
            return rect;
        }

        static TMP_Text Label(Transform parent, TMP_Text font, float l, float r, int size)
        {
            var label = Box(parent,"Label",l,.18f,r,.92f).gameObject.AddComponent<TextMeshProUGUI>();
            label.font = font.font;
            label.alignment = TextAlignmentOptions.Center;
            RoyalFrame.Type(label, RoyalFrame.Ivory, size);
            label.fontSizeMin = 10;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            var shadow = label.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0, 0, 0, .85f);
            shadow.effectDistance = new Vector2(1, -1);
            label.raycastTarget = false;
            return label;
        }

        void OnEnable()
        {
            source = CombatHitVfxController.Instance;
            source.StrikeConfirmed += OnStrike;
        }

        void OnDisable()
        {
            if (source) source.StrikeConfirmed -= OnStrike;
            if (fade) fade.alpha = 0;
        }

        void OnStrike(int hits, StrikeKind kind, bool finish)
        {
            if (hits == 0) { fade.alpha = 0; finishUntil = 0; return; }
            count.SetText("x{0}", hits);
            if (!finish && Time.time < finishUntil) return;
            // A single ordinary hit already has feedback on the target.
            if (!finish && hits == 1 && kind is StrikeKind.Arrow or StrikeKind.Melee or StrikeKind.Storm)
            {
                fade.alpha = 0;
                return;
            }
            finishing = finish;
            finishUntil = finish ? Time.time + 1.05f : 0;
            title.color = CombatHitVfxController.StrikeTint(kind);
            title.text = finish ? kind switch
            {
                StrikeKind.Storm => "STORM FINISH",
                StrikeKind.Solar => "SOLAR FINISH",
                StrikeKind.Divine => "DIVINE FINISH",
                StrikeKind.Counter => "COUNTER FINISH",
                StrikeKind.Melee => "MIGHTY FINISH",
                _ => "BOW FINISH"
            } : kind switch
            {
                StrikeKind.Counter => "COUNTER",
                StrikeKind.Empowered => "POWER SHOT",
                _ => hits >= 3 ? "CHAIN" : "HITS"
            };
            fade.alpha = finish ? .9f : .76f;
        }

        void Update()
        {
            if (fade.alpha <= 0 || !source) return;
            float left = source.ChainEnd - Time.time;
            if (left <= 0 || JourneyRewards.Visible) { fade.alpha = 0; return; }
            if (finishing && Time.time >= finishUntil)
            {
                finishing = false;
                title.text = "HIT CHAIN";
                title.color = RoyalFrame.Ivory;
            }
            fuse.localScale = new Vector3(Mathf.Clamp01(left / CombatHitVfxController.ChainWindow),1,1);
            fade.alpha = (finishing ? .9f : .76f) * Mathf.Clamp01(left - 1.25f);
        }
    }
}
