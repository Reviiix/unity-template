using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace UnityTemplate.EditorTools
{
    /// <summary>Android and iOS builds: warns when the platform's Firebase config file is missing, because Firebase then can't start on the device and Remote Config and Analytics stay off.</summary>
    public sealed class FirebaseConfigCheck : IPreprocessBuildWithReport
    {
        private const string AndroidConfigPath = "Assets/google-services.json";
        private const string IosConfigPath = "Assets/GoogleService-Info.plist";

        public int callbackOrder => 0;

        /// <summary>Logs a warning if the config file for the build's platform isn't in Assets.</summary>
        public void OnPreprocessBuild(BuildReport report)
        {
            var path = report.summary.platform switch
            {
                BuildTarget.Android => AndroidConfigPath,
                BuildTarget.iOS => IosConfigPath,
                _ => null,
            };
            if (path != null && !File.Exists(path))
            {
                Debug.LogWarning($"{path} is missing, so Firebase (Remote Config and Analytics) won't start in this build. Download it from the game's Firebase project.");
            }
        }
    }
}
