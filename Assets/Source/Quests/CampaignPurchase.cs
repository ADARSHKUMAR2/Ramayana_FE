using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Purchasing;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Purchasing.Security;
#endif

namespace Source.Quests
{
    // One store connection across scenes. Story progress never proves ownership.
    public sealed class CampaignPurchase : MonoBehaviour
    {
        public const string ProductId = "ayodhya_full_game";
        public const int FreeChapters = 4;
        public static CampaignPurchase Instance { get; private set; }
        public static bool RequiresPurchase(int index) =>
            index >= FreeChapters && (Application.isEditor || Application.platform == RuntimePlatform.Android)
            && (!Instance || !Instance.Owned);

        public event Action Changed;
        public bool Owned { get; private set; }
        public bool Busy { get; private set; }
        public string Message { get; private set; }
        public string Price { get; private set; }
        public bool CanBuy => !Owned && !Busy && ready && !deferred;
        // Only a successful ownership check can identify a free player.
        public bool CanShowChapterAds => ready && !Owned && !Busy && !deferred;
        StoreController store;
        bool connected, ready, deferred;
        string cachePath;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install()
        {
#if UNITY_ANDROID || UNITY_EDITOR
            if (!Instance) new GameObject("Campaign purchase").AddComponent<CampaignPurchase>();
#endif
        }

        void Awake()
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
#if UNITY_EDITOR
            ready = true;
            Price = "INR 99";
            Status("Editor simulation only. No payment.");
#elif UNITY_ANDROID
            try
            {
                using var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = unity.GetStatic<AndroidJavaObject>("currentActivity");
                using var directory = activity.Call<AndroidJavaObject>("getNoBackupFilesDir");
                cachePath = Path.Combine(directory.Call<string>("getAbsolutePath"), ProductId + ".receipt");
                Owned = File.Exists(cachePath) && Valid(File.ReadAllText(cachePath));
            }
            catch (Exception) { cachePath = null; }
#endif
        }

