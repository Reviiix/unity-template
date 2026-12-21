using NUnit.Framework;
using UnityEngine;
using UnityTemplate.Achievements;
using UnityTemplate.Core;
using UnityTemplate.Debugging;
using UnityTemplate.Economy;
using UnityTemplate.Engagement;

namespace UnityTemplate.Tests
{
    /// <summary>Tests the cheat page's achievement list: what it offers, unlocking from it and what it says when there is nothing to unlock.</summary>
    public class UnlockableAchievementsTests
    {
        private const int Week = 150;

        private TestSaveFolder folder;
        private AchievementCatalogue catalogue;

        [SetUp]
        public void CreateCatalogue()
        {
            folder = new TestSaveFolder();
            catalogue = ScriptableObject.CreateInstance<AchievementCatalogue>();
            JsonUtility.FromJsonOverwrite("{\"permanentAchievements\":[{\"achievement\":1,\"reward\":10},{\"achievement\":7,\"reward\":25}],\"weeklyCount\":1,\"weeklyPool\":[{\"id\":\"weekly-score\",\"titleKey\":\"Weekly.BigScore\",\"goal\":0,\"target\":500,\"reward\":20}]}", catalogue);
        }

        [TearDown]
        public void Clean()
        {
            Object.DestroyImmediate(catalogue);
            folder.Dispose();
        }

        [Test]
        public void ItListsTheLockedPermanentAchievementsThenThisWeeksOnes()
        {
            var (unlockable, achievements, _) = CreateServices(true);
            achievements.Unlock(Achievement.PlayForOneHour);

            unlockable.Refresh();

            CollectionAssert.AreEqual(new[] { "Achievement.OpenTheAppOnce.Title", "Cheats.WeeklyAchievement(Weekly.BigScore)" }, unlockable.Labels);
            Assert.IsTrue(unlockable.CanUnlock);
        }

        [Test]
        public void UnlockingPaysTheRewardAndTakesItOffTheList()
        {
            var (unlockable, _, credits) = CreateServices(true);
            unlockable.Refresh();

            Assert.AreEqual("Cheats.WeeklyAchievement(Weekly.BigScore)", unlockable.Unlock(2));
            Assert.AreEqual("Achievement.PlayForOneHour.Title", unlockable.Unlock(0));

            Assert.AreEqual(30, credits.GetBalance(Currency.PremiumCredits));
            CollectionAssert.AreEqual(new[] { "Achievement.OpenTheAppOnce.Title" }, unlockable.Labels);
        }

        [Test]
        public void AnIndexOutsideTheListUnlocksNothing()
        {
            var (unlockable, _, credits) = CreateServices(true);
            unlockable.Refresh();

            Assert.IsNull(unlockable.Unlock(3));
            Assert.IsNull(unlockable.Unlock(-1));

            Assert.AreEqual(0, credits.GetBalance(Currency.PremiumCredits));
        }

        [Test]
        public void WithEverythingUnlockedItSaysSoAndCannotUnlock()
        {
            var (unlockable, _, _) = CreateServices(true);
            unlockable.Refresh();
            while (unlockable.CanUnlock) unlockable.Unlock(0);

            CollectionAssert.AreEqual(new[] { "Cheats.AllUnlocked" }, unlockable.Labels);
        }

        [Test]
        public void WithAchievementsOffItSaysSoAndCannotUnlock()
        {
            var (unlockable, _, _) = CreateServices(false);

            unlockable.Refresh();

            CollectionAssert.AreEqual(new[] { "Cheats.AchievementsOff" }, unlockable.Labels);
            Assert.IsFalse(unlockable.CanUnlock);
        }

        private (UnlockableAchievements, AchievementService, CreditsService) CreateServices(bool enabled)
        {
            var saveService = folder.CreateSaveService();
            var credits = new CreditsService(saveService);
            var engagement = new EngagementService(saveService, () => 0);
            var achievements = new AchievementService(saveService, credits, catalogue, enabled);
            var weekly = new WeeklyAchievementService(achievements, engagement, catalogue, new RotatingWeeklyAchievements(), Week);
            saveService.Register(credits);
            saveService.Register(engagement);
            saveService.Register(achievements);
            saveService.Register(weekly);
            saveService.Load();
            return (new UnlockableAchievements(achievements, weekly, new KeyTextSource()), achievements, credits);
        }
    }
}
