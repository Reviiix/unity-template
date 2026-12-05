using System.IO;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEngine;
using UnityEngine.Networking;

namespace UnityTemplate.EditorTools
{
    /// <summary>Tools > Firebase > Install: downloads Google's Firebase App, Remote Config, Analytics and Crashlytics packages (about 65 MB, too big to ship in the template) into Packages/Firebase and adds them to the manifest, which switches on FirebaseConfiguration, analytics and crash reporting.</summary>
    public static class FirebaseInstaller
    {
        private const string Version = "14.2.0";
        private const string Folder = "Packages/Firebase";
        private const string ManifestPath = "Packages/manifest.json";
        private const string DownloadUrlFormat = "https://dl.google.com/games/registry/unity/{0}/{0}-{1}.tgz";
        private static readonly string[] _packageIds = { "com.google.firebase.app", "com.google.firebase.remote-config", "com.google.firebase.analytics", "com.google.firebase.crashlytics" };

        /// <summary>Asks first (outside batch mode), then downloads the packages and adds them to the manifest.</summary>
        [MenuItem("Tools/Firebase/Install")]
        public static void Install()
        {
            var isConfirmed = Application.isBatchMode || EditorUtility.DisplayDialog("Install Firebase",
                $"Download Firebase App, Remote Config, Analytics and Crashlytics {Version} (about 65 MB) from dl.google.com into {Folder} and add them to the project?\n\nCommit the downloaded files so teammates get them. Then add google-services.json and GoogleService-Info.plist from the Firebase console and set Remote Config Source to Firebase on GameInitialiser.",
                "Install", "Cancel");
            if (!isConfirmed)
            {
                return;
            }
            Directory.CreateDirectory(Folder);
            try
            {
                for (var i = 0; i < _packageIds.Length; i++)
                {
                    var fileName = $"{_packageIds[i]}-{Version}.tgz";
                    var path = Path.Combine(Folder, fileName);
                    if (!File.Exists(path) && !Download(string.Format(DownloadUrlFormat, _packageIds[i], Version), path, i))
                    {
                        return;
                    }
                    AddToManifest(_packageIds[i], "file:Firebase/" + fileName);
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
            Client.Resolve();
            Debug.Log("Firebase " + Version + " installed.");
        }

        /// <summary>Downloads one file with a progress bar; returns false (and logs why) when it fails.</summary>
        private static bool Download(string url, string path, int index)
        {
            using var request = new UnityWebRequest(url, UnityWebRequest.kHttpVerbGET, new DownloadHandlerFile(Path.GetFullPath(path)) { removeFileOnAbort = true }, null);
            var operation = request.SendWebRequest();
            while (!operation.isDone)
            {
                EditorUtility.DisplayProgressBar("Installing Firebase", $"Downloading {Path.GetFileName(path)}", (index + request.downloadProgress) / _packageIds.Length);
            }
            if (request.result == UnityWebRequest.Result.Success)
            {
                return true;
            }
            Debug.LogError($"Downloading {url} failed: {request.error}");
            return false;
        }

        /// <summary>Adds or updates a dependency in Packages/manifest.json without reordering the rest.</summary>
        private static void AddToManifest(string packageId, string version)
        {
            var manifest = File.ReadAllText(ManifestPath);
            var key = $"\"{packageId}\":";
            var start = manifest.IndexOf(key, System.StringComparison.Ordinal);
            if (start >= 0)
            {
                var lineEnd = manifest.IndexOf('\n', start);
                var hasComma = manifest.Substring(start, lineEnd - start).TrimEnd().EndsWith(",");
                manifest = manifest.Substring(0, start) + $"{key} \"{version}\"{(hasComma ? "," : string.Empty)}" + manifest.Substring(lineEnd);
            }
            else
            {
                const string dependencies = "\"dependencies\": {";
                var insertAt = manifest.IndexOf(dependencies, System.StringComparison.Ordinal) + dependencies.Length;
                manifest = manifest.Insert(insertAt, $"\n    {key} \"{version}\",");
            }
            File.WriteAllText(ManifestPath, manifest);
        }
    }
}
