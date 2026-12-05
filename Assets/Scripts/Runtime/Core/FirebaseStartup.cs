using System;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
#if FIREBASE_APP && (UNITY_ANDROID || UNITY_IOS || UNITY_EDITOR || UNITY_STANDALONE)
using Firebase;
#endif

namespace UnityTemplate.Core
{
    /// <summary>Checks once per launch that Firebase can run on this device (on Android this also fixes out-of-date Google Play services); Remote Config and Analytics both wait on the same check.</summary>
    public sealed class FirebaseStartup
    {
        private const string DesktopConfigFileName = "google-services-desktop.json";
        private const string DesktopKeyFileName = "firebase-desktop-key.json";
        private Task<bool> readyTask;

        /// <summary>Returns true once Firebase is ready, or false when it isn't installed, isn't supported on this platform or can't run on this device.</summary>
        public Task<bool> WaitUntilReadyAsync()
        {
            return readyTask ??= CheckDependenciesAsync();
        }

        /// <summary>Runs Firebase's dependency check; never throws.</summary>
        private static async Task<bool> CheckDependenciesAsync()
        {
#if FIREBASE_APP && (UNITY_ANDROID || UNITY_IOS || UNITY_EDITOR || UNITY_STANDALONE)
            try
            {
                if (!TryCreateDesktopApp())
                {
                    return false;
                }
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

#if FIREBASE_APP && (UNITY_ANDROID || UNITY_IOS || UNITY_EDITOR || UNITY_STANDALONE)
        /// <summary>In the Editor and desktop builds, creates the Firebase app from the config Firebase generates into StreamingAssets, swapping in the desktop API key: the generated config carries the Android key, which only the Android app may use. Returns false, with a log line, when either file is missing. Device builds read their own config and are checked when they are built (FirebaseConfigCheck).</summary>
        private static bool TryCreateDesktopApp()
        {
#if UNITY_EDITOR || UNITY_STANDALONE
            var configPath = Path.Combine(Application.streamingAssetsPath, DesktopConfigFileName);
            var keyPath = Path.Combine(Application.streamingAssetsPath, DesktopKeyFileName);
            if (!File.Exists(configPath))
            {
                GameLog.Info("Firebase is off: add google-services.json and GoogleService-Info.plist from the Firebase console to Assets.");
                return false;
            }
            if (!File.Exists(keyPath))
            {
                GameLog.Info($"Firebase is off in the Editor and desktop builds: add the desktop API key to StreamingAssets/{DesktopKeyFileName} (README, Firebase).");
                return false;
            }
            var desktopKey = JsonUtility.FromJson<DesktopKey>(File.ReadAllText(keyPath));
            if (string.IsNullOrWhiteSpace(desktopKey?.apiKey))
            {
                Debug.LogWarning($"StreamingAssets/{DesktopKeyFileName} has no apiKey, so Firebase stays off.");
                return false;
            }
            if (desktopKey.packageName != Application.identifier)
            {
                Debug.LogWarning($"StreamingAssets/{DesktopKeyFileName} is for {desktopKey.packageName}, not this game ({Application.identifier}), so Firebase stays off. Add the desktop key from the game's own Firebase project.");
                return false;
            }
            // The native Firebase app can outlive a Play Mode session, so an app made earlier is reused.
            if (FirebaseApp.GetInstance(FirebaseApp.DefaultName) == null)
            {
                var options = AppOptions.LoadFromJsonConfig(File.ReadAllText(configPath));
                options.ApiKey = desktopKey.apiKey;
                FirebaseApp.Create(options);
            }
#endif
            return true;
        }
#endif

        /// <summary>The contents of firebase-desktop-key.json: the Firebase project's desktop API key, restricted to the Firebase APIs, and the identifier of the app it belongs to.</summary>
        [Serializable]
        private sealed class DesktopKey
        {
            public string apiKey;
            public string packageName;
        }
    }
}
