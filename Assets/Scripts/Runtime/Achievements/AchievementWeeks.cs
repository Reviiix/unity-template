using System;

namespace UnityTemplate.Achievements
{
    /// <summary>Numbers the weeks weekly achievements belong to. Each runs from midnight UTC on a Monday, so a week changes at the same moment on every phone.</summary>
    public static class AchievementWeeks
    {
        private const int DaysPerWeek = 7;

        /// <summary>Week zero's first day; it must be a Monday.</summary>
        private static readonly DateTime FirstWeekStart = new(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        /// <summary>Returns the number of the week holding the given UTC time, counting from week zero; a time before week zero (a wrong clock) gets a negative number.</summary>
        public static int GetWeekNumber(DateTime utcTime)
        {
            var days = (long)Math.Floor((utcTime - FirstWeekStart).TotalDays);
            return (int)Math.Floor(days / (double)DaysPerWeek);
        }
    }
}
