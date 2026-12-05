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

        /// <summary>Raised with the "Configuration" JSON after each successful fetch from either source; the Editor uses it to keep the fallback configuration in step with Remote Config.</summary>
        public static event Action<string> Fetched;

        /// <summary>Returns the cached remote configuration from the chosen source laid over the fallback configuration; when nothing is cached, or it is invalid, the fallback is used as it is.</summary>
        public static GameConfiguration LoadCachedConfiguration(RemoteConfigSource source, GameConfiguration fallback)
        {
            if (source == RemoteConfigSource.Firebase)
            {
                return Parse(FirebaseConfiguration.LoadCachedJson(), fallback);
            }
            string json = null;
            try
            {
                var cachedConfig = RemoteConfigService.Instance.GetConfig(ConfigType);
                // GetJson dereferences null when the key isn't cached yet, which WebGL can't catch without full exception support.
                if (cachedConfig.HasKey(ConfigurationKey))
                {
                    json = cachedConfig.GetJson(ConfigurationKey, "{}");
                }
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Cached Remote Config could not be read; using the fallback configuration. " + exception.Message);
            }
            return Parse(json, fallback);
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

        /// <summary>Lays configuration JSON over a copy of the fallback configuration (GameConfiguration's defaults when there is none), keeping the fallback when the JSON is missing or invalid.</summary>
        public static GameConfiguration Parse(string json, GameConfiguration fallback = null)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return CopyOf(fallback);
            }
            var configuration = CopyOf(fallback);
            try
            {
                JsonUtility.FromJsonOverwrite(json, configuration);
            }
            catch (Exception exception)
            {
                Debug.LogWarning("The cached configuration is not valid JSON; using the fallback configuration. " + exception.Message);
                return CopyOf(fallback);
            }
            return configuration.IsValid ? configuration : CopyOf(fallback);
        }

        /// <summary>Reports a fetched "Configuration" JSON to listeners of Fetched.</summary>
        internal static void ReportFetched(string json)
        {
            if (!string.IsNullOrWhiteSpace(json))
            {
                Fetched?.Invoke(json);
            }
        }

        /// <summary>Returns a separate copy of the configuration, so changes never reach the fallback asset; GameConfiguration's defaults for a missing or invalid one.</summary>
        private static GameConfiguration CopyOf(GameConfiguration configuration)
        {
            if (configuration == null || !configuration.IsValid)
            {
                return new GameConfiguration();
            }
            return JsonUtility.FromJson<GameConfiguration>(JsonUtility.ToJson(configuration));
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
                var fetchedConfig = RemoteConfigService.Instance.GetConfig(ConfigType);
                if (fetchedConfig.HasKey(ConfigurationKey))
                {
                    ReportFetched(fetchedConfig.GetJson(ConfigurationKey, "{}"));
                }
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
