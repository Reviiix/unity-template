using UnityEngine;

namespace UnityTemplate.Ads
{
    /// <summary>LevelPlay (Unity's ad mediation) and remove-ads pass set-up for this game. Ads stay off until Ads Enabled is ticked and this platform's app key and rewarded ad unit are filled in from the LevelPlay dashboard; the pass stays off until Remove Ads For Sale is ticked and the product exists in the stores.</summary>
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
        [Header("Remove ads pass (in-app purchase)")]
        [Tooltip("Off by default. Tick it once the non-consumable product below exists in App Store Connect and Google Play Console.")]
        [SerializeField] private bool removeAdsForSale;
        [SerializeField] private string removeAdsProductId = "remove_ads";
        [Header("iOS")]
        [Tooltip("Shown in Apple's tracking permission prompt, which appears before the first ad when ads are enabled.")]
        [TextArea]
        [SerializeField] private string trackingUsageDescription = "Your data is used to show you more relevant ads, which keeps the game free to play.";

        public bool AreAdsEnabled => adsEnabled;
        public int RewardedAdCredits => rewardedAdCredits;
        public string TrackingUsageDescription => trackingUsageDescription;
        public string RemoveAdsProductId => removeAdsProductId;
        public string AppKey => Application.platform == RuntimePlatform.IPhonePlayer ? iosAppKey : androidAppKey;
        public string RewardedAdUnitId => Application.platform == RuntimePlatform.IPhonePlayer ? iosRewardedAdUnitId : androidRewardedAdUnitId;

        /// <summary>True when the remove-ads pass is on sale, ads are on and this is a platform with a store (Android, iOS, or the Editor's fake store).</summary>
        public bool IsRemoveAdsForSale
        {
            get
            {
                var hasStore = Application.isEditor || Application.platform is RuntimePlatform.Android or RuntimePlatform.IPhonePlayer;
                return removeAdsForSale && adsEnabled && hasStore && !string.IsNullOrWhiteSpace(removeAdsProductId);
            }
        }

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
