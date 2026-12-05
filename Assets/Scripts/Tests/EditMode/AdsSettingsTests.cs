using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityTemplate.Ads;
using UnityTemplate.Core;
using UnityTemplate.Economy;

namespace UnityTemplate.Tests
{
    /// <summary>Checks the template ships with ads and the remove-ads pass switched off, that the ads service then does nothing, and that owning the pass turns ads off for good.</summary>
    public class AdsSettingsTests
    {
        [Test]
        public void TheTemplateShipsWithAdsOffAndNoKeys()
        {
            var settings = AssetDatabase.LoadAssetAtPath<AdsSettings>("Assets/Settings/AdsSettings.asset");
            Assert.IsNotNull(settings, "Assets/Settings/AdsSettings.asset is missing.");
            Assert.IsFalse(settings.AreAdsEnabled, "Ads should be off in the template; a game switches them on.");
            Assert.IsFalse(settings.IsReadyForThisPlatform);
            Assert.IsFalse(settings.IsRemoveAdsForSale, "The remove-ads pass should be off in the template.");
        }

        [Test]
        public void OwningThePassTurnsAdsOffAndIsSaved()
        {
            var settings = ScriptableObject.CreateInstance<AdsSettings>();
            JsonUtility.FromJsonOverwrite("{\"adsEnabled\":true,\"androidAppKey\":\"key\",\"iosAppKey\":\"key\",\"androidRewardedAdUnitId\":\"unit\",\"iosRewardedAdUnitId\":\"unit\"}", settings);
            var ads = new AdsService(settings, new CreditsService(null), null);
            Assert.IsTrue(ads.IsActive, "Ads with keys are active (the Editor counts as a supported platform).");

            ads.SetAdFree(true);
            Assert.IsFalse(ads.IsActive);
            var data = new SaveData();
            ads.Save(data);
            var reloaded = new AdsService(settings, new CreditsService(null), null);
            reloaded.Load(data);
            Assert.IsTrue(reloaded.IsAdFree);
            Assert.IsFalse(reloaded.IsActive);
            Object.DestroyImmediate(settings);
        }

        [Test]
        public void AdsStayInactiveWhileSwitchedOff()
        {
            var settings = ScriptableObject.CreateInstance<AdsSettings>();
            var ads = new AdsService(settings, new CreditsService(null), null);

            ads.Initialise();

            Assert.IsFalse(ads.IsActive);
            Assert.IsFalse(ads.IsRewardedAdReady);
            Assert.IsFalse(ads.ShowRewardedAd());
            ads.Dispose();
            Object.DestroyImmediate(settings);
        }

        [Test]
        public void AdsKeepTheUsageDataAnswerAsTheirConsent()
        {
            var settings = ScriptableObject.CreateInstance<AdsSettings>();
            var inactive = new AdsService(settings, new CreditsService(null), null);
            Assert.IsFalse(inactive.IsDataSharingAllowed, "Ads have no consent until the player answers.");

            inactive.SetDataConsent(true);
            Assert.IsTrue(inactive.IsDataSharingAllowed, "Switched-off ads still remember the answer for when they start.");

            JsonUtility.FromJsonOverwrite("{\"adsEnabled\":true,\"androidAppKey\":\"key\",\"iosAppKey\":\"key\",\"androidRewardedAdUnitId\":\"unit\",\"iosRewardedAdUnitId\":\"unit\"}", settings);
            var active = new AdsService(settings, new CreditsService(null), null);
            Assert.IsTrue(active.IsActive);
            active.SetDataConsent(true);
            active.SetDataConsent(false);
            Assert.IsFalse(active.IsDataSharingAllowed);
            Object.DestroyImmediate(settings);
        }
    }
}
