using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using DG.Tweening;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.Accessibility;
using UnityEngine.EventSystems;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using UnityTemplate.Accessibility;
using UnityTemplate.Achievements;
using UnityTemplate.Analytics;
using UnityTemplate.Core;
using UnityTemplate.Economy;
using UnityTemplate.Engagement;
using UnityTemplate.Gameplay;
using UnityTemplate.Localisation;
using UnityTemplate.Progression;
using UnityTemplate.Theming;
using UnityTemplate.UserInterface;
using UnityTemplate.UserInterface.ConditionalMenus;
using UnityTemplate.UserInterface.Kit;
using UnityTemplate.UserInterface.MainMenus;
using UnityTemplate.UserInterface.MainMenus.StageSelection;
using UnityTemplate.UserInterface.PopUpMenus;
using Object = UnityEngine.Object;

namespace UnityTemplate.Tests.PlayMode
{
    /// <summary>Boots the real game and walks the menu loop: first launch and its welcome reward, the daily bonus wheel, the RESET ALL confirmation, starting the first stage and leaving it again; any logged error or exception fails the test.</summary>
    [Category("Smoke")]
    [PrebuildSetup(typeof(RealSaveBackup))]
    [PostBuildCleanup(typeof(RealSaveBackup))]
    public class MetaLoopSmokeTests
    {
        private const string InitialisationScene = "Initialisation";
        private const string TutorialStageScene = "0-0(Tutorial)";
        private const float TimeoutSeconds = 20;
        private static readonly string[] GameRoots = { "GlobalGameManagers", "UserInterface", "DontDestroyOnLoadMarker" };

        [SetUp]
        public void StartWithoutASave()
        {
            RealSaveBackup.DeleteSaves();
        }

        [UnityTearDown]
        public IEnumerator TearDownGameAndDeleteItsSave()
        {
            AssistiveSupport.screenReaderStatusOverride = AssistiveSupport.ScreenReaderStatusOverride.OSDriven;
            DOTween.KillAll();
            var marker = new GameObject("DontDestroyOnLoadMarker");
            Object.DontDestroyOnLoad(marker);
            foreach (var root in marker.scene.GetRootGameObjects())
            {
                if (GameRoots.Contains(root.name)) Object.Destroy(root);
            }
            yield return null;
            ServiceLocator.Reset();
            RealSaveBackup.DeleteSaves();
        }

        [UnityTest]
        public IEnumerator FirstLaunchWelcomePopUpPaysItsRewardOnce()
        {
            yield return LoadInitialisation();

            var engagement = ServiceLocator.Get<EngagementService>();
            Assert.AreEqual(1, engagement.TimesOpened);
            yield return AnswerUsageDataQuestionIfAsked(false);
            var welcome = default(FirstOpenPopUpMenu);
            yield return WaitUntil(() => (welcome = Object.FindFirstObjectByType<FirstOpenPopUpMenu>()) != null && welcome.State == PopUpState.Open);

            FindButtonByName(welcome.gameObject, "BTN_Claim").onClick.Invoke();
            yield return WaitUntil(() => welcome == null);

            var credits = ServiceLocator.Get<CreditsService>();
            Assert.AreEqual(EngagementService.WelcomeCredits, credits.GetBalance(Currency.Credits));
            Assert.AreEqual(EngagementService.WelcomePremiumCredits + PaidAchievementRewards(), credits.GetBalance(Currency.PremiumCredits), "Premium credits should be the welcome reward plus the rewards of any achievements it unlocked.");
            Assert.IsFalse(engagement.IsWelcomeRewardPending);
        }

