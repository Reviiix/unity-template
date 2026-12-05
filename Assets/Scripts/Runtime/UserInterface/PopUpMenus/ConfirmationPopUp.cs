using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UnityTemplate.UserInterface.PopUpMenus
{
    /// <summary>A reusable YES/NO popup in the scene; open it with UserInterfaceManager.OpenPopUpAsync and read Confirmed afterwards. SetQuestion changes its texts for one opening, and the panel grows taller when the message needs more lines than the design allows.</summary>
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
        private RectTransform panel;
        private float designPanelHeight;
        private float designMessageHeight;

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
            panel = (RectTransform)message.rectTransform.parent;
            designPanelHeight = panel.sizeDelta.y;
            designMessageHeight = message.rectTransform.sizeDelta.y;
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
            FitPanelToMessage();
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
            FitPanelToMessage();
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
