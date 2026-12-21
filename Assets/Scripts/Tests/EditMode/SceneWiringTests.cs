using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.SceneManagement;
using UnityTemplate.Accessibility;
using UnityTemplate.Achievements;
using UnityTemplate.Core;
using UnityTemplate.Localisation;
using UnityTemplate.Theming;
using UnityTemplate.UserInterface;

namespace UnityTemplate.Tests
{
    /// <summary>Opens Initialisation.unity additively and checks that every serialized reference the boot sequence needs is assigned and that menus and popups are variants of Menu.prefab and PopUp.prefab.</summary>
    public class SceneWiringTests
    {
        private const string InitialisationScenePath = "Assets/Scenes/Initialisation.unity";
        private const string MenuBasePath = "Assets/Prefabs/UserInterface/Menus/Menu.prefab";
        private const string PopUpBasePath = "Assets/Prefabs/UserInterface/PopUps/PopUp.prefab";
        private static readonly string[] InterFontPaths = { "Assets/Fonts/Inter/Inter-Regular SDF.asset", "Assets/Fonts/Inter/Inter-SemiBold SDF.asset" };
        private static readonly string[] MenuFields = { "mainMenu", "stageSelectionMenu", "statisticsMenu", "settingsMenu", "storeMenu" };
        private Scene scene;
        private bool openedByTest;

        [SetUp]
        public void OpenScene()
        {
            scene = SceneManager.GetSceneByPath(InitialisationScenePath);
            openedByTest = !scene.isLoaded;
            if (openedByTest) scene = EditorSceneManager.OpenScene(InitialisationScenePath, OpenSceneMode.Additive);
        }

        [TearDown]
        public void CloseScene()
        {
            if (openedByTest) EditorSceneManager.CloseScene(scene, true);
        }

        [Test]
        public void GameInitialiserReferencesAreAssigned()
        {
            var initialiser = new SerializedObject(FindInScene<GameInitialiser>());
            foreach (var field in new[] { "objectPooler", "audioManager", "userInterfaceManager", "menuCamera", "stageCatalogue", "achievementCatalogue", "lightTheme", "darkTheme", "highContrastLightTheme", "highContrastDarkTheme", "adsSettings" })
            {
                Assert.IsNotNull(initialiser.FindProperty(field).objectReferenceValue, $"GameInitialiser.{field} is not assigned.");
            }
        }

        [Test]
        public void EveryPoolHasAPrefab()
        {
            var pools = new SerializedObject(FindInScene<ObjectPooler>()).FindProperty("pools");
            Assert.Greater(pools.arraySize, 0);
            for (var i = 0; i < pools.arraySize; i++)
            {
                Assert.IsNotNull(pools.GetArrayElementAtIndex(i).FindPropertyRelative("prefab").objectReferenceValue, $"Pool {i} has no prefab.");
            }
        }

        /// <summary>Checks that UserInterfaceManager has all five menus and that every reference on each menu is assigned.</summary>
        [Test]
        public void EveryMenuAndItsReferencesAreAssigned()
        {
            var userInterface = new SerializedObject(FindInScene<UserInterfaceManager>());
            foreach (var field in MenuFields)
            {
                var menu = userInterface.FindProperty(field).objectReferenceValue as MenuBase;
                Assert.IsNotNull(menu, $"UserInterfaceManager.{field} is not assigned.");
                var property = new SerializedObject(menu).GetIterator();
                while (property.NextVisible(true))
                {
                    if (property.propertyType != SerializedPropertyType.ObjectReference || property.name == "m_Script") continue;
                    Assert.IsNotNull(property.objectReferenceValue, $"{menu.name}.{property.propertyPath} is not assigned.");
                }
            }
        }

        /// <summary>Checks that each menu is a scene instance of a variant of Menu.prefab with its script in the variant.</summary>
        [Test]
        public void NoticeToastIsAssignedAndHasItsMessageText()
        {
            var toast = new SerializedObject(FindInScene<UserInterfaceManager>()).FindProperty("noticeToast").objectReferenceValue as NoticeToast;
            Assert.IsNotNull(toast, "UserInterfaceManager.noticeToast is not assigned.");
            Assert.IsNotNull(new SerializedObject(toast).FindProperty("message").objectReferenceValue, "NoticeToast.message is not assigned.");
        }

        [Test]
        public void CoinEffectsAreAssignedWithBothSprites()
        {
            var effects = new SerializedObject(FindInScene<UserInterfaceManager>()).FindProperty("coinEffects").objectReferenceValue as CoinEffects;
            Assert.IsNotNull(effects, "UserInterfaceManager.coinEffects is not assigned.");
            var serialized = new SerializedObject(effects);
            Assert.IsNotNull(serialized.FindProperty("creditsSprite").objectReferenceValue, "CoinEffects.creditsSprite is not assigned.");
            Assert.IsNotNull(serialized.FindProperty("premiumCreditsSprite").objectReferenceValue, "CoinEffects.premiumCreditsSprite is not assigned.");
        }

