using NUnit.Framework;
using UnityEngine;
using UnityTemplate.Achievements;
using UnityTemplate.Core;
using UnityTemplate.Economy;
using UnityTemplate.Engagement;

namespace UnityTemplate.Tests
{
    /// <summary>Tests weekly achievement progress, unlocks, rewards, saving within a week and the reset each new week.</summary>
    public class WeeklyAchievementServiceTests
    {
        private const int Week = 150;
        private const double SecondsPerMinute = 60;

        private TestSaveFolder folder;
        private AchievementCatalogue catalogue;
        private double clockSeconds;

        [SetUp]
        public void CreateCatalogue()
        {
            folder = new TestSaveFolder();
            clockSeconds = 0;
            catalogue = ScriptableObject.CreateInstance<AchievementCatalogue>();
            var json = JsonUtility.ToJson(new CatalogueJson
            {
                weeklyCount = 5,
                weeklyPool = new[]
                {
                    WeeklyPool.Create("weekly-score", WeeklyGoal.ScoreInOneStage, 500, 20),
                    WeeklyPool.Create("weekly-experience", WeeklyGoal.ExperienceGained, 100, 10),
                    WeeklyPool.Create("weekly-stages", WeeklyGoal.StagesCompleted, 2, 5),
                    WeeklyPool.Create("weekly-play", WeeklyGoal.PlayMinutes, 30, 5),
                    WeeklyPool.Create("weekly-sitting", WeeklyGoal.MinutesInOneSitting, 15, 5),
                },
            });
            JsonUtility.FromJsonOverwrite(json, catalogue);
        }

        [TearDown]
        public void Clean()
        {
            Object.DestroyImmediate(catalogue);
            folder.Dispose();
        }

        [Test]
        public void AScoreReachingTheTargetUnlocksAndPaysOnce()
        {
            var services = CreateServices(true, Week);

            services.Weekly.RecordScore(499);
            services.Weekly.RecordScore(500);
            services.Weekly.RecordScore(900);

            Assert.IsTrue(Find(services.Weekly, "weekly-score").IsUnlocked);
            Assert.AreEqual(20, services.Credits.GetBalance(Currency.PremiumCredits));
        }

        [Test]
        public void ExperienceAddsUpAcrossTheWeek()
        {
            var services = CreateServices(true, Week);

            services.Weekly.RecordExperience(60);
            Assert.IsFalse(Find(services.Weekly, "weekly-experience").IsUnlocked);
            services.Weekly.RecordExperience(40);

            Assert.IsTrue(Find(services.Weekly, "weekly-experience").IsUnlocked);
        }

        [Test]
        public void ProgressAndUnlocksAreRestoredLaterInTheSameWeek()
        {
            var services = CreateServices(true, Week);
            services.Weekly.RecordStageCompleted();
            services.Weekly.RecordScore(500);
            services.SaveService.Save();

            var restored = CreateServices(true, Week);
            restored.Weekly.RecordStageCompleted();

            Assert.IsTrue(Find(restored.Weekly, "weekly-score").IsUnlocked);
            Assert.IsTrue(Find(restored.Weekly, "weekly-stages").IsUnlocked);
        }

        [Test]
        public void ASaveFromAnEarlierWeekStartsTheWeekAfresh()
        {
            var services = CreateServices(true, Week);
            services.Weekly.RecordStageCompleted();
            services.Weekly.RecordScore(500);
            services.SaveService.Save();

            var nextWeek = CreateServices(true, Week + 1);
            nextWeek.Weekly.RecordStageCompleted();

            Assert.IsFalse(Find(nextWeek.Weekly, "weekly-score").IsUnlocked);
            Assert.IsFalse(Find(nextWeek.Weekly, "weekly-stages").IsUnlocked);
        }

        [Test]
        public void ANewWeekLocksEverythingAndRaisesWeekChangedOnce()
        {
            var services = CreateServices(true, Week);
            services.Weekly.RecordScore(500);
            var weekChanges = 0;
            services.Weekly.WeekChanged += () => weekChanges++;

            services.Weekly.SetWeek(Week);
            services.Weekly.SetWeek(Week + 1);

            Assert.AreEqual(1, weekChanges);
            Assert.AreEqual(Week + 1, services.Weekly.WeekNumber);
            Assert.AreEqual(0, AchievementService.GetCount(services.Weekly.Achievements, true));
        }

