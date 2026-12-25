using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Source.UI
{
    /// <summary>
    /// Interface for plugging in a real rewarded video ad SDK (Unity Ads, LevelPlay, or Google AdMob).
    /// Register your implementation via RewardedAdManager.SetProvider(provider).
    /// </summary>
    public interface IRewardedAdProvider
    {
        bool IsAdReady { get; }
        void ShowRewarded(Action onRewardEarned, Action onClosedWithoutReward);
    }

    /// <summary>
    /// Persistent rewarded ad coordinator used by PlayerDefeatScreenController to revive
    /// players right where they fell. Uses a registered SDK provider when configured, or
    /// a clearly-labeled 3-second preview overlay while testing before an ad SDK is linked.
    /// </summary>
    public sealed class RewardedAdManager : MonoBehaviour
    {
        public static RewardedAdManager Instance { get; private set; }

        private static IRewardedAdProvider _customProvider;
        private bool _isShowing;

        public static bool IsAdAvailable => _customProvider == null || _customProvider.IsAdReady;

        public static void SetProvider(IRewardedAdProvider provider)
        {
            _customProvider = provider;
        }

        public static void EnsureInstance()
        {
            if (Instance != null) return;
            var go = new GameObject("[RewardedAdManager]");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<RewardedAdManager>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        public void ShowRewardedReviveAd(Action onRewardEarned, Action onClosedWithoutReward = null)
        {
            if (_isShowing) return;

            if (_customProvider != null)
            {
                if (!_customProvider.IsAdReady)
                {
                    onClosedWithoutReward?.Invoke();
                    return;
                }
                _isShowing = true;
                _customProvider.ShowRewarded(
                    () => { _isShowing = false; onRewardEarned?.Invoke(); },
                    () => { _isShowing = false; onClosedWithoutReward?.Invoke(); });
                return;
            }

            // Built-in preview overlay so Watch-Ad-to-Revive works end-to-end before adding AdMob / Unity Ads.
            StartCoroutine(SimulatedRewardedAdRoutine(3.0f, onRewardEarned));
        }

        private IEnumerator SimulatedRewardedAdRoutine(float duration, Action onRewardEarned)
        {
            _isShowing = true;
            float savedScale = Time.timeScale;
            Time.timeScale = 0f;

            var canvasGo = new GameObject("RewardedAdPreviewOverlay", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            DontDestroyOnLoad(canvasGo);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 600;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var dim = new GameObject("Backdrop", typeof(RectTransform), typeof(Image));
            dim.transform.SetParent(canvasGo.transform, false);
            RoyalFrame.Fit(dim.GetComponent<RectTransform>(), 0f, 0f, 1f, 1f);
            dim.GetComponent<Image>().color = new Color(0.02f, 0.01f, 0.02f, 0.94f);

            var card = new GameObject("Card", typeof(RectTransform), typeof(Image));
            card.transform.SetParent(canvasGo.transform, false);
            var cardRt = card.GetComponent<RectTransform>();
            cardRt.anchorMin = cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.sizeDelta = new Vector2(760f, 340f);
            card.GetComponent<Image>().color = new Color(0.11f, 0.05f, 0.06f, 0.98f);
            RoyalFrame.Mount(card, RoyalFrame.Kind.Panel);

            var title = MakeText("Title", card.transform, "REWARDED AD PREVIEW", RoyalFrame.Gold, 36f, FontStyles.Bold);
            title.rectTransform.anchorMin = new Vector2(0.08f, 0.66f);
            title.rectTransform.anchorMax = new Vector2(0.92f, 0.88f);
            title.rectTransform.offsetMin = title.rectTransform.offsetMax = Vector2.zero;

            var body = MakeText("Body", card.transform,
                "Link Unity Ads or Google AdMob in RewardedAdManager.SetProvider(...)\nfor live ads on Play Store.",
                RoyalFrame.Ivory, 20f, FontStyles.Normal);
            body.rectTransform.anchorMin = new Vector2(0.08f, 0.42f);
            body.rectTransform.anchorMax = new Vector2(0.92f, 0.64f);
            body.rectTransform.offsetMin = body.rectTransform.offsetMax = Vector2.zero;

            var timerText = MakeText("Timer", card.transform, "Reviving in 3s...", RoyalFrame.Gold, 26f, FontStyles.Bold);
            timerText.rectTransform.anchorMin = new Vector2(0.1f, 0.25f);
            timerText.rectTransform.anchorMax = new Vector2(0.9f, 0.40f);
            timerText.rectTransform.offsetMin = timerText.rectTransform.offsetMax = Vector2.zero;

            var barBg = new GameObject("ProgressBg", typeof(RectTransform), typeof(Image));
            barBg.transform.SetParent(card.transform, false);
            var barBgRt = barBg.GetComponent<RectTransform>();
            barBgRt.anchorMin = new Vector2(0.14f, 0.14f);
            barBgRt.anchorMax = new Vector2(0.86f, 0.20f);
            barBgRt.offsetMin = barBgRt.offsetMax = Vector2.zero;
            barBg.GetComponent<Image>().color = new Color(0.22f, 0.12f, 0.12f, 1f);

            var barFill = new GameObject("ProgressFill", typeof(RectTransform), typeof(Image));
            barFill.transform.SetParent(barBg.transform, false);
            RoyalFrame.Fit(barFill.GetComponent<RectTransform>(), 0.01f, 0.12f, 0.99f, 0.88f);
            var fillImg = barFill.GetComponent<Image>();
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            fillImg.color = new Color(1f, 0.78f, 0.26f, 1f);
            fillImg.fillAmount = 0f;

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / duration);
                fillImg.fillAmount = u;
                int secsLeft = Mathf.Max(1, Mathf.CeilToInt(duration - elapsed));
                timerText.text = $"Reviving Lord Rama in {secsLeft}...";
                yield return null;
            }

            Destroy(canvasGo);
            Time.timeScale = savedScale > 0f ? savedScale : 1f;
            _isShowing = false;
            onRewardEarned?.Invoke();
        }

        private static TMP_Text MakeText(string name, Transform parent, string text, Color color, float maxSize, FontStyles style)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.color = color;
            tmp.fontStyle = style;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 12f;
            tmp.fontSizeMax = maxSize;
            tmp.raycastTarget = false;
            return tmp;
        }
    }
}
