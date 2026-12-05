using System;
using UnityEngine;

namespace UnityTemplate.Achievements
{
    /// <summary>One weekly achievement in the AchievementCatalogue's weekly pool: what it asks for, how much, and its premium-credit reward.</summary>
    [Serializable]
    public sealed class WeeklyAchievementDefinition
    {
        [Tooltip("Saved with the player's weekly unlocks and named in the Remote Config schedule; never change it once released.")]
        public string id;
        public string title;
        public WeeklyGoal goal;
        [Tooltip("The score, minutes, experience or stages the goal needs.")]
        public int target;
        [Tooltip("Premium credits paid on unlocking.")]
        public int reward;

        /// <summary>Returns the line shown under the title, such as "Complete 3 stages this week.".</summary>
        public string GetDescription()
        {
            return goal switch
            {
                WeeklyGoal.ScoreInOneStage => $"Score {target} in one stage.",
                WeeklyGoal.PlayMinutes => $"Play for {target} minutes this week.",
                WeeklyGoal.MinutesInOneSitting => $"Play for {target} minutes in one sitting.",
                WeeklyGoal.ExperienceGained => $"Gain {target} experience this week.",
                WeeklyGoal.StagesCompleted => $"Complete {target} stages this week.",
                _ => string.Empty,
            };
        }
    }
}
