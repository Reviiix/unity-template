using UnityEngine;

namespace UnityTemplate.UserInterface.MainMenus
{
    /// <summary>The store menu: the credit balances and a list of offer rows (free daily and hourly credits, and a rewarded ad while ads are on), each of which runs itself.</summary>
    public class StoreMenu : MenuBase
    {
        [SerializeField] private RewardedAdOffer rewardedAdOffer;

        /// <summary>Sets up the rows that need services; called once by UserInterfaceManager.</summary>
        public void Initialise()
        {
            rewardedAdOffer.Initialise();
        }
    }
}
