#if UNITY_IOS
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.iOS.Xcode;

namespace UnityTemplate.EditorTools
{
    /// <summary>iOS builds: writes Firebase Analytics' and Crashlytics' start-up switches into Info.plist so nothing is collected until the player agrees to share usage data (AnalyticsService then turns collection on). Ad-related consent stays off. The Android equivalent is Plugins/Android/FirebaseAnalyticsConsent.androidlib.</summary>
    public sealed class FirebaseBuildSettings : IPostprocessBuildWithReport
    {
        private static readonly string[] _disabledKeys =
        {
            "FIREBASE_ANALYTICS_COLLECTION_ENABLED",
            "FirebaseCrashlyticsCollectionEnabled",
            "GOOGLE_ANALYTICS_DEFAULT_ALLOW_ANALYTICS_STORAGE",
            "GOOGLE_ANALYTICS_DEFAULT_ALLOW_AD_STORAGE",
            "GOOGLE_ANALYTICS_DEFAULT_ALLOW_AD_USER_DATA",
            "GOOGLE_ANALYTICS_DEFAULT_ALLOW_AD_PERSONALIZATION_SIGNALS",
        };

        public int callbackOrder => 999;

        /// <summary>Sets each start-up switch to NO in the built Xcode project's Info.plist.</summary>
        public void OnPostprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.iOS)
            {
                return;
            }
            var plistPath = Path.Combine(report.summary.outputPath, "Info.plist");
            var plist = new PlistDocument();
            plist.ReadFromFile(plistPath);
            foreach (var key in _disabledKeys)
            {
                plist.root.SetBoolean(key, false);
            }
            plist.WriteToFile(plistPath);
        }
    }
}
#endif
