using UnityEngine;
#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace UnityTemplate.Ads
{
    /// <summary>Apple's App Tracking Transparency prompt, which iOS requires before ads may use the advertising identifier; finishes at once on other platforms and when the player has already answered.</summary>
    public static class TrackingTransparency
    {
#if UNITY_IOS && !UNITY_EDITOR
        private const int NotDetermined = 0;
        private static AwaitableCompletionSource _pendingRequest;

        private delegate void PermissionCallback(int status);

        [DllImport("__Internal")] private static extern int UnityTemplateTrackingStatus();
        [DllImport("__Internal")] private static extern void UnityTemplateRequestTracking(PermissionCallback callback);

        /// <summary>Shows the prompt if the player hasn't answered it yet and waits for the answer.</summary>
        public static async Awaitable RequestPermissionAsync()
        {
            if (UnityTemplateTrackingStatus() != NotDetermined)
            {
                return;
            }
            _pendingRequest = new AwaitableCompletionSource();
            UnityTemplateRequestTracking(OnAnswered);
            await _pendingRequest.Awaitable;
            _pendingRequest = null;
        }

        /// <summary>Receives the player's answer from the native plugin on the main thread.</summary>
        [AOT.MonoPInvokeCallback(typeof(PermissionCallback))]
        private static void OnAnswered(int status)
        {
            Debug.Log("App Tracking Transparency answered with status " + status);
            _pendingRequest?.TrySetResult();
        }
#else
        /// <summary>Nothing to ask outside iOS devices.</summary>
        public static Awaitable RequestPermissionAsync()
        {
            var done = new AwaitableCompletionSource();
            done.SetResult();
            return done.Awaitable;
        }
#endif
    }
}
