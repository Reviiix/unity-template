using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace UnityTemplate.EditorTools
{
    /// <summary>Android, iOS and desktop builds: warns when the platform's Firebase config file is missing, because Firebase then can't start in the build and Remote Config (and Analytics, on phones) stay off.</summary>
    public sealed class FirebaseConfigCheck : IPreprocessBuildWithReport
    {
        private const string AndroidConfigPath = "Assets/google-services.json";
        private const string IosConfigPath = "Assets/GoogleService-Info.plist";
        private const string DesktopKeyPath = "Assets/StreamingAssets/firebase-desktop-key.json";

        public int callbackOrder => 0;

        /// <summary>Logs a warning if a config file the build's platform needs isn't in Assets.</summary>
        public void OnPreprocessBuild(BuildReport report)
        {
            var paths = report.summary.platformGroup switch
            {
                BuildTargetGroup.Android => new[] { AndroidConfigPath },
                BuildTargetGroup.iOS => new[] { IosConfigPath },
                // Desktop builds use the config Firebase generates from google-services.json, with the desktop key swapped in.
                BuildTargetGroup.Standalone => new[] { AndroidConfigPath, DesktopKeyPath },
                _ => new string[0],
            };
            foreach (var path in paths)
            {
                if (!File.Exists(path))
                {
                    Debug.LogWarning($"{path} is missing, so Firebase won't start in this build. Get it from the game's Firebase project (README, Firebase).");
                }
            }
        }
    }
}
