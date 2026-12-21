using TMPro;
using UnityEngine;
using UnityTemplate.Core;

namespace UnityTemplate.Localisation
{
    /// <summary>Gives one text the selected language's font, such as Noto Sans JP for Japanese, in the same style (Regular or SemiBold) as the Inter font it was designed with. Every user interface text carries one, alongside AccessibleText.</summary>
    [RequireComponent(typeof(TMP_Text))]
    public class LanguageFont : MonoBehaviour
    {
        private TMP_Text text;
        private TMP_FontAsset designedFont;
        private LocalisationService localisation;

        /// <summary>Remembers the font the text was designed with.</summary>
        private void Awake()
        {
            RememberDesign();
        }

        /// <summary>Applies the language's font and follows language changes.</summary>
        private void OnEnable()
        {
            if (!ServiceLocator.TryGet(out localisation))
            {
                return;
            }
            RememberDesign();
            localisation.Changed += Apply;
            Apply();
        }

        /// <summary>Stops following language changes.</summary>
        private void OnDisable()
        {
            if (localisation != null)
            {
                localisation.Changed -= Apply;
            }
        }

        /// <summary>Caches the designed font once, before any language changes it.</summary>
        private void RememberDesign()
        {
            if (designedFont != null)
            {
                return;
            }
            text = GetComponent<TMP_Text>();
            designedFont = text.font;
        }

        /// <summary>Sets the text's font for the selected language.</summary>
        private void Apply()
        {
            var font = localisation.GetFont(designedFont);
            if (text.font != font)
            {
                text.font = font;
            }
        }
    }
}
