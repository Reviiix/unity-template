using System;
using UnityEngine;
using UnityEngine.Serialization;
using UnityTemplate.Localisation;

namespace UnityTemplate.Achievements
{
    /// <summary>One weekly achievement in the AchievementCatalogue's weekly pool: what it asks for, how much, and its premium-credit reward.</summary>
    [Serializable]
    public sealed class WeeklyAchievementDefinition
    {
        [Tooltip("Saved with the player's weekly unlocks and named in the Remote Config schedule; never change it once released.")]
        public string id;
        [Tooltip("The Game string table key of the title, e.g. Weekly.HighScorer.")]
        [FormerlySerializedAs("title")] public string titleKey;
        public WeeklyGoal goal;
        [Tooltip("The score, minutes, experience or stages the goal needs.")]
        public int target;
        [Tooltip("Premium credits paid on unlocking.")]
        public int reward;

        /// <summary>The Game table key of the line shown under the title, such as "Complete {0} stages this week.", which takes the target.</summary>
        public string DescriptionKey => TextKeys.WeeklyGoal(goal.ToString());
    }
}
