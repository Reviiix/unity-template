using System;
using NUnit.Framework;
using UnityTemplate.Achievements;
using UnityTemplate.Core;

namespace UnityTemplate.Tests
{
    /// <summary>Checks how cached configuration JSON (from Unity Remote Config or Firebase) is laid over the built-in defaults or the fallback configuration, and that the template ships with Firebase installed.</summary>
    public class RemoteConfigurationTests
    {
        [Test]
        public void ValidJsonOverridesTheDefaults()
        {
            var configuration = RemoteConfiguration.Parse("{\"AmountOfExperienceLevels\":80,\"WeeklyAchievements\":{\"weeks\":[{\"start\":\"2026-12-07\",\"ids\":[\"weekly-a\"]}]}}");

            Assert.AreEqual(80, configuration.AmountOfExperienceLevels);
            Assert.AreEqual(new[] { "weekly-a" }, configuration.WeeklyAchievements.GetIds(AchievementWeeks.GetWeekNumber(new DateTime(2026, 12, 7, 0, 0, 0, DateTimeKind.Utc))));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("not json")]
        [TestCase("{\"AmountOfExperienceLevels\":0}")]
        public void MissingOrInvalidJsonKeepsTheDefaults(string json)
        {
            Assert.AreEqual(new GameConfiguration().AmountOfExperienceLevels, RemoteConfiguration.Parse(json).AmountOfExperienceLevels);
        }

        [TestCase(null)]
        [TestCase("not json")]
        [TestCase("{\"AmountOfExperienceLevels\":0}")]
        public void MissingOrInvalidJsonUsesTheFallback(string json)
        {
            var fallback = new GameConfiguration { AmountOfExperienceLevels = 60, Holiday = "Halloween" };

            var configuration = RemoteConfiguration.Parse(json, fallback);

            Assert.AreEqual(60, configuration.AmountOfExperienceLevels);
            Assert.AreEqual("Halloween", configuration.Holiday);
        }

        [Test]
        public void JsonOverridesOnlyTheFallbackValuesItNames()
        {
            var fallback = new GameConfiguration { AmountOfExperienceLevels = 60, Holiday = "Halloween" };

            var configuration = RemoteConfiguration.Parse("{\"AmountOfExperienceLevels\":80}", fallback);

            Assert.AreEqual(80, configuration.AmountOfExperienceLevels);
            Assert.AreEqual("Halloween", configuration.Holiday);
        }

        [Test]
        public void ChangingTheResultLeavesTheFallbackAlone()
        {
            var fallback = new GameConfiguration { AmountOfExperienceLevels = 60 };

            var configuration = RemoteConfiguration.Parse(null, fallback);
            configuration.AmountOfExperienceLevels = 10;
            configuration.WeeklyAchievements = null;

            Assert.AreEqual(60, fallback.AmountOfExperienceLevels);
            Assert.IsNotNull(fallback.WeeklyAchievements);
        }

        [Test]
        public void TheTemplateShipsWithFirebase()
        {
            Assert.IsTrue(FirebaseConfiguration.IsInstalled, "Firebase App and Remote Config are missing from Packages/Firebase; run Tools > Firebase > Install Remote Config.");
        }
    }
}