        /// <summary>On a first launch the share usage data question comes before the welcome popup, and YES is saved; skipped when the project has no Firebase config files, as the game then doesn't ask.</summary>
        [UnityTest]
        public IEnumerator FirstLaunchAsksToShareUsageDataBeforeTheWelcomePopUp()
        {
            yield return LoadInitialisation();
            var analytics = ServiceLocator.Get<AnalyticsService>();
            var shouldAsk = analytics.ShouldAskForConsentAsync();
            yield return WaitUntil(() => shouldAsk.IsCompleted);
            if (!shouldAsk.Result)
            {
                Assert.Ignore("Firebase isn't set up in this project, so the game doesn't ask to share usage data.");
            }
            var question = Object.FindFirstObjectByType<ConfirmationPopUp>(FindObjectsInactive.Include);
            yield return WaitUntil(() => question.State == PopUpState.Open);
            Assert.IsNull(Object.FindFirstObjectByType<FirstOpenPopUpMenu>(), "The welcome popup opened before the share usage data question.");
            FindButtonByName(question.gameObject, "BTN_Yes").onClick.Invoke();
            yield return WaitUntil(() => question.State == PopUpState.Hidden);

            var welcome = default(FirstOpenPopUpMenu);
            yield return WaitUntil(() => (welcome = Object.FindFirstObjectByType<FirstOpenPopUpMenu>()) != null && welcome.State == PopUpState.Open);
            FindButtonByName(welcome.gameObject, "BTN_Claim").onClick.Invoke();
            yield return WaitUntil(() => welcome == null);

            Assert.IsTrue(analytics.IsSharingAllowed);
            Assert.IsFalse(analytics.ShouldAskForConsent);
            Assert.IsFalse(ServiceLocator.Get<UserInterfaceManager>().IsShowingStartUpPopUps);
        }

        [UnityTest]
        public IEnumerator NextDayTheDailyWheelPaysOutPremiumCredits()
        {
            WriteSave(new SaveData { timesOpened = 1, firstOpenDateTicks = DateTime.Today.AddDays(-1).Ticks, lastDailyBonusDay = DayNumber(DateTime.Today.AddDays(-1)), dailyBonusStreak = 1 });
            yield return LoadInitialisation();

            var daily = default(DailyLogInPopUp);
            yield return WaitUntil(() => (daily = Object.FindFirstObjectByType<DailyLogInPopUp>()) != null && daily.State == PopUpState.Open);
            var proceed = FindButtonByName(daily.gameObject, "BTN_Proceed");
            proceed.onClick.Invoke();
            yield return WaitUntil(() => proceed.interactable, 15);
            proceed.onClick.Invoke();
            yield return WaitUntil(() => daily == null, 15);

            Assert.Greater(ServiceLocator.Get<CreditsService>().GetBalance(Currency.PremiumCredits), 20);
            Assert.IsFalse(ServiceLocator.Get<EngagementService>().IsDailyBonusAvailable(DateTime.Now));
        }

        /// <summary>Opens the RESET ALL confirmation and checks that a tap on BACK behind it lands on the popup, then reaches BACK again once the popup has closed.</summary>
        [UnityTest]
        public IEnumerator ResetAllConfirmationBlocksTapsOnTheMenuBehindIt()
        {
            WriteSave(new SaveData { timesOpened = 3, firstOpenDateTicks = DateTime.Today.AddDays(-2).Ticks, lastDailyBonusDay = DayNumber(DateTime.Today) });
            yield return LoadInitialisation();

            var back = FindLoadedButton("BTN_BackToMainMenu");
            FindLoadedButton("BTN_Settings").onClick.Invoke();
            FindLoadedButton("BTN_DeleteAllData").onClick.Invoke();
            var confirmation = default(ConfirmationPopUp);
            yield return WaitUntil(() => (confirmation = Object.FindFirstObjectByType<ConfirmationPopUp>()) != null && confirmation.State == PopUpState.Open);

            var tappedWhileOpen = TopObjectUnderTap(back.transform.position);
            Assert.IsNotNull(tappedWhileOpen, "Nothing took a tap on BACK while the RESET ALL confirmation was open.");
            Assert.IsTrue(tappedWhileOpen.transform.IsChildOf(confirmation.transform), $"A tap on BACK reached {tappedWhileOpen.name} behind the RESET ALL confirmation.");

            FindButtonByName(confirmation.gameObject, "BTN_No").onClick.Invoke();
            yield return WaitUntil(() => confirmation.State == PopUpState.Hidden);
            yield return null;
            var tappedAfterClosing = TopObjectUnderTap(back.transform.position);
            Assert.IsTrue(tappedAfterClosing != null && tappedAfterClosing.transform.IsChildOf(back.transform), $"After the confirmation closed, a tap on BACK reached {(tappedAfterClosing == null ? "nothing" : tappedAfterClosing.name)}.");
        }

