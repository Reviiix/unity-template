using System;
using System.Diagnostics;
using System.IO;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace UnityTemplate.EditorTools
{
    /// <summary>Fetches Rainbow Folders (the Project window's folder colours) when the project opens without it, by running scripts/fetch-rainbow-folders in the background once per Editor session; Tools > Rainbow Folders > Fetch Or Update runs it on demand. Machines without access to the private repo just get one log line and plain folders.</summary>
    [InitializeOnLoad]
    public static class RainbowFoldersFetcher
    {
        private const string ScriptPath = "scripts/fetch-rainbow-folders";
        private const string PackageFolder = "Assets/Plugins/Borodar";
        private const string TriedThisSessionKey = "UnityTemplate.RainbowFoldersFetcher.Tried";
        private const string MenuPath = "Tools/Rainbow Folders/Fetch Or Update";
        /// <summary>Gives up on an SSH connection that hangs, so a background fetch can't run forever.</summary>
        private const string NonInteractiveSsh = "ssh -o BatchMode=yes -o ConnectTimeout=15";

        private static Process _fetch;

        static RainbowFoldersFetcher()
        {
            var shouldFetch = ShouldFetchOnOpen(Application.isBatchMode, Directory.Exists(PackageFolder), SessionState.GetBool(TriedThisSessionKey, false), File.Exists(ScriptPath));
            if (shouldFetch && !EditorApplication.isPlayingOrWillChangePlaymode)
            {
                SessionState.SetBool(TriedThisSessionKey, true);
                EditorApplication.delayCall += () => Run(false);
            }
        }

        /// <summary>Fetches only in an interactive Editor (never in batch runs such as tests and builds), when the package is missing, the script exists and this session hasn't tried yet.</summary>
        public static bool ShouldFetchOnOpen(bool isBatchMode, bool isPackagePresent, bool hasTriedThisSession, bool isScriptPresent)
        {
            return !isBatchMode && !isPackagePresent && !hasTriedThisSession && isScriptPresent;
        }

        /// <summary>Clones Rainbow Folders, or pulls the latest, from the Tools menu.</summary>
        [MenuItem(MenuPath)]
        private static void FetchOrUpdate()
        {
            Run(true);
        }

        /// <summary>Greys out the menu item while a fetch is running.</summary>
        [MenuItem(MenuPath, true)]
        private static bool FetchOrUpdateValidate()
        {
            return _fetch == null;
        }

        /// <summary>Starts the script without a terminal (so git and SSH can't stop to ask anything) and watches for it to finish.</summary>
        private static void Run(bool wasAsked)
        {
            if (_fetch != null)
            {
                return;
            }
            var startInfo = new ProcessStartInfo("/bin/bash", ScriptPath)
            {
                WorkingDirectory = Path.GetDirectoryName(Application.dataPath),
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
            };
            startInfo.EnvironmentVariables["GIT_TERMINAL_PROMPT"] = "0";
            startInfo.EnvironmentVariables["GIT_SSH_COMMAND"] = NonInteractiveSsh;
            try
            {
                _fetch = Process.Start(startInfo);
            }
            catch (Exception exception)
            {
                Debug.Log($"Rainbow Folders: couldn't run {ScriptPath} ({exception.Message}). Run it from a terminal, or import Rainbow Folders from Package Manager > My Assets.");
                return;
            }
            var output = _fetch.StandardOutput.ReadToEndAsync();
            var errors = _fetch.StandardError.ReadToEndAsync();
            EditorApplication.update += WaitForExit;

            void WaitForExit()
            {
                if (!_fetch.HasExited)
                {
                    return;
                }
                EditorApplication.update -= WaitForExit;
                var isFetched = _fetch.ExitCode == 0;
                var message = (output.Result + errors.Result).Trim();
                _fetch.Dispose();
                _fetch = null;
                if (isFetched)
                {
                    Debug.Log("Rainbow Folders: " + message);
                    AssetDatabase.Refresh();
                }
                else if (wasAsked)
                {
                    Debug.LogWarning("Rainbow Folders: " + message);
                }
                else
                {
                    Debug.Log("Rainbow Folders wasn't fetched, so folders stay plain. " + message);
                }
            }
        }
    }
}
