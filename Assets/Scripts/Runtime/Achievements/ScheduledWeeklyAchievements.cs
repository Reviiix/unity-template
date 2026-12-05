using System.Collections.Generic;

namespace UnityTemplate.Achievements
{
    /// <summary>Chooses each week's achievements from the Remote Config schedule, taking the ids it names that are in the pool, and fills any week it leaves short, or doesn't cover, from the rotation.</summary>
    public sealed class ScheduledWeeklyAchievements : IWeeklyAchievementSource
    {
        private readonly WeeklyAchievementSchedule schedule;
        private readonly IWeeklyAchievementSource fallback;
        private readonly List<WeeklyAchievementDefinition> fallbackChoice = new();

        /// <summary>Uses the schedule (an empty one when null) and the given source for weeks it leaves short.</summary>
        public ScheduledWeeklyAchievements(WeeklyAchievementSchedule schedule, IWeeklyAchievementSource fallback)
        {
            this.schedule = schedule ?? new WeeklyAchievementSchedule();
            this.fallback = fallback;
        }

        /// <summary>Takes the scheduled ids for the week in order, skipping unknown and repeated ones, then tops the week up from the fallback.</summary>
        public void Choose(int weekNumber, IReadOnlyList<WeeklyAchievementDefinition> pool, int count, List<WeeklyAchievementDefinition> chosen)
        {
            chosen.Clear();
            foreach (var id in schedule.GetIds(weekNumber))
            {
                if (chosen.Count >= count) break;

                var achievement = Find(pool, id);
                if (achievement != null && !chosen.Contains(achievement)) chosen.Add(achievement);
            }
            if (chosen.Count >= count) return;

            fallback.Choose(weekNumber, pool, pool.Count, fallbackChoice);
            foreach (var achievement in fallbackChoice)
            {
                if (chosen.Count >= count) break;

                if (!chosen.Contains(achievement)) chosen.Add(achievement);
            }
        }

        /// <summary>Returns the pool's achievement with the given id, or null.</summary>
        private static WeeklyAchievementDefinition Find(IReadOnlyList<WeeklyAchievementDefinition> pool, string id)
        {
            for (var index = 0; index < pool.Count; index++)
            {
                if (pool[index].id == id) return pool[index];
            }
            return null;
        }
    }
}
