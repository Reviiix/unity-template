using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityTemplate.Achievements;
using UnityTemplate.Core;
using UnityTemplate.EditorTools;

namespace UnityTemplate.Tests
{
    /// <summary>Checks that a fetched Remote Config updates the fallback configuration only when it differs and is valid, and that the template's fallback asset is wired up.</summary>
    public class FallbackConfigurationSyncTests
    {
        private FallbackConfiguration fallback;

        [SetUp]
        public void CreateFallback()
        {
            fallback = ScriptableObject.CreateInstance<FallbackConfiguration>();
            fallback.SetConfiguration(new GameConfiguration { AmountOfExperienceLevels = 50 });
        }

        [TearDown]
        public void DestroyFallback()
        {
            Object.DestroyImmediate(fallback);
        }

        [Test]
        public void ADifferentConfigurationUpdatesTheFallback()
        {
            var isUpdated = FallbackConfigurationSync.TryUpdate(fallback, "{\"AmountOfExperienceLevels\":60,\"WeeklyAchievements\":{\"weeks\":[{\"start\":\"2026-12-07\",\"ids\":[\"weekly-a\"]}]}}");

            Assert.IsTrue(isUpdated);
            Assert.AreEqual(60, fallback.Configuration.AmountOfExperienceLevels);
            Assert.AreEqual(new[] { "weekly-a" }, fallback.Configuration.WeeklyAchievements.GetIds(AchievementWeeks.GetWeekNumber(new System.DateTime(2026, 12, 7, 0, 0, 0, System.DateTimeKind.Utc))));
        }

        [Test]
        public void TheSameConfigurationLeavesTheFallbackAlone()
        {
            Assert.IsFalse(FallbackConfigurationSync.TryUpdate(fallback, JsonUtility.ToJson(fallback.Configuration)));
        }

        [Test]
        public void AnInvalidConfigurationLeavesTheFallbackAlone()
        {
            var isUpdated = FallbackConfigurationSync.TryUpdate(fallback, "{\"AmountOfExperienceLevels\":0}");

            Assert.IsFalse(isUpdated);
            Assert.AreEqual(50, fallback.Configuration.AmountOfExperienceLevels);
        }

        [Test]
        public void TheTemplateHasAValidFallbackAsset()
        {
            var asset = AssetDatabase.LoadAssetAtPath<FallbackConfiguration>(FallbackConfigurationSync.AssetPath);

            Assert.IsNotNull(asset, $"{FallbackConfigurationSync.AssetPath} is missing.");
            Assert.IsTrue(asset.Configuration.IsValid);
        }
    }
}
