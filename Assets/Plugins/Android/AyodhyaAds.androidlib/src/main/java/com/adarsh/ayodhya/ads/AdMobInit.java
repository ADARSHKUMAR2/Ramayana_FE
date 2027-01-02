package com.adarsh.ayodhya.ads;

import android.app.Activity;
import android.util.Log;
import com.google.android.gms.ads.MobileAds;
import com.google.android.gms.ads.RequestConfiguration;
import com.google.android.ump.ConsentInformation;
import com.google.android.ump.ConsentRequestParameters;
import com.google.android.ump.UserMessagingPlatform;
import java.util.ArrayList;
import java.util.List;

// Shared single-shot initializer for Google Mobile Ads + UMP EU/UK consent across ChapterAds and RewardedAds.
final class AdMobInit {
    private static final String TAG = "AyodhyaAds";
    private static boolean initialized;
    private static boolean initializing;
    private static boolean mobileAdsInitStarted;
    private static boolean consentRequested;
    private static final List<Runnable> waiters = new ArrayList<>();

    private AdMobInit() {}

    static synchronized boolean isInitialized() {
        return initialized;
    }

    static void ensureInitialized(Activity activity, Runnable onReady) {
        if (activity == null || activity.isFinishing() || activity.isDestroyed()) return;
        activity.runOnUiThread(() -> {
            if (activity.isFinishing() || activity.isDestroyed()) return;
            synchronized (AdMobInit.class) {
                if (initialized) {
                    if (onReady != null) onReady.run();
                    return;
                }
                if (onReady != null) waiters.add(onReady);
                if (initializing) return;
                initializing = true;
            }
            requestConsentThenInit(activity);
        });
    }

    private static void requestConsentThenInit(Activity activity) {
        try {
            ConsentInformation consentInfo = UserMessagingPlatform.getConsentInformation(activity);
            if (consentInfo.canRequestAds()) {
                initializeMobileAds(activity);
            }
            if (consentRequested) {
                if (!consentInfo.canRequestAds()) finishFailure();
                return;
            }
            consentRequested = true;
            ConsentRequestParameters params = new ConsentRequestParameters.Builder().build();
            consentInfo.requestConsentInfoUpdate(
                activity,
                params,
                () -> UserMessagingPlatform.loadAndShowConsentFormIfRequired(
                    activity,
                    formError -> {
                        if (formError != null) {
                            Log.i(TAG, "UMP consent form notice: " + formError.getErrorCode()
                                + " " + formError.getMessage());
                        }
                        if (consentInfo.canRequestAds()) {
                            initializeMobileAds(activity);
                        } else {
                            Log.i(TAG, "UMP canRequestAds=false; skipping MobileAds init for now.");
                            finishFailure();
                        }
                    }),
                requestError -> {
                    Log.i(TAG, "UMP consent update notice: " + requestError.getErrorCode()
                        + " " + requestError.getMessage());
                    if (consentInfo.canRequestAds()) {
                        initializeMobileAds(activity);
                    } else {
                        finishFailure();
                    }
                });
        } catch (RuntimeException error) {
            Log.w(TAG, "UMP consent check skipped: " + error.getMessage(), error);
            initializeMobileAds(activity);
        }
    }

    private static void initializeMobileAds(Activity activity) {
        if (activity == null || activity.isFinishing() || activity.isDestroyed()) {
            finishFailure();
            return;
        }
        synchronized (AdMobInit.class) {
            if (initialized || mobileAdsInitStarted) return;
            mobileAdsInitStarted = true;
        }
        try {
            MobileAds.setRequestConfiguration(new RequestConfiguration.Builder()
                .setMaxAdContentRating(RequestConfiguration.MAX_AD_CONTENT_RATING_PG)
                .build());
            MobileAds.initialize(activity.getApplicationContext(), status ->
                activity.runOnUiThread(() -> {
                    List<Runnable> toRun;
                    synchronized (AdMobInit.class) {
                        initialized = true;
                        initializing = false;
                        toRun = new ArrayList<>(waiters);
                        waiters.clear();
                    }
                    Log.i(TAG, "MobileAds initialized: " + status.getAdapterStatusMap().keySet());
                    for (Runnable r : toRun) {
                        try { r.run(); } catch (RuntimeException e) { Log.w(TAG, "Init callback failed", e); }
                    }
                }));
        } catch (RuntimeException error) {
            synchronized (AdMobInit.class) {
                mobileAdsInitStarted = false;
            }
            Log.w(TAG, "MobileAds.initialize failed: " + error.getMessage(), error);
            finishFailure();
        }
    }

    private static void finishFailure() {
        synchronized (AdMobInit.class) {
            if (!initialized) {
                initializing = false;
                waiters.clear();
            }
        }
    }
}