        [Test]
        public void PlayTimeCountsFromTheStartOfTheWeek()
        {
            clockSeconds = 0;
            var services = CreateServices(true, Week);
            clockSeconds = 20 * SecondsPerMinute;
            services.Engagement.PauseSession();
            services.Weekly.SetWeek(Week + 1);
            services.Engagement.ResumeSession();

            clockSeconds = 45 * SecondsPerMinute;
            services.Weekly.CheckPlayTime();
            Assert.IsFalse(Find(services.Weekly, "weekly-play").IsUnlocked);
            clockSeconds = 50 * SecondsPerMinute;
            services.Weekly.CheckPlayTime();

            Assert.IsTrue(Find(services.Weekly, "weekly-play").IsUnlocked);
        }

        [Test]
        public void ALongSittingUnlocksTheSittingGoal()
        {
            var services = CreateServices(true, Week);

            clockSeconds = 15 * SecondsPerMinute;
            services.Weekly.CheckPlayTime();

            Assert.IsTrue(Find(services.Weekly, "weekly-sitting").IsUnlocked);
        }

        [Test]
        public void NothingUnlocksWhileAchievementsAreDisabled()
        {
            var services = CreateServices(false, Week);

            services.Weekly.RecordScore(900);

            Assert.AreEqual(0, AchievementService.GetCount(services.Weekly.Achievements, true));
            Assert.AreEqual(0, services.Credits.GetBalance(Currency.PremiumCredits));
        }

        [Test]
        public void UnlockingByKeyIgnoresProgressAndPaysOnce()
        {
            var services = CreateServices(true, Week);

            services.Weekly.Unlock("weekly-score");
            services.Weekly.Unlock("weekly-score");
            services.Weekly.RecordScore(900);

            Assert.IsTrue(Find(services.Weekly, "weekly-score").IsUnlocked);
            Assert.AreEqual(20, services.Credits.GetBalance(Currency.PremiumCredits));
        }

        [Test]
        public void UnlockingByKeyIgnoresKeysOutsideThisWeekAndDisabledAchievements()
        {
            var enabled = CreateServices(true, Week);
            enabled.Weekly.Unlock("weekly-missing");
            var disabled = CreateServices(false, Week);
            disabled.Weekly.Unlock("weekly-score");

            Assert.AreEqual(0, AchievementService.GetCount(enabled.Weekly.Achievements, true));
            Assert.AreEqual(0, AchievementService.GetCount(disabled.Weekly.Achievements, true));
            Assert.AreEqual(0, disabled.Credits.GetBalance(Currency.PremiumCredits));
        }

        [Test]
        public void AWeekHasTheCatalogueCount()
        {
            JsonUtility.FromJsonOverwrite("{\"weeklyCount\":3}", catalogue);

            var services = CreateServices(true, Week);

            Assert.AreEqual(3, services.Weekly.Achievements.Count);
        }

        private Services CreateServices(bool enabled, int week)
        {
            var saveService = folder.CreateSaveService();
            var credits = new CreditsService(saveService);
            var engagement = new EngagementService(saveService, () => clockSeconds);
            var achievements = new AchievementService(saveService, credits, catalogue, enabled);
            var weekly = new WeeklyAchievementService(achievements, engagement, catalogue, new RotatingWeeklyAchievements(), week);
            saveService.Register(credits);
            saveService.Register(engagement);
            saveService.Register(achievements);
            saveService.Register(weekly);
            saveService.Load();
            engagement.ResumeSession();
            return new Services(saveService, credits, engagement, weekly);
        }

        private static AchievementInfo Find(WeeklyAchievementService weekly, string key)
        {
            foreach (var achievement in weekly.Achievements)
            {
                if (achievement.Key == key) return achievement;
            }
            Assert.Fail(key + " is not in this week's achievements.");
            return null;
        }

        /// <summary>The services one test session uses.</summary>
        private readonly struct Services
        {
            public SaveService SaveService { get; }
            public CreditsService Credits { get; }
            public EngagementService Engagement { get; }
            public WeeklyAchievementService Weekly { get; }

            public Services(SaveService saveService, CreditsService credits, EngagementService engagement, WeeklyAchievementService weekly)
            {
                SaveService = saveService;
                Credits = credits;
                Engagement = engagement;
                Weekly = weekly;
            }
        }

        /// <summary>The catalogue's weekly fields, written as JSON to fill a test catalogue.</summary>
        [System.Serializable]
        private sealed class CatalogueJson
        {
            public WeeklyAchievementDefinition[] weeklyPool;
            public int weeklyCount;
        }
    }
}
