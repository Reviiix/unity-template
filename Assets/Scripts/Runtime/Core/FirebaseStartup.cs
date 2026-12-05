using System;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
#if FIREBASE_APP && (UNITY_ANDROID || UNITY_IOS || UNITY_EDITOR)
using Firebase;
#endif

namespace UnityTemplate.Core
{
    /// <summary>Checks once per launch that Firebase can run on this device (on Android this also fixes out-of-date Google Play services); Remote Config and Analytics both wait on the same check.</summary>
    public sealed class FirebaseStartup
    {
        private const string DesktopConfigFileName = "google-services-desktop.json";
        private Task<bool> readyTask;

        /// <summary>Returns true once Firebase is ready, or false when it isn't installed, isn't supported on this platform or can't run on this device.</summary>
        public Task<bool> WaitUntilReadyAsync()
        {
            return readyTask ??= CheckDependenciesAsync();
        }

        /// <summary>Runs Firebase's dependency check; never throws.</summary>
        private static async Task<bool> CheckDependenciesAsync()
        {
#if FIREBASE_APP && (UNITY_ANDROID || UNITY_IOS || UNITY_EDITOR)
            if (!HasDesktopConfig())
            {
                GameLog.Info("Firebase is off: add google-services.json and GoogleService-Info.plist from the Firebase console to Assets.");
                return false;
            }
            try
            {
                var status = await FirebaseApp.CheckAndFixDependenciesAsync();
                if (status == DependencyStatus.Available)
                {
                    return true;
                }
                Debug.LogWarning("Firebase is not available on this device: " + status);
                return false;
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Firebase could not start (are the Firebase config files missing?): " + exception.Message);
                return false;
            }
#else
            await Task.CompletedTask;
            return false;
#endif
        }

        /// <summary>In the Editor, Firebase reads the config it generates into StreamingAssets from google-services.json; without it Firebase logs errors, so it stays off instead. Device builds are checked when they are built (FirebaseConfigCheck).</summary>
        private static bool HasDesktopConfig()
        {
#if UNITY_EDITOR
            return File.Exists(Path.Combine(Application.streamingAssetsPath, DesktopConfigFileName));
#else
            return true;
#endif
        }
    }
}
