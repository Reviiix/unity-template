using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UnityTemplate.UserInterface.PopUpMenus
{
    /// <summary>A reusable YES/NO popup in the scene; open it with UserInterfaceManager.OpenPopUpAsync and read Confirmed afterwards. SetQuestion changes its texts for one opening.</summary>
    public class ConfirmationPopUp : PopUpWindow
    {
        [SerializeField] private Button confirm;
        [SerializeField] private Button deny;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text message;
        [SerializeField] private TMP_Text confirmLabel;
        [SerializeField] private TMP_Text denyLabel;
        private string defaultTitle;
        private string defaultMessage;
        private string defaultConfirmLabel;
        private string defaultDenyLabel;

        public bool Confirmed { get; private set; }

        /// <summary>Wires YES and NO and remembers the default texts.</summary>
        protected override void Awake()
        {
            base.Awake();
            confirm.onClick.AddListener(() => Choose(true));
            deny.onClick.AddListener(() => Choose(false));
            defaultTitle = title.text;
            defaultMessage = message.text;
            defaultConfirmLabel = confirmLabel.text;
            defaultDenyLabel = denyLabel.text;
        }

        /// <summary>Shows a different question the next time the popup opens; the default texts come back when it closes.</summary>
        public void SetQuestion(string titleText, string messageText, string confirmText, string denyText)
        {
            title.text = titleText;
            message.text = messageText;
            confirmLabel.text = confirmText;
            denyLabel.text = denyText;
        }

        /// <summary>Resets the answer each time the popup opens.</summary>
        protected override void OnOpening()
        {
            Confirmed = false;
        }

        /// <summary>The back button answers NO.</summary>
        protected override void OnBackPressed()
        {
            Choose(false);
        }

        /// <summary>Keeps the popup in the scene for reuse instead of releasing it, and puts the default texts back.</summary>
        protected override void OnClosed()
        {
            SetQuestion(defaultTitle, defaultMessage, defaultConfirmLabel, defaultDenyLabel);
        }

        /// <summary>Records the answer and slides the popup out with the whoosh.</summary>
        private void Choose(bool confirmed)
        {
            if (State is PopUpState.Hidden or PopUpState.Closing) return;

            Confirmed = confirmed;
            CloseWithSlide(playSound: true);
        }
    }
}