        [UnityTest]
        public IEnumerator ClosingAPopUpClearsTheDimmedBackgroundBeforeThePanelMoves()
        {
            WriteSave(new SaveData { timesOpened = 3, firstOpenDateTicks = DateTime.Today.AddDays(-2).Ticks, lastDailyBonusDay = DayNumber(DateTime.Today) });
            yield return LoadInitialisation();

            FindLoadedButton("BTN_Settings").onClick.Invoke();
            FindLoadedButton("BTN_DeleteAllData").onClick.Invoke();
            var confirmation = ServiceLocator.Get<UserInterfaceManager>().ConfirmationScreen;
            yield return WaitUntil(() => confirmation.State == PopUpState.Open);
            var background = confirmation.transform.Find("IMG_GreyBackground").GetComponent<Graphic>();
            var panel = confirmation.transform.Find("GRP_Content");
            Assert.AreEqual(1f, background.canvasRenderer.GetAlpha(), "The dimmed background isn't showing while the popup is open.");

            FindButtonByName(confirmation.gameObject, "BTN_No").onClick.Invoke();
            var hasBackgroundCleared = false;
            while (confirmation.State != PopUpState.Hidden)
            {
                var backgroundAlpha = background.canvasRenderer.GetAlpha();
                hasBackgroundCleared |= backgroundAlpha <= 0f;
                Assert.IsFalse(panel.localPosition.x < -1f && backgroundAlpha > 0f, $"The panel moved while the dimmed background was still showing (alpha {backgroundAlpha}).");
                yield return null;
            }
            Assert.IsTrue(hasBackgroundCleared, "The dimmed background never faded out.");

            FindLoadedButton("BTN_DeleteAllData").onClick.Invoke();
            yield return WaitUntil(() => confirmation.State == PopUpState.Open);
            Assert.AreEqual(1f, background.canvasRenderer.GetAlpha(), "The dimmed background didn't come back when the popup opened again.");
            FindButtonByName(confirmation.gameObject, "BTN_No").onClick.Invoke();
            yield return WaitUntil(() => confirmation.State == PopUpState.Hidden);
        }

        [UnityTest]
        public IEnumerator StartFadesOutAndLoadsTheTutorialStage()
        {
            WriteSave(new SaveData { timesOpened = 3, firstOpenDateTicks = DateTime.Today.AddDays(-2).Ticks, lastDailyBonusDay = DayNumber(DateTime.Today) });
            yield return LoadInitialisation();

            var start = FindLoadedButton("BTN_PlayButton");
            start.onClick.Invoke();
            var stageLoader = ServiceLocator.Get<StageLoader>();
            yield return WaitUntil(() => stageLoader.IsInStage && !stageLoader.IsLoading, 15);

            Assert.IsTrue(ServiceLocator.TryGet<GameManager>(out _));
            Assert.AreEqual(TutorialStageScene, SceneManager.GetActiveScene().name);
        }

        /// <summary>Confirms RESET ALL and checks that the save is wiped and the game boots again as a first launch, with the welcome popup.</summary>
        [UnityTest]
        public IEnumerator ResetAllDeletesTheSaveAndRestartsTheGame()
        {
            WriteSave(new SaveData { timesOpened = 3, credits = 500, firstOpenDateTicks = DateTime.Today.AddDays(-2).Ticks, lastDailyBonusDay = DayNumber(DateTime.Today) });
            yield return LoadInitialisation();
            var firstBoot = Object.FindFirstObjectByType<GameInitialiser>();
            Assert.AreEqual(500, ServiceLocator.Get<CreditsService>().GetBalance(Currency.Credits));

            FindLoadedButton("BTN_Settings").onClick.Invoke();
            FindLoadedButton("BTN_DeleteAllData").onClick.Invoke();
            var confirmation = default(ConfirmationPopUp);
            yield return WaitUntil(() => (confirmation = Object.FindFirstObjectByType<ConfirmationPopUp>()) != null && confirmation.State == PopUpState.Open);
            FindButtonByName(confirmation.gameObject, "BTN_Yes").onClick.Invoke();

            yield return WaitUntil(() => firstBoot == null && ServiceLocator.TryGet<EngagementService>(out _));
            Assert.AreEqual(0, ServiceLocator.Get<CreditsService>().GetBalance(Currency.Credits));
            Assert.AreEqual(1, ServiceLocator.Get<EngagementService>().TimesOpened, "The restart should count as a first launch.");
            yield return AnswerUsageDataQuestionIfAsked(false);
            yield return WaitUntil(() => Object.FindFirstObjectByType<FirstOpenPopUpMenu>() != null);
        }

