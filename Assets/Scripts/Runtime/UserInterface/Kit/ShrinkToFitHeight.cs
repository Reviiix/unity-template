using UnityEngine;
using UnityEngine.UI;

namespace UnityTemplate.UserInterface.Kit
{
    /// <summary>Scales a stretched layout down evenly when its content's minimum height is taller than the area it stretches over (a menu on a short landscape phone), and widens it by the same amount so it still fills that area. Runs in Play Mode only, so the prefab keeps its design size.</summary>
    [RequireComponent(typeof(RectTransform))]
    public class ShrinkToFitHeight : MonoBehaviour
    {
        private RectTransform rectTransform;
        private RectTransform parent;
        private Vector2 designSizeDelta;
        private Vector2 fittedParentSize;
        private float fittedMinimumHeight;

        /// <summary>Caches the layout, its parent and the stretch it was designed with.</summary>
        private void Awake()
        {
            rectTransform = (RectTransform)transform;
            parent = transform.parent as RectTransform;
            designSizeDelta = rectTransform.sizeDelta;
        }

        /// <summary>Fits the layout as soon as it shows.</summary>
        private void OnEnable()
        {
            Fit();
        }

        /// <summary>Fits again after the screen rotates or the content's minimum height changes.</summary>
        private void LateUpdate()
        {
            if (parent != null && (parent.rect.size != fittedParentSize || !Mathf.Approximately(LayoutUtility.GetMinHeight(rectTransform), fittedMinimumHeight)))
            {
                Fit();
            }
        }

        /// <summary>Puts the layout back to its design size and scale when it is switched off.</summary>
        private void OnDisable()
        {
            if (rectTransform == null)
            {
                return;
            }
            rectTransform.localScale = Vector3.one;
            rectTransform.sizeDelta = designSizeDelta;
        }

        /// <summary>Returns the even scale, at most 1, that fits a minimum height inside an available height.</summary>
        public static float FittingScale(float minimumHeight, float availableHeight)
        {
            if (minimumHeight <= 0 || availableHeight <= 0)
            {
                return 1f;
            }
            return Mathf.Clamp(availableHeight / minimumHeight, 0.01f, 1f);
        }

        /// <summary>Scales the layout for the parent's current size and stretches it so the scaled result covers the designed area.</summary>
        private void Fit()
        {
            if (parent == null)
            {
                return;
            }
            fittedParentSize = parent.rect.size;
            fittedMinimumHeight = LayoutUtility.GetMinHeight(rectTransform);
            var available = fittedParentSize + designSizeDelta;
            var scale = FittingScale(fittedMinimumHeight, available.y);
            rectTransform.localScale = new Vector3(scale, scale, 1f);
            rectTransform.sizeDelta = available / scale - fittedParentSize;
        }
    }
}
