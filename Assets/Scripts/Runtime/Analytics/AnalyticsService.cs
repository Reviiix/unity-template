using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using UnityTemplate.Achievements;
using UnityTemplate.Core;
using UnityTemplate.Economy;
using UnityTemplate.Progression;
#if FIREBASE_ANALYTICS && (UNITY_ANDROID || UNITY_IOS || UNITY_EDITOR)
using Firebase.Analytics;
#endif

namespace UnityTemplate.Analytics
{
    /// <summary>Sends gameplay events and the player's statistics (as user properties) to Firebase Analytics, and turns on Crashlytics crash reports (CrashReporting), only after the player agrees to share usage data (asked once at start-up, changeable in Settings). Ad storage, ad user data and ad personalisation are always denied.</summary>
    public sealed class AnalyticsService : ISaveable, IDisposable
    {
        private const string CrashStageKey = "stage";
        private const string NoStage = "none";
        private readonly SaveService saveService;
        private readonly FirebaseStartup firebase;
        private readonly bool isEnabled;
        private readonly Action<string, IReadOnlyList<(string Name, object Value)>> send;
        private readonly Action<string, string> setUserProperty;
        private readonly Dictionary<string, string> sentUserProperties = new();
        private readonly bool isUsingFirebase;
        private CreditsService credits;
        private ExperienceService experience;
        private AchievementService achievements;
        private bool isFirebaseReady;
        private Task<bool> readyTask;
        private SaveData latestData;

        public event Action Changed;

        public static bool IsInstalled =>
#if FIREBASE_ANALYTICS
            true;
#else
            false;
#endif

        /// <summary>True when analytics is switched on in GameInitialiser and Firebase Analytics is installed.</summary>
        public bool IsAvailable => isEnabled && IsInstalled;
        public bool HasAnswered { get; private set; }
        public bool IsSharingAllowed { get; private set; }
        public bool ShouldAskForConsent => IsAvailable && !HasAnswered;

        /// <summary>Creates the service; send and setUserProperty replace Firebase as the destination of events and user properties (tests pass their own).</summary>
        public AnalyticsService(SaveService saveService, FirebaseStartup firebase, bool isEnabled, Action<string, IReadOnlyList<(string Name, object Value)>> send = null, Action<string, string> setUserProperty = null)
        {
            this.saveService = saveService;
            this.firebase = firebase;
            this.isEnabled = isEnabled;
            isUsingFirebase = send == null;
            this.send = send ?? SendToFirebase;
            this.setUserProperty = setUserProperty ?? SetUserPropertyInFirebase;
        }

        /// <summary>Follows currency, level and achievement changes and every save, then waits for Firebase, applies the saved consent and sends the player's statistics.</summary>
        public async void Initialise(CreditsService creditsService, ExperienceService experienceService, AchievementService achievementService)
        {
            if (!IsAvailable)
            {
                return;
            }
            credits = creditsService;
            experience = experienceService;
            achievements = achievementService;
            if (credits != null)
            {
                credits.BalanceChanged += OnBalanceChanged;
            }
            if (experience != null)
            {
                experience.LevelChanged += OnLevelChanged;
            }
            if (achievements != null)
            {
                achievements.AchievementUnlocked += OnAchievementUnlocked;
            }
            saveService.Saved += OnSaved;
            readyTask = isUsingFirebase ? firebase.WaitUntilReadyAsync() : Task.FromResult(true);
            isFirebaseReady = await readyTask;
            ApplyConsent();
            SendUserProperties();
        }

        /// <summary>Returns true when the player should be asked to share usage data: analytics is on, they haven't answered and Firebase can run, so a project without its Firebase config files never asks.</summary>
        public async Task<bool> ShouldAskForConsentAsync()
        {
            if (!ShouldAskForConsent || readyTask == null)
            {
                return false;
            }
            return await readyTask && !HasAnswered;
        }

        /// <summary>Records the player's answer, applies it to Firebase and saves (which sends the statistics if they agreed).</summary>
        public void SetSharingAllowed(bool isAllowed)
        {
            HasAnswered = true;
            IsSharingAllowed = isAllowed;
            if (!isAllowed)
            {
                // Agreeing again later sends every statistic afresh.
                sentUserProperties.Clear();
            }
            ApplyConsent();
            saveService.Save();
            Changed?.Invoke();
        }

