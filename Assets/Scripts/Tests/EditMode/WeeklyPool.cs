using UnityTemplate.Achievements;

namespace UnityTemplate.Tests
{
    /// <summary>Builds weekly achievement definitions for tests.</summary>
    public static class WeeklyPool
    {
        /// <summary>Returns a definition with the given id, goal, target and reward.</summary>
        public static WeeklyAchievementDefinition Create(string id, WeeklyGoal goal = WeeklyGoal.StagesCompleted, int target = 1, int reward = 0)
        {
            return new WeeklyAchievementDefinition { id = id, titleKey = id, goal = goal, target = target, reward = reward };
        }

        /// <summary>Returns definitions named weekly-a, weekly-b and so on.</summary>
        public static WeeklyAchievementDefinition[] CreateLettered(int count)
        {
            var pool = new WeeklyAchievementDefinition[count];
            for (var index = 0; index < count; index++) pool[index] = Create("weekly-" + (char)('a' + index));
            return pool;
        }
    }
}
