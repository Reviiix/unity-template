using NUnit.Framework;
using UnityEngine;
using UnityTemplate.UserInterface.Kit;
using UnityTemplate.UserInterface.MainMenus.StageSelection;
using UnityTemplate.UserInterface.PopUpMenus;

namespace UnityTemplate.Tests
{
    /// <summary>Checks the layout maths that adapts the UI to portrait and landscape: the stage map turning a quarter, grid cells sharing the width, and popups and menus scaling down to fit.</summary>
    public class OrientationLayoutTests
    {
        private const float NodeSize = 100f;
        private const float MarkerSpace = 50f;
        private static readonly Vector2 Page = new(1000f, 600f);

        [Test]
        public void TheStageMapScrollsSidewaysInLandscapeAndDownInPortrait()
        {
            Assert.AreEqual(new Vector2(400f, 0f), StageMapLayout.PageOverflow(1400f, new Vector2(1000f, 600f), false));
            Assert.AreEqual(new Vector2(0f, 200f), StageMapLayout.PageOverflow(1400f, new Vector2(600f, 1200f), true));
            Assert.AreEqual(Vector2.zero, StageMapLayout.PageOverflow(500f, new Vector2(1000f, 600f), false));
        }

        [Test]
        public void InLandscapeTheMapRunsLeftToRight()
        {
            var topLeft = StageMapLayout.NodePoint(Vector2.zero, Page, NodeSize, MarkerSpace, false);
            var bottomRight = StageMapLayout.NodePoint(Vector2.one, Page, NodeSize, MarkerSpace, false);
            Assert.AreEqual(new Vector2(50f, -100f), topLeft);
            Assert.AreEqual(new Vector2(950f, -550f), bottomRight);
        }

        [Test]
        public void InPortraitTheMapIsTurnedAQuarterClockwise()
        {
            var start = StageMapLayout.NodePoint(new Vector2(0f, 0f), Page, NodeSize, MarkerSpace, true);
            var end = StageMapLayout.NodePoint(new Vector2(1f, 1f), Page, NodeSize, MarkerSpace, true);
            Assert.AreEqual(new Vector2(950f, -100f), start, "The map's top left goes to the top right.");
            Assert.AreEqual(new Vector2(50f, -550f), end, "The map's bottom right goes to the bottom left.");
        }

        [Test]
        public void GridCellsShareTheWidthUpToTheirMaximum()
        {
            Assert.AreEqual(250f, AdaptiveGridLayoutGroup.CellWidth(1120f, 4, 40f, 0f));
            Assert.AreEqual(540f, AdaptiveGridLayoutGroup.CellWidth(1120f, 2, 40f, 0f));
            Assert.AreEqual(420f, AdaptiveGridLayoutGroup.CellWidth(1120f, 2, 40f, 420f));
            Assert.AreEqual(0f, AdaptiveGridLayoutGroup.CellWidth(20f, 2, 40f, 0f));
        }

        [Test]
        public void APanelScalesDownOnlyWhenItDoesNotFit()
        {
            Assert.AreEqual(1f, FitInsideParent.FittingScale(new Vector2(600f, 400f), new Vector2(1600f, 900f), 32f));
            Assert.AreEqual(0.75f, FitInsideParent.FittingScale(new Vector2(1000f, 400f), new Vector2(814f, 1800f), 32f), 0.0001f);
            Assert.AreEqual(0.5f, FitInsideParent.FittingScale(new Vector2(400f, 1600f), new Vector2(1600f, 864f), 32f), 0.0001f);
        }

        [Test]
        public void AMenuShrinksOnlyWhenItsContentIsTallerThanTheScreenAllows()
        {
            Assert.AreEqual(1f, ShrinkToFitHeight.FittingScale(600f, 700f));
            Assert.AreEqual(0.875f, ShrinkToFitHeight.FittingScale(704f, 616f), 0.0001f);
            Assert.AreEqual(1f, ShrinkToFitHeight.FittingScale(0f, 616f));
        }

        [Test]
        public void AConfirmationGrowsOnlyForAMessageTallerThanItsBox()
        {
            Assert.AreEqual(0f, ConfirmationPopUp.ExtraHeight(72f, 80f));
            Assert.AreEqual(100f, ConfirmationPopUp.ExtraHeight(179.4f, 80f));
        }
    }
}
