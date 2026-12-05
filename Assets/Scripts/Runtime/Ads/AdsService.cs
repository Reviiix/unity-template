using System;
using Unity.Services.LevelPlay;
using UnityEngine;
using UnityTemplate.Core;
using UnityTemplate.Economy;

namespace UnityTemplate.Ads
{
    /// <summary>Rewarded ads through LevelPlay: initialises the SDK (after Apple's tracking prompt on iOS) with the player's SHARE USAGE DATA answer as its consent, keeps one rewarded ad loaded and pays credits when the player finishes one. Does nothing while AdsSettings has ads off or no keys for this platform, or once the player owns the remove-ads pass (saved).</summary>
    public sealed class AdsService : IDisposable, ISaveable
    {
        private const float RetrySeconds = 30f;
        private readonly AdsSettings settings;
        private readonly CreditsService credits;
        private readonly SaveService saveService;
        private LevelPlayRewardedAd rewardedAd;
        private bool isInitialising;
        private bool isDisposed;

        public bool IsActive => settings != null && settings.IsReadyForThisPlatform && !IsAdFree;
        public bool IsAdFree { get; private set; }
        public bool IsDataSharingAllowed { get; private set; }
        public bool IsRewardedAdReady => !IsAdFree && rewardedAd != null && rewardedAd.IsAdReady();
        public int RewardedAdCredits => settings != null ? settings.RewardedAdCredits : 0;

        /// <summary>Raised when a rewarded ad becomes ready or stops being ready, so buttons can follow.</summary>
        public event Action AvailabilityChanged;

        /// <summary>Raised with the credits paid after the player finished a rewarded ad.</summary>
        public event Action<int> RewardPaid;

        /// <summary>Creates the service; nothing starts until Initialise.</summary>
        public AdsService(AdsSettings settings, CreditsService credits, SaveService saveService)
        {
            this.settings = settings;
            this.credits = credits;
            this.saveService = saveService;
        }

        /// <summary>Asks for tracking permission on iOS, then initialises LevelPlay; called once from GameInitialiser.Start, and does nothing while ads are off.</summary>
        public async void Initialise()
        {
            if (!IsActive || isInitialising)
            {
                return;
            }
            isInitialising = true;
            await TrackingTransparency.RequestPermissionAsync();
            if (isDisposed)
            {
                return;
            }
            ApplyDataConsent();
            LevelPlay.OnInitSuccess += OnInitialised;
            LevelPlay.OnInitFailed += OnInitialiseFailed;
            LevelPlay.Init(settings.AppKey);
        }

        /// <summary>Takes the player's SHARE USAGE DATA answer as LevelPlay's consent: GDPR consent when they share, and the CCPA opt-out of data sale when they don't. Call it before Initialise and again whenever the answer changes; a change applies to later ad requests.</summary>
        public void SetDataConsent(bool isAllowed)
        {
            IsDataSharingAllowed = isAllowed;
            if (IsActive)
            {
                ApplyDataConsent();
            }
        }

        /// <summary>Turns ads off for good once the remove-ads pass is owned (or back on if a restore finds it isn't), and saves it.</summary>
        public void SetAdFree(bool isAdFree)
        {
            if (isAdFree == IsAdFree)
            {
                return;
            }
            IsAdFree = isAdFree;
            saveService?.Save();
            AvailabilityChanged?.Invoke();
        }

        /// <summary>Restores whether the remove-ads pass is owned.</summary>
        public void Load(SaveData data)
        {
            IsAdFree = data.adsRemoved;
            AvailabilityChanged?.Invoke();
        }

        /// <summary>Writes whether the remove-ads pass is owned.</summary>
        public void Save(SaveData data)
        {
            data.adsRemoved = IsAdFree;
        }

        /// <summary>Shows the loaded rewarded ad; returns false when none is ready.</summary>
        public bool ShowRewardedAd()
        {
            if (!IsRewardedAdReady)
            {
                return false;
            }
            rewardedAd.ShowAd();
            return true;
        }

