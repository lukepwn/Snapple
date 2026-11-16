using UnityEngine;

namespace Snapple.Juice
{
    /// <summary>
    /// Cross-platform mobile haptic feedback bridge supporting iOS Impact Generators
    /// and Android VibrationEffect with zero GC allocation.
    /// </summary>
    public static class MobileHaptics
    {
        private static bool isInitialized;
        
#if UNITY_ANDROID && !UNITY_EDITOR
        private static AndroidJavaObject vibrator;
        private static AndroidJavaClass vibrationEffectClass;
        private static int apiLevel;
        private static readonly int EFFECT_CLICK = 0;
#endif

        public static void Initialize()
        {
            if (isInitialized) return;

#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var versionClass = new AndroidJavaClass("android.os.Build$VERSION"))
                {
                    apiLevel = versionClass.GetStatic<int>("SDK_INT");
                }

                using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var currentActivity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                {
                    vibrator = currentActivity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                }

                if (apiLevel >= 29)
                {
                    vibrationEffectClass = new AndroidJavaClass("android.os.VibrationEffect");
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[MobileHaptics] Android haptics init failed: {ex.Message}");
            }
#endif
            isInitialized = true;
        }

        /// <summary>
        /// Crisp, light tap haptic impulse for standard button down events.
        /// </summary>
        public static void TriggerLightImpact()
        {
            if (!isInitialized) Initialize();

#if UNITY_IOS && !UNITY_EDITOR
            Handheld.Vibrate();
#elif UNITY_ANDROID && !UNITY_EDITOR
            if (vibrator == null) return;
            try
            {
                if (apiLevel >= 29 && vibrationEffectClass != null)
                {
                    using (var effect = vibrationEffectClass.CallStatic<AndroidJavaObject>("createPredefined", EFFECT_CLICK))
                    {
                        vibrator.Call("vibrate", effect);
                    }
                }
                else
                {
                    vibrator.Call("vibrate", 15L);
                }
            }
            catch
            {
                // Fallback graceful silence
            }
#else
            // In Unity Editor, no-op or debug feedback
#endif
        }

        /// <summary>
        /// Punchy, medium impact for milestones or critical clicks.
        /// </summary>
        public static void TriggerMediumImpact()
        {
            if (!isInitialized) Initialize();

#if UNITY_IOS && !UNITY_EDITOR
            Handheld.Vibrate();
#elif UNITY_ANDROID && !UNITY_EDITOR
            if (vibrator == null) return;
            try
            {
                if (apiLevel >= 26 && vibrationEffectClass != null)
                {
                    using (var effect = vibrationEffectClass.CallStatic<AndroidJavaObject>("createOneShot", 35L, 200))
                    {
                        vibrator.Call("vibrate", effect);
                    }
                }
                else
                {
                    vibrator.Call("vibrate", 35L);
                }
            }
            catch
            {
                // Fallback graceful silence
            }
#endif
        }

        /// <summary>
        /// Heavy, resonant haptic impulse for target shatter explosions and major jackpots.
        /// </summary>
        public static void TriggerHeavyImpact()
        {
            if (!isInitialized) Initialize();

#if UNITY_IOS && !UNITY_EDITOR
            Handheld.Vibrate();
#elif UNITY_ANDROID && !UNITY_EDITOR
            if (vibrator == null) return;
            try
            {
                if (apiLevel >= 26 && vibrationEffectClass != null)
                {
                    using (var effect = vibrationEffectClass.CallStatic<AndroidJavaObject>("createOneShot", 65L, 255))
                    {
                        vibrator.Call("vibrate", effect);
                    }
                }
                else
                {
                    vibrator.Call("vibrate", 65L);
                }
            }
            catch
            {
                // Fallback graceful silence
            }
#endif
        }
    }
}

