using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Localization;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityTemplate.Achievements;
using UnityTemplate.EditorTools;
using UnityTemplate.Localisation;
using UnityTemplate.Progression;

namespace UnityTemplate.Tests
{
    /// <summary>Checks the game's languages: every Game table key has a text in every language, every key the code, data and prefabs use exists, the language fonts hold every character, and no runtime code writes English straight into a text.</summary>
    public class LocalisationTests
    {
        private const string ScenePath = "Assets/Scenes/Initialisation.unity";
        private static readonly object[] SampleArguments = { 2, 3, 250, 50 };

        private StringTableCollection strings;

        [SetUp]
        public void LoadTables()
        {
            strings = LocalizationEditorSettings.GetStringTableCollection(LocalisationService.StringTableName);
            Assert.IsNotNull(strings, "The Game string table collection is missing.");
        }

        /// <summary>Every language needs its own Game table, and English is the project's language (the one the texts are written in first).</summary>
        [Test]
        public void EveryLanguageHasAGameTable()
        {
            var codes = LocalizationEditorSettings.GetLocales().Select(locale => locale.Identifier.Code).ToList();
            var tables = strings.StringTables.Select(table => table.LocaleIdentifier.Code).ToList();
            CollectionAssert.AreEquivalent(codes, tables, "Each language needs exactly one Game table.");
            Assert.AreEqual("en", UnityEngine.Localization.Settings.LocalizationSettings.ProjectLocale?.Identifier.Code, "English should be the project's language.");
        }

        /// <summary>A key without a text in some language would show the package's "No translation found" message in the game.</summary>
        [Test]
        public void EveryKeyHasATextInEveryLanguage()
        {
            var gaps = new List<string>();
            foreach (var key in strings.SharedData.Entries)
            {
                foreach (var table in strings.StringTables)
                {
                    var entry = table.GetEntry(key.Id);
                    if (entry == null || string.IsNullOrWhiteSpace(entry.Value))
                    {
                        gaps.Add(table.LocaleIdentifier.Code + "/" + key.Key);
                    }
                }
            }
            Assert.IsEmpty(gaps, "These texts are missing: " + string.Join(", ", gaps));
        }

        /// <summary>Every text with a {placeholder} must be a smart string that formats, so plurals and conditions written by translators work.</summary>
        [Test]
        public void EveryTextWithPlaceholdersFormats()
        {
            var failures = new List<string>();
            foreach (var table in strings.StringTables)
            {
                foreach (var entry in table.Values)
                {
                    var hasPlaceholder = entry.Value.Contains("{");
                    if (hasPlaceholder != entry.IsSmart)
                    {
                        failures.Add(table.LocaleIdentifier.Code + "/" + entry.Key + " (Smart should be " + hasPlaceholder + ")");
                        continue;
                    }
                    if (!hasPlaceholder)
                    {
                        continue;
                    }
                    try
                    {
                        entry.GetLocalizedString(SampleArguments);
                    }
                    catch (Exception exception)
                    {
                        failures.Add(table.LocaleIdentifier.Code + "/" + entry.Key + " (" + exception.Message + ")");
                    }
                }
            }
            Assert.IsEmpty(failures, "These texts don't format: " + string.Join(", ", failures));
        }

        [Test]
        public void EveryKeyTheGameUsesIsInTheTable()
        {
            var used = new List<string>();
            used.AddRange(typeof(TextKeys).GetFields(BindingFlags.Public | BindingFlags.Static).Where(field => field.IsLiteral).Select(field => (string)field.GetRawConstantValue()));
            foreach (Achievement achievement in Enum.GetValues(typeof(Achievement)))
            {
                used.Add(TextKeys.AchievementTitle(achievement.ToString()));
                used.Add(TextKeys.AchievementDescription(achievement.ToString()));
            }
            foreach (WeeklyGoal goal in Enum.GetValues(typeof(WeeklyGoal)))
            {
                used.Add(TextKeys.WeeklyGoal(goal.ToString()));
            }
            var catalogue = AssetDatabase.LoadAssetAtPath<AchievementCatalogue>("Assets/Settings/AchievementCatalogue.asset");
            used.AddRange(catalogue.WeeklyPool.Select(definition => definition.titleKey));
            foreach (var guid in AssetDatabase.FindAssets("t:StageMap", new[] { "Assets/Settings" }))
            {
                var map = AssetDatabase.LoadAssetAtPath<StageMap>(AssetDatabase.GUIDToAssetPath(guid));
                if (!string.IsNullOrEmpty(map.AreaNameKey))
                {
                    used.Add(map.AreaNameKey);
                }
            }
            var missing = used.Where(key => strings.SharedData.GetEntry(key) == null).Distinct().ToList();
            Assert.IsEmpty(missing, "These keys are used but not in the Game table: " + string.Join(", ", missing));
        }

