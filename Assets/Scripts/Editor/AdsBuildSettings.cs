#if UNITY_IOS
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.iOS.Xcode;
using UnityTemplate.Ads;

namespace UnityTemplate.EditorTools
{
    /// <summary>iOS builds with ads enabled: writes the App Tracking Transparency prompt text (AdsSettings) into Info.plist, which Apple requires before the prompt can show.</summary>
    public sealed class AdsBuildSettings : IPostprocessBuildWithReport
    {
        private const string SettingsPath = "Assets/Settings/AdsSettings.asset";
        private const string TrackingUsageKey = "NSUserTrackingUsageDescription";

        public int callbackOrder => 999;

        /// <summary>Adds the tracking prompt text to the built Xcode project's Info.plist when ads are on.</summary>
        public void OnPostprocessBuild(BuildReport report)
        {
            var settings = AssetDatabase.LoadAssetAtPath<AdsSettings>(SettingsPath);
            if (report.summary.platform != BuildTarget.iOS || settings == null || !settings.AreAdsEnabled)
            {
                return;
            }
            var plistPath = Path.Combine(report.summary.outputPath, "Info.plist");
            var plist = new PlistDocument();
            plist.ReadFromFile(plistPath);
            plist.root.SetString(TrackingUsageKey, settings.TrackingUsageDescription);
            plist.WriteToFile(plistPath);
        }
    }
}
#endif