        /// <summary>Claims the Store's daily credits and checks they are paid once, after which the button counts down; coins fly to the balance and land, and none fly with effects off.</summary>
        [UnityTest]
        public IEnumerator StoreDailyCreditsPayOnceThenCountDown()
        {
            WriteSave(new SaveData { timesOpened = 3, firstOpenDateTicks = DateTime.Today.AddDays(-2).Ticks, lastDailyBonusDay = DayNumber(DateTime.Today) });
            yield return LoadInitialisation();
            FindLoadedButton("BTN_Store").onClick.Invoke();
            Assert.IsFalse(Object.FindObjectsByType<RewardedAdOffer>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single().gameObject.activeSelf, "The watch-an-ad row should stay hidden while ads are off.");
            Assert.IsFalse(Object.FindObjectsByType<RemoveAdsOffer>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single().gameObject.activeSelf, "The remove-ads row should stay hidden while the pass is off.");
            Assert.IsFalse(Object.FindObjectsByType<RestorePurchasesOffer>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single().gameObject.activeSelf, "The restore row should stay hidden while the pass is off.");
            var dailyRow = Object.FindObjectsByType<FreeCreditsOffer>(FindObjectsSortMode.None).Single(offer => offer.name == "ROW_DailyCredits");
            var claim = FindButtonByName(dailyRow.gameObject, "BTN_Action");
            yield return null;
            Assert.IsTrue(claim.interactable);

            claim.onClick.Invoke();

            Assert.AreEqual(ServiceLocator.Get<FreeCreditsService>().DailyCredits, ServiceLocator.Get<CreditsService>().GetBalance(Currency.Credits));
            Assert.IsFalse(claim.interactable);
            StringAssert.Contains(":", claim.GetComponentInChildren<TMP_Text>().text, "The button should show the time until the next claim.");

            var effects = Object.FindFirstObjectByType<CoinEffects>();
            Assert.Greater(effects.transform.childCount, 0, "No coins flew from the claim button.");
            yield return WaitUntil(() => effects.transform.childCount == 0, 5);

            ServiceLocator.Get<AccessibilityService>().SetEffectsOn(false);
            ServiceLocator.Get<FreeCreditsService>().ClaimHourly(DateTime.Now);
            Assert.IsFalse(ServiceLocator.Get<UserInterfaceManager>().PlayRewardEffect(Currency.Credits, 50, claim.transform as RectTransform), "Coins flew with effects off.");
        }

        /// <summary>Opens the stage map on a save from before stage exits with 0-0 and 0-1 completed: the marker starts on CONTINUE (0-2, a blank stage, so PLAY is on), the locked stages past it and the secret one still show (the template's maps don't hide locked stages), and tapping 0-0 walks back along the open paths so tapping it again starts it.</summary>
        [UnityTest]
        public IEnumerator StageMapWalksTheMarkerAndStartsTheStageItStandsOn()
        {
            WriteSave(new SaveData { timesOpened = 3, firstOpenDateTicks = DateTime.Today.AddDays(-2).Ticks, lastDailyBonusDay = DayNumber(DateTime.Today), accessibilitySaved = true, reduceMotion = true, stageRatings = new[] { 1, 1 } });
            yield return LoadInitialisation();
            FindLoadedButton("BTN_StageSelection").onClick.Invoke();
            yield return null;
            var play = FindLoadedButton("BTN_Play");
            var playLabel = play.GetComponentInChildren<TMP_Text>();
            yield return WaitUntil(() => playLabel.text.StartsWith("PLAY "));
            Assert.AreEqual("PLAY 0-2", playLabel.text, "The marker starts on the CONTINUE stage.");
            Assert.IsTrue(play.interactable, "Stage 0-2 has a blank scene, so PLAY should be on.");

            var items = Object.FindObjectsByType<StageListItem>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Assert.IsTrue(items.Where(item => item.StageNameDisplay.text == "0-2").Any(item => item.gameObject.activeInHierarchy), "0-2 is open, so it shows.");
            Assert.IsTrue(items.Where(item => item.StageNameDisplay.text == "0-3").Any(item => item.gameObject.activeInHierarchy), "0-3 is locked but shows, as the map doesn't hide locked stages.");
            Assert.IsTrue(items.Where(item => item.StageNameDisplay.text == "0-6").Any(item => item.gameObject.activeInHierarchy), "0-6 is secret and locked but shows, as the map doesn't hide locked stages.");

            var tutorial = items.Single(item => item.StageNameDisplay.text == "0-0" && item.gameObject.activeInHierarchy);
            tutorial.Button.onClick.Invoke();
            yield return null;
            yield return null;
            Assert.AreEqual("PLAY 0-0", playLabel.text);
            Assert.IsTrue(play.interactable);
            tutorial.Button.onClick.Invoke();
            var stageLoader = ServiceLocator.Get<StageLoader>();
            yield return WaitUntil(() => stageLoader.IsInStage && !stageLoader.IsLoading, 15);
            Assert.AreEqual(TutorialStageScene, SceneManager.GetActiveScene().name);
        }

