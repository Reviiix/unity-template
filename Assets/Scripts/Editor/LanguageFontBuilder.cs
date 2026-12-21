using System.Collections.Generic;
using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine;
using UnityTemplate.Localisation;

namespace UnityTemplate.EditorTools
{
    /// <summary>Refills the static atlases of the language fonts with every character their languages' Game string table texts use, so no text shows missing-glyph boxes. A language's fonts are the ones its Fonts asset table names, else the Inter fonts the user interface is designed with. Run it after adding or changing texts; LocalisationTests checks it was.</summary>
    public static class LanguageFontBuilder
    {
        /// <summary>The fonts the user interface is designed with, used by every language whose Fonts table has no entry of that style.</summary>
        public static readonly string[] DesignedFontPaths = { "Assets/Fonts/Inter/Inter-Regular SDF.asset", "Assets/Fonts/Inter/Inter-SemiBold SDF.asset" };

        /// <summary>The atlas sizes a language font may take, smallest first; it takes the first that holds all its characters.</summary>
        private static readonly Vector2Int[] AtlasSizes = { new(1024, 1024), new(1024, 2048), new(2048, 2048) };

        /// <summary>Characters every language font holds whatever its texts say: printable ASCII (numbers, prices, the product name), spaces and the symbols code writes, such as the dash, arrows and common currency signs in store prices.</summary>
        public static readonly string BaseCharacters = BuildBaseCharacters();

        [MenuItem("Tools/Localisation/Rebuild Font Atlases")]
        public static void Rebuild()
        {
            var report = new StringBuilder();
            foreach (var pair in CollectCharactersByFont())
            {
                var missing = Refill(pair.Key, pair.Value);
                report.Append(pair.Key.name).Append(": ").Append(pair.Value.Length).Append(" characters in a ").Append(pair.Key.atlasWidth).Append("x").Append(pair.Key.atlasHeight).Append(" atlas");
                if (missing.Length > 0)
                {
                    report.Append(", not in the source font: ").Append(missing);
                }
                report.AppendLine();
            }
            AssetDatabase.SaveAssets();
            Debug.Log("Language font atlases rebuilt.\n" + report);
        }

        /// <summary>Returns, for every language font, the characters it must hold: the base characters (optionally) plus every character in the Game texts and the name of each language that uses it.</summary>
        public static Dictionary<TMP_FontAsset, string> CollectCharactersByFont(bool includeBaseCharacters = true)
        {
            var strings = LocalizationEditorSettings.GetStringTableCollection(LocalisationService.StringTableName);
            var fonts = LocalizationEditorSettings.GetAssetTableCollection(LocalisationService.FontTableName);
            var designedFonts = DesignedFontPaths.Select(AssetDatabase.LoadAssetAtPath<TMP_FontAsset>).ToArray();
            var characters = new Dictionary<TMP_FontAsset, HashSet<char>>();
            foreach (var fontTable in fonts.AssetTables)
            {
                var locale = LocalizationEditorSettings.GetLocale(fontTable.LocaleIdentifier);
                var stringTable = strings.GetTable(fontTable.LocaleIdentifier) as UnityEngine.Localization.Tables.StringTable;
                var text = new StringBuilder(includeBaseCharacters ? BaseCharacters : string.Empty);
                if (locale != null)
                {
                    text.Append(locale.LocaleName);
                }
                if (stringTable != null)
                {
                    foreach (var entry in stringTable.Values)
                    {
                        text.Append(entry.Value);
                    }
                }
                foreach (var designedFont in designedFonts)
                {
                    var entry = fontTable.GetEntry(LocalisationService.GetFontKey(designedFont));
                    var font = entry == null || entry.IsEmpty ? designedFont : AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(entry.Guid));
                    if (font == null)
                    {
                        continue;
                    }
                    if (!characters.TryGetValue(font, out var set))
                    {
                        characters[font] = set = new HashSet<char>();
                    }
                    set.UnionWith(text.ToString().Where(character => !char.IsControl(character)));
                }
            }
            return characters.ToDictionary(pair => pair.Key, pair => new string(pair.Value.OrderBy(character => character).ToArray()));
        }

        /// <summary>Empties a font asset's atlas and fills it with exactly these characters from its source font, keeping it static; returns the characters the source font lacks. Everything goes in one atlas texture, the smallest of the AtlasSizes that holds it, because TMP draws the glyphs of a second atlas with the first one's texture when the text sits under a mask.</summary>
        private static string Refill(TMP_FontAsset font, string characters)
        {
            var largest = AtlasSizes[^1];
            var unsupported = Fill(font, characters, largest);
            foreach (var size in AtlasSizes)
            {
                if (size == largest || Fill(font, characters, size) == unsupported)
                {
                    break;
                }
            }
            if (unsupported == characters)
            {
                Debug.LogError(font.name + "'s source font could not be loaded, so its atlas is empty; set Source Font File in its Generation Settings.");
            }
            RemoveStrayTextures(font);
            font.atlasPopulationMode = AtlasPopulationMode.Static;
            EditorUtility.SetDirty(font);
            return unsupported;
        }

        /// <summary>Resizes a font asset's single atlas, empties it and adds the characters; returns the characters that weren't added (missing from the source font, or out of room).</summary>
        private static string Fill(TMP_FontAsset font, string characters, Vector2Int size)
        {
            var serialized = new SerializedObject(font);
            serialized.FindProperty("m_AtlasWidth").intValue = size.x;
            serialized.FindProperty("m_AtlasHeight").intValue = size.y;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            font.atlasPopulationMode = AtlasPopulationMode.Dynamic;
            font.isMultiAtlasTexturesEnabled = false;
            font.ClearFontAssetData(false);
            if (font.atlasTexture.width != size.x || font.atlasTexture.height != size.y)
            {
                font.atlasTexture.Reinitialize(size.x, size.y);
            }
            font.material.SetFloat(ShaderUtilities.ID_TextureWidth, size.x);
            font.material.SetFloat(ShaderUtilities.ID_TextureHeight, size.y);
            font.TryAddCharacters(characters, out var missing, false);
            return missing ?? string.Empty;
        }

        /// <summary>Removes atlas textures saved in the font asset that it no longer uses, such as a second atlas from an earlier build.</summary>
        private static void RemoveStrayTextures(TMP_FontAsset font)
        {
            var path = AssetDatabase.GetAssetPath(font);
            foreach (var texture in AssetDatabase.LoadAllAssetsAtPath(path).OfType<Texture2D>())
            {
                if (!font.atlasTextures.Contains(texture))
                {
                    Object.DestroyImmediate(texture, true);
                }
            }
            if (!AssetDatabase.Contains(font.atlasTexture))
            {
                AssetDatabase.AddObjectToAsset(font.atlasTexture, font);
            }
        }

        /// <summary>Builds the base character set.</summary>
        private static string BuildBaseCharacters()
        {
            var text = new StringBuilder();
            for (var character = ' '; character <= '~'; character++)
            {
                text.Append(character);
            }
            text.Append("\u00a0\u202f\u2039\u203a\u2022\u00d7\u2013\u2014\u2026\u2018\u2019\u201c\u201d\u00ab\u00bb\u00b0\u00ba\u00aa\u00bf\u00a1\u20ac\u00a3\u00a5\u20a9\u20bd\u20b9\u20ba\u20ab\u20aa");
            return text.ToString();
        }
    }
}
