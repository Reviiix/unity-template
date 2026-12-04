using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityTemplate.Ads;
using UnityTemplate.Economy;

namespace UnityTemplate.Tests
{
    /// <summary>Checks the template ships with ads switched off and that the ads service then does nothing.</summary>
    public class AdsSettingsTests
    {
        [Test]
        public void TheTemplateShipsWithAdsOffAndNoKeys()
        {
            var settings = AssetDatabase.LoadAssetAtPath<AdsSettings>("Assets/Settings/AdsSettings.asset");
            Assert.IsNotNull(settings, "Assets/Settings/AdsSettings.asset is missing.");
            Assert.IsFalse(settings.AreAdsEnabled, "Ads should be off in the template; a game switches them on.");
            Assert.IsFalse(settings.IsReadyForThisPlatform);
        }

        [Test]
        public void AdsStayInactiveWhileSwitchedOff()
        {
            var settings = ScriptableObject.CreateInstance<AdsSettings>();
            var ads = new AdsService(settings, new CreditsService(null));

            ads.Initialise();

            Assert.IsFalse(ads.IsActive);
            Assert.IsFalse(ads.IsRewardedAdReady);
            Assert.IsFalse(ads.ShowRewardedAd());
            ads.Dispose();
            Object.DestroyImmediate(settings);
        }
    }
}
