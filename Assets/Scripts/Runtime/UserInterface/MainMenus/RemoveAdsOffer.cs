using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityTemplate.Ads;
using UnityTemplate.Core;
using UnityTemplate.Localisation;

namespace UnityTemplate.UserInterface.MainMenus
{
    /// <summary>The Store's remove-ads row: shown while the pass is on sale and not owned, its button shows the store's price and opens the purchase sheet.</summary>
    public class RemoveAdsOffer : MonoBehaviour
    {
        [SerializeField] private Button buyButton;
        [SerializeField] private TMP_Text buyLabel;
        private AdPassService adPass;
        private AdsService ads;
        private LocalisationService localisation;

        /// <summary>Follows the pass and the ads and shows or hides the row; called once by StoreMenu.</summary>
        public void Initialise()
        {
            adPass = ServiceLocator.Get<AdPassService>();
            ads = ServiceLocator.Get<AdsService>();
            localisation = ServiceLocator.Get<LocalisationService>();
            buyButton.onClick.AddListener(adPass.Buy);
            localisation.Changed += Refresh;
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
            if (localisation != null)
            {
                localisation.Changed -= Refresh;
            }
        }

        /// <summary>Shows the row while the pass is on sale and not owned; the button reads BUY with the price once the store has it.</summary>
        private void Refresh()
        {
            gameObject.SetActive(adPass.IsActive && !ads.IsAdFree);
            buyButton.interactable = adPass.CanBuy;
            buyLabel.SetText(adPass.CanBuy ? localisation.Get(TextKeys.Buy, adPass.Price) : localisation.Get(TextKeys.Loading));
        }
    }
}
