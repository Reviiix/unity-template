using System;
using System.IO;
using UnityEngine;
#if FIREBASE_REMOTE_CONFIG && (UNITY_ANDROID || UNITY_IOS || UNITY_EDITOR)
using Firebase;
using Firebase.RemoteConfig;
#endif

namespace UnityTemplate.Core
{
    /// <summary>The game configuration from Firebase Remote Config: the "Configuration" parameter (the same JSON as Unity Remote Config's) is fetched in the background and cached to a file for the next launch. Needs the Firebase packages (Tools > Firebase > Install Remote Config) and the game's Firebase config files; otherwise it logs once and the built-in configuration is used.</summary>
    public static class FirebaseConfiguration
    {
        private const string ConfigurationKey = "Configuration";
        private const string CacheFileName = "firebase-configuration.json";

        public static bool IsInstalled =>
#if FIREBASE_REMOTE_CONFIG
            true;
#else
            false;
#endif

        private static string CachePath => Path.Combine(Application.persistentDataPath, CacheFileName);

        /// <summary>Returns the configuration cached from Firebase on an earlier launch, or null when there is none.</summary>
        public static string LoadCachedJson()
        {
            try
            {
                return File.Exists(CachePath) ? File.ReadAllText(CachePath) : null;
            }
            catch (Exception exception)
            {
                Debug.LogWarning("The cached Firebase configuration could not be read: " + exception.Message);
                return null;
            }
        }

        /// <summary>Fetches and activates Firebase Remote Config and caches the "Configuration" JSON for the next launch; never throws.</summary>
        public static async void FetchForNextLaunchAsync()
        {
#if FIREBASE_REMOTE_CONFIG && (UNITY_ANDROID || UNITY_IOS || UNITY_EDITOR)
            try
            {
                var dependencies = await FirebaseApp.CheckAndFixDependenciesAsync();
                if (dependencies != DependencyStatus.Available)
                {
                    Debug.LogWarning("Firebase is not available on this device: " + dependencies);
                    return;
                }
                var remoteConfig = FirebaseRemoteConfig.DefaultInstance;
                await remoteConfig.FetchAndActivateAsync();
                var json = remoteConfig.GetValue(ConfigurationKey).StringValue;
                if (string.IsNullOrWhiteSpace(json))
                {
                    GameLog.Info("Firebase Remote Config has no Configuration parameter; the built-in configuration stays.");
                    return;
                }
                File.WriteAllText(CachePath, json);
                GameLog.Info("Firebase Remote Config fetched; it applies from the next launch.");
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Firebase Remote Config fetch failed (offline, or the Firebase config files are missing): " + exception.Message);
            }
#else
            Debug.LogWarning("GameInitialiser uses Firebase Remote Config, but Firebase isn't installed on this platform; run Tools > Firebase > Install Remote Config. The built-in configuration is used.");
            await Awaitable.NextFrameAsync();
#endif
        }
    }
}
