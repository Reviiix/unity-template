using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityTemplate.Ads;
using UnityTemplate.Core;

namespace UnityTemplate.UserInterface.MainMenus
{
    /// <summary>The Store's remove-ads row: shown while the pass is on sale and not owned, its button shows the store's price and opens the purchase sheet.</summary>
    public class RemoveAdsOffer : MonoBehaviour
    {
        private const string LoadingText = "LOADING";
        [SerializeField] private Button buyButton;
        [SerializeField] private TMP_Text buyLabel;
        private readonly StringBuilder textBuilder = new();
        private AdPassService adPass;
        private AdsService ads;

        /// <summary>Follows the pass and the ads and shows or hides the row; called once by StoreMenu.</summary>
        public void Initialise()
        {
            adPass = ServiceLocator.Get<AdPassService>();
            ads = ServiceLocator.Get<AdsService>();
            buyButton.onClick.AddListener(adPass.Buy);
            adPass.Changed += Refresh;
            ads.AvailabilityChanged += Refresh;
            Refresh();
        }

        /// <summary>Stops following the pass and the ads.</summary>
        private void OnDestroy()
        {
            if (adPass != null)
            {
                adPass.Changed -= Refresh;
            }
            if (ads != null)
            {
                ads.AvailabilityChanged -= Refresh;
            }
        }

        /// <summary>Shows the row while the pass is on sale and not owned; the button reads BUY with the price once the store has it.</summary>
        private void Refresh()
        {
            gameObject.SetActive(adPass.IsActive && !ads.IsAdFree);
            buyButton.interactable = adPass.CanBuy;
            if (adPass.CanBuy)
            {
                buyLabel.SetText(textBuilder.Clear().Append("BUY ").Append(adPass.Price));
            }
            else
            {
                buyLabel.SetText(LoadingText);
            }
        }
    }
}