        /// <summary>Logs that a menu came on screen.</summary>
        public void LogScreen(string screenName)
        {
            Send("screen_view", ("screen_name", screenName), ("screen_class", screenName));
        }

        /// <summary>Logs that a stage started.</summary>
        public void LogStageStart(int group, int stage)
        {
            var stageName = StageName(group, stage);
            Send("level_start", ("level_name", stageName));
            SetCrashKey(CrashStageKey, stageName);
        }

        /// <summary>Logs that the player left a stage.</summary>
        public void LogStageEnd(int group, int stage)
        {
            Send("level_end", ("level_name", StageName(group, stage)));
            SetCrashKey(CrashStageKey, NoStage);
        }

        /// <summary>Logs a stage's final score.</summary>
        public void LogScore(int score)
        {
            Send("post_score", ("score", (long)score));
        }

        /// <summary>Restores the consent answer and keeps the loaded statistics to send once Firebase is ready.</summary>
        public void Load(SaveData data)
        {
            HasAnswered = data.usageDataAnswered;
            IsSharingAllowed = data.usageDataAllowed;
            latestData = data;
        }

        /// <summary>Writes the consent answer.</summary>
        public void Save(SaveData data)
        {
            data.usageDataAnswered = HasAnswered;
            data.usageDataAllowed = IsSharingAllowed;
        }

        /// <summary>Stops following the other services.</summary>
        public void Dispose()
        {
            if (credits != null)
            {
                credits.BalanceChanged -= OnBalanceChanged;
            }
            if (experience != null)
            {
                experience.LevelChanged -= OnLevelChanged;
            }
            if (achievements != null)
            {
                achievements.AchievementUnlocked -= OnAchievementUnlocked;
            }
            saveService.Saved -= OnSaved;
        }

        /// <summary>Names a stage by its group and stage numbers, e.g. 0-2, as StagePlayCheck does.</summary>
        private static string StageName(int group, int stage)
        {
            return $"{group}-{stage}";
        }

        /// <summary>Logs currency earned or spent.</summary>
        private void OnBalanceChanged(Currency currency, ValueChange change)
        {
            var amount = change.NewValue - change.OldValue;
            if (amount == 0)
            {
                return;
            }
            var eventName = amount > 0 ? "earn_virtual_currency" : "spend_virtual_currency";
            Send(eventName, ("virtual_currency_name", currency.ToString()), ("value", Math.Abs(amount)));
        }

        /// <summary>Logs a new experience level.</summary>
        private void OnLevelChanged(int level)
        {
            Send("level_up", ("level", (long)level));
        }

        /// <summary>Logs an unlocked achievement.</summary>
        private void OnAchievementUnlocked(AchievementInfo achievement)
        {
            Send("unlock_achievement", ("achievement_id", achievement.Id.ToString()));
        }

        /// <summary>Keeps the statistics from the save that just happened and sends any that changed.</summary>
        private void OnSaved(SaveData data)
        {
            latestData = data;
            SendUserProperties();
        }

        /// <summary>Sends the player's statistics as user properties when analytics is available, Firebase is ready and the player has agreed; a property is only sent again when its value changes. Names are at most 24 characters and values at most 36, Google Analytics' limits.</summary>
        private void SendUserProperties()
        {
            if (!IsAvailable || !isFirebaseReady || !IsSharingAllowed || latestData == null)
            {
                return;
            }
            var stagesCompleted = 0;
            var stageStars = 0;
            foreach (var rating in latestData.stageRatings ?? Array.Empty<int>())
            {
                if (rating > 0)
                {
                    stagesCompleted++;
                    stageStars += rating;
                }
            }
            if (experience != null)
            {
                SetUserProperty("experience_level", experience.CurrentLevel + 1);
            }
            SetUserProperty("total_experience", latestData.totalExperience);
            SetUserProperty("times_opened", latestData.timesOpened);
            SetUserProperty("play_time_minutes", (long)TimeSpan.FromTicks(latestData.totalPlayTimeTicks).TotalMinutes);
            SetUserProperty("high_score", latestData.highScore);
            SetUserProperty("stages_completed", stagesCompleted);
            SetUserProperty("stage_stars", stageStars);
            SetUserProperty("achievements_unlocked", latestData.unlockedAchievements?.Length ?? 0);
            SetUserProperty("daily_streak", latestData.dailyBonusStreak);
            SetUserProperty("credits", latestData.credits);
            SetUserProperty("premium_credits", latestData.premiumCredits);
            SetUserProperty("ads_removed", latestData.adsRemoved ? "true" : "false");
        }

