using System.Collections.Generic;
using NUnit.Framework;
using UnityTemplate.Analytics;
using UnityTemplate.Core;
using UnityTemplate.Economy;

namespace UnityTemplate.Tests
{
    /// <summary>Checks that analytics sends nothing until the player agrees, sends the expected events once they do, and saves the answer.</summary>
    public class AnalyticsServiceTests
    {
        private TestSaveFolder folder;
        private SaveService saveService;
        private CreditsService credits;
        private List<(string Name, IReadOnlyList<(string Name, object Value)> Parameters)> sent;

        [SetUp]
        public void CreateServices()
        {
            folder = new TestSaveFolder();
            saveService = folder.CreateSaveService();
            credits = new CreditsService(saveService);
            sent = new List<(string, IReadOnlyList<(string, object)>)>();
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

        /// <summary>Creates an initialised service that records events instead of sending them to Firebase.</summary>
        private AnalyticsService CreateAnalytics(bool isEnabled)
        {
            var analytics = new AnalyticsService(saveService, new FirebaseStartup(), isEnabled, (name, parameters) => sent.Add((name, parameters)));
            analytics.Initialise(credits, null, null);
            return analytics;
        }
    }
}
