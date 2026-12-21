using UnityEngine;
using UnityEngine.UI;
using UnityTemplate.Ads;
using UnityTemplate.Core;
using UnityTemplate.Localisation;

namespace UnityTemplate.UserInterface.MainMenus
{
    /// <summary>The Store's restore-purchases row, which Apple requires for non-consumables: shown on iOS (and in the Editor) while the remove-ads pass is on sale, it asks the store to deliver past purchases again and says how it went.</summary>
    public class RestorePurchasesOffer : MonoBehaviour
    {
        private const float NoticeSeconds = 4f;
        [SerializeField] private Button restoreButton;
        private AdPassService adPass;

        /// <summary>Wires the button and shows or hides the row; called once by StoreMenu.</summary>
        public void Initialise()
        {
            adPass = ServiceLocator.Get<AdPassService>();
            restoreButton.onClick.AddListener(Restore);
            var isApplePlatform = Application.isEditor || Application.platform == RuntimePlatform.IPhonePlayer;
            gameObject.SetActive(adPass.IsActive && isApplePlatform);
        }

        /// <summary>Restores purchases and shows a short notice with the result.</summary>
        private void Restore()
        {
            restoreButton.interactable = false;
            adPass.Restore(isSuccess =>
            {
                restoreButton.interactable = true;
                var message = ServiceLocator.Get<LocalisationService>().Get(isSuccess ? TextKeys.RestoreSucceeded : TextKeys.RestoreFailed);
                ServiceLocator.Get<UserInterfaceManager>().ShowNotice(message, NoticeSeconds);
            });
        }
    }
}
