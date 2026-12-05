#if FIREBASE_CRASHLYTICS && (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
using Firebase.Crashlytics;
#endif

namespace UnityTemplate.Analytics
{
    /// <summary>Firebase Crashlytics crash reports from Android and iOS devices. Builds start with collection off (FirebaseBuildSettings on iOS, Plugins/Android/FirebaseAnalyticsConsent.androidlib on Android); AnalyticsService turns it on only while the player shares usage data. Does nothing in the Editor, on desktop and WebGL, or when Crashlytics isn't installed.</summary>
    public static class CrashReporting
    {
        public static bool IsInstalled =>
#if FIREBASE_CRASHLYTICS
            true;
#else
            false;
#endif

        /// <summary>Starts or stops sending crash reports; the device remembers the choice between launches. Call only once Firebase is ready.</summary>
        public static void SetCollectionEnabled(bool isEnabled)
        {
#if FIREBASE_CRASHLYTICS && (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            Crashlytics.IsCrashlyticsCollectionEnabled = isEnabled;
#endif
        }

        /// <summary>Adds a line to the trail of recent events sent with the next crash report.</summary>
        public static void Log(string message)
        {
#if FIREBASE_CRASHLYTICS && (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            Crashlytics.Log(message);
#endif
        }

        /// <summary>Sets a value shown with every later crash report, such as the stage being played.</summary>
        public static void SetKey(string key, string value)
        {
#if FIREBASE_CRASHLYTICS && (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            Crashlytics.SetCustomKey(key, value);
#endif
        }
    }
}
