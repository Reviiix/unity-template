using NUnit.Framework;
using UnityTemplate.Core;

namespace UnityTemplate.Tests
{
    /// <summary>Checks how cached configuration JSON (from Unity Remote Config or Firebase) is laid over the built-in defaults, and that the template ships without Firebase installed.</summary>
    public class RemoteConfigurationTests
    {
        [Test]
        public void ValidJsonOverridesTheDefaults()
        {
            var configuration = RemoteConfiguration.Parse("{\"AmountOfExperienceLevels\":80,\"DynamicAchievements\":{\"highScore\":500,\"highScoreReward\":20}}");

            Assert.AreEqual(80, configuration.AmountOfExperienceLevels);
            Assert.AreEqual(500, configuration.DynamicAchievements.highScore);
            Assert.AreEqual(20, configuration.DynamicAchievements.highScoreReward);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("not json")]
        [TestCase("{\"AmountOfExperienceLevels\":0}")]
        public void MissingOrInvalidJsonKeepsTheDefaults(string json)
        {
            Assert.AreEqual(new GameConfiguration().AmountOfExperienceLevels, RemoteConfiguration.Parse(json).AmountOfExperienceLevels);
        }

        [Test]
        public void TheTemplateShipsWithoutFirebase()
        {
            Assert.IsFalse(FirebaseConfiguration.IsInstalled, "Firebase is installed per game with Tools > Firebase > Install Remote Config, not shipped in the template.");
        }
    }
}
