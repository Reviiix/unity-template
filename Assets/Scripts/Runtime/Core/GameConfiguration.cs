using System;
using UnityTemplate.Achievements;

namespace UnityTemplate.Core
{
    /// <summary>Remotely tunable settings; field names must match the JSON keys of the "Configuration" entry in the Remote Config dashboard.</summary>
    [Serializable]
    public class GameConfiguration
    {
        private const int MaximumExperienceLevels = 200;

        public string Holiday = "None";
        public int AmountOfExperienceLevels = 50;
        public WeeklyAchievementSchedule WeeklyAchievements = new();

        public bool IsValid => AmountOfExperienceLevels is > 0 and <= MaximumExperienceLevels && WeeklyAchievements != null;
    }
}
