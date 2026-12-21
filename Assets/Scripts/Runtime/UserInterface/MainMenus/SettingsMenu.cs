using UnityEngine;
using UnityEngine.UI;
using UnityTemplate.Accessibility;
using UnityTemplate.Analytics;
using UnityTemplate.Core;
using UnityTemplate.Theming;
using UnityTemplate.UserInterface.Kit;

namespace UnityTemplate.UserInterface.MainMenus
{
    /// <summary>The settings menu: the dark mode, effects and share usage data switches (the last only when analytics is on), the ACCESSIBILITY and LANGUAGE buttons, which open the accessibility options and the language list, and the RESET ALL button, which deletes the save and restarts the game after a confirmation.</summary>
    public class SettingsMenu : MenuBase
    {
        [SerializeField] private ToggleSwitch darkModeSwitch;
        [SerializeField] private ToggleSwitch effectsSwitch;
        [SerializeField] private ToggleSwitch usageDataSwitch;
        [Tooltip("The share usage data row, hidden with its divider when analytics is off.")]
        [SerializeField] private GameObject usageDataRow;
        [SerializeField] private GameObject usageDataDivider;
        [Tooltip("The rows panel, which shrinks by a row when the share usage data row is hidden.")]
        [SerializeField] private LayoutElement preferencesLayout;
        [SerializeField] private Button accessibilityButton;
        [SerializeField] private Button languageButton;
        [SerializeField] private Button deleteAllDataButton;
        private UserInterfaceManager userInterface;
        private ThemeService theme;
        private AccessibilityService accessibility;
        private AnalyticsService analytics;

        /// <summary>Wires the dark mode switch to the theme, the effects switch to the accessibility service, the share usage data switch to analytics and the ACCESSIBILITY, LANGUAGE and RESET ALL buttons.</summary>
        public void Initialise(UserInterfaceManager userInterfaceManager)
        {
            userInterface = userInterfaceManager;
            theme = ServiceLocator.Get<ThemeService>();
            ShowThemeMode();
            theme.Changed += ShowThemeMode;
            darkModeSwitch.Toggle.onValueChanged.AddListener(isOn => theme.SetMode(isOn ? ThemeMode.Dark : ThemeMode.Light));
            accessibility = ServiceLocator.Get<AccessibilityService>();
            ShowEffects();
            accessibility.Changed += ShowEffects;
            effectsSwitch.Toggle.onValueChanged.AddListener(accessibility.SetEffectsOn);
            analytics = ServiceLocator.Get<AnalyticsService>();
            if (!analytics.IsAvailable)
            {
                HideUsageDataRow();
            }
            ShowUsageData();
            analytics.Changed += ShowUsageData;
            usageDataSwitch.Toggle.onValueChanged.AddListener(analytics.SetSharingAllowed);
            accessibilityButton.onClick.AddListener(AccessibilityPressed);
            languageButton.onClick.AddListener(LanguagePressed);
            deleteAllDataButton.onClick.AddListener(DeleteAllDataPressed);
        }

        /// <summary>Stops following theme and effects changes when the menu is destroyed.</summary>
        private void OnDestroy()
        {
            if (theme != null) theme.Changed -= ShowThemeMode;
            if (accessibility != null)
            {
                accessibility.Changed -= ShowEffects;
            }
            if (analytics != null)
            {
                analytics.Changed -= ShowUsageData;
            }
        }

        /// <summary>Hides the share usage data row and its divider and shrinks the rows panel to match.</summary>
        private void HideUsageDataRow()
        {
            var rowHeight = ((RectTransform)usageDataRow.transform).rect.height;
            usageDataRow.SetActive(false);
            usageDataDivider.SetActive(false);
            preferencesLayout.minHeight -= rowHeight;
            preferencesLayout.preferredHeight -= rowHeight;
        }

        /// <summary>Sets the share usage data switch to the player's answer.</summary>
        private void ShowUsageData()
        {
            usageDataSwitch.SetIsOnWithoutNotify(analytics.IsSharingAllowed);
        }

        /// <summary>Sets the effects switch to the current setting, e.g. after RESET ALL turns effects back on.</summary>
        private void ShowEffects()
        {
            effectsSwitch.SetIsOnWithoutNotify(accessibility.AreEffectsOn);
        }

        /// <summary>Sets the switch to the current theme, e.g. after RESET ALL returns to light.</summary>
        private void ShowThemeMode()
        {
            darkModeSwitch.SetIsOnWithoutNotify(theme.Mode == ThemeMode.Dark);
        }

        /// <summary>Opens the accessibility options.</summary>
        private async void AccessibilityPressed()
        {
            await userInterface.OpenPopUpAsync(userInterface.AccessibilityPopUp);
        }

        /// <summary>Opens the language list.</summary>
        private async void LanguagePressed()
        {
            await userInterface.OpenPopUpAsync(userInterface.LanguagePopUp);
        }

        /// <summary>Asks for confirmation and, on YES, deletes the save and restarts the game as if freshly installed.</summary>
        private async void DeleteAllDataPressed()
        {
            var confirmation = userInterface.ConfirmationScreen;
            await userInterface.OpenPopUpAsync(confirmation);
            if (!confirmation.Confirmed)
            {
                return;
            }
            ServiceLocator.Get<SaveService>().DeleteAll();
            ServiceLocator.Get<GameInitialiser>().Restart();
        }
    }
}
