using System;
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
    }
}