        /// <summary>Starts the tutorial stage, presses BACK and checks that the stage unloads and the main menu shows again.</summary>
        [UnityTest]
        public IEnumerator BackLeavesTheStageForTheMainMenu()
        {
            WriteSave(new SaveData { timesOpened = 3, firstOpenDateTicks = DateTime.Today.AddDays(-2).Ticks, lastDailyBonusDay = DayNumber(DateTime.Today) });
            yield return LoadInitialisation();
            var stageLoader = ServiceLocator.Get<StageLoader>();
            FindLoadedButton("BTN_PlayButton").onClick.Invoke();
            yield return WaitUntil(() => stageLoader.IsInStage && !stageLoader.IsLoading, 15);

            var back = FindLoadedButton("BTN_BackToMainMenu");
            Assert.IsTrue(back.interactable && back.gameObject.activeInHierarchy, "BACK isn't available in the stage.");
            back.onClick.Invoke();
            yield return WaitUntil(() => !stageLoader.IsInStage && !stageLoader.IsLoading, 15);

            Assert.IsFalse(ServiceLocator.TryGet<GameManager>(out _), "The stage's GameManager is still registered.");
            Assert.IsFalse(SceneManager.GetSceneByName(TutorialStageScene).isLoaded);
            Assert.AreEqual(InitialisationScene, SceneManager.GetActiveScene().name);
            Assert.IsTrue(Object.FindFirstObjectByType<MainMenu>().IsVisible);
            Assert.IsFalse(back.interactable, "BACK should be inactive on the main menu.");
        }

        /// <summary>Flips the dark mode switch in Settings and checks that the UI recolours, the choice is saved, and flipping it back returns to light; then turns EFFECTS off and checks it is saved.</summary>
        [UnityTest]
        public IEnumerator DarkModeSwitchRecoloursTheUiAndIsSaved()
        {
            WriteSave(new SaveData { timesOpened = 3, firstOpenDateTicks = DateTime.Today.AddDays(-2).Ticks, lastDailyBonusDay = DayNumber(DateTime.Today) });
            yield return LoadInitialisation();
            var theme = ServiceLocator.Get<ThemeService>();
            var backdrop = Object.FindObjectsByType<Image>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single(image => image.name == "IMG_Backdrop");
            var lightBackground = theme.Get(ThemeColour.Background);
            Assert.AreEqual(ThemeMode.Light, theme.Mode);
            Assert.AreEqual(lightBackground, backdrop.color);

            var darkModeSwitch = Object.FindFirstObjectByType<SettingsMenu>().GetComponentInChildren<ToggleSwitch>(true);
            darkModeSwitch.Toggle.isOn = true;
            yield return null;

            Assert.AreEqual(ThemeMode.Dark, theme.Mode);
            Assert.AreEqual(theme.Get(ThemeColour.Background), backdrop.color);
            Assert.AreNotEqual(lightBackground, backdrop.color);
            StringAssert.Contains("\"darkMode\":true", File.ReadAllText(Path.Combine(Application.persistentDataPath, RealSaveBackup.SaveFileName)));

            darkModeSwitch.Toggle.isOn = false;
            yield return null;
            Assert.AreEqual(ThemeMode.Light, theme.Mode);
            Assert.AreEqual(lightBackground, backdrop.color);

            var effectsSwitch = Object.FindFirstObjectByType<SettingsMenu>().GetComponentsInChildren<ToggleSwitch>(true).Single(toggle => toggle.transform.parent.name == "GRP_Effects");
            Assert.IsTrue(effectsSwitch.Toggle.isOn);
            effectsSwitch.Toggle.isOn = false;
            Assert.IsTrue(ServiceLocator.Get<AccessibilityService>().IsMotionOff);
            StringAssert.Contains("\"effectsOff\":true", File.ReadAllText(Path.Combine(Application.persistentDataPath, RealSaveBackup.SaveFileName)));
        }

