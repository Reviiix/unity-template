using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityTemplate.Achievements;

namespace UnityTemplate.Tests
{
    /// <summary>Checks that the Remote Config schedule sets a week's achievements and the rotation fills the rest.</summary>
    public class ScheduledWeeklyAchievementsTests
    {
        private static readonly int ScheduledWeek = AchievementWeeks.GetWeekNumber(new DateTime(2026, 12, 7, 0, 0, 0, DateTimeKind.Utc));
        private readonly List<WeeklyAchievementDefinition> chosen = new();
        private readonly List<WeeklyAchievementDefinition> rotated = new();
        private WeeklyAchievementDefinition[] pool;

        [SetUp]
        public void CreatePool()
        {
            pool = WeeklyPool.CreateLettered(9);
        }

        [Test]
        public void AScheduledWeekTakesItsIdsInOrder()
        {
            Create("{\"weeks\":[{\"start\":\"2026-12-07\",\"ids\":[\"weekly-e\",\"weekly-b\",\"weekly-h\"]}]}").Choose(ScheduledWeek, pool, 3, chosen);

            CollectionAssert.AreEqual(new[] { pool[4], pool[1], pool[7] }, chosen);
        }

        [Test]
        public void UnknownAndRepeatedIdsAreSkippedAndTheRotationTopsTheWeekUp()
        {
            Create("{\"weeks\":[{\"start\":\"2026-12-07\",\"ids\":[\"weekly-e\",\"missing\",\"weekly-e\"]}]}").Choose(ScheduledWeek, pool, 3, chosen);

            Assert.AreEqual(3, chosen.Count);
            Assert.AreEqual(pool[4], chosen[0]);
            CollectionAssert.AllItemsAreUnique(chosen);
        }

        [Test]
        public void AnUnscheduledWeekUsesTheRotation()
        {
            new RotatingWeeklyAchievements().Choose(ScheduledWeek + 1, pool, 3, rotated);

            Create("{\"weeks\":[{\"start\":\"2026-12-07\",\"ids\":[\"weekly-e\"]}]}").Choose(ScheduledWeek + 1, pool, 3, chosen);

            CollectionAssert.AreEqual(rotated, chosen);
        }

        [TestCase("{\"weeks\":[{\"start\":\"someday\",\"ids\":[\"weekly-e\"]}]}")]
        [TestCase("{\"weeks\":[{\"start\":\"2026-12-07\"}]}")]
        [TestCase("{}")]
        public void ABrokenScheduleUsesTheRotation(string json)
        {
            new RotatingWeeklyAchievements().Choose(ScheduledWeek, pool, 3, rotated);

            Create(json).Choose(ScheduledWeek, pool, 3, chosen);

            CollectionAssert.AreEqual(rotated, chosen);
        }

        [Test]
        public void NoScheduleUsesTheRotation()
        {
            new RotatingWeeklyAchievements().Choose(ScheduledWeek, pool, 3, rotated);

            new ScheduledWeeklyAchievements(null, new RotatingWeeklyAchievements()).Choose(ScheduledWeek, pool, 3, chosen);

            CollectionAssert.AreEqual(rotated, chosen);
        }

        private static ScheduledWeeklyAchievements Create(string scheduleJson)
        {
            return new ScheduledWeeklyAchievements(JsonUtility.FromJson<WeeklyAchievementSchedule>(scheduleJson), new RotatingWeeklyAchievements());
        }
    }
}
