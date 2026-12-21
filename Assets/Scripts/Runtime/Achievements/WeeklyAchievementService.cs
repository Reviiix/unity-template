using System;
using System.Collections.Generic;
using UnityTemplate.Core;
using UnityTemplate.Engagement;

namespace UnityTemplate.Achievements
{
    /// <summary>Keeps this week's achievements: chooses them from the catalogue's weekly pool, counts the week's progress, unlocks them through AchievementService and starts again, all locked, each Monday (UTC).</summary>
    public sealed class WeeklyAchievementService : ISaveable
    {
        private const double SecondsPerMinute = 60;

        private readonly AchievementService achievements;
        private readonly EngagementService engagement;
        private readonly AchievementCatalogue catalogue;
        private readonly IWeeklyAchievementSource source;
        private readonly List<WeeklyAchievementDefinition> chosen;
        private readonly List<AchievementInfo> weeklyAchievements;
        private readonly HashSet<string> unlocked = new();
        private long experienceGained;
        private int stagesCompleted;
        private TimeSpan playTimeAtWeekStart;

        public int WeekNumber { get; private set; }
        public IReadOnlyList<AchievementInfo> Achievements => weeklyAchievements;

        /// <summary>Raised when a new week brings new achievements.</summary>
        public event Action WeekChanged;

        /// <summary>Chooses the given week's achievements; they unlock only while AchievementService is enabled.</summary>
        public WeeklyAchievementService(AchievementService achievements, EngagementService engagement, AchievementCatalogue catalogue, IWeeklyAchievementSource source, int weekNumber)
        {
            this.achievements = achievements;
            this.engagement = engagement;
            this.catalogue = catalogue;
            this.source = source;
            chosen = new List<WeeklyAchievementDefinition>(catalogue.WeeklyCount);
            weeklyAchievements = new List<AchievementInfo>(catalogue.WeeklyCount);
            WeekNumber = weekNumber;
            ChooseAchievements();
        }

        /// <summary>Moves on to the given week if it has changed: new achievements, all locked, and progress from zero.</summary>
        public void SetWeek(int weekNumber)
        {
            if (weekNumber == WeekNumber) return;

            WeekNumber = weekNumber;
            ChooseAchievements();
            StartWeek(engagement.TotalPlayTime);
            WeekChanged?.Invoke();
        }

        /// <summary>Checks a stage's final score against the score goals.</summary>
        public void RecordScore(int score)
        {
            CheckGoal(WeeklyGoal.ScoreInOneStage, score);
        }

        /// <summary>Adds experience gained to the week's total.</summary>
        public void RecordExperience(long amount)
        {
            if (amount <= 0) return;

            experienceGained += amount;
            CheckGoal(WeeklyGoal.ExperienceGained, experienceGained);
        }

        /// <summary>Counts a completed stage.</summary>
        public void RecordStageCompleted()
        {
            stagesCompleted++;
            CheckGoal(WeeklyGoal.StagesCompleted, stagesCompleted);
        }

        /// <summary>Checks the week's play time and this sitting's against the time goals.</summary>
        public void CheckPlayTime()
        {
            CheckGoal(WeeklyGoal.PlayMinutes, (long)((engagement.TotalPlayTime - playTimeAtWeekStart).TotalSeconds / SecondsPerMinute));
            CheckGoal(WeeklyGoal.MinutesInOneSitting, (long)(engagement.SessionPlayTime.TotalSeconds / SecondsPerMinute));
        }

        /// <summary>Unlocks one of this week's achievements whatever its progress, pays its reward and announces it (the cheat page uses this); ignored when achievements are disabled, the key isn't this week's or it is already unlocked.</summary>
        public void Unlock(string key)
        {
            if (!achievements.IsEnabled || unlocked.Contains(key))
            {
                return;
            }

            var index = chosen.FindIndex(definition => definition.id == key);
            if (index >= 0)
            {
                UnlockAt(index);
            }
        }

        /// <summary>Restores the week's unlocks and progress if the save is from this week; otherwise starts the week afresh.</summary>
        public void Load(SaveData data)
        {
            if (data.weeklyAchievementsWeek != WeekNumber)
            {
                StartWeek(TimeSpan.FromTicks(data.totalPlayTimeTicks));
                return;
            }

            unlocked.Clear();
            foreach (var id in data.unlockedWeeklyAchievements) unlocked.Add(id);
            experienceGained = data.weeklyExperienceGained;
            stagesCompleted = data.weeklyStagesCompleted;
            playTimeAtWeekStart = TimeSpan.FromTicks(data.weeklyPlayTimeStartTicks);
            RefreshUnlockedFlags();
        }

        /// <summary>Writes the week, its unlocks and its progress.</summary>
        public void Save(SaveData data)
        {
            data.weeklyAchievementsWeek = WeekNumber;
            var ids = new string[unlocked.Count];
            var index = 0;
            foreach (var id in unlocked) ids[index++] = id;
            data.unlockedWeeklyAchievements = ids;
            data.weeklyExperienceGained = experienceGained;
            data.weeklyStagesCompleted = stagesCompleted;
            data.weeklyPlayTimeStartTicks = playTimeAtWeekStart.Ticks;
        }

        /// <summary>Chooses the week's achievements and builds their runtime entries.</summary>
        private void ChooseAchievements()
        {
            source.Choose(WeekNumber, catalogue.WeeklyPool, catalogue.WeeklyCount, chosen);
            weeklyAchievements.Clear();
            foreach (var definition in chosen)
            {
                weeklyAchievements.Add(new AchievementInfo(definition.id, definition.titleKey, definition.DescriptionKey, definition.target, definition.reward, catalogue.WeeklyAchievementIcon));
            }
        }

        /// <summary>Clears the week's unlocks and progress, counting play time from the given total.</summary>
        private void StartWeek(TimeSpan totalPlayTime)
        {
            unlocked.Clear();
            experienceGained = 0;
            stagesCompleted = 0;
            playTimeAtWeekStart = totalPlayTime;
            RefreshUnlockedFlags();
        }

        /// <summary>Unlocks every locked achievement this week whose goal matches and whose target the progress has reached.</summary>
        private void CheckGoal(WeeklyGoal goal, long progress)
        {
            if (!achievements.IsEnabled) return;

            for (var index = 0; index < chosen.Count; index++)
            {
                var definition = chosen[index];
                if (definition.goal != goal || progress < definition.target || unlocked.Contains(definition.id)) continue;

                UnlockAt(index);
            }
        }

        /// <summary>Marks the week's achievement at this index unlocked and pays its reward.</summary>
        private void UnlockAt(int index)
        {
            unlocked.Add(chosen[index].id);
            weeklyAchievements[index].IsUnlocked = true;
            achievements.Reward(weeklyAchievements[index]);
        }

        /// <summary>Copies the unlock state onto each of this week's achievements.</summary>
        private void RefreshUnlockedFlags()
        {
            foreach (var info in weeklyAchievements) info.IsUnlocked = unlocked.Contains(info.Key);
        }
    }
}