        [Test]
        public void EveryMenuIsAVariantOfTheMenuBase()
        {
            var userInterface = new SerializedObject(FindInScene<UserInterfaceManager>());
            foreach (var field in MenuFields)
            {
                var menu = userInterface.FindProperty(field).objectReferenceValue as MenuBase;
                Assert.IsNotNull(menu, $"UserInterfaceManager.{field} is not assigned.");
                AssertIsSceneInstanceOfVariant(menu, MenuBasePath);
            }
        }

        /// <summary>Checks that the confirmation, accessibility and language popups and the three Addressable popups are variants of PopUp.prefab.</summary>
        [Test]
        public void EveryPopUpIsAVariantOfThePopUpBase()
        {
            var userInterface = new SerializedObject(FindInScene<UserInterfaceManager>());
            var confirmation = userInterface.FindProperty("confirmationScreen").objectReferenceValue as PopUpWindow;
            Assert.IsNotNull(confirmation, "UserInterfaceManager.confirmationScreen is not assigned.");
            AssertIsSceneInstanceOfVariant(confirmation, PopUpBasePath);
            foreach (var field in new[] { "accessibilityPopUp", "languagePopUp" })
            {
                var popUp = userInterface.FindProperty(field).objectReferenceValue as PopUpWindow;
                Assert.IsNotNull(popUp, $"UserInterfaceManager.{field} is not assigned.");
                AssertIsSceneInstanceOfVariant(popUp, PopUpBasePath);
                var property = new SerializedObject(popUp).GetIterator();
                while (property.NextVisible(true))
                {
                    if (property.propertyType != SerializedPropertyType.ObjectReference || property.name == "m_Script") continue;
                    Assert.IsNotNull(property.objectReferenceValue, $"{popUp.name}.{property.propertyPath} is not assigned.");
                }
            }
            foreach (var field in new[] { "firstOpenPopUp", "dailyLogInPopUp", "anniversaryPopUp" })
            {
                var guid = userInterface.FindProperty(field).FindPropertyRelative("m_AssetGUID").stringValue;
                var popUp = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                Assert.IsNotNull(popUp, $"UserInterfaceManager.{field} does not point at a prefab.");
                Assert.AreEqual(PrefabAssetType.Variant, PrefabUtility.GetPrefabAssetType(popUp), $"{popUp.name} is not a prefab variant.");
                var popUpBase = PrefabUtility.GetCorrespondingObjectFromOriginalSource(popUp);
                Assert.AreEqual(PopUpBasePath, AssetDatabase.GetAssetPath(popUpBase), $"{popUp.name} is not a variant of {PopUpBasePath}.");
            }
        }

