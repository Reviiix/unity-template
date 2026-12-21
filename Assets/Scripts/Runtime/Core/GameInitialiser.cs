using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;
using UnityTemplate.Accessibility;
using UnityTemplate.Ads;
using UnityTemplate.Analytics;
using UnityTemplate.Achievements;
using UnityTemplate.Audio;
using UnityTemplate.Economy;
using UnityTemplate.Engagement;
using UnityTemplate.Localisation;
using UnityTemplate.Progression;
using UnityTemplate.Theming;
using UnityTemplate.UserInterface;

namespace UnityTemplate.Core
{
    /// <summary>Single entry point of the game: creates and registers every service in a fixed order during Awake, then queues the start-up popups.</summary>
    [DefaultExecutionOrder(-1000)]
    public class GameInitialiser : MonoBehaviour
    {
        private const int TweenCapacity = 200;
        private const int SequenceCapacity = 20;
        private const string InitialisationScene = "Initialisation";

        [Header("Scene objects")]
        [FormerlySerializedAs("objectPool")] [SerializeField] private ObjectPooler objectPooler;
        [SerializeField] private AudioManager audioManager;
        [FormerlySerializedAs("userInterface")] [SerializeField] private UserInterfaceManager userInterfaceManager;
        [SerializeField] private Camera menuCamera;

        [Header("Data")]
        [SerializeField] private StageCatalogue stageCatalogue;
        [SerializeField] private AchievementCatalogue achievementCatalogue;
        [SerializeField] private ThemePalette lightTheme;
        [SerializeField] private ThemePalette darkTheme;
        [SerializeField] private ThemePalette highContrastLightTheme;
        [SerializeField] private ThemePalette highContrastDarkTheme;
        [Tooltip("LevelPlay ads; off until enabled with keys in the asset.")]
        [SerializeField] private AdsSettings adsSettings;

        [Header("Features")]
        [Tooltip("Where the game configuration (levels, holiday, weekly achievement schedule) comes from. Firebase needs Tools > Firebase > Install and the game's Firebase config files.")]
        [SerializeField] private RemoteConfigSource remoteConfigSource = RemoteConfigSource.UnityRemoteConfig;
        [Tooltip("The configuration used until Remote Config has been fetched once. The Editor keeps it in step with the live Remote Config.")]
        [SerializeField] private FallbackConfiguration fallbackConfiguration;
        [Tooltip("Send gameplay events to Firebase Analytics once the player agrees to share usage data. Needs Tools > Firebase > Install and the game's Firebase config files.")]
        [SerializeField] private bool analyticsEnabled = true;
        [SerializeField] private bool achievementsEnabled;
        [SerializeField] private bool dailyBonusEnabled = true;
        [Tooltip("Report achievements to Google Play Games on Android. Needs Window > Google Play Games > Setup and the ids in the AchievementCatalogue.")]
        [SerializeField] private bool playGamesEnabled;
        [SerializeField] private int targetFrameRate = 60;

        [Header("Free credits (Store)")]
        [SerializeField] private int dailyFreeCredits = 250;
        [SerializeField] private int hourlyFreeCredits = 50;
        [Tooltip("Hours between claims of the hourly free credits.")]
        [SerializeField] private float hourlyFreeCreditsInterval = 4;

        private SaveService saveService;
        private EngagementService engagementService;
        private ScreenReaderService screenReader;
        private AdsService ads;
        private AdPassService adPass;
        private PlayGamesAchievements playGames;
        private FirebaseStartup firebase;
        private AnalyticsService analytics;
        private CreditsService credits;
        private ExperienceService experience;
        private AchievementService achievements;
        private LocalisationService localisation;

