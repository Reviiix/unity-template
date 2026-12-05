using UnityEngine;

namespace UnityTemplate.UserInterface.Kit
{
    /// <summary>Tells layouts whether the screen is portrait, from the root canvas's shape so it follows rotation and Game view resizes alike.</summary>
    public static class ScreenShape
    {
        /// <summary>True when the root canvas holding this transform is taller than it is wide; uses the screen when it isn't under a canvas.</summary>
        public static bool IsPortrait(Transform transform)
        {
            var canvas = transform.GetComponentInParent<Canvas>();
            if (canvas == null)
            {
                return Screen.height > Screen.width;
            }
            var size = ((RectTransform)canvas.rootCanvas.transform).rect.size;
            return IsPortrait(size);
        }

        /// <summary>True when a size is taller than it is wide.</summary>
        public static bool IsPortrait(Vector2 size)
        {
            return size.y > size.x;
        }
    }
}
