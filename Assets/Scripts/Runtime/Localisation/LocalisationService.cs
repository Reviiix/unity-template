using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityTemplate.Core;
using UnityTemplate.Utilities;

namespace UnityTemplate.Localisation
{
    /// <summary>The game's language: which locale is selected (the player's choice from Settings, else the device language), the words for code-built texts from the Game string table, and the fonts for the language from the Fonts asset table. Texts that never change carry a LocalizeStringEvent instead.</summary>
    public class LocalisationService : ITextSource, ISaveable, IDisposable
    {
        public const string StringTableName = "Game";
        public const string FontTableName = "Fonts";

        /// <summary>The Fonts table's keys: the style names, without spaces, of the Inter font assets the user interface is designed with.</summary>
        private static readonly string[] FontStyles = { "Regular", "SemiBold" };

        private readonly Dictionary<string, TMP_FontAsset> fonts = new();
        private readonly SaveService saveService;
        private string savedLanguageCode = string.Empty;
        private bool isDisposed;
        private int loadNumber;

        /// <summary>Raised once the selected language's words and fonts are loaded, at start-up and after every language change; code-built texts redraw on it.</summary>
        public event Action Changed;

        /// <summary>True once the selected language's words and fonts are loaded; until then Get returns empty text.</summary>
        public bool IsReady { get; private set; }

        /// <summary>The selected language.</summary>
        public Locale Language => LocalizationSettings.SelectedLocale;

        /// <summary>Every language the game offers, in the order the Localization Settings list them.</summary>
        public IReadOnlyList<Locale> Languages => LocalizationSettings.AvailableLocales.Locales;

        /// <summary>Starts loading the language the package picked at start-up (the device language, else English).</summary>
        public LocalisationService(SaveService saveService)
        {
            this.saveService = saveService;
            LocalizationSettings.SelectedLocaleChanged += OnSelectedLocaleChanged;
            LoadLanguageAsync();
        }

        /// <summary>Returns the selected language's text for a Game table key, or empty text until the language is loaded.</summary>
        public string Get(string key)
        {
            return IsReady ? LocalizationSettings.StringDatabase.GetLocalizedString(StringTableName, key) : string.Empty;
        }

        /// <summary>Returns the selected language's text for a Game table key with its {0}, {1}... placeholders filled in, or empty text until the language is loaded.</summary>
        public string Get(string key, params object[] arguments)
        {
            return IsReady ? LocalizationSettings.StringDatabase.GetLocalizedString(StringTableName, key, arguments) : string.Empty;
        }

        /// <summary>Returns the selected language's font for a text designed with the given Inter font asset, matched by its style name; the designed font itself until the language is loaded or when the language has no font of that style.</summary>
        public TMP_FontAsset GetFont(TMP_FontAsset designedFont)
        {
            if (designedFont == null || !fonts.TryGetValue(GetFontKey(designedFont), out var font) || font == null)
            {
                return designedFont;
            }
            return font;
        }

        /// <summary>Returns the Fonts table key for a font: its style name without spaces, such as SemiBold for Inter's "Semi Bold".</summary>
        public static string GetFontKey(TMP_FontAsset font)
        {
            return font.faceInfo.styleName.Replace(" ", string.Empty);
        }

        /// <summary>Switches the game to a language and saves the choice.</summary>
        public void SetLanguage(Locale locale)
        {
            if (locale == null)
            {
                return;
            }
            savedLanguageCode = locale.Identifier.Code;
            LocalizationSettings.SelectedLocale = locale;
            saveService?.Save();
        }

        /// <summary>Waits until the selected language is loaded.</summary>
        public async Awaitable WaitUntilReadyAsync()
        {
            while (!IsReady && !isDisposed)
            {
                await Awaitable.NextFrameAsync();
            }
        }

        /// <summary>Selects the saved language, or the device language when the save has none (a new or reset game).</summary>
        public void Load(SaveData data)
        {
            savedLanguageCode = data.languageCode ?? string.Empty;
            var locale = FindLocale(savedLanguageCode) ?? GetDeviceLocale();
            if (locale != null && locale != LocalizationSettings.SelectedLocale)
            {
                LocalizationSettings.SelectedLocale = locale;
            }
        }

        /// <summary>Writes the player's language choice.</summary>
        public void Save(SaveData data)
        {
            data.languageCode = savedLanguageCode;
        }

        /// <summary>Stops following language changes.</summary>
        public void Dispose()
        {
            isDisposed = true;
            LocalizationSettings.SelectedLocaleChanged -= OnSelectedLocaleChanged;
        }

        /// <summary>Returns the offered language with this code, or null.</summary>
        private Locale FindLocale(string code)
        {
            return string.IsNullOrEmpty(code) ? null : LocalizationSettings.AvailableLocales.GetLocale(code);
        }

        /// <summary>Returns the language the package's start-up selectors pick (the device language, else English).</summary>
        private static Locale GetDeviceLocale()
        {
            foreach (var selector in LocalizationSettings.StartupLocaleSelectors)
            {
                var locale = selector.GetStartupLocale(LocalizationSettings.AvailableLocales);
                if (locale != null)
                {
                    return locale;
                }
            }
            return null;
        }

        /// <summary>Reloads the words and fonts when the language changes.</summary>
        private void OnSelectedLocaleChanged(Locale locale)
        {
            LoadLanguageAsync();
        }

        /// <summary>Waits for the package to load the selected language's preloaded tables, looks up its fonts, then raises Changed; a newer load supersedes an older one still waiting.</summary>
        private async void LoadLanguageAsync()
        {
            var number = ++loadNumber;
            IsReady = false;
            await LocalizationSettings.InitializationOperation.ToAwaitable();
            var loadedFonts = new Dictionary<string, TMP_FontAsset>();
            foreach (var style in FontStyles)
            {
                loadedFonts[style] = await LocalizationSettings.AssetDatabase.GetLocalizedAssetAsync<TMP_FontAsset>(FontTableName, style).ToAwaitable();
            }
            if (isDisposed || number != loadNumber)
            {
                return;
            }
            fonts.Clear();
            foreach (var pair in loadedFonts)
            {
                fonts[pair.Key] = pair.Value;
            }
            IsReady = true;
            Changed?.Invoke();
        }
    }
}
