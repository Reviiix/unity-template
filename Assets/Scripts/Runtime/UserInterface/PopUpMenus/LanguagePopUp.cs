using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;
using UnityTemplate.Accessibility;
using UnityTemplate.Core;
using UnityTemplate.Localisation;
using UnityTemplate.Utilities;

namespace UnityTemplate.UserInterface.PopUpMenus
{
    /// <summary>The language list opened from Settings: one button per language the game offers, each named in its own language and font, with the selected one highlighted; a tap switches the game to it and closes the list.</summary>
    public class LanguagePopUp : PopUpWindow, IScreenReaderSelection
    {
        [Tooltip("An inactive button copied once per language that isn't selected.")]
        [SerializeField] private Button languageButtonTemplate;
        [Tooltip("An inactive button copied once per language, shown for the selected one.")]
        [SerializeField] private Button selectedLanguageButtonTemplate;
        private readonly List<LanguageButtons> languageButtons = new();
        private LocalisationService localisation;

        /// <summary>Builds a pair of buttons per language.</summary>
        protected override void Awake()
        {
            base.Awake();
            localisation = ServiceLocator.Get<LocalisationService>();
            foreach (var locale in localisation.Languages)
            {
                languageButtons.Add(new LanguageButtons(locale, CreateButton(languageButtonTemplate, locale), CreateButton(selectedLanguageButtonTemplate, locale)));
            }
        }

        /// <summary>Highlights the selected language each time the list opens.</summary>
        protected override void OnOpening()
        {
            foreach (var buttons in languageButtons)
            {
                var isSelected = buttons.Locale == localisation.Language;
                buttons.Normal.gameObject.SetActive(!isSelected);
                buttons.Selected.gameObject.SetActive(isSelected);
            }
        }

        /// <summary>Keeps the popup in the scene for reuse instead of releasing it.</summary>
        protected override void OnClosed()
        {
        }

        /// <summary>True for the selected language's button, so the screen reader says "selected".</summary>
        public bool IsSelected(Selectable control)
        {
            foreach (var buttons in languageButtons)
            {
                if (control == buttons.Selected)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>Copies a template into a button that names the language in its own words and font and selects it when tapped.</summary>
        private Button CreateButton(Button template, Locale locale)
        {
            var button = Instantiate(template, template.transform.parent);
            button.name = template.name + "_" + locale.Identifier.Code;
            var label = button.GetComponentInChildren<TMP_Text>(true);
            var languageFont = label.GetComponent<LanguageFont>();
            if (languageFont != null)
            {
                languageFont.enabled = false;
            }
            label.text = locale.LocaleName;
            ShowInLanguageFont(label, locale);
            button.onClick.AddListener(() => Choose(locale));
            return button;
        }

        /// <summary>Gives a label the font its language is shown in, so 日本語 is drawn in the Japanese font whatever the selected language.</summary>
        private async void ShowInLanguageFont(TMP_Text label, Locale locale)
        {
            var key = LocalisationService.GetFontKey(label.font);
            var font = await LocalizationSettings.AssetDatabase.GetLocalizedAssetAsync<TMP_FontAsset>(LocalisationService.FontTableName, key, locale).ToAwaitable();
            if (label != null && font != null)
            {
                label.font = font;
            }
        }

        /// <summary>Switches the game to the language and closes the list.</summary>
        private void Choose(Locale locale)
        {
            if (State != PopUpState.Open)
            {
                return;
            }
            localisation.SetLanguage(locale);
            CloseWithSlide(playSound: true);
        }

        /// <summary>A language with its normal and highlighted buttons.</summary>
        private sealed class LanguageButtons
        {
            public LanguageButtons(Locale locale, Button normal, Button selected)
            {
                Locale = locale;
                Normal = normal;
                Selected = selected;
            }

            public Locale Locale { get; }
            public Button Normal { get; }
            public Button Selected { get; }
        }
    }
}
