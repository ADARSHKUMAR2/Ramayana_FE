using System;
using System.Collections;
using System.Collections.Generic;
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
    /// Persistent rewarded ad coordinator used by defeat/revive screens to revive
    /// players right where they fell. Automatically wires Google AdMob (Revive_Rewarded)
    /// on Android builds, and keeps a 3-second preview overlay in the Unity Editor.
    /// </summary>
    public sealed class RewardedAdManager : MonoBehaviour
    {
        public static RewardedAdManager Instance { get; private set; }

        private static IRewardedAdProvider _customProvider;
        private static readonly object QueueLock = new object();
        private static readonly Queue<Action> MainThreadQueue = new Queue<Action>();
        private bool _isShowing;

        public static bool IsAdAvailable
        {
            get
            {
#if UNITY_ANDROID && !UNITY_EDITOR
                EnsureAndroidProvider();
                return _customProvider != null && _customProvider.IsAdReady;
#else
                return _customProvider == null || _customProvider.IsAdReady;
#endif
            }
        }

        public static bool IsAdLoading
        {
            get
            {
#if UNITY_ANDROID && !UNITY_EDITOR
                EnsureAndroidProvider();
                return _customProvider is AndroidAdMobRewardedProvider android && android.IsLoading;
#else
                return false;
#endif
            }
        }

        public static string LastError
        {
            get
            {
#if UNITY_ANDROID && !UNITY_EDITOR
                EnsureAndroidProvider();
                return (_customProvider as AndroidAdMobRewardedProvider)?.LastError ?? string.Empty;
#else
                return string.Empty;
#endif
            }
        }

        public void PrepareAd(bool forceRetry = false)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            EnsureAndroidProvider();
            (_customProvider as AndroidAdMobRewardedProvider)?.Prepare(forceRetry);
#endif
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            EnsureInstance();
#endif
        }

        private static void EnsureAndroidProvider()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (_customProvider == null)
            {
                _customProvider = new AndroidAdMobRewardedProvider();
            }
#endif
        }

        private static void EnqueueMainThread(Action action)
        {
            if (action == null) return;
            lock (QueueLock)
            {
                MainThreadQueue.Enqueue(action);
            }
        }

        public static void SetProvider(IRewardedAdProvider provider)
        {
            _customProvider = provider;
        }

        public static void EnsureInstance()
        {
            EnsureAndroidProvider();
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
            EnsureAndroidProvider();
#if UNITY_ANDROID && !UNITY_EDITOR
            (_customProvider as AndroidAdMobRewardedProvider)?.Prepare();
#endif
        }

        private void Update()
        {
            while (true)
            {
                Action next = null;
                lock (QueueLock)
                {
                    if (MainThreadQueue.Count > 0) next = MainThreadQueue.Dequeue();
                }
                if (next == null) break;
                next.Invoke();
            }
        }

        public void ShowRewardedReviveAd(Action onRewardEarned, Action onClosedWithoutReward = null)
        {
            if (_isShowing) return;
            EnsureAndroidProvider();

            if (_customProvider != null)
            {
                if (!_customProvider.IsAdReady)
                {
#if UNITY_ANDROID && !UNITY_EDITOR
                    (_customProvider as AndroidAdMobRewardedProvider)?.Prepare();
#endif
                    onClosedWithoutReward?.Invoke();
                    return;
                }
                _isShowing = true;
                _customProvider.ShowRewarded(
                    () => EnqueueMainThread(() => { _isShowing = false; onRewardEarned?.Invoke(); }),
                    () => EnqueueMainThread(() => { _isShowing = false; onClosedWithoutReward?.Invoke(); }));
                return;
            }

#if UNITY_ANDROID && !UNITY_EDITOR
            onClosedWithoutReward?.Invoke();
#else
            // Editor preview overlay so Watch-Ad-to-Revive can be tested in Play Mode.
            StartCoroutine(SimulatedRewardedAdRoutine(3.0f, onRewardEarned));
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private sealed class RewardedCallbackProxy : AndroidJavaProxy
        {
            private readonly Action _onEarned;
            private readonly Action _onClosed;

            public RewardedCallbackProxy(Action onEarned, Action onClosed)
                : base("com.adarsh.ayodhya.ads.RewardedAds$Callback")
            {
                _onEarned = onEarned;
                _onClosed = onClosed;
            }

            public void onResult(bool earned)
            {
                if (earned) _onEarned?.Invoke();
                else _onClosed?.Invoke();
            }
        }

        private sealed class AndroidAdMobRewardedProvider : IRewardedAdProvider
        {
            public bool IsAdReady
            {
                get
                {
                    try
                    {
                        using var ads = new AndroidJavaClass("com.adarsh.ayodhya.ads.RewardedAds");
                        return ads.CallStatic<bool>("isReady");
                    }
                    catch (AndroidJavaException error)
                    {
                        Debug.LogWarning("Rewarded ad availability check skipped: " + error.Message);
                        return false;
                    }
                }
            }

            public bool IsLoading
            {
                get
                {
                    try
                    {
                        using var ads = new AndroidJavaClass("com.adarsh.ayodhya.ads.RewardedAds");
                        return ads.CallStatic<bool>("isLoading");
                    }
                    catch (AndroidJavaException)
                    {
                        return false;
                    }
                }
            }

            public string LastError
            {
                get
                {
                    try
                    {
                        using var ads = new AndroidJavaClass("com.adarsh.ayodhya.ads.RewardedAds");
                        return ads.CallStatic<string>("getLastError") ?? string.Empty;
                    }
                    catch (AndroidJavaException)
                    {
                        return string.Empty;
                    }
                }
            }

            public void Prepare(bool forceRetry = false)
            {
                try
                {
                    using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                    using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                    using var ads = new AndroidJavaClass("com.adarsh.ayodhya.ads.RewardedAds");
                    ads.CallStatic(forceRetry ? "forceRetry" : "prepare", activity);
                }
                catch (AndroidJavaException error)
                {
                    Debug.LogWarning("Rewarded ad prepare skipped: " + error.Message);
                }
            }

            public void ShowRewarded(Action onRewardEarned, Action onClosedWithoutReward)
            {
                try
                {
                    using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                    using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                    using var ads = new AndroidJavaClass("com.adarsh.ayodhya.ads.RewardedAds");
                    ads.CallStatic("show", activity, new RewardedCallbackProxy(onRewardEarned, onClosedWithoutReward));
                }
                catch (AndroidJavaException error)
                {
                    Debug.LogWarning("Rewarded ad display skipped: " + error.Message);
                    onClosedWithoutReward?.Invoke();
                }
            }
        }
#endif

#if !UNITY_ANDROID || UNITY_EDITOR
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
#endif
    }
}
