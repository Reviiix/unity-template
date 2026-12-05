using System.Collections.Generic;
using UnityTemplate.Achievements;

namespace UnityTemplate.Debugging
{
    /// <summary>The achievements the cheat page can unlock: every locked permanent one, then this week's locked ones, with a label for each, or one label saying why there are none.</summary>
    public sealed class UnlockableAchievements
    {
        public const string WeeklyPrefix = "Weekly: ";
        public const string AchievementsOffLabel = "Achievements are off";
        public const string AllUnlockedLabel = "All unlocked";

        private readonly AchievementService achievements;
        private readonly WeeklyAchievementService weeklyAchievements;
        private readonly List<AchievementInfo> locked = new();
        private readonly List<string> labels = new();

        public IReadOnlyList<string> Labels => labels;
        public bool CanUnlock => locked.Count > 0;

        public UnlockableAchievements(AchievementService achievements, WeeklyAchievementService weeklyAchievements)
        {
            this.achievements = achievements;
            this.weeklyAchievements = weeklyAchievements;
        }

        /// <summary>Lists the achievements that are still locked; none while achievements are disabled, since they can't be unlocked then.</summary>
        public void Refresh()
        {
            locked.Clear();
            labels.Clear();
            if (!achievements.IsEnabled)
            {
                labels.Add(AchievementsOffLabel);
                return;
            }

            foreach (var achievement in achievements.PermanentAchievements)
            {
                AddIfLocked(achievement, achievement.Title);
            }
            foreach (var achievement in weeklyAchievements.Achievements)
            {
                AddIfLocked(achievement, WeeklyPrefix + achievement.Title);
            }
            if (locked.Count == 0)
            {
                labels.Add(AllUnlockedLabel);
            }
        }

        /// <summary>Unlocks the listed achievement at this index, which pays its reward, then lists the rest again; returns its label, or null for an index that isn't listed.</summary>
        public string Unlock(int index)
        {
            if (index < 0 || index >= locked.Count)
            {
                return null;
            }

            var achievement = locked[index];
            var label = labels[index];
            if (achievement is PermanentAchievementInfo permanent)
            {
                achievements.Unlock(permanent.Id);
            }
            else
            {
                weeklyAchievements.Unlock(achievement.Key);
            }
            Refresh();
            return label;
        }

        private void AddIfLocked(AchievementInfo achievement, string label)
        {
            if (achievement.IsUnlocked)
            {
                return;
            }

            locked.Add(achievement);
            labels.Add(label);
        }
    }
}
