using System.Collections.Generic;

namespace UnityTemplate.Achievements
{
    /// <summary>Chooses each week's achievements on the phone: the same ones on every phone in the same week, stepping through the pool so a week rarely repeats the last.</summary>
    public sealed class RotatingWeeklyAchievements : IWeeklyAchievementSource
    {
        /// <summary>A prime step through the pool, so consecutive weeks start in different places and every achievement comes round in turn.</summary>
        private const int WeekStride = 7;

        /// <summary>Takes neighbouring achievements from a place in the pool that moves on each week, wrapping round its end.</summary>
        public void Choose(int weekNumber, IReadOnlyList<WeeklyAchievementDefinition> pool, int count, List<WeeklyAchievementDefinition> chosen)
        {
            chosen.Clear();
            var poolSize = pool.Count;
            if (poolSize == 0) return;

            var first = GetPositiveRemainder((long)weekNumber * WeekStride, poolSize);
            var takeCount = count < poolSize ? count : poolSize;
            for (var offset = 0; offset < takeCount; offset++)
            {
                chosen.Add(pool[(first + offset) % poolSize]);
            }
        }

        /// <summary>Returns the remainder of a division from zero up to the divisor, even for a negative number.</summary>
        private static int GetPositiveRemainder(long number, int divisor)
        {
            var remainder = (int)(number % divisor);
            return remainder < 0 ? remainder + divisor : remainder;
        }
    }
}
