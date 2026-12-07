using NUnit.Framework;
using UnityTemplate.EditorTools;

namespace UnityTemplate.Tests
{
    /// <summary>Checks when opening the project fetches Rainbow Folders by itself.</summary>
    public class RainbowFoldersFetcherTests
    {
        [Test]
        public void AnEditorWithoutThePackageFetchesItOnce()
        {
            Assert.IsTrue(RainbowFoldersFetcher.ShouldFetchOnOpen(false, false, false, true));
            Assert.IsFalse(RainbowFoldersFetcher.ShouldFetchOnOpen(false, false, true, true), "Only one try per Editor session.");
        }

        [Test]
        public void NothingIsFetchedWhenThePackageIsThereOrInBatchRuns()
        {
            Assert.IsFalse(RainbowFoldersFetcher.ShouldFetchOnOpen(false, true, false, true));
            Assert.IsFalse(RainbowFoldersFetcher.ShouldFetchOnOpen(true, false, false, true), "Tests and builds run in batch mode and never fetch.");
        }

        [Test]
        public void NothingIsFetchedWithoutTheScript()
        {
            Assert.IsFalse(RainbowFoldersFetcher.ShouldFetchOnOpen(false, false, false, false));
        }
    }
}
