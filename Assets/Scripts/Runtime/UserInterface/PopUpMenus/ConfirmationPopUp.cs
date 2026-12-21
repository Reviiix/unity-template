using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityTemplate.Core;
using UnityTemplate.Localisation;

namespace UnityTemplate.UserInterface.PopUpMenus
{
    /// <summary>A reusable YES/NO popup in the scene; open it with UserInterfaceManager.OpenPopUpAsync and read Confirmed afterwards. SetQuestion changes its texts (Game table keys) for one opening; by default it asks whether to RESET ALL, and the panel grows taller when the message needs more lines than the design allows.</summary>
    public class ConfirmationPopUp : PopUpWindow
    {
        [SerializeField] private Button confirm;
        [SerializeField] private Button deny;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text message;
        [SerializeField] private TMP_Text confirmLabel;
        [SerializeField] private TMP_Text denyLabel;
        private string titleKey;
        private string messageKey;
        private string confirmKey;
        private string denyKey;
        private RectTransform panel;
        private float designPanelHeight;
        private float designMessageHeight;

        public bool Confirmed { get; private set; }

        /// <summary>Wires YES and NO and selects the default question.</summary>
        protected override void Awake()
        {
            base.Awake();
            confirm.onClick.AddListener(() => Choose(true));
            deny.onClick.AddListener(() => Choose(false));
            SetDefaultQuestion();
            panel = (RectTransform)message.rectTransform.parent;
            designPanelHeight = panel.sizeDelta.y;
            designMessageHeight = message.rectTransform.sizeDelta.y;
        }

        /// <summary>Shows a different question, given as Game table keys, the next time the popup opens; the default question comes back when it closes.</summary>
        public void SetQuestion(string titleTextKey, string messageTextKey, string confirmTextKey, string denyTextKey)
        {
            titleKey = titleTextKey;
            messageKey = messageTextKey;
            confirmKey = confirmTextKey;
            denyKey = denyTextKey;
        }

        /// <summary>Resets the answer and writes the question in the selected language each time the popup opens.</summary>
        protected override void OnOpening()
        {
            Confirmed = false;
            var localisation = ServiceLocator.Get<LocalisationService>();
            title.text = localisation.Get(titleKey);
            message.text = localisation.Get(messageKey);
            confirmLabel.text = localisation.Get(confirmKey);
            denyLabel.text = localisation.Get(denyKey);
            FitPanelToMessage();
        }

        /// <summary>Selects the RESET ALL question.</summary>
        private void SetDefaultQuestion()
        {
            SetQuestion(TextKeys.ConfirmationTitle, TextKeys.ResetAllMessage, TextKeys.Yes, TextKeys.No);
        }

        /// <summary>The back button answers NO.</summary>
        protected override void OnBackPressed()
        {
            Choose(false);
        }

        /// <summary>Keeps the popup in the scene for reuse instead of releasing it, and puts the default question back.</summary>
        protected override void OnClosed()
        {
            SetDefaultQuestion();
        }

        /// <summary>Returns how much taller than its design height a text box must grow to hold text of the needed height; never negative.</summary>
        public static float ExtraHeight(float neededHeight, float designHeight)
        {
            return Mathf.Max(0f, Mathf.Ceil(neededHeight - designHeight));
        }

        /// <summary>Grows the message box (pinned to the top) and the panel by the same amount, so a long message pushes the buttons down instead of running into the title and the buttons.</summary>
        private void FitPanelToMessage()
        {
            var messageRect = message.rectTransform;
            var neededHeight = message.GetPreferredValues(message.text, messageRect.rect.width, 0f).y;
            var extraHeight = ExtraHeight(neededHeight, designMessageHeight);
            messageRect.sizeDelta = new Vector2(messageRect.sizeDelta.x, designMessageHeight + extraHeight);
            panel.sizeDelta = new Vector2(panel.sizeDelta.x, designPanelHeight + extraHeight);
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
