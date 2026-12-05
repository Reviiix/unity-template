using System;
using System.Collections.Generic;
using UnityTemplate.Core;
using UnityTemplate.Economy;

namespace UnityTemplate.Achievements
{
    /// <summary>Holds the permanent achievements, unlocks them and saves them by id, and pays and announces every unlock, weekly ones (WeeklyAchievementService) included.</summary>
    public class AchievementService : ISaveable
    {
        private readonly SaveService saveService;
        private readonly CreditsService credits;
        private readonly List<PermanentAchievementInfo> permanentAchievements = new();
        private readonly HashSet<Achievement> unlocked = new();

        public bool IsEnabled { get; }
        public IReadOnlyList<PermanentAchievementInfo> PermanentAchievements => permanentAchievements;

        public event Action<AchievementInfo> AchievementUnlocked;

        /// <summary>Builds the permanent list; when the feature is disabled the list still exists but nothing can be unlocked.</summary>
        public AchievementService(SaveService saveService, CreditsService credits, AchievementCatalogue catalogue, bool isEnabled)
        {
            this.saveService = saveService;
            this.credits = credits;
            IsEnabled = isEnabled;

            foreach (var definition in catalogue.PermanentAchievements)
            {
                permanentAchievements.Add(new PermanentAchievementInfo(definition.achievement, definition.description, definition.reward, definition.icon));
            }
        }

        /// <summary>Unlocks an achievement once, pays its reward and announces it; ignored when the feature is disabled.</summary>
        public void Unlock(Achievement achievement)
        {
            if (!IsEnabled || unlocked.Contains(achievement)) return;

            var info = Find(achievement);
            if (info == null) return;

            unlocked.Add(achievement);
            info.IsUnlocked = true;
            Reward(info);
        }

        /// <summary>Pays an achievement's reward, announces it and saves; the caller has already marked it unlocked.</summary>
        internal void Reward(AchievementInfo info)
        {
            credits.Add(Currency.PremiumCredits, info.Reward);
            AchievementUnlocked?.Invoke(info);
            saveService.Save();
        }

        /// <summary>Sums the rewards of a list, optionally only of its unlocked achievements.</summary>
        public static int GetTotalReward(IReadOnlyList<AchievementInfo> achievements, bool unlockedOnly)
        {
            var total = 0;
            foreach (var achievement in achievements)
            {
                if (!unlockedOnly || achievement.IsUnlocked) total += achievement.Reward;
            }
            return total;
        }

        /// <summary>Counts a list's achievements, optionally only the unlocked ones.</summary>
        public static int GetCount(IReadOnlyList<AchievementInfo> achievements, bool unlockedOnly)
        {
            if (!unlockedOnly) return achievements.Count;

            var count = 0;
            foreach (var achievement in achievements)
            {
                if (achievement.IsUnlocked) count++;
            }
            return count;
        }

        /// <summary>Restores unlocked achievements by id; unknown ids from older versions are ignored.</summary>
        public void Load(SaveData data)
        {
            unlocked.Clear();
            foreach (var id in data.unlockedAchievements)
            {
                if (Enum.TryParse<Achievement>(id, out var achievement)) unlocked.Add(achievement);
            }
            RefreshUnlockedFlags();
        }

        /// <summary>Writes the ids of every unlocked achievement.</summary>
        public void Save(SaveData data)
        {
            var ids = new string[unlocked.Count];
            var i = 0;
            foreach (var achievement in unlocked) ids[i++] = achievement.ToString();
            data.unlockedAchievements = ids;
        }

        /// <summary>Returns the permanent achievement with this id, or null.</summary>
        private PermanentAchievementInfo Find(Achievement achievement)
        {
            foreach (var info in permanentAchievements) if (info.Id == achievement) return info;
            return null;
        }

        /// <summary>Copies the saved unlock state onto each permanent achievement.</summary>
        private void RefreshUnlockedFlags()
        {
            foreach (var info in permanentAchievements) info.IsUnlocked = unlocked.Contains(info.Id);
        }
    }
}
