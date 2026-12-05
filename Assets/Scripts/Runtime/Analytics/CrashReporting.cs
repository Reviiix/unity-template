#if FIREBASE_CRASHLYTICS && (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
using Firebase.Crashlytics;
#endif
#if FIREBASE_CRASHLYTICS && UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif
#if FIREBASE_CRASHLYTICS && UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine;
#endif

namespace UnityTemplate.Analytics
{
    /// <summary>Firebase Crashlytics crash reports from Android and iOS devices. Builds start with collection off (FirebaseBuildSettings on iOS, Plugins/Android/FirebaseAnalyticsConsent.androidlib on Android); AnalyticsService turns it on only while the player shares usage data. Does nothing in the Editor, on desktop and WebGL, or when Crashlytics isn't installed.</summary>
    public static class CrashReporting
    {
#if FIREBASE_CRASHLYTICS && UNITY_ANDROID && !UNITY_EDITOR
        private const string CrashlyticsClass = "com.google.firebase.crashlytics.FirebaseCrashlytics";
#endif
#if FIREBASE_CRASHLYTICS && UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern void UnityTemplateDeleteUnsentCrashReports();
#endif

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

        /// <summary>Throws away the crash reports the device is holding back because collection is off, so a crash from while the player wasn't sharing is never sent later. Firebase's Unity API has no such call, so this goes to the Android and iOS SDKs directly; it does nothing while collection is on.</summary>
        public static void DeleteUnsentReports()
        {
#if FIREBASE_CRASHLYTICS && UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using var crashlytics = new AndroidJavaClass(CrashlyticsClass);
                using var instance = crashlytics.CallStatic<AndroidJavaObject>("getInstance");
                instance.Call("deleteUnsentReports");
            }
            catch (AndroidJavaException exception)
            {
                Debug.LogWarning($"Couldn't delete unsent crash reports: {exception.Message}");
            }
#elif FIREBASE_CRASHLYTICS && UNITY_IOS && !UNITY_EDITOR
            UnityTemplateDeleteUnsentCrashReports();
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
