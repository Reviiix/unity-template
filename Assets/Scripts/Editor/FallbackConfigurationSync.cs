using System;
using UnityEditor;
using UnityEngine;
using UnityTemplate.Core;

namespace UnityTemplate.EditorTools
{
    /// <summary>Keeps Assets/Settings/FallbackConfiguration.asset in step with the live Remote Config: whenever the Editor fetches a configuration that differs (each Play Mode session, or Tools > Remote Config), the asset is updated and should be committed. Batch-mode test runs never edit it.</summary>
    [InitializeOnLoad]
    public static class FallbackConfigurationSync
    {
        public const string AssetPath = "Assets/Settings/FallbackConfiguration.asset";
        private const string SourceArgument = "-source";
        private const double CommandLineTimeoutSeconds = 60;
        private static bool isUpdateRequested;
        private static bool isCommandLine;
        private static double commandLineDeadline;

        /// <summary>Follows every Remote Config fetch.</summary>
        static FallbackConfigurationSync()
        {
            RemoteConfiguration.Fetched += OnFetched;
        }

        /// <summary>Lays the fetched JSON over the fallback and stores the result when it differs; invalid JSON leaves the fallback unchanged. Returns true when the fallback changed.</summary>
        public static bool TryUpdate(FallbackConfiguration fallback, string json)
        {
            var current = fallback.Configuration;
            var fetched = RemoteConfiguration.Parse(json, current);
            if (JsonUtility.ToJson(fetched) == JsonUtility.ToJson(current))
            {
                return false;
            }
            Undo.RecordObject(fallback, "Update Fallback Configuration");
            fallback.SetConfiguration(fetched);
            EditorUtility.SetDirty(fallback);
            return true;
        }

        /// <summary>Fetches the configuration from Firebase Remote Config and updates the fallback.</summary>
        [MenuItem("Tools/Remote Config/Update Fallback From Firebase")]
        public static void UpdateFromFirebase()
        {
            RequestUpdate(RemoteConfigSource.Firebase);
        }

        /// <summary>Fetches the configuration from Unity Remote Config and updates the fallback.</summary>
        [MenuItem("Tools/Remote Config/Update Fallback From Unity Remote Config")]
        public static void UpdateFromUnityRemoteConfig()
        {
            RequestUpdate(RemoteConfigSource.UnityRemoteConfig);
        }

        /// <summary>For -executeMethod: fetches from the source named by -source (Firebase by default, or UnityRemoteConfig), updates the fallback and quits; exits with 1 if nothing arrives within a minute.</summary>
        public static void UpdateFromCommandLine()
        {
            var source = RemoteConfigSource.Firebase;
            var arguments = Environment.GetCommandLineArgs();
            var index = Array.IndexOf(arguments, SourceArgument);
            if (index >= 0 && index + 1 < arguments.Length && !Enum.TryParse(arguments[index + 1], out source))
            {
                Debug.LogError($"Unknown {SourceArgument} '{arguments[index + 1]}'; use Firebase or UnityRemoteConfig.");
                EditorApplication.Exit(1);
                return;
            }
            isCommandLine = true;
            commandLineDeadline = EditorApplication.timeSinceStartup + CommandLineTimeoutSeconds;
            EditorApplication.update += WaitForCommandLineFetch;
            RequestUpdate(source);
        }

        /// <summary>Starts a fetch whose result updates the fallback, even in batch mode.</summary>
        private static void RequestUpdate(RemoteConfigSource source)
        {
            isUpdateRequested = true;
            Debug.Log($"Fetching the configuration from {source} to update the fallback configuration...");
            RemoteConfiguration.FetchForNextLaunch(source, new FirebaseStartup());
        }

        /// <summary>Gives up on a command-line update that got no configuration in time.</summary>
        private static void WaitForCommandLineFetch()
        {
            if (EditorApplication.timeSinceStartup < commandLineDeadline)
            {
                return;
            }
            EditorApplication.update -= WaitForCommandLineFetch;
            Debug.LogError("No configuration arrived from Remote Config within a minute (offline, not set up, or no Configuration parameter); the fallback configuration is unchanged.");
            EditorApplication.Exit(1);
        }

        /// <summary>Updates the fallback on the main thread after a fetch, unless this is a batch-mode run (tests) that didn't ask for it.</summary>
        private static void OnFetched(string json)
        {
            if (Application.isBatchMode && !isUpdateRequested)
            {
                return;
            }
            EditorApplication.delayCall += () => UpdateAsset(json);
        }

        /// <summary>Loads the fallback asset, updates and saves it if the fetched configuration differs, and quits a command-line update.</summary>
        private static void UpdateAsset(string json)
        {
            var wasRequested = isUpdateRequested;
            isUpdateRequested = false;
            var fallback = AssetDatabase.LoadAssetAtPath<FallbackConfiguration>(AssetPath);
            if (fallback == null)
            {
                Debug.LogWarning($"{AssetPath} is missing, so the fetched configuration wasn't kept as the fallback. Create it with Assets > Create > Game > Fallback Configuration and assign it to GameInitialiser.");
            }
            else if (TryUpdate(fallback, json))
            {
                AssetDatabase.SaveAssetIfDirty(fallback);
                Debug.Log($"The fallback configuration now matches Remote Config: {JsonUtility.ToJson(fallback.Configuration)}. Commit {AssetPath}.");
            }
            else if (wasRequested)
            {
                Debug.Log("The fallback configuration already matches Remote Config.");
            }
            if (isCommandLine)
            {
                isCommandLine = false;
                EditorApplication.update -= WaitForCommandLineFetch;
                EditorApplication.Exit(fallback == null ? 1 : 0);
            }
        }
    }
}