        /// <summary>Creates, registers and initialises every service in order, then counts the app open.</summary>
        private void Awake()
        {
            Application.targetFrameRate = targetFrameRate;
            DOTween.Init(recycleAllByDefault: false, useSafeMode: true, logBehaviour: LogBehaviour.ErrorsOnly).SetCapacity(TweenCapacity, SequenceCapacity);

            saveService = new SaveService(Application.persistentDataPath);
            localisation = new LocalisationService(saveService);
            var configuration = RemoteConfiguration.LoadCachedConfiguration(remoteConfigSource, fallbackConfiguration != null ? fallbackConfiguration.Configuration : null);
            firebase = new FirebaseStartup();
            analytics = new AnalyticsService(saveService, firebase, analyticsEnabled);
            credits = new CreditsService(saveService);
            ads = new AdsService(adsSettings, credits, saveService);
            adPass = new AdPassService(adsSettings, ads);
            var freeCredits = new FreeCreditsService(saveService, credits, dailyFreeCredits, hourlyFreeCredits, TimeSpan.FromHours(hourlyFreeCreditsInterval));
            experience = new ExperienceService(saveService, configuration.AmountOfExperienceLevels);
            var progress = new ProgressService(saveService, stageCatalogue);
            engagementService = new EngagementService(saveService, () => Time.realtimeSinceStartupAsDouble);
            var accessibility = new AccessibilityService(saveService, SystemAccessibility.Read());
            screenReader = new ScreenReaderService();
            var theme = new ThemeService(lightTheme, darkTheme, highContrastLightTheme, highContrastDarkTheme, saveService, accessibility);
            achievements = new AchievementService(saveService, credits, achievementCatalogue, achievementsEnabled);
            var weeklyAchievements = new WeeklyAchievementService(achievements, engagementService, achievementCatalogue, new ScheduledWeeklyAchievements(configuration.WeeklyAchievements, new RotatingWeeklyAchievements()), AchievementWeeks.GetWeekNumber(DateTime.UtcNow));
            playGames = new PlayGamesAchievements(achievements, achievementCatalogue, playGamesEnabled);

            foreach (var saveable in new ISaveable[] { localisation, credits, freeCredits, ads, experience, progress, engagementService, achievements, weeklyAchievements, audioManager, accessibility, theme, analytics })
            {
                saveService.Register(saveable);
            }

            ServiceLocator.Register(saveService);
            ServiceLocator.Register(localisation);
            ServiceLocator.Register(accessibility);
            ServiceLocator.Register(screenReader);
            ServiceLocator.Register(theme);
            ServiceLocator.Register(credits);
            ServiceLocator.Register(freeCredits);
            ServiceLocator.Register(ads);
            ServiceLocator.Register(adPass);
            ServiceLocator.Register(experience);
            ServiceLocator.Register(progress);
            ServiceLocator.Register(engagementService);
            ServiceLocator.Register(achievements);
            ServiceLocator.Register(weeklyAchievements);
            ServiceLocator.Register(playGames);
            ServiceLocator.Register(analytics);
            ServiceLocator.Register(this);
            ServiceLocator.Register(objectPooler);
            ServiceLocator.Register(audioManager);
            ServiceLocator.Register(userInterfaceManager);
            ServiceLocator.Register(new StageLoader(stageCatalogue, userInterfaceManager, menuCamera, analytics));

            saveService.Load();
            objectPooler.Initialise();
            audioManager.Initialise();
            userInterfaceManager.Initialise();
            engagementService.RecordAppOpen(DateTime.Now);
            engagementService.ResumeSession();
        }

        /// <summary>Starts the background Remote Config fetch and analytics, and shows the start-up popups once the language is loaded; the ads, the ad pass store and Play Games (if enabled) start only once the player has answered SHARE USAGE DATA?.</summary>
        private async void Start()
        {
            RemoteConfiguration.FetchForNextLaunch(remoteConfigSource, firebase);
            analytics.Initialise(credits, experience, achievements);
            await localisation.WaitUntilReadyAsync();
            if (this == null)
            {
                return;
            }
            await userInterfaceManager.ShowStartUpPopUpsAsync(dailyBonusEnabled, StartServicesAfterConsent);
        }

        /// <summary>Starts the ads (with Apple's tracking prompt on iOS, and the usage data answer as LevelPlay's consent), the ad pass store and Play Games sign-in, which come after the usage data question.</summary>
        private void StartServicesAfterConsent()
        {
            if (this == null)
            {
                return;
            }
            ads.SetDataConsent(analytics.IsSharingAllowed);
            analytics.Changed += OnUsageDataAnswerChanged;
            ads.Initialise();
            adPass.Initialise();
            playGames.Initialise();
        }

        /// <summary>Restarts the game as if it had just been launched: destroys the boot objects, and with them every service, then loads the boot scene again.</summary>
        public void Restart()
        {
            DOTween.KillAll();
            Destroy(userInterfaceManager.transform.root.gameObject);
            Destroy(transform.root.gameObject);
            SceneManager.LoadScene(InitialisationScene);
        }

        /// <summary>Saves and pauses the play-time clock when the app goes to the background, and resumes it on return.</summary>
        private void OnApplicationPause(bool paused)
        {
            if (paused)
            {
                engagementService.PauseSession();
                saveService.Save();
            }
            else
            {
                engagementService.ResumeSession();
            }
        }

        /// <summary>Saves on quit (desktop and Editor; mobile relies on the pause save).</summary>
        private void OnApplicationQuit()
        {
            engagementService.PauseSession();
            saveService.Save();
        }

        /// <summary>Passes a changed SHARE USAGE DATA answer (from Settings) on to the ads.</summary>
        private void OnUsageDataAnswerChanged()
        {
            ads.SetDataConsent(analytics.IsSharingAllowed);
        }

        /// <summary>Takes the nodes away from the screen reader and clears the service registry when the boot objects are destroyed.</summary>
        private void OnDestroy()
        {
            if (analytics != null)
            {
                analytics.Changed -= OnUsageDataAnswerChanged;
            }
            screenReader?.Dispose();
            localisation?.Dispose();
            ads?.Dispose();
            adPass?.Dispose();
            playGames?.Dispose();
            analytics?.Dispose();
            ServiceLocator.Reset();
        }
    }
}
