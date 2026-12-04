using UnityEngine;

namespace UnityTemplate.Ads
{
    /// <summary>LevelPlay (Unity's ad mediation) set-up for this game. Ads stay off until Ads Enabled is ticked and this platform's app key and rewarded ad unit are filled in from the LevelPlay dashboard.</summary>
    [CreateAssetMenu(fileName = "AdsSettings", menuName = "Unity Template/Ads Settings")]
    public class AdsSettings : ScriptableObject
    {
        [Tooltip("Off by default. Tick it once the app keys and ad unit ids below are filled in.")]
        [SerializeField] private bool adsEnabled;
        [Header("LevelPlay app keys (dashboard: Apps)")]
        [SerializeField] private string androidAppKey = string.Empty;
        [SerializeField] private string iosAppKey = string.Empty;
        [Header("Rewarded ad unit ids (dashboard: Ad units)")]
        [SerializeField] private string androidRewardedAdUnitId = string.Empty;
        [SerializeField] private string iosRewardedAdUnitId = string.Empty;
        [Header("Rewards")]
        [SerializeField] private int rewardedAdCredits = 100;
        [Header("iOS")]
        [Tooltip("Shown in Apple's tracking permission prompt, which appears before the first ad when ads are enabled.")]
        [TextArea]
        [SerializeField] private string trackingUsageDescription = "Your data is used to show you more relevant ads, which keeps the game free to play.";

        public bool AreAdsEnabled => adsEnabled;
        public int RewardedAdCredits => rewardedAdCredits;
        public string TrackingUsageDescription => trackingUsageDescription;
        public string AppKey => Application.platform == RuntimePlatform.IPhonePlayer ? iosAppKey : androidAppKey;
        public string RewardedAdUnitId => Application.platform == RuntimePlatform.IPhonePlayer ? iosRewardedAdUnitId : androidRewardedAdUnitId;

        /// <summary>True when ads are on and this platform has an app key and a rewarded ad unit; LevelPlay runs on Android and iOS, and with mock ads in the Editor.</summary>
        public bool IsReadyForThisPlatform
        {
            get
            {
                var isSupportedPlatform = Application.isEditor || Application.platform is RuntimePlatform.Android or RuntimePlatform.IPhonePlayer;
                return adsEnabled && isSupportedPlatform && !string.IsNullOrWhiteSpace(AppKey) && !string.IsNullOrWhiteSpace(RewardedAdUnitId);
            }
        }
    }
}
