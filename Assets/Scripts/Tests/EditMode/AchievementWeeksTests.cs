using System;
using NUnit.Framework;
using UnityTemplate.Achievements;

namespace UnityTemplate.Tests
{
    /// <summary>Checks that weeks run from midnight UTC on a Monday.</summary>
    public class AchievementWeeksTests
    {
        [Test]
        public void TheFirstMondayOf2024IsWeekZero()
        {
            Assert.AreEqual(0, AchievementWeeks.GetWeekNumber(new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)));
        }

        [Test]
        public void AWeekLastsUntilTheNextMondayAtMidnight()
        {
            var monday = AchievementWeeks.GetWeekNumber(new DateTime(2026, 12, 7, 0, 0, 0, DateTimeKind.Utc));

            Assert.AreEqual(monday, AchievementWeeks.GetWeekNumber(new DateTime(2026, 12, 13, 23, 59, 59, DateTimeKind.Utc)));
            Assert.AreEqual(monday + 1, AchievementWeeks.GetWeekNumber(new DateTime(2026, 12, 14, 0, 0, 0, DateTimeKind.Utc)));
            Assert.AreEqual(monday - 1, AchievementWeeks.GetWeekNumber(new DateTime(2026, 12, 6, 23, 59, 59, DateTimeKind.Utc)));
        }

        [Test]
        public void ATimeBeforeWeekZeroIsANegativeWeek()
        {
            Assert.AreEqual(-1, AchievementWeeks.GetWeekNumber(new DateTime(2023, 12, 31, 12, 0, 0, DateTimeKind.Utc)));
        }
    }
}