        /// <summary>Hands the consent answer to LevelPlay, which must have it before it initialises.</summary>
        private void ApplyDataConsent()
        {
            LevelPlayPrivacySettings.SetGDPRConsent(IsDataSharingAllowed);
            LevelPlayPrivacySettings.SetCCPA(!IsDataSharingAllowed);
        }

        /// <summary>Stops listening to LevelPlay and releases the ad.</summary>
        public void Dispose()
        {
            isDisposed = true;
            LevelPlay.OnInitSuccess -= OnInitialised;
            LevelPlay.OnInitFailed -= OnInitialiseFailed;
            if (rewardedAd == null)
            {
                return;
            }
            rewardedAd.OnAdLoaded -= OnAdLoaded;
            rewardedAd.OnAdLoadFailed -= OnAdLoadFailed;
            rewardedAd.OnAdDisplayFailed -= OnAdDisplayFailed;
            rewardedAd.OnAdRewarded -= OnAdRewarded;
            rewardedAd.OnAdClosed -= OnAdClosed;
            rewardedAd.DestroyAd();
            rewardedAd = null;
        }

        /// <summary>Creates the rewarded ad once LevelPlay is ready and loads the first one.</summary>
        private void OnInitialised(LevelPlayConfiguration configuration)
        {
            GameLog.Info("LevelPlay SDK initialized successfully");
            rewardedAd = new LevelPlayRewardedAd(settings.RewardedAdUnitId);
            rewardedAd.OnAdLoaded += OnAdLoaded;
            rewardedAd.OnAdLoadFailed += OnAdLoadFailed;
            rewardedAd.OnAdDisplayFailed += OnAdDisplayFailed;
            rewardedAd.OnAdRewarded += OnAdRewarded;
            rewardedAd.OnAdClosed += OnAdClosed;
            rewardedAd.LoadAd();
        }

        /// <summary>Logs a failed initialisation; ads simply stay unavailable.</summary>
        private void OnInitialiseFailed(LevelPlayInitError error)
        {
            Debug.LogWarning("LevelPlay initialisation failed: " + error.ErrorMessage);
        }

        /// <summary>Tells listeners an ad can be shown.</summary>
        private void OnAdLoaded(LevelPlayAdInfo adInfo)
        {
            AvailabilityChanged?.Invoke();
        }

        /// <summary>Tries again later when no ad could be loaded (no fill, offline).</summary>
        private void OnAdLoadFailed(LevelPlayAdError error)
        {
            GameLog.Info("Rewarded ad failed to load: " + error.ErrorMessage);
            AvailabilityChanged?.Invoke();
            LoadAgainLater();
        }

        /// <summary>Loads another ad when one couldn't be shown.</summary>
        private void OnAdDisplayFailed(LevelPlayAdInfo adInfo, LevelPlayAdError error)
        {
            Debug.LogWarning("Rewarded ad failed to show: " + error.ErrorMessage);
            rewardedAd?.LoadAd();
            AvailabilityChanged?.Invoke();
        }

        /// <summary>Pays the reward credits for a finished ad.</summary>
        private void OnAdRewarded(LevelPlayAdInfo adInfo, LevelPlayReward reward)
        {
            credits.Add(Currency.Credits, settings.RewardedAdCredits);
            RewardPaid?.Invoke(settings.RewardedAdCredits);
        }

        /// <summary>Loads the next ad as soon as one closes, so the button is ready again.</summary>
        private void OnAdClosed(LevelPlayAdInfo adInfo)
        {
            rewardedAd?.LoadAd();
            AvailabilityChanged?.Invoke();
        }

        /// <summary>Waits, then loads again unless the service has been disposed.</summary>
        private async void LoadAgainLater()
        {
            await Awaitable.WaitForSecondsAsync(RetrySeconds);
            if (!isDisposed)
            {
                rewardedAd?.LoadAd();
            }
        }
    }
}
