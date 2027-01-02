package com.adarsh.ayodhya.ads;

import android.app.Activity;
import android.os.Handler;
import android.os.Looper;
import android.os.SystemClock;
import android.util.Log;
import com.google.android.gms.ads.AdError;
import com.google.android.gms.ads.AdRequest;
import com.google.android.gms.ads.FullScreenContentCallback;
import com.google.android.gms.ads.LoadAdError;
import com.google.android.gms.ads.interstitial.InterstitialAd;
import com.google.android.gms.ads.interstitial.InterstitialAdLoadCallback;

// Production AdMob chapter-completion interstitials with shared init, retry backoff, and full error logs.
public final class ChapterAds {
    private static final String INTERSTITIAL_UNIT = "ca-app-pub-6112415378868236/9577520699";
    private static final String TAG = "AyodhyaAds";
    private static final long[] RETRY_DELAYS_MS = { 6000L, 15000L, 30000L };

    private static final Handler MAIN = new Handler(Looper.getMainLooper());
    private static volatile int generation;
    private static volatile boolean isLoading;
    private static volatile int retryAttempt;
    private static InterstitialAd loaded;
    private static long loadedAt;
    private static Runnable pendingRetry;

    private ChapterAds() {}

    private static boolean valid(Activity activity, int ticket) {
        return generation == ticket && activity != null && !activity.isFinishing() && !activity.isDestroyed();
    }

    private static void cancelRetry() {
        MAIN.post(() -> {
            if (pendingRetry != null) {
                MAIN.removeCallbacks(pendingRetry);
                pendingRetry = null;
            }
        });
    }

    public static void prepare(Activity activity) {
        if (activity == null) return;
        final int ticket = ++generation;
        retryAttempt = 0;
        isLoading = false;
        cancelRetry();
        activity.runOnUiThread(() -> {
            if (!valid(activity, ticket)) return;
            loaded = null;
            AdMobInit.ensureInitialized(activity, () -> load(activity, ticket));
        });
    }

    private static void scheduleRetry(Activity activity, int ticket) {
        if (!valid(activity, ticket) || retryAttempt >= RETRY_DELAYS_MS.length) return;
        long delay = RETRY_DELAYS_MS[retryAttempt++];
        MAIN.post(() -> {
            if (pendingRetry != null) MAIN.removeCallbacks(pendingRetry);
            pendingRetry = () -> {
                pendingRetry = null;
                if (valid(activity, ticket) && loaded == null && !isLoading) {
                    Log.i(TAG, "Retrying chapter ad load (attempt " + retryAttempt + ")");
                    load(activity, ticket);
                }
            };
            MAIN.postDelayed(pendingRetry, delay);
        });
    }

    private static void load(Activity activity, int ticket) {
        if (!valid(activity, ticket) || isLoading) return;
        isLoading = true;
        try {
            AdRequest request = new AdRequest.Builder().build();
            InterstitialAd.load(activity.getApplicationContext(), INTERSTITIAL_UNIT, request, new InterstitialAdLoadCallback() {
                @Override public void onAdLoaded(InterstitialAd ad) {
                    isLoading = false;
                    if (!valid(activity, ticket)) return;
                    retryAttempt = 0;
                    loadedAt = SystemClock.elapsedRealtime();
                    loaded = ad;
                    Log.i(TAG, "Chapter ad loaded successfully.");
                }

                @Override public void onAdFailedToLoad(LoadAdError error) {
                    isLoading = false;
                    Log.i(TAG, "No chapter ad available: " + error.getCode()
                        + " domain=" + error.getDomain()
                        + " msg=" + error.getMessage()
                        + " info=" + error.getResponseInfo());
                    scheduleRetry(activity, ticket);
                }
            });
        } catch (RuntimeException error) {
            isLoading = false;
            Log.w(TAG, "Chapter ad load skipped", error);
        }
    }

    public static void discard(Activity activity) {
        final int ticket = ++generation;
        isLoading = false;
        cancelRetry();
        if (activity == null) return;
        activity.runOnUiThread(() -> {
            if (ticket == generation) loaded = null;
        });
    }

    // Never queue a future show from a load callback. A missed break stays missed.
    public static void show(Activity activity) {
        if (activity == null) return;
        final int ticket = ++generation;
        final long requestedAt = SystemClock.elapsedRealtime();
        cancelRetry();
        activity.runOnUiThread(() -> {
            if (!valid(activity, ticket)) return;
            InterstitialAd ad = loaded;
            loaded = null;
            long now = SystemClock.elapsedRealtime();
            if (ad == null || !activity.hasWindowFocus() || now - requestedAt > 2500 ||
                    now - loadedAt > 55 * 60 * 1000L) {
                Log.i(TAG, "Chapter ad show skipped (loaded=" + (ad != null)
                    + ", focus=" + activity.hasWindowFocus()
                    + ", delayMs=" + (now - requestedAt) + ")");
                return;
            }
            try {
                ad.setFullScreenContentCallback(new FullScreenContentCallback() {
                    @Override public void onAdFailedToShowFullScreenContent(AdError error) {
                        Log.i(TAG, "Chapter ad failed to show: " + error.getCode()
                            + " msg=" + error.getMessage());
                    }
                });
                ad.show(activity);
            } catch (RuntimeException error) {
                Log.w(TAG, "Chapter ad display skipped", error);
            }
        });
    }
}
