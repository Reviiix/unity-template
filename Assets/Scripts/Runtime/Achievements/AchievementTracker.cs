using System;
using UnityEngine;
using UnityTemplate.Core;
using UnityTemplate.Economy;
using UnityTemplate.Engagement;
using UnityTemplate.Progression;

namespace UnityTemplate.Achievements
{
    /// <summary>Watches levels, app opens, balances and play time and unlocks the matching permanent achievements, and feeds scores, completed stages, experience and play time to the weekly ones.</summary>
    public class AchievementTracker : MonoBehaviour
    {
        private const float PlayTimeCheckIntervalSeconds = 600;
        private const float WeeklyCheckIntervalSeconds = 60;
        private const float OneHourInSeconds = 3600;
        private static readonly (int LevelIndex, Achievement Achievement)[] LevelAchievements =
        {
            (1, Achievement.ReachLevelTwo), (4, Achievement.ReachLevelFive), (9, Achievement.ReachLevelTen),
            (24, Achievement.ReachLevelTwentyFive), (49, Achievement.ReachLevelFifty), (99, Achievement.ReachLevelOneHundred),
        };
        private static readonly (int Opens, Achievement Achievement)[] OpenAchievements =
        {
            (1, Achievement.OpenTheAppOnce), (5, Achievement.OpenTheAppFiveTimes), (10, Achievement.OpenTheAppTenTimes),
            (25, Achievement.OpenTheAppTwentyFiveTimes), (50, Achievement.OpenTheAppFiftyTimes), (100, Achievement.OpenTheAppOneHundredTimes),
        };
        private static readonly (int Hours, Achievement Achievement)[] PlayTimeAchievements =
        {
            (1, Achievement.PlayForOneHour), (5, Achievement.PlayForFiveHours), (10, Achievement.PlayForTenHours),
            (25, Achievement.PlayForTwentyFiveHours), (50, Achievement.PlayForFiftyHours), (100, Achievement.PlayForOneHundredHours),
        };
        private static readonly (long Balance, Achievement Credits, Achievement Premium)[] BalanceAchievements =
        {
            (100, Achievement.OneHundredCredits, Achievement.OneHundredPremiumCredits),
            (250, Achievement.TwoHundredAndFiftyCredits, Achievement.TwoHundredAndFiftyPremiumCredits),
            (500, Achievement.FiveHundredCredits, Achievement.FiveHundredPremiumCredits),
            (1000, Achievement.OneThousandCredits, Achievement.OneThousandPremiumCredits),
            (10000, Achievement.TenThousandCredits, Achievement.TenThousandPremiumCredits),
            (100000, Achievement.OneHundredThousandCredits, Achievement.OneHundredThousandPremiumCredits),
        };
        private AchievementService achievements;
        private ExperienceService experience;
        private CreditsService credits;
        private EngagementService engagement;
        private ProgressService progress;
        private WeeklyAchievementService weekly;

        /// <summary>When achievements are enabled, follows level, balance, experience, score and stage changes.</summary>
        private void OnEnable()
        {
            achievements = ServiceLocator.Get<AchievementService>();
            if (!achievements.IsEnabled) return;

            experience = ServiceLocator.Get<ExperienceService>();
            credits = ServiceLocator.Get<CreditsService>();
            engagement = ServiceLocator.Get<EngagementService>();
            progress = ServiceLocator.Get<ProgressService>();
            weekly = ServiceLocator.Get<WeeklyAchievementService>();
            experience.LevelChanged += OnLevelChanged;
            experience.ExperienceChanged += OnExperienceChanged;
            credits.BalanceChanged += OnBalanceChanged;
            progress.ScoreSubmitted += weekly.RecordScore;
            progress.StageCompleted += weekly.RecordStageCompleted;
        }

        /// <summary>Checks the app-open achievements and starts the play-time checks once every view is listening (Start runs after all OnEnable calls).</summary>
        private void Start()
        {
            if (!achievements.IsEnabled) return;

            foreach (var (opens, achievement) in OpenAchievements)
            {
                if (engagement.TimesOpened >= opens) achievements.Unlock(achievement);
            }
            CheckPlayTimePeriodicallyAsync();
            CheckWeekPeriodicallyAsync();
            UnlockAfterOneHourOfPlayAsync();
        }

        /// <summary>Stops following level and balance changes.</summary>
        private void OnDisable()
        {
            if (!achievements.IsEnabled) return;

            experience.LevelChanged -= OnLevelChanged;
            experience.ExperienceChanged -= OnExperienceChanged;
            credits.BalanceChanged -= OnBalanceChanged;
            progress.ScoreSubmitted -= weekly.RecordScore;
            progress.StageCompleted -= weekly.RecordStageCompleted;
        }

        /// <summary>Moves the weekly achievements on if a new week began while the app was in the background.</summary>
        private void OnApplicationPause(bool paused)
        {
            if (!paused && achievements.IsEnabled) weekly.SetWeek(AchievementWeeks.GetWeekNumber(DateTime.UtcNow));
        }

        /// <summary>Adds experience gained to the week's total.</summary>
        private void OnExperienceChanged(ValueChange change)
        {
            weekly.RecordExperience(change.NewValue - change.OldValue);
        }

        /// <summary>Unlocks every level achievement the new level has reached.</summary>
        private void OnLevelChanged(int levelIndex)
        {
            foreach (var (requiredLevel, achievement) in LevelAchievements)
            {
                if (levelIndex >= requiredLevel) achievements.Unlock(achievement);
            }
        }

        /// <summary>Unlocks the balance achievements the new balance has passed.</summary>
        private void OnBalanceChanged(Currency currency, ValueChange change)
        {
            foreach (var (balance, creditsAchievement, premiumAchievement) in BalanceAchievements)
            {
                if (change.NewValue > balance) achievements.Unlock(currency == Currency.Credits ? creditsAchievement : premiumAchievement);
            }
        }

        /// <summary>Checks total play time against the play-time achievements every ten minutes until destroyed.</summary>
        private async void CheckPlayTimePeriodicallyAsync()
        {
            try
            {
                while (true)
                {
                    var hoursPlayed = engagement.TotalPlayTime.TotalHours;
                    foreach (var (hours, achievement) in PlayTimeAchievements)
                    {
                        if (hoursPlayed >= hours) achievements.Unlock(achievement);
                    }
                    await Awaitable.WaitForSecondsAsync(PlayTimeCheckIntervalSeconds, destroyCancellationToken);
                }
            }
            catch (System.OperationCanceledException)
            {
            }
        }

        /// <summary>Every minute until destroyed, moves the weekly achievements on when a new week begins and checks the week's play time against them.</summary>
        private async void CheckWeekPeriodicallyAsync()
        {
            try
            {
                while (true)
                {
                    weekly.SetWeek(AchievementWeeks.GetWeekNumber(DateTime.UtcNow));
                    weekly.CheckPlayTime();
                    await Awaitable.WaitForSecondsAsync(WeeklyCheckIntervalSeconds, destroyCancellationToken);
                }
            }
            catch (OperationCanceledException)
            {
            }
        }

        /// <summary>Unlocks the one-hour session achievement after an hour of continuous play.</summary>
        private async void UnlockAfterOneHourOfPlayAsync()
        {
            try
            {
                await Awaitable.WaitForSecondsAsync(OneHourInSeconds, destroyCancellationToken);
                achievements.Unlock(Achievement.PlayForOneHourConsecutively);
            }
            catch (System.OperationCanceledException)
            {
            }
        }
    }
}