        void Start()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            store = UnityIAPServices.StoreController();
            store.OnStoreConnected += Connected;
            store.OnStoreDisconnected += Disconnected;
            store.OnProductsFetched += Products;
            store.OnProductsFetchFailed += CatalogFailed;
            store.OnPurchasesFetched += OrdersReceived;
            store.OnPurchasesFetchFailed += FetchFailed;
            store.OnPurchasePending += Fulfill;
            store.OnPurchaseConfirmed += Confirmed;
            store.OnPurchaseFailed += Failed;
            store.OnPurchaseDeferred += Deferred;
            store.OnAuthAccountChanged += AccountChanged;
            // Handle restored pending orders once, in OrdersReceived.
            store.ProcessPendingOrdersOnPurchasesFetched(false);
            Restore();
#endif
        }

        void Status(string message, bool busy = false)
        {
            Busy = busy;
            Message = message;
            Changed?.Invoke();
        }

        public async void Restore()
        {
            if (Busy) return;
#if UNITY_EDITOR
            if (Application.isEditor) { Status(Owned ? "Full game unlocked." : "No simulated purchase found."); return; }
#endif
            if (store == null) return;
            Status("Checking Google Play...", true);
            try
            {
                if (!connected) await store.Connect();
                else if (!ready) Connected();
                else store.FetchPurchases();
            }
            catch (Exception) { Disconnected(null); }
        }

        void Connected()
        {
            connected = true;
            ready = false;
            Status("Checking Google Play...", true);
            store.FetchProductsWithNoRetries(new List<ProductDefinition> {
                new ProductDefinition(ProductId, ProductType.NonConsumable)
            });
        }

        void AccountChanged()
        {
            Save(null);
            deferred = false;
            Connected();
        }

        void Disconnected(StoreConnectionFailureDescription reason)
        {
            connected = ready = false;
            Status("Google Play is offline. Tap Restore to retry.");
        }

        void CatalogFailed(ProductFetchFailed reason)
        {
            ready = false;
            Status("Full game unavailable. Tap Restore to retry.");
        }

        void Products(List<Product> products)
        {
            var item = products.Find(p => p.definition.id == ProductId && p.availableToPurchase);
            if (item == null || string.IsNullOrEmpty(item.metadata.localizedPriceString))
            {
                CatalogFailed(null);
                return;
            }
            Price = item.metadata.isoCurrencyCode == "INR"
                ? "INR " + item.metadata.localizedPrice.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)
                : item.metadata.localizedPriceString;
            store.FetchPurchases();
        }

        void FetchFailed(PurchasesFetchFailureDescription reason)
        {
            ready = false;
            Status("Could not check purchases. Tap Restore to retry.");
        }

        static bool Matches(Order order) =>
            order.CartOrdered.Items().Any(i => i.Product.definition.id == ProductId);

        void OrdersReceived(Orders orders)
        {
            ready = true;
            deferred = orders.DeferredOrders.Any(Matches);
            var pending = orders.PendingOrders.FirstOrDefault(Matches);
            if (pending != null) { Fulfill(pending); return; }
            var paid = orders.ConfirmedOrders.FirstOrDefault(Matches);
            if (paid != null && !Valid(paid.Info.Receipt))
            {
                ready = false;
                Status("Receipt could not be verified. Retry Restore.");
                return;
            }
            Save(paid?.Info.Receipt);
            Status(Owned ? "Full game unlocked." : deferred ? "Payment pending approval." : "One payment. No subscription.");
        }

        public void Buy()
        {
            if (!CanBuy) return;
#if UNITY_EDITOR
            if (Application.isEditor) { Owned = true; Status("Simulated purchase complete."); return; }
#endif
            Status("Complete your purchase in Google Play.", true);
            store.PurchaseProduct(ProductId);
        }

        void Deferred(DeferredOrder order)
        {
            if (!Matches(order)) return;
            deferred = true;
            Status("Payment pending approval. Tap Restore after approval.");
        }

        void Failed(FailedOrder order)
        {
            Status(order.FailureReason == PurchaseFailureReason.UserCancelled
                ? "Purchase cancelled." : "Purchase incomplete. Tap Restore to check ownership.");
        }

        void Fulfill(PendingOrder order)
        {
            if (!Matches(order)) return;
            if (!Valid(order.Info.Receipt))
            {
                ready = false;
                Status("Unable to verify payment. Tap Restore to retry.");
                return;
            }
            deferred = false;
            Save(order.Info.Receipt);
            Status("Finalizing your purchase...", true);
            store.ConfirmPurchase(order);
        }

        void Confirmed(Order order)
        {
            if (!Matches(order)) return;
            Status(order is FailedOrder ? "Confirmation incomplete. Please retry Restore." : "Full game unlocked.");
        }

        void OnApplicationPause(bool paused)
        {
            if (!paused && !Busy && store != null) Restore();
        }

        void Save(string receipt)
        {
            Owned = !string.IsNullOrEmpty(receipt);
            if (cachePath == null) return;
            try
            {
                if (Owned) File.WriteAllText(cachePath, receipt);
                else File.Delete(cachePath);
            }
            catch (IOException) { /* Re-fetch from Play next launch. */ }
            catch (UnauthorizedAccessException) { /* Private storage unavailable. */ }
        }

        static bool Valid(string receipt)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            const string publicKey = "MIIBIjANBgkqhkiG9w0BAQEFAAOCAQ8AMIIBCgKCAQEAvlhwc6ac/bfoHeBLPKIRLVIDA1VeIGl7LRmUPmMrHeOpnwmE0Z/iZCpkCfOKhf7U7kKHNnQjrqyMo2Mq9kAKU5FXuMCSCzATcCo/Z68AMrt5afelKK6277xIkOMnKIy6mKqBMi+GIjzYsbjQ1SknY4KWPSTZqTMZp2k8eoE/sIzLfV4pamyjttSNfYoKdGFijPhbZfimas7DMXCQ376VeTQfi8fkkIqfAxITPLMQUqEQJSUPhT2BLjSLefcnPnnyC6fJAJSTOoykWyEGaxbU6GmsRZoU1TGGt0XxrKXIqHNj0OOKbYgcEtNRRUVV+Oww375/oBhCs1k6mZyZxjVa5QIDAQAB";
            try
            {
                var validator = new CrossPlatformValidator(Convert.FromBase64String(publicKey), Application.identifier);
                return validator.Validate(receipt).OfType<GooglePlayReceipt>().Any(r =>
                    r.productID == ProductId && r.packageName == Application.identifier &&
                    r.purchaseState == GooglePurchaseState.Purchased && !string.IsNullOrEmpty(r.purchaseToken));
            }
            catch (Exception) { return false; }
#else
            return false;
#endif
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (store == null) return;
            store.OnStoreConnected -= Connected;
            store.OnStoreDisconnected -= Disconnected;
            store.OnProductsFetched -= Products;
            store.OnProductsFetchFailed -= CatalogFailed;
            store.OnPurchasesFetched -= OrdersReceived;
            store.OnPurchasesFetchFailed -= FetchFailed;
            store.OnPurchasePending -= Fulfill;
            store.OnPurchaseConfirmed -= Confirmed;
            store.OnPurchaseFailed -= Failed;
            store.OnPurchaseDeferred -= Deferred;
            store.OnAuthAccountChanged -= AccountChanged;
        }
    }
}