        /// <summary>Opens the accessibility options from Settings and checks that text size, high contrast and reduced motion apply at once and are saved.</summary>
        [UnityTest]
        public IEnumerator AccessibilityOptionsApplyAtOnceAndAreSaved()
        {
            WriteSave(new SaveData { timesOpened = 3, firstOpenDateTicks = DateTime.Today.AddDays(-2).Ticks, lastDailyBonusDay = DayNumber(DateTime.Today), accessibilitySaved = true });
            yield return LoadInitialisation();
            var accessibility = ServiceLocator.Get<AccessibilityService>();
            var theme = ServiceLocator.Get<ThemeService>();
            var title = Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single(text => text.name == "TXT_SettingsTitle");
            var designedSize = title.fontSize;
            var normalSecondary = theme.Get(ThemeColour.TextSecondary);

            FindLoadedButton("BTN_Settings").onClick.Invoke();
            FindLoadedButton("BTN_Accessibility").onClick.Invoke();
            var popUp = default(AccessibilityPopUp);
            yield return WaitUntil(() => (popUp = Object.FindFirstObjectByType<AccessibilityPopUp>()) != null && popUp.State == PopUpState.Open);

            FindButtonByName(popUp.gameObject, "BTN_Largest").onClick.Invoke();
            Assert.AreEqual(TextSize.Largest, accessibility.TextSize);
            Assert.IsTrue(title.enableAutoSizing);
            Assert.AreEqual(designedSize, title.fontSizeMin);
            Assert.AreEqual(designedSize * AccessibilityService.LargestTextScale, title.fontSizeMax, 0.01f);

            popUp.GetComponentsInChildren<ToggleSwitch>(true).Single(toggle => toggle.transform.parent.name == "GRP_HighContrast").Toggle.isOn = true;
            Assert.AreNotEqual(normalSecondary, theme.Get(ThemeColour.TextSecondary));

            popUp.GetComponentsInChildren<ToggleSwitch>(true).Single(toggle => toggle.transform.parent.name == "GRP_ReduceMotion").Toggle.isOn = true;
            popUp.PressBack();
            yield return WaitUntil(() => popUp.State == PopUpState.Hidden, 1);

            var save = File.ReadAllText(Path.Combine(Application.persistentDataPath, RealSaveBackup.SaveFileName));
            StringAssert.Contains("\"textSize\":2", save);
            StringAssert.Contains("\"highContrast\":true", save);
            StringAssert.Contains("\"reduceMotion\":true", save);
        }

        /// <summary>Picks French from Settings > LANGUAGE, checks the texts (the stage map's area title too) and the save follow, then switches to Japanese and checks the texts take the Japanese font.</summary>
        [UnityTest]
        public IEnumerator LanguageListSwitchesTheTextsAndFontsAndIsSaved()
        {
            WriteSave(new SaveData { timesOpened = 3, firstOpenDateTicks = DateTime.Today.AddDays(-2).Ticks, lastDailyBonusDay = DayNumber(DateTime.Today), languageCode = "en" });
            yield return LoadInitialisation();
            var localisation = ServiceLocator.Get<LocalisationService>();
            var title = Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single(text => text.name == "TXT_SettingsTitle");
            var designedFont = title.font;
            yield return WaitUntil(() => localisation.IsReady && title.text == "SETTINGS");

            FindLoadedButton("BTN_Settings").onClick.Invoke();
            FindLoadedButton("BTN_Language").onClick.Invoke();
            var popUp = default(LanguagePopUp);
            yield return WaitUntil(() => (popUp = Object.FindFirstObjectByType<LanguagePopUp>()) != null && popUp.State == PopUpState.Open);
            FindButtonByName(popUp.gameObject, "BTN_LanguageTemplate_fr").onClick.Invoke();
            yield return WaitUntil(() => localisation.IsReady && title.text == "PARAMÈTRES");
            Assert.AreEqual(designedFont, title.font, "French should keep the Inter font.");
            var areaTitle = Object.FindFirstObjectByType<StageSelectionMenu>(FindObjectsInactive.Include).GetComponentsInChildren<TMP_Text>(true).First(text => text.name == "TXT_Title");
            Assert.AreEqual("COLLINES VERTES", areaTitle.text, "The stage map's area title should follow the language.");
            StringAssert.Contains("\"languageCode\":\"fr\"", File.ReadAllText(Path.Combine(Application.persistentDataPath, RealSaveBackup.SaveFileName)));

            localisation.SetLanguage(LocalizationSettings.AvailableLocales.GetLocale("ja"));
            yield return WaitUntil(() => localisation.IsReady && title.text == "設定");
            StringAssert.StartsWith("NotoSansJP", title.font.name, "Japanese texts should use the Japanese font.");
        }

