package com.adarsh.ayodhya.ads;

import android.app.Activity;
import android.content.Context;
import android.os.Handler;
import android.os.Looper;
import android.os.SystemClock;
import android.util.Log;
import com.google.android.gms.ads.AdError;
import com.google.android.gms.ads.AdRequest;
import com.google.android.gms.ads.FullScreenContentCallback;
import com.google.android.gms.ads.LoadAdError;
import com.google.android.gms.ads.rewarded.RewardedAd;
import com.google.android.gms.ads.rewarded.RewardedAdLoadCallback;

// Production AdMob rewarded revive ads with automatic retry backoff and detailed logging.
public final class RewardedAds {
    private static final String REWARDED_UNIT = "ca-app-pub-6112415378868236/8264439023";
    private static final String TAG = "AyodhyaAds";
    private static final long MAX_AGE_MS = 55L * 60L * 1000L;
    private static final long[] RETRY_DELAYS_MS = { 5000L, 12000L, 25000L, 45000L };

    private static final Handler MAIN = new Handler(Looper.getMainLooper());
    private static volatile boolean isLoading;
    private static volatile boolean isShowing;
    private static volatile RewardedAd loaded;
    private static volatile long loadedAt;
    private static volatile int retryAttempt;
    private static volatile String lastError = "";
    private static volatile Context appContext;
    private static Runnable pendingRetry;

    public interface Callback {
        void onResult(boolean earned);
    }

    private RewardedAds() {}

    public static boolean isReady() {
        return loaded != null && !isShowing && (SystemClock.elapsedRealtime() - loadedAt < MAX_AGE_MS);
    }

    public static boolean isLoading() {
        return isLoading;
    }

    public static String getLastError() {
        return lastError == null ? "" : lastError;
    }

    public static void prepare(Activity activity) {
        prepareInternal(activity, false);
    }

    public static void forceRetry(Activity activity) {
        prepareInternal(activity, true);
    }

    private static void prepareInternal(Activity activity, boolean resetBackoff) {
        if (activity == null) return;
        appContext = activity.getApplicationContext();
        if (resetBackoff) {
            retryAttempt = 0;
            cancelPendingRetry();
        }
        AdMobInit.ensureInitialized(activity, () -> load(appContext));
    }

    private static void cancelPendingRetry() {
        MAIN.post(() -> {
            if (pendingRetry != null) {
                MAIN.removeCallbacks(pendingRetry);
                pendingRetry = null;
            }
        });
    }

    private static void scheduleRetry() {
        if (appContext == null || isReady() || isLoading) return;
        int idx = Math.min(retryAttempt, RETRY_DELAYS_MS.length - 1);
        long delay = RETRY_DELAYS_MS[idx];
        retryAttempt = Math.min(retryAttempt + 1, RETRY_DELAYS_MS.length);
        MAIN.post(() -> {
            if (pendingRetry != null) MAIN.removeCallbacks(pendingRetry);
            pendingRetry = () -> {
                pendingRetry = null;
                if (appContext != null && !isReady() && !isLoading) {
                    Log.i(TAG, "Retrying rewarded ad load (attempt " + retryAttempt + ")");
                    load(appContext);
                }
            };
            MAIN.postDelayed(pendingRetry, delay);
        });
    }

    private static void load(Context context) {
        if (context == null || isReady() || isLoading) return;
        loaded = null;
        isLoading = true;
        try {
            AdRequest request = new AdRequest.Builder().build();
            RewardedAd.load(context, REWARDED_UNIT, request, new RewardedAdLoadCallback() {
                @Override public void onAdLoaded(RewardedAd ad) {
                    isLoading = false;
                    retryAttempt = 0;
                    lastError = "";
                    ad.setImmersiveMode(true);
                    loadedAt = SystemClock.elapsedRealtime();
                    loaded = ad;
                    Log.i(TAG, "Rewarded ad loaded successfully.");
                }

                @Override public void onAdFailedToLoad(LoadAdError error) {
                    isLoading = false;
                    loaded = null;
                    lastError = "code=" + error.getCode() + " (" + error.getMessage() + ")";
                    Log.i(TAG, "No rewarded ad available: " + error.getCode()
                        + " domain=" + error.getDomain()
                        + " msg=" + error.getMessage()
                        + " info=" + error.getResponseInfo());
                    scheduleRetry();
                }
            });
        } catch (RuntimeException error) {
            isLoading = false;
            lastError = error.getClass().getSimpleName() + ": " + error.getMessage();
            Log.w(TAG, "Rewarded ad load skipped", error);
            scheduleRetry();
        }
    }

    public static void show(Activity activity, Callback callback) {
        if (activity == null) {
            notifyOnce(new boolean[]{ false }, callback, false);
            return;
        }
        appContext = activity.getApplicationContext();
        final boolean[] finished = { false };
        final boolean[] earned = { false };
        activity.runOnUiThread(() -> {
            RewardedAd ad = loaded;
            long now = SystemClock.elapsedRealtime();
            if (ad == null || isShowing || now - loadedAt >= MAX_AGE_MS ||
                    activity.isFinishing() || activity.isDestroyed()) {
                if (now - loadedAt >= MAX_AGE_MS) loaded = null;
                retryAttempt = 0;
                load(appContext);
                notifyOnce(finished, callback, false);
                return;
            }
            loaded = null;
            isShowing = true;
            try {
                ad.setFullScreenContentCallback(new FullScreenContentCallback() {
                    @Override public void onAdDismissedFullScreenContent() {
                        isShowing = false;
                        retryAttempt = 0;
                        load(appContext);
                        notifyOnce(finished, callback, earned[0]);
                    }

                    @Override public void onAdFailedToShowFullScreenContent(AdError error) {
                        isShowing = false;
                        lastError = "show_code=" + error.getCode() + " (" + error.getMessage() + ")";
                        Log.i(TAG, "Rewarded ad failed to show: " + error.getCode()
                            + " msg=" + error.getMessage());
                        retryAttempt = 0;
                        load(appContext);
                        notifyOnce(finished, callback, false);
                    }
                });
                ad.show(activity, rewardItem -> earned[0] = true);
            } catch (RuntimeException error) {
                isShowing = false;
                Log.w(TAG, "Rewarded ad display skipped", error);
                retryAttempt = 0;
                load(appContext);
                notifyOnce(finished, callback, false);
            }
        });
    }

    private static void notifyOnce(boolean[] finished, Callback callback, boolean earned) {
        if (finished[0]) return;
        finished[0] = true;
        if (callback != null) {
            callback.onResult(earned);
        }
    }
}
