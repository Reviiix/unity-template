using System.Collections.Generic;
using UnityTemplate.Achievements;
using UnityTemplate.Localisation;

namespace UnityTemplate.Debugging
{
    /// <summary>The achievements the cheat page can unlock: every locked permanent one, then this week's locked ones, with a label for each, or one label saying why there are none.</summary>
    public sealed class UnlockableAchievements
    {
        private readonly AchievementService achievements;
        private readonly WeeklyAchievementService weeklyAchievements;
        private readonly ITextSource texts;
        private readonly List<AchievementInfo> locked = new();
        private readonly List<string> labels = new();

        public IReadOnlyList<string> Labels => labels;
        public bool CanUnlock => locked.Count > 0;

        public UnlockableAchievements(AchievementService achievements, WeeklyAchievementService weeklyAchievements, ITextSource texts)
        {
            this.achievements = achievements;
            this.weeklyAchievements = weeklyAchievements;
            this.texts = texts;
        }

        /// <summary>Lists the achievements that are still locked; none while achievements are disabled, since they can't be unlocked then.</summary>
        public void Refresh()
        {
            locked.Clear();
            labels.Clear();
            if (!achievements.IsEnabled)
            {
                labels.Add(texts.Get(TextKeys.CheatsAchievementsOff));
                return;
            }

            foreach (var achievement in achievements.PermanentAchievements)
            {
                AddIfLocked(achievement, achievement.GetTitle(texts));
            }
            foreach (var achievement in weeklyAchievements.Achievements)
            {
                AddIfLocked(achievement, texts.Get(TextKeys.CheatsWeeklyAchievement, achievement.GetTitle(texts)));
            }
            if (locked.Count == 0)
            {
                labels.Add(texts.Get(TextKeys.CheatsAllUnlocked));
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
