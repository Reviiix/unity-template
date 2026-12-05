using System;
using System.Globalization;
using UnityEngine;

namespace UnityTemplate.Achievements
{
    /// <summary>Which achievements chosen weeks have, set in Remote Config as <c>"WeeklyAchievements":{"weeks":[{"start":"2026-12-07","ids":["weekly-score-250","weekly-play-30","weekly-stages-3"]}]}</c>: each start is that week's Monday (UTC) and each id is one from the weekly pool.</summary>
    [Serializable]
    public sealed class WeeklyAchievementSchedule
    {
        private const string StartFormat = "yyyy-MM-dd";

        [SerializeField] private WeeklyAchievementWeek[] weeks = Array.Empty<WeeklyAchievementWeek>();

        /// <summary>Returns the ids set for the given week, or none when the schedule doesn't cover it; a start that isn't a valid date is skipped.</summary>
        public string[] GetIds(int weekNumber)
        {
            if (weeks == null) return Array.Empty<string>();

            foreach (var week in weeks)
            {
                if (week?.ids != null && DateTime.TryParseExact(week.start, StartFormat, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var start)
                    && AchievementWeeks.GetWeekNumber(start) == weekNumber)
                {
                    return week.ids;
                }
            }
            return Array.Empty<string>();
        }

        /// <summary>One week of a schedule: its Monday and its achievement ids; fields are lower case to match the JSON.</summary>
        [Serializable]
        private sealed class WeeklyAchievementWeek
        {
            public string start;
            public string[] ids;
        }
    }
}
