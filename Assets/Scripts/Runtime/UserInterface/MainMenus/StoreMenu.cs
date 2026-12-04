using UnityEngine;

namespace UnityTemplate.UserInterface.MainMenus
{
    /// <summary>The store menu: the credit balances and a list of offer rows (free daily and hourly credits; while ads are on, a rewarded ad and the remove-ads pass with its restore button) in a scrolling list, each of which runs itself.</summary>
    public class StoreMenu : MenuBase
    {
        [SerializeField] private RewardedAdOffer rewardedAdOffer;
        [SerializeField] private RemoveAdsOffer removeAdsOffer;
        [SerializeField] private RestorePurchasesOffer restorePurchasesOffer;

        /// <summary>Sets up the rows that need services; called once by UserInterfaceManager.</summary>
        public void Initialise()
        {
            rewardedAdOffer.Initialise();
            removeAdsOffer.Initialise();
            restorePurchasesOffer.Initialise();
        }
    }
}
