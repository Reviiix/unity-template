using System.Collections.Generic;
using UnityTemplate.Core;

namespace UnityTemplate.Achievements
{
    /// <summary>Lists this week's achievements in the statistics menu, rebuilding the rows when a new week begins.</summary>
    public class WeeklyAchievementListDisplay : AchievementListDisplay
    {
        private WeeklyAchievementService weekly;

        protected override IReadOnlyList<AchievementInfo> ListedAchievements => Weekly.Achievements;

        private WeeklyAchievementService Weekly => weekly ??= ServiceLocator.Get<WeeklyAchievementService>();

        /// <summary>Also listens for a new week.</summary>
        protected override void OnEnable()
        {
            base.OnEnable();
            Weekly.WeekChanged += RebuildRows;
        }

        /// <summary>Stops listening for a new week.</summary>
        protected override void OnDisable()
        {
            base.OnDisable();
            Weekly.WeekChanged -= RebuildRows;
        }
    }
}
