using System;
using System.Collections.Generic;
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
    /// <summary>Sends gameplay events to Firebase Analytics, only after the player agrees to share usage data (asked once at start-up, changeable in Settings). Ad storage, ad user data and ad personalisation are always denied.</summary>
    public sealed class AnalyticsService : ISaveable, IDisposable
    {
        private readonly SaveService saveService;
        private readonly FirebaseStartup firebase;
        private readonly bool isEnabled;
        private readonly Action<string, IReadOnlyList<(string Name, object Value)>> send;
        private readonly bool isUsingFirebase;
        private CreditsService credits;
        private ExperienceService experience;
        private AchievementService achievements;
        private bool isFirebaseReady;
        private Task<bool> readyTask;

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

        /// <summary>Creates the service; send replaces Firebase as the event destination (tests pass their own).</summary>
        public AnalyticsService(SaveService saveService, FirebaseStartup firebase, bool isEnabled, Action<string, IReadOnlyList<(string Name, object Value)>> send = null)
        {
            this.saveService = saveService;
            this.firebase = firebase;
            this.isEnabled = isEnabled;
            isUsingFirebase = send == null;
            this.send = send ?? SendToFirebase;
        }

        /// <summary>Follows currency, level and achievement changes, then waits for Firebase and applies the saved consent.</summary>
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
            readyTask = isUsingFirebase ? firebase.WaitUntilReadyAsync() : Task.FromResult(true);
            isFirebaseReady = await readyTask;
            ApplyConsent();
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

        /// <summary>Records the player's answer, applies it to Firebase and saves.</summary>
        public void SetSharingAllowed(bool isAllowed)
        {
            HasAnswered = true;
            IsSharingAllowed = isAllowed;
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
            Send("level_start", ("level_name", StageName(group, stage)));
        }

        /// <summary>Logs that the player left a stage.</summary>
        public void LogStageEnd(int group, int stage)
        {
            Send("level_end", ("level_name", StageName(group, stage)));
        }

        /// <summary>Logs a stage's final score.</summary>
        public void LogScore(int score)
        {
            Send("post_score", ("score", (long)score));
        }

        /// <summary>Restores the consent answer.</summary>
        public void Load(SaveData data)
        {
            HasAnswered = data.usageDataAnswered;
            IsSharingAllowed = data.usageDataAllowed;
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

        /// <summary>Sends an event when analytics is available, Firebase is ready and the player has agreed.</summary>
        private void Send(string eventName, params (string Name, object Value)[] parameters)
        {
            if (!IsAvailable || !isFirebaseReady || !IsSharingAllowed)
            {
                return;
            }
            send(eventName, parameters);
        }

        /// <summary>Turns collection on or off to match the answer; ad-related consent is always denied.</summary>
        private void ApplyConsent()
        {
            if (!IsAvailable || !isFirebaseReady || !isUsingFirebase)
            {
                return;
            }
#if FIREBASE_ANALYTICS && (UNITY_ANDROID || UNITY_IOS || UNITY_EDITOR)
            var isGranted = HasAnswered && IsSharingAllowed;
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
    }
}
