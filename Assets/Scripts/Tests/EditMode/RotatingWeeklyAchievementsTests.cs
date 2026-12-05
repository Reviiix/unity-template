using System.Collections.Generic;
using NUnit.Framework;
using UnityTemplate.Achievements;

namespace UnityTemplate.Tests
{
    /// <summary>Checks the on-phone rotation of weekly achievements.</summary>
    public class RotatingWeeklyAchievementsTests
    {
        private readonly RotatingWeeklyAchievements rotation = new();
        private readonly List<WeeklyAchievementDefinition> chosen = new();

        [Test]
        public void TheSameWeekAlwaysGetsTheSameAchievements()
        {
            var pool = WeeklyPool.CreateLettered(9);
            rotation.Choose(150, pool, 3, chosen);
            var first = new List<WeeklyAchievementDefinition>(chosen);

            rotation.Choose(150, pool, 3, chosen);

            CollectionAssert.AreEqual(first, chosen);
        }

        [Test]
        public void ConsecutiveWeeksGetDifferentAchievements()
        {
            var pool = WeeklyPool.CreateLettered(9);
            rotation.Choose(150, pool, 3, chosen);
            var first = new List<WeeklyAchievementDefinition>(chosen);

            rotation.Choose(151, pool, 3, chosen);

            CollectionAssert.AreNotEqual(first, chosen);
        }

        [Test]
        public void AWeekTakesNoMoreThanThePoolHolds()
        {
            rotation.Choose(150, WeeklyPool.CreateLettered(2), 3, chosen);

            Assert.AreEqual(2, chosen.Count);
            CollectionAssert.AllItemsAreUnique(chosen);
        }

        [Test]
        public void AnEmptyPoolChoosesNothing()
        {
            rotation.Choose(-3, new WeeklyAchievementDefinition[0], 3, chosen);

            Assert.IsEmpty(chosen);
        }
    }
}