        /// <summary>Turns a screen reader on, checks the main menu's nodes, double-taps through to the accessibility popup and checks that only the popup is then readable.</summary>
        [UnityTest]
        public IEnumerator ScreenReaderReadsTheScreenAndKeepsFocusInsidePopUps()
        {
            AssistiveSupport.screenReaderStatusOverride = AssistiveSupport.ScreenReaderStatusOverride.ForceEnabled;
            WriteSave(new SaveData { timesOpened = 3, firstOpenDateTicks = DateTime.Today.AddDays(-2).Ticks, lastDailyBonusDay = DayNumber(DateTime.Today) });
            yield return LoadInitialisation();
            var screenReader = ServiceLocator.Get<ScreenReaderService>();
            Assert.IsTrue(screenReader.IsScreenReaderOn);
            yield return null;
            yield return null;

            Assert.AreSame(screenReader.Hierarchy, AssistiveSupport.activeHierarchy);
            var settings = NodeLabelled(screenReader, "Settings");
            Assert.AreEqual(AccessibilityRole.Button, settings.role);
            Assert.Greater(settings.frame.width, 0);
            Assert.IsTrue(new Rect(0, 0, Screen.width, Screen.height).Overlaps(settings.frame), $"The Settings frame {settings.frame} is off screen.");
            Assert.IsNotNull(NodeLabelled(screenReader, "Credits 0"));

            Assert.IsTrue(screenReader.Activate(settings));
            yield return null;
            yield return null;
            Assert.IsTrue(Object.FindFirstObjectByType<SettingsMenu>().IsVisible);
            Assert.AreEqual(AccessibilityRole.Toggle, NodeLabelled(screenReader, "Dark Mode").role);
            Assert.AreEqual(AccessibilityRole.Slider, NodeLabelled(screenReader, "Volume").role);

            Assert.IsTrue(screenReader.Activate(NodeLabelled(screenReader, "Accessibility")));
            yield return null;
            yield return null;
            var labels = screenReader.Hierarchy.rootNodes.Select(node => node.label).ToList();
            CollectionAssert.Contains(labels, "Close");
            CollectionAssert.Contains(labels, "Bold Text");
            CollectionAssert.DoesNotContain(labels, "Reset All", "The menu behind the popup is still readable.");
            Assert.IsTrue((NodeLabelled(screenReader, "100%").state & AccessibilityState.Selected) != 0, "The selected text size isn't read as selected.");
        }

        /// <summary>Returns the screen reader node with a label, failing with the labels there are if none matches.</summary>
        private static AccessibilityNode NodeLabelled(ScreenReaderService screenReader, string label)
        {
            var nodes = screenReader.Hierarchy.rootNodes;
            var node = nodes.FirstOrDefault(candidate => candidate.label == label);
            Assert.IsNotNull(node, $"No node labelled '{label}'. Labels: {string.Join(" | ", nodes.Select(candidate => candidate.label))}");
            return node;
        }