        [Test]
        public void EveryKeyThePrefabsAndBootSceneUseIsInTheTable()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            try
            {
                var roots = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs" }).Select(guid => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid))).Concat(scene.GetRootGameObjects());
                var missing = new List<string>();
                foreach (var root in roots)
                {
                    foreach (var localized in root.GetComponentsInChildren<LocalizeStringEvent>(true))
                    {
                        var key = localized.StringReference.TableEntryReference;
                        if (strings.SharedData.GetEntryFromReference(key) == null)
                        {
                            missing.Add(root.name + "/" + localized.name);
                        }
                    }
                    foreach (var label in root.GetComponentsInChildren<Accessibility.ScreenReaderLabel>(true))
                    {
                        var key = new SerializedObject(label).FindProperty("labelKey").stringValue;
                        if (!string.IsNullOrEmpty(key) && strings.SharedData.GetEntry(key) == null)
                        {
                            missing.Add(root.name + "/" + label.name + " (" + key + ")");
                        }
                    }
                }
                Assert.IsEmpty(missing, "These point at keys that aren't in the Game table: " + string.Join(", ", missing));
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        /// <summary>A character missing from a language font's static atlas shows as a box; Tools > Localisation > Rebuild Font Atlases fixes it.</summary>
        [Test]
        public void TheLanguageFontsHoldEveryCharacterTheirTextsUse()
        {
            var missing = new List<string>();
            foreach (var pair in LanguageFontBuilder.CollectCharactersByFont(false))
            {
                var absent = pair.Value.Where(character => !char.IsWhiteSpace(character) && !pair.Key.characterLookupTable.ContainsKey(character)).ToArray();
                if (absent.Length > 0)
                {
                    missing.Add(pair.Key.name + ": " + new string(absent));
                }
                if (pair.Key.atlasTextures.Count(texture => texture != null) != 1)
                {
                    missing.Add(pair.Key.name + " has more than one atlas texture (text under a mask draws a second atlas's glyphs wrongly)");
                }
            }
            Assert.IsEmpty(missing, "Run Tools > Localisation > Rebuild Font Atlases; these characters aren't in the fonts: " + string.Join("; ", missing));
        }

        /// <summary>Catches English written straight into a text from code: words must come from the Game table through LocalisationService.</summary>
        [Test]
        public void NoRuntimeCodeWritesWordsIntoATextDirectly()
        {
            var pattern = new Regex(@"(\.text\s*(=|\+=)\s*\$?""[^""]*[A-Za-z]|SetText\(\s*\$?""[^""]*[A-Za-z]|Announce\(\s*\$?""[^""]*[A-Za-z]|ShowNotice\(\s*\$?""[^""]*[A-Za-z])");
            var offenders = new List<string>();
            foreach (var path in Directory.GetFiles("Assets/Scripts/Runtime", "*.cs", SearchOption.AllDirectories))
            {
                var lines = File.ReadAllLines(path);
                for (var index = 0; index < lines.Length; index++)
                {
                    if (pattern.IsMatch(lines[index]))
                    {
                        offenders.Add(path + ":" + (index + 1));
                    }
                }
            }
            Assert.IsEmpty(offenders, "These lines write English into a text; use LocalisationService.Get with a Game table key: " + string.Join(", ", offenders));
        }
    }
}
