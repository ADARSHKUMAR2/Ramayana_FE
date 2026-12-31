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
import com.google.android.gms.ads.rewarded.RewardedAd;
import com.google.android.gms.ads.rewarded.RewardedAdLoadCallback;

// Production AdMob rewarded revive ads. All ad objects are accessed on the Android UI thread.
public final class RewardedAds {
    private static final String REWARDED_UNIT = "ca-app-pub-6112415378868236/8264439023";
    private static final String TAG = "AyodhyaAds";
    private static final long MAX_AGE_MS = 55L * 60L * 1000L;

    private static volatile boolean initialized;
    private static volatile boolean isLoading;
    private static volatile boolean isShowing;
    private static volatile RewardedAd loaded;
    private static volatile long loadedAt;

    public interface Callback {
        void onResult(boolean earned);
    }

    private RewardedAds() {}

    public static boolean isReady() {
        return loaded != null && !isShowing && (SystemClock.elapsedRealtime() - loadedAt < MAX_AGE_MS);
    }

    public static void prepare(Activity activity) {
        if (activity == null) return;
        activity.runOnUiThread(() -> {
            if (activity.isFinishing() || activity.isDestroyed()) return;
            try {
                if (!initialized) {
                    MobileAds.setRequestConfiguration(new RequestConfiguration.Builder()
                        .setMaxAdContentRating(RequestConfiguration.MAX_AD_CONTENT_RATING_PG).build());
                    MobileAds.initialize(activity.getApplicationContext(), status ->
                        activity.runOnUiThread(() -> {
                            initialized = true;
                            load(activity);
                        }));
                } else {
                    load(activity);
                }
            } catch (RuntimeException error) {
                Log.w(TAG, "Rewarded ad initialization skipped", error);
            }
        });
    }

    private static void load(Activity activity) {
        if (activity == null || activity.isFinishing() || activity.isDestroyed()) return;
        if (isReady() || isLoading) return;
        loaded = null;
        isLoading = true;
        Bundle extras = new Bundle();
        extras.putString("npa", "1");
        try {
            AdRequest request = new AdRequest.Builder()
                .addNetworkExtrasBundle(AdMobAdapter.class, extras).build();
            RewardedAd.load(activity.getApplicationContext(), REWARDED_UNIT, request, new RewardedAdLoadCallback() {
                @Override public void onAdLoaded(RewardedAd ad) {
                    isLoading = false;
                    if (activity.isFinishing() || activity.isDestroyed()) return;
                    ad.setImmersiveMode(true);
                    loadedAt = SystemClock.elapsedRealtime();
                    loaded = ad;
                }

                @Override public void onAdFailedToLoad(LoadAdError error) {
                    isLoading = false;
                    loaded = null;
                    Log.i(TAG, "No rewarded ad available: " + error.getCode());
                }
            });
        } catch (RuntimeException error) {
            isLoading = false;
            Log.w(TAG, "Rewarded ad load skipped", error);
        }
    }

    public static void show(Activity activity, Callback callback) {
        if (activity == null) {
            notifyOnce(new boolean[]{ false }, callback, false);
            return;
        }
        final boolean[] finished = { false };
        final boolean[] earned = { false };
        activity.runOnUiThread(() -> {
            RewardedAd ad = loaded;
            long now = SystemClock.elapsedRealtime();
            if (ad == null || isShowing || now - loadedAt >= MAX_AGE_MS ||
                    activity.isFinishing() || activity.isDestroyed()) {
                if (now - loadedAt >= MAX_AGE_MS) loaded = null;
                load(activity);
                notifyOnce(finished, callback, false);
                return;
            }
            loaded = null;
            isShowing = true;
            try {
                ad.setFullScreenContentCallback(new FullScreenContentCallback() {
                    @Override public void onAdDismissedFullScreenContent() {
                        isShowing = false;
                        load(activity);
                        notifyOnce(finished, callback, earned[0]);
                    }

                    @Override public void onAdFailedToShowFullScreenContent(AdError error) {
                        isShowing = false;
                        Log.i(TAG, "Rewarded ad skipped: " + error.getCode());
                        load(activity);
                        notifyOnce(finished, callback, false);
                    }
                });
                ad.show(activity, rewardItem -> earned[0] = true);
            } catch (RuntimeException error) {
                isShowing = false;
                Log.w(TAG, "Rewarded ad display skipped", error);
                load(activity);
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
