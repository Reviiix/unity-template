using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityTemplate.Ads;
using UnityTemplate.Core;
using UnityTemplate.Economy;

namespace UnityTemplate.UserInterface.MainMenus
{
    /// <summary>The Store's "watch an ad" row: shown only while ads are on and the remove-ads pass isn't owned, its button reads WATCH once a rewarded ad is loaded and pays credits (with flying coins) when the ad is finished.</summary>
    public class RewardedAdOffer : MonoBehaviour
    {
        private const string WatchText = "WATCH";
        private const string LoadingText = "LOADING";
        [SerializeField] private TMP_Text description;
        [SerializeField] private Button watchButton;
        [SerializeField] private TMP_Text watchLabel;
        private readonly StringBuilder textBuilder = new();
        private AdsService ads;

        /// <summary>Follows the ads service and shows or hides the row; called once by StoreMenu.</summary>
        public void Initialise()
        {
            ads = ServiceLocator.Get<AdsService>();
            watchButton.onClick.AddListener(Watch);
            ads.AvailabilityChanged += Refresh;
            ads.RewardPaid += OnRewardPaid;
            description.SetText(textBuilder.Clear().Append('+').Append(ads.RewardedAdCredits).Append(" credits for watching a short ad"));
            Refresh();
        }

        /// <summary>Stops following the ads service.</summary>
        private void OnDestroy()
        {
            if (ads == null)
            {
                return;
            }
            ads.AvailabilityChanged -= Refresh;
            ads.RewardPaid -= OnRewardPaid;
        }

        /// <summary>Shows the row only while ads are on, with the button enabled once an ad is loaded.</summary>
        private void Refresh()
        {
            gameObject.SetActive(ads.IsActive);
            var isReady = ads.IsRewardedAdReady;
            watchButton.interactable = isReady;
            watchLabel.SetText(isReady ? WatchText : LoadingText);
        }

        /// <summary>Shows the rewarded ad.</summary>
        private void Watch()
        {
            ads.ShowRewardedAd();
            Refresh();
        }

        /// <summary>Flies the reward's coins from the button to the balance.</summary>
        private void OnRewardPaid(int amount)
        {
            ServiceLocator.Get<UserInterfaceManager>().PlayRewardEffect(Currency.Credits, amount, (RectTransform)watchButton.transform);
        }
    }
}
