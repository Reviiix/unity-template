using System.Collections.Generic;
using NUnit.Framework;
using UnityTemplate.Analytics;
using UnityTemplate.Core;
using UnityTemplate.Economy;

namespace UnityTemplate.Tests
{
    /// <summary>Checks that analytics sends nothing until the player agrees, sends the expected events and statistics once they do, and saves the answer.</summary>
    public class AnalyticsServiceTests
    {
        private TestSaveFolder folder;
        private SaveService saveService;
        private CreditsService credits;
        private List<(string Name, IReadOnlyList<(string Name, object Value)> Parameters)> sent;
        private List<(string Name, string Value)> userProperties;

        [SetUp]
        public void CreateServices()
        {
            folder = new TestSaveFolder();
            saveService = folder.CreateSaveService();
            credits = new CreditsService(saveService);
            sent = new List<(string, IReadOnlyList<(string, object)>)>();
            userProperties = new List<(string, string)>();
        }

        [TearDown]
        public void DeleteFolder()
        {
            folder.Dispose();
        }

        [Test]
        public void NothingIsSentBeforeThePlayerAgrees()
        {
            var analytics = CreateAnalytics(isEnabled: true);

            credits.Add(Currency.Credits, 100);
            analytics.LogStageStart(0, 0);

            Assert.IsTrue(analytics.ShouldAskForConsent);
            Assert.IsEmpty(sent);
        }

        [Test]
        public void AgreeingSendsCurrencyAndStageEvents()
        {
            var analytics = CreateAnalytics(isEnabled: true);
            analytics.SetSharingAllowed(true);

            credits.Add(Currency.Credits, 100);
            credits.Add(Currency.Credits, -40);
            analytics.LogStageStart(0, 2);

            Assert.IsFalse(analytics.ShouldAskForConsent);
            Assert.AreEqual(3, sent.Count);
            Assert.AreEqual("earn_virtual_currency", sent[0].Name);
            CollectionAssert.Contains(sent[0].Parameters, ("value", (object)100L));
            Assert.AreEqual("spend_virtual_currency", sent[1].Name);
            CollectionAssert.Contains(sent[1].Parameters, ("value", (object)40L));
            Assert.AreEqual("level_start", sent[2].Name);
            CollectionAssert.Contains(sent[2].Parameters, ("level_name", (object)"0-2"));
        }

        [Test]
        public void DecliningSendsNothing()
        {
            var analytics = CreateAnalytics(isEnabled: true);
            analytics.SetSharingAllowed(false);

            credits.Add(Currency.Credits, 100);

            Assert.IsFalse(analytics.ShouldAskForConsent);
            Assert.IsEmpty(sent);
        }

        [Test]
        public void TheAnswerIsSaved()
        {
            var data = new SaveData();
            var original = CreateAnalytics(isEnabled: true);
            original.SetSharingAllowed(true);
            original.Save(data);
            var reloaded = CreateAnalytics(isEnabled: true);
            reloaded.Load(data);

            Assert.IsTrue(data.usageDataAnswered);
            Assert.IsTrue(data.usageDataAllowed);
            Assert.IsFalse(reloaded.ShouldAskForConsent);
            Assert.IsTrue(reloaded.IsSharingAllowed);
        }

        [Test]
        public void SwitchedOffAnalyticsNeverAsksOrSends()
        {
            var analytics = CreateAnalytics(isEnabled: false);
            analytics.SetSharingAllowed(true);

            credits.Add(Currency.Credits, 100);

            Assert.IsFalse(analytics.ShouldAskForConsent);
            Assert.IsEmpty(sent);
        }

        [Test]
        public void AgreeingSendsTheStatisticsAsUserProperties()
        {
            var analytics = CreateLoadedAnalytics();
            credits.Add(Currency.Credits, 250);
            Assert.IsEmpty(userProperties, "Statistics went out before the player agreed.");

            analytics.SetSharingAllowed(true);

            CollectionAssert.Contains(userProperties, ("credits", "250"));
            CollectionAssert.Contains(userProperties, ("times_opened", "0"));
            CollectionAssert.Contains(userProperties, ("ads_removed", "false"));
        }

        [Test]
        public void OnlyChangedStatisticsAreSentAgain()
        {
            var analytics = CreateLoadedAnalytics();
            analytics.SetSharingAllowed(true);
            userProperties.Clear();

            credits.Add(Currency.Credits, 40);

            CollectionAssert.AreEqual(new[] { ("credits", "40") }, userProperties);
        }

        [Test]
        public void DecliningSendsNoStatistics()
        {
            var analytics = CreateLoadedAnalytics();
            analytics.SetSharingAllowed(false);

            credits.Add(Currency.Credits, 40);

            Assert.IsEmpty(userProperties);
        }

        /// <summary>Creates an initialised service that records events and user properties instead of sending them to Firebase.</summary>
        private AnalyticsService CreateAnalytics(bool isEnabled)
        {
            var analytics = new AnalyticsService(saveService, new FirebaseStartup(), isEnabled, (name, parameters) => sent.Add((name, parameters)), (name, value) => userProperties.Add((name, value)));
            analytics.Initialise(credits, null, null);
            return analytics;
        }

        /// <summary>Creates an enabled service registered with the save service, as the game does, and loads a new game so saves happen.</summary>
        private AnalyticsService CreateLoadedAnalytics()
        {
            var analytics = CreateAnalytics(isEnabled: true);
            saveService.Register(credits);
            saveService.Register(analytics);
            saveService.Load();
            return analytics;
        }
    }
}