        /// <summary>Checks that every popup prefab names its dimmed background, the full-screen image beside its panel that fades out before the panel slides away.</summary>
        [Test]
        public void EveryPopUpNamesItsDimmedBackground()
        {
            var popUpBase = AssetDatabase.LoadAssetAtPath<GameObject>(PopUpBasePath);
            var popUps = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs/UserInterface" })
                .Select(guid => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid)))
                .Where(prefab => PrefabUtility.GetCorrespondingObjectFromOriginalSource(prefab) == popUpBase && prefab != popUpBase)
                .ToList();
            Assert.GreaterOrEqual(popUps.Count, 5, "Expected the five popup variants of PopUp.prefab.");
            foreach (var popUp in popUps)
            {
                var window = popUp.GetComponent<PopUpWindow>();
                Assert.IsNotNull(window, $"{popUp.name} has no PopUpWindow on its root.");
                var serialized = new SerializedObject(window);
                var background = serialized.FindProperty("dimmedBackground").objectReferenceValue as Component;
                var panel = serialized.FindProperty("popUpMenu").objectReferenceValue as Transform;
                Assert.IsNotNull(background, $"{popUp.name}.dimmedBackground is not assigned.");
                Assert.IsFalse(panel != null && background.transform.IsChildOf(panel), $"{popUp.name}.dimmedBackground is inside the panel, so it would slide with it.");
            }
        }

        /// <summary>Asserts that a component sits on the root of a scene instance of a variant of the given base prefab, and comes from the variant rather than a scene override.</summary>
        private void AssertIsSceneInstanceOfVariant(Component component, string basePrefabPath)
        {
            var root = component.gameObject;
            Assert.AreEqual(scene, root.scene, $"{root.name} is not an object in {InitialisationScenePath}.");
            Assert.IsTrue(PrefabUtility.IsAnyPrefabInstanceRoot(root), $"{root.name} is not the root of a prefab instance.");
            Assert.AreEqual(PrefabAssetType.Variant, PrefabUtility.GetPrefabAssetType(root), $"{root.name} is not an instance of a prefab variant.");
            Assert.IsFalse(PrefabUtility.IsAddedComponentOverride(component), $"{component.GetType().Name} is added to {root.name} in the scene instead of in its prefab.");
            var basePrefab = PrefabUtility.GetCorrespondingObjectFromOriginalSource(root);
            Assert.AreEqual(basePrefabPath, AssetDatabase.GetAssetPath(basePrefab), $"{root.name} is not a variant of {basePrefabPath}.");
        }

        /// <summary>Checks that every text in the user interface prefabs and the boot scene uses one of the two Inter font assets.</summary>
        [Test]
        public void EveryUserInterfaceTextUsesInter()
        {
            var inter = InterFontPaths.Select(AssetDatabase.LoadAssetAtPath<TMP_FontAsset>).ToArray();
            Assert.IsTrue(inter.All(font => font != null), "The Inter font assets are missing.");
            var offenders = new List<string>();
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs/UserInterface" }))
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                offenders.AddRange(prefab.GetComponentsInChildren<TMP_Text>(true).Where(text => !inter.Contains(text.font)).Select(text => prefab.name + "/" + text.name));
            }
            foreach (var root in scene.GetRootGameObjects())
            {
                offenders.AddRange(root.GetComponentsInChildren<TMP_Text>(true).Where(text => !inter.Contains(text.font)).Select(text => root.name + "/" + text.name));
            }
            Assert.IsEmpty(offenders, "These texts do not use Inter: " + string.Join(", ", offenders));
        }

        /// <summary>Checks that every text in the user interface prefabs and the boot scene carries AccessibleText, so text size and bold text reach it.</summary>
        [Test]
        public void EveryUserInterfaceTextFollowsTheTextSettings()
        {
            var roots = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs/UserInterface" }).Select(guid => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid))).Concat(scene.GetRootGameObjects());
            var offenders = new List<string>();
            foreach (var root in roots)
            {
                offenders.AddRange(root.GetComponentsInChildren<TMP_Text>(true).Where(text => text.GetComponent<AccessibleText>() == null).Select(text => root.name + "/" + text.name));
            }
            Assert.IsEmpty(offenders, "These texts have no AccessibleText: " + string.Join(", ", offenders));
        }

        /// <summary>Checks that every text in the user interface prefabs and the boot scene carries LanguageFont, so it is drawn in the selected language's font.</summary>
        [Test]
        public void EveryUserInterfaceTextFollowsTheLanguageFont()
        {
            var offenders = new List<string>();
            foreach (var root in UserInterfaceRoots())
            {
                offenders.AddRange(root.GetComponentsInChildren<TMP_Text>(true).Where(text => text.GetComponents<LanguageFont>().Length != 1).Select(text => root.name + "/" + text.name));
            }
            Assert.IsEmpty(offenders, "These texts need exactly one LanguageFont: " + string.Join(", ", offenders));
        }

        /// <summary>Checks that every text with words in the user interface prefabs (apart from the bare kit pieces) and the boot scene is translated: a LocalizeStringEvent writes it from the Game table, or its placeholder contains ERROR because code fills it in from the table.</summary>
        [Test]
        public void EveryUserInterfaceTextIsTranslated()
        {
            var prefabs = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs/UserInterface" }).Select(AssetDatabase.GUIDToAssetPath).Where(path => !path.Contains("/Kit/")).Select(AssetDatabase.LoadAssetAtPath<GameObject>);
            var offenders = new List<string>();
            foreach (var root in prefabs.Concat(scene.GetRootGameObjects()))
            {
                offenders.AddRange(root.GetComponentsInChildren<TMP_Text>(true).Where(text => !IsTranslated(text)).Select(text => root.name + "/" + text.name + " (\"" + text.text + "\")"));
            }
            Assert.IsEmpty(offenders, "These texts are in English only. Give each a LocalizeStringEvent with a Game table key, or, if code writes it, an ERROR placeholder (README, Languages): " + string.Join(", ", offenders));
        }

        /// <summary>Checks that every control in the user interface prefabs (apart from the bare kit pieces) and under the scene's UserInterface root has something for the screen reader to say.</summary>
        [Test]
        public void EveryControlHasASpokenLabel()
        {
            var prefabs = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs/UserInterface" }).Select(AssetDatabase.GUIDToAssetPath).Where(path => !path.Contains("/Kit/")).Select(AssetDatabase.LoadAssetAtPath<GameObject>);
            var roots = prefabs.Concat(scene.GetRootGameObjects().Where(root => root.name == "UserInterface"));
            var offenders = new List<string>();
            foreach (var root in roots)
            {
                offenders.AddRange(root.GetComponentsInChildren<UnityEngine.UI.Selectable>(true).Where(control => ScreenReaderLabels.Describe(control).Length == 0).Select(control => root.name + "/" + control.name));
            }
            Assert.IsEmpty(offenders, "These controls have no text or ScreenReaderLabel: " + string.Join(", ", offenders));
        }

        /// <summary>Checks that the popup references and the stage selection menu's stage item point at Addressable assets.</summary>
        [Test]
        public void PopUpAndStageItemReferencesPointAtAddressableAssets()
        {
            var userInterface = new SerializedObject(FindInScene<UserInterfaceManager>());
            var stageSelectionMenu = userInterface.FindProperty("stageSelectionMenu").objectReferenceValue;
            Assert.IsNotNull(stageSelectionMenu, "UserInterfaceManager.stageSelectionMenu is not assigned.");
            var settings = AddressableAssetSettingsDefaultObject.Settings;
            foreach (var property in new[]
                     {
                         userInterface.FindProperty("firstOpenPopUp"),
                         userInterface.FindProperty("dailyLogInPopUp"),
                         userInterface.FindProperty("anniversaryPopUp"),
                         new SerializedObject(stageSelectionMenu).FindProperty("stageItemPrefab"),
                     })
            {
                var guid = property.FindPropertyRelative("m_AssetGUID").stringValue;
                Assert.IsFalse(string.IsNullOrEmpty(guid), $"{property.propertyPath} is not assigned.");
                Assert.IsNotNull(settings.FindAssetEntry(guid), $"{property.propertyPath} points at an asset that is not Addressable.");
            }
        }

        [Test]
        public void AchievementListsHaveAnItemPrefab()
        {
            foreach (var list in scene.GetRootGameObjects())
            {
                foreach (var display in list.GetComponentsInChildren<AchievementListDisplay>(true))
                {
                    Assert.IsNotNull(new SerializedObject(display).FindProperty("listItemPrefab").objectReferenceValue, $"{display.name} has no list item prefab.");
                }
            }
        }

        /// <summary>Checks that every themed graphic in the user interface prefabs and the boot scene already shows its light-theme colour, so the Editor shows what the game shows.</summary>
        [Test]
        public void ThemedGraphicsShowTheirLightThemeColour()
        {
            var light = (ThemePalette)new SerializedObject(FindInScene<GameInitialiser>()).FindProperty("lightTheme").objectReferenceValue;
            var roots = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs/UserInterface" }).Select(guid => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid))).Concat(scene.GetRootGameObjects());
            var offenders = new List<string>();
            foreach (var root in roots)
            {
                foreach (var themed in root.GetComponentsInChildren<ThemedGraphic>(true))
                {
                    var graphic = themed.GetComponent<UnityEngine.UI.Graphic>();
                    if (graphic == null) offenders.Add($"{root.name}/{themed.name} has no Graphic");
                    else if (graphic.color != light.Get(themed.Colour)) offenders.Add($"{root.name}/{themed.name} is {graphic.color}, not {themed.Colour}");
                }
            }
            Assert.IsEmpty(offenders, string.Join("\n", offenders));
        }

        /// <summary>Returns whether a text is written from the Game table: it has no words, its placeholder says code fills it in, or a LocalizeStringEvent with a Game key writes it.</summary>
        private static bool IsTranslated(TMP_Text text)
        {
            if (!text.text.Any(char.IsLetter) || text.text.IndexOf("ERROR", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return true;
            }
            var localized = text.GetComponent<LocalizeStringEvent>();
            if (localized == null || localized.StringReference.IsEmpty || localized.StringReference.TableReference.TableCollectionName != LocalisationService.StringTableName)
            {
                return false;
            }
            var events = localized.OnUpdateString;
            return Enumerable.Range(0, events.GetPersistentEventCount()).Any(index => events.GetPersistentTarget(index) == text && events.GetPersistentMethodName(index) == "set_text");
        }

        /// <summary>Returns the user interface prefabs and the boot scene's root objects.</summary>
        private IEnumerable<GameObject> UserInterfaceRoots()
        {
            return AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs/UserInterface" }).Select(guid => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid))).Concat(scene.GetRootGameObjects());
        }

        private T FindInScene<T>() where T : Component
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                var component = root.GetComponentInChildren<T>(true);
                if (component != null) return component;
            }
            Assert.Fail($"{typeof(T).Name} is missing from {InitialisationScenePath}.");
            return null;
        }
    }
}
