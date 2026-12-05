using System;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.RemoteConfig;
using UnityEngine;

namespace UnityTemplate.Core
{
    /// <summary>Reads the game configuration cached on the last launch from Unity Remote Config or Firebase Remote Config, and refreshes that cache in the background for the next launch.</summary>
    public static class RemoteConfiguration
    {
        private const string ConfigType = "settings";
        private const string ConfigurationKey = "Configuration";

        /// <summary>Returns the cached remote configuration from the chosen source laid over the built-in defaults; invalid or missing values keep their defaults.</summary>
        public static GameConfiguration LoadCachedConfiguration(RemoteConfigSource source)
        {
            if (source == RemoteConfigSource.Firebase)
            {
                return Parse(FirebaseConfiguration.LoadCachedJson());
            }
            var configuration = new GameConfiguration();
            try
            {
                var cachedConfig = RemoteConfigService.Instance.GetConfig(ConfigType);
                // GetJson dereferences null when the key isn't cached yet, which WebGL can't catch without full exception support.
                if (cachedConfig.HasKey(ConfigurationKey)) JsonUtility.FromJsonOverwrite(cachedConfig.GetJson(ConfigurationKey, "{}"), configuration);
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Cached Remote Config could not be read; using the built-in configuration. " + exception.Message);
            }
            return configuration.IsValid ? configuration : new GameConfiguration();
        }

        /// <summary>Fetches the latest configuration from the chosen source for the next launch; never throws.</summary>
        public static void FetchForNextLaunch(RemoteConfigSource source, FirebaseStartup firebase)
        {
            if (source == RemoteConfigSource.Firebase)
            {
                FirebaseConfiguration.FetchForNextLaunchAsync(firebase);
                return;
            }
            FetchFromUnityRemoteConfigAsync();
        }

        /// <summary>Lays configuration JSON over the built-in configuration, keeping the defaults when it is missing or invalid.</summary>
        public static GameConfiguration Parse(string json)
        {
            var configuration = new GameConfiguration();
            if (string.IsNullOrWhiteSpace(json))
            {
                return configuration;
            }
            try
            {
                JsonUtility.FromJsonOverwrite(json, configuration);
            }
            catch (Exception exception)
            {
                Debug.LogWarning("The cached configuration is not valid JSON; using the built-in configuration. " + exception.Message);
                return new GameConfiguration();
            }
            return configuration.IsValid ? configuration : new GameConfiguration();
        }

        /// <summary>Signs in anonymously and fetches the latest configuration, which Unity Remote Config caches for the next launch; never throws.</summary>
        private static async void FetchFromUnityRemoteConfigAsync()
        {
            try
            {
                if (UnityServices.State == ServicesInitializationState.Uninitialized) await UnityServices.InitializeAsync();
                if (!AuthenticationService.Instance.IsSignedIn) await AuthenticationService.Instance.SignInAnonymouslyAsync();
                await RemoteConfigService.Instance.FetchConfigsAsync(new UserAttributes(), new AppAttributes());
                GameLog.Info("Remote Config fetched; it applies from the next launch.");
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Remote Config fetch failed (offline or project not linked to Unity Cloud): " + exception.Message);
            }
        }

        /// <summary>Empty user attributes, which Remote Config requires.</summary>
        private struct UserAttributes { }

        /// <summary>Empty app attributes, which Remote Config requires.</summary>
        private struct AppAttributes { }
    }
}
