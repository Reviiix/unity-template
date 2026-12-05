using UnityEngine;

namespace UnityTemplate.UserInterface.MainMenus.StageSelection
{
    /// <summary>Where a stage map's page and nodes go on screen. In landscape the map runs left to right and scrolls sideways; in portrait it is turned a quarter clockwise, so it runs top to bottom and scrolls down.</summary>
    public static class StageMapLayout
    {
        /// <summary>Returns how much bigger than the viewport the map's page is (its size delta on a page stretched over the viewport): along the screen's width in landscape and its height in portrait.</summary>
        public static Vector2 PageOverflow(float mapLength, Vector2 viewport, bool isPortrait)
        {
            return isPortrait ? new Vector2(0, Mathf.Max(0, mapLength - viewport.y)) : new Vector2(Mathf.Max(0, mapLength - viewport.x), 0);
        }

        /// <summary>Returns a node's centre on the page, measured from the page's top left, for a map position from (0, 0) at the top left to (1, 1) at the bottom right. Nodes stay inside the page, with room above for the marker.</summary>
        public static Vector2 NodePoint(Vector2 position, Vector2 pageSize, float nodeSize, float markerSpace, bool isPortrait)
        {
            var half = nodeSize * 0.5f;
            var top = half + markerSpace;
            var across = isPortrait ? 1f - position.y : position.x;
            var down = isPortrait ? position.x : position.y;
            return new Vector2(half + across * Mathf.Max(0, pageSize.x - nodeSize), -(top + down * Mathf.Max(0, pageSize.y - top - half)));
        }
    }
}
