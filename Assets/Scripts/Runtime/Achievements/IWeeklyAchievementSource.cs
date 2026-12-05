using System.Collections.Generic;

namespace UnityTemplate.Achievements
{
    /// <summary>Chooses a week's achievements from the weekly pool.</summary>
    public interface IWeeklyAchievementSource
    {
        /// <summary>Fills the list with the given week's achievements from the pool: at most the given count, none twice.</summary>
        void Choose(int weekNumber, IReadOnlyList<WeeklyAchievementDefinition> pool, int count, List<WeeklyAchievementDefinition> chosen);
    }
}