        /// <summary>Sends one user property as a whole number.</summary>
        private void SetUserProperty(string name, long value)
        {
            SetUserProperty(name, value.ToString(CultureInfo.InvariantCulture));
        }

        /// <summary>Sends one user property unless it was already sent with this value.</summary>
        private void SetUserProperty(string name, string value)
        {
            if (sentUserProperties.TryGetValue(name, out var sentValue) && sentValue == value)
            {
                return;
            }
            sentUserProperties[name] = value;
            setUserProperty(name, value);
        }

        /// <summary>Sends an event when analytics is available, Firebase is ready and the player has agreed, and adds it to the crash report trail.</summary>
        private void Send(string eventName, params (string Name, object Value)[] parameters)
        {
            if (!IsAvailable || !isFirebaseReady || !IsSharingAllowed)
            {
                return;
            }
            send(eventName, parameters);
            if (isUsingFirebase)
            {
                CrashReporting.Log(parameters.Length > 0 ? $"{eventName} {parameters[0].Value}" : eventName);
            }
        }

        /// <summary>Sets a value shown with later crash reports, under the same conditions as sending an event.</summary>
        private void SetCrashKey(string key, string value)
        {
            if (!IsAvailable || !isFirebaseReady || !IsSharingAllowed || !isUsingFirebase)
            {
                return;
            }
            CrashReporting.SetKey(key, value);
        }

        /// <summary>Turns analytics collection and crash reports on or off to match the answer, and once the player has said no, throws away crash reports held from while they weren't sharing; ad-related consent is always denied.</summary>
        private void ApplyConsent()
        {
            if (!IsAvailable || !isFirebaseReady || !isUsingFirebase)
            {
                return;
            }
            var isGranted = HasAnswered && IsSharingAllowed;
            CrashReporting.SetCollectionEnabled(isGranted);
            if (HasAnswered && !IsSharingAllowed)
            {
                CrashReporting.DeleteUnsentReports();
            }
#if FIREBASE_ANALYTICS && (UNITY_ANDROID || UNITY_IOS || UNITY_EDITOR)
            FirebaseAnalytics.SetConsent(new Dictionary<ConsentType, ConsentStatus>
            {
                { ConsentType.AnalyticsStorage, isGranted ? ConsentStatus.Granted : ConsentStatus.Denied },
                { ConsentType.AdStorage, ConsentStatus.Denied },
                { ConsentType.AdUserData, ConsentStatus.Denied },
                { ConsentType.AdPersonalization, ConsentStatus.Denied },
            });
            FirebaseAnalytics.SetAnalyticsCollectionEnabled(isGranted);
#endif
        }

        /// <summary>Sends an event to Firebase Analytics.</summary>
        private static void SendToFirebase(string eventName, IReadOnlyList<(string Name, object Value)> parameters)
        {
#if FIREBASE_ANALYTICS && (UNITY_ANDROID || UNITY_IOS || UNITY_EDITOR)
            var firebaseParameters = new Parameter[parameters.Count];
            for (var i = 0; i < parameters.Count; i++)
            {
                var (name, value) = parameters[i];
                firebaseParameters[i] = value switch
                {
                    long number => new Parameter(name, number),
                    double number => new Parameter(name, number),
                    _ => new Parameter(name, value?.ToString() ?? string.Empty),
                };
            }
            FirebaseAnalytics.LogEvent(eventName, firebaseParameters);
#endif
        }

        /// <summary>Sets a user property in Firebase Analytics.</summary>
        private static void SetUserPropertyInFirebase(string name, string value)
        {
#if FIREBASE_ANALYTICS && (UNITY_ANDROID || UNITY_IOS || UNITY_EDITOR)
            FirebaseAnalytics.SetUserProperty(name, value);
#endif
        }
    }
}
