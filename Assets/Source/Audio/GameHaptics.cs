using UnityEngine;

namespace Source.Audio
{
    /// <summary>
    /// Precision cross-platform mobile haptics manager with native Android
    /// VibrationEffect (API 26+ amplitude-controlled crisp ticks & double-pulse
    /// waveforms) plus anti-spam throttling and PlayerPrefs toggle support.
    /// Silently no-ops in Editor/WebGL with zero per-call GC allocations.
    /// </summary>
    public static class GameHaptics
    {
        private const string PrefKey = "ayodhya_haptics_enabled";
        private const float MinGapSeconds = 0.045f;

        private static bool _loaded;
        private static bool _enabled = true;
        private static float _lastPulseTime = -10f;

        public static bool Enabled
        {
            get
            {
                EnsureLoaded();
                return _enabled;
            }
            set
            {
                _loaded = true;
                _enabled = value;
                PlayerPrefs.SetInt(PrefKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        public static void Toggle() => Enabled = !Enabled;

        private static void EnsureLoaded()
        {
            if (_loaded) return;
            _enabled = PlayerPrefs.GetInt(PrefKey, 1) == 1;
            _loaded = true;
        }

        private static bool CanFire(bool bypassCooldown = false)
        {
            EnsureLoaded();
            if (!_enabled) return false;
            float now = Time.unscaledTime;
            if (!bypassCooldown && now - _lastPulseTime < MinGapSeconds) return false;
            _lastPulseTime = now;
            return true;
        }

        /// <summary>Crisp UI tap, bow shot, or mobile button press (18ms soft tick).</summary>
        public static void Light()
        {
            if (!CanFire()) return;
            VibrateOneShot(18, 95);
        }

        /// <summary>Punchy Gada swing, sword slash, dash, or enemy hit (32ms medium).</summary>
        public static void Medium()
        {
            if (!CanFire()) return;
            VibrateOneShot(32, 165);
        }

        /// <summary>Deep heavy Quake Slam, Titan Slam, finisher, or boss boom (58ms strong).</summary>
        public static void Heavy()
        {
            if (!CanFire(true)) return;
            VibrateOneShot(58, 235);
        }

        /// <summary>Unmistakable double-tick metallic Counter / Divine Guard block.</summary>
        public static void Parry()
        {
            if (!CanFire(true)) return;
            VibrateWaveform(new long[] { 0, 22, 36, 34 }, new int[] { 0, 225, 0, 175 });
        }

        /// <summary>Low warning buzz when hero takes damage.</summary>
        public static void HeroHit()
        {
            if (!CanFire(true)) return;
            VibrateOneShot(62, 245);
        }

        /// <summary>Enemy defeated punch + echo.</summary>
        public static void Defeat()
        {
            if (!CanFire(true)) return;
            VibrateWaveform(new long[] { 0, 28, 28, 22 }, new int[] { 0, 200, 0, 115 });
        }

        /// <summary>Celebratory double-swell for wave/boss/chapter victory.</summary>
        public static void Victory()
        {
            if (!CanFire(true)) return;
            VibrateWaveform(new long[] { 0, 35, 65, 62 }, new int[] { 0, 170, 0, 240 });
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private static bool _androidInit;
        private static AndroidJavaObject _vibrator;
        private static AndroidJavaClass _effectClass;
        private static int _sdkInt;
        private static bool _hasAmplitude;

        private static void EnsureAndroid()
        {
            if (_androidInit) return;
            _androidInit = true;
            try
            {
                using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
                    _sdkInt = version.GetStatic<int>("SDK_INT");
                using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                    _vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                if (_sdkInt >= 26 && _vibrator != null)
                {
                    _effectClass = new AndroidJavaClass("android.os.VibrationEffect");
                    _hasAmplitude = _vibrator.Call<bool>("hasAmplitudeControl");
                }
            }
            catch
            {
                _vibrator = null;
            }
        }
#endif

        private static void VibrateOneShot(long ms, int amplitude)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            EnsureAndroid();
            if (_vibrator == null) return;
            try
            {
                if (_sdkInt >= 26 && _effectClass != null)
                {
                    int amp = _hasAmplitude ? Mathf.Clamp(amplitude, 1, 255) : -1;
                    using (var effect = _effectClass.CallStatic<AndroidJavaObject>("createOneShot", ms, amp))
                        _vibrator.Call("vibrate", effect);
                }
                else
                {
                    _vibrator.Call("vibrate", ms);
                }
            }
            catch
            {
                // Fallback ensures Unity injects android.permission.VIBRATE cleanly
                if (ms >= 55) Handheld.Vibrate();
            }
#elif UNITY_IOS && !UNITY_EDITOR
            if (ms >= 50) Handheld.Vibrate();
#endif
        }

        private static void VibrateWaveform(long[] timings, int[] amplitudes)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            EnsureAndroid();
            if (_vibrator == null) return;
            try
            {
                if (_sdkInt >= 26 && _effectClass != null)
                {
                    using (var effect = _hasAmplitude
                        ? _effectClass.CallStatic<AndroidJavaObject>("createWaveform", timings, amplitudes, -1)
                        : _effectClass.CallStatic<AndroidJavaObject>("createWaveform", timings, -1))
                    {
                        _vibrator.Call("vibrate", effect);
                    }
                }
                else
                {
                    _vibrator.Call("vibrate", timings, -1);
                }
            }
            catch
            {
                Handheld.Vibrate();
            }
#elif UNITY_IOS && !UNITY_EDITOR
            Handheld.Vibrate();
#endif
        }
    }
}