        /// <summary>Shows a notice and checks it appears without blocking taps, then hides itself after its time.</summary>
        [UnityTest]
        public IEnumerator NoticeToastShowsThenHidesItself()
        {
            WriteSave(new SaveData { timesOpened = 3, firstOpenDateTicks = DateTime.Today.AddDays(-2).Ticks, lastDailyBonusDay = DayNumber(DateTime.Today) });
            yield return LoadInitialisation();
            var toast = Object.FindFirstObjectByType<NoticeToast>();
            Assert.IsFalse(toast.IsShowing);

            ServiceLocator.Get<UserInterfaceManager>().ShowNotice("Test notice", 0.5f);
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.IsTrue(toast.IsShowing);
            Assert.AreEqual(1, toast.GetComponent<CanvasGroup>().alpha, 0.01f);
            Assert.IsFalse(toast.GetComponent<CanvasGroup>().blocksRaycasts);

            yield return WaitUntil(() => !toast.IsShowing, 3);
        }

        private static IEnumerator LoadInitialisation()
        {
            yield return SceneManager.LoadSceneAsync(InitialisationScene);
            yield return null;
            Assert.IsTrue(ServiceLocator.TryGet<SaveService>(out _), "GameInitialiser did not register its services.");
        }

        /// <summary>Answers the share usage data question that opens first on a first launch; does nothing when the project has no Firebase config files, as the game then doesn't ask.</summary>
        private static IEnumerator AnswerUsageDataQuestionIfAsked(bool isAllowed)
        {
            var userInterface = default(UserInterfaceManager);
            yield return WaitUntil(() => ServiceLocator.TryGet(out userInterface) && userInterface.IsShowingStartUpPopUps);
            var shouldAsk = ServiceLocator.Get<AnalyticsService>().ShouldAskForConsentAsync();
            yield return WaitUntil(() => shouldAsk.IsCompleted);
            if (!shouldAsk.Result)
            {
                yield break;
            }
            var question = userInterface.ConfirmationScreen;
            yield return WaitUntil(() => question.State == PopUpState.Open);
            FindButtonByName(question.gameObject, isAllowed ? "BTN_Yes" : "BTN_No").onClick.Invoke();
            yield return WaitUntil(() => question.State == PopUpState.Hidden);
        }

        private static IEnumerator WaitUntil(Func<bool> condition, float timeoutSeconds = TimeoutSeconds)
        {
            var deadline = Time.realtimeSinceStartup + timeoutSeconds;
            while (!condition())
            {
                if (Time.realtimeSinceStartup > deadline) Assert.Fail("Timed out waiting for the game.");
                yield return null;
            }
        }

        /// <summary>The premium credits paid so far by unlocked achievements, permanent and weekly; none while achievements are off.</summary>
        private static int PaidAchievementRewards()
        {
            var permanent = ServiceLocator.Get<AchievementService>().PermanentAchievements;
            var weekly = ServiceLocator.Get<WeeklyAchievementService>().Achievements;
            return AchievementService.GetTotalReward(permanent, true) + AchievementService.GetTotalReward(weekly, true);
        }

        private static Button FindButtonByName(GameObject root, string name)
        {
            foreach (var button in root.GetComponentsInChildren<Button>(true))
            {
                if (button.name == name) return button;
            }
            Assert.Fail($"No button named {name} under {root.name}.");
            return null;
        }

        /// <summary>Returns the object a tap at this overlay-canvas position would reach first, or null if nothing takes it.</summary>
        private static GameObject TopObjectUnderTap(Vector3 overlayPosition)
        {
            var tap = new PointerEventData(EventSystem.current) { position = RectTransformUtility.WorldToScreenPoint(null, overlayPosition) };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(tap, hits);
            return hits.Count > 0 ? hits[0].gameObject : null;
        }

        private static Button FindLoadedButton(string name)
        {
            foreach (var button in Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (button.name == name) return button;
            }
            Assert.Fail($"No loaded button is named {name}.");
            return null;
        }

        /// <summary>Writes a save for the next boot; it has already answered the share usage data question, so that popup stays away unless a test clears usageDataAnswered.</summary>
        private static void WriteSave(SaveData data, bool hasAnsweredUsageData = true)
        {
            data.usageDataAnswered = hasAnsweredUsageData;
            File.WriteAllText(Path.Combine(Application.persistentDataPath, RealSaveBackup.SaveFileName), JsonUtility.ToJson(data));
        }

        private static int DayNumber(DateTime date)
        {
            return (int)(date.Date.Ticks / TimeSpan.TicksPerDay);
        }
    }
}
