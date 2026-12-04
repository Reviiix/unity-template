using System;
using NUnit.Framework;
using UnityTemplate.Economy;

namespace UnityTemplate.Tests
{
    /// <summary>Checks the Store's free credits: daily once per calendar day, hourly once per interval, no early claims from moving the clock back, and saving.</summary>
    public class FreeCreditsServiceTests
    {
        private static readonly DateTime Monday = new(2026, 11, 9, 10, 0, 0);
        private static readonly TimeSpan Interval = TimeSpan.FromHours(4);
        private TestSaveFolder folder;
        private CreditsService credits;
        private FreeCreditsService freeCredits;

        [SetUp]
        public void CreateServices()
        {
            folder = new TestSaveFolder();
            (credits, freeCredits) = LoadFromSave();
        }

        [TearDown]
        public void DeleteFolder()
        {
            folder.Dispose();
        }

        [Test]
        public void DailyCreditsPayOncePerCalendarDay()
        {
            Assert.IsTrue(freeCredits.ClaimDaily(Monday));
            Assert.AreEqual(250, credits.GetBalance(Currency.Credits));
            Assert.IsFalse(freeCredits.ClaimDaily(Monday.AddHours(13)));
            Assert.AreEqual(TimeSpan.FromHours(14), freeCredits.TimeUntilDaily(Monday));
            Assert.IsTrue(freeCredits.ClaimDaily(Monday.Date.AddDays(1)));
            Assert.AreEqual(500, credits.GetBalance(Currency.Credits));
        }

        [Test]
        public void HourlyCreditsPayOncePerInterval()
        {
            Assert.IsTrue(freeCredits.ClaimHourly(Monday));
            Assert.IsFalse(freeCredits.ClaimHourly(Monday.AddHours(3)));
            Assert.AreEqual(TimeSpan.FromHours(1), freeCredits.TimeUntilHourly(Monday.AddHours(3)));
            Assert.IsTrue(freeCredits.ClaimHourly(Monday.AddHours(4)));
            Assert.AreEqual(100, credits.GetBalance(Currency.Credits));
        }

        [Test]
        public void MovingTheClockBackNeverPaysEarlyOrLocksForLongerThanOneInterval()
        {
            freeCredits.ClaimDaily(Monday);
            freeCredits.ClaimHourly(Monday);

            Assert.IsFalse(freeCredits.ClaimDaily(Monday.AddDays(-3)));
            Assert.IsFalse(freeCredits.ClaimHourly(Monday.AddDays(-3)));
            Assert.AreEqual(Interval, freeCredits.TimeUntilHourly(Monday.AddDays(-3)));
        }

        [Test]
        public void ClaimTimesAreSavedAndLoaded()
        {
            freeCredits.ClaimDaily(Monday);
            freeCredits.ClaimHourly(Monday);

            var (_, reloaded) = LoadFromSave();

            Assert.Greater(reloaded.TimeUntilDaily(Monday.AddHours(1)), TimeSpan.Zero);
            Assert.AreEqual(TimeSpan.FromHours(3), reloaded.TimeUntilHourly(Monday.AddHours(1)));
        }

        /// <summary>Creates credits and free-credits services from the test folder's save file, as a fresh launch would.</summary>
        private (CreditsService, FreeCreditsService) LoadFromSave()
        {
            var saveService = folder.CreateSaveService();
            var loadedCredits = new CreditsService(saveService);
            var loadedFreeCredits = new FreeCreditsService(saveService, loadedCredits, 250, 50, Interval);
            saveService.Register(loadedCredits);
            saveService.Register(loadedFreeCredits);
            saveService.Load();
            return (loadedCredits, loadedFreeCredits);
        }
    }
}
