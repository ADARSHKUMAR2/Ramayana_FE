package com.adarsh.ayodhya.ads;

import android.app.Activity;
import android.os.Bundle;
import android.os.SystemClock;
import android.util.Log;
import com.google.ads.mediation.admob.AdMobAdapter;
import com.google.android.gms.ads.AdError;
import com.google.android.gms.ads.AdRequest;
import com.google.android.gms.ads.FullScreenContentCallback;
import com.google.android.gms.ads.LoadAdError;
import com.google.android.gms.ads.MobileAds;
import com.google.android.gms.ads.RequestConfiguration;
import com.google.android.gms.ads.interstitial.InterstitialAd;
import com.google.android.gms.ads.interstitial.InterstitialAdLoadCallback;

// Production AdMob chapter-completion interstitials. All ad objects are accessed on the Android UI thread.
public final class ChapterAds {
    private static final String INTERSTITIAL_UNIT = "ca-app-pub-6112415378868236/9577520699";
    private static final String TAG = "AyodhyaAds";
    private static boolean initialized;
    private static volatile int generation;
    private static InterstitialAd loaded;
    private static long loadedAt;

    private ChapterAds() {}

    private static boolean valid(Activity activity, int ticket) {
        return generation == ticket && !activity.isFinishing() && !activity.isDestroyed();
    }

    public static void prepare(Activity activity) {
        final int ticket = ++generation;
        activity.runOnUiThread(() -> {
            if (!valid(activity, ticket)) return;
            loaded = null;
            try {
                if (!initialized) {
                    MobileAds.setRequestConfiguration(new RequestConfiguration.Builder()
                        .setMaxAdContentRating(RequestConfiguration.MAX_AD_CONTENT_RATING_PG).build());
                    MobileAds.initialize(activity.getApplicationContext(), status ->
                        activity.runOnUiThread(() -> {
                            initialized = true;
                            load(activity, ticket);
                        }));
                } else {
                    load(activity, ticket);
                }
            } catch (RuntimeException error) {
                Log.w(TAG, "Chapter ad initialization skipped", error);
            }
        });
    }

    private static void load(Activity activity, int ticket) {
        if (!valid(activity, ticket)) return;
        Bundle extras = new Bundle();
        extras.putString("npa", "1");
        try {
            AdRequest request = new AdRequest.Builder()
                .addNetworkExtrasBundle(AdMobAdapter.class, extras).build();
            InterstitialAd.load(activity, INTERSTITIAL_UNIT, request, new InterstitialAdLoadCallback() {
                @Override public void onAdLoaded(InterstitialAd ad) {
                    if (!valid(activity, ticket)) return;
                    loadedAt = SystemClock.elapsedRealtime();
                    loaded = ad;
                }

                @Override public void onAdFailedToLoad(LoadAdError error) {
                    Log.i(TAG, "No chapter ad available: " + error.getCode());
                }
            });
        } catch (RuntimeException error) {
            Log.w(TAG, "Chapter ad load skipped", error);
        }
    }

    public static void discard(Activity activity) {
        final int ticket = ++generation;
        activity.runOnUiThread(() -> {
            if (ticket == generation) loaded = null;
        });
    }

    // Never queue a future show from a load callback. A missed break stays missed.
    public static void show(Activity activity) {
        final int ticket = ++generation;
        final long requestedAt = SystemClock.elapsedRealtime();
        activity.runOnUiThread(() -> {
            if (!valid(activity, ticket)) return;
            InterstitialAd ad = loaded;
            loaded = null;
            long now = SystemClock.elapsedRealtime();
            if (ad == null || !activity.hasWindowFocus() || now - requestedAt > 800 ||
                    now - loadedAt > 55 * 60 * 1000L) return;
            try {
                ad.setFullScreenContentCallback(new FullScreenContentCallback() {
                    @Override public void onAdFailedToShowFullScreenContent(AdError error) {
                        Log.i(TAG, "Chapter ad skipped: " + error.getCode());
                    }
                });
                ad.show(activity);
            } catch (RuntimeException error) {
                Log.w(TAG, "Chapter ad display skipped", error);
            }
        });
    }
}
