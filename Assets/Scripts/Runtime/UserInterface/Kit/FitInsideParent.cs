using UnityEngine;

namespace UnityTemplate.UserInterface.Kit
{
    /// <summary>Scales a panel down evenly when it is wider or taller than its parent less a margin, so a popup designed for landscape still fits a portrait screen. Runs in Play Mode only, so the prefab keeps its design scale.</summary>
    [RequireComponent(typeof(RectTransform))]
    public class FitInsideParent : MonoBehaviour
    {
        [Min(0)] [SerializeField] private float margin = 32f;
        private RectTransform rectTransform;
        private RectTransform parent;
        private Vector2 fittedParentSize;
        private Vector2 fittedSize;

        /// <summary>Caches the panel and its parent.</summary>
        private void Awake()
        {
            rectTransform = (RectTransform)transform;
            parent = transform.parent as RectTransform;
        }

        /// <summary>Fits the panel as soon as it shows.</summary>
        private void OnEnable()
        {
            Fit();
        }

        /// <summary>Fits again after the screen rotates or the panel changes size.</summary>
        private void LateUpdate()
        {
            if (parent != null && (parent.rect.size != fittedParentSize || rectTransform.rect.size != fittedSize))
            {
                Fit();
            }
        }

        /// <summary>Returns the even scale, at most 1, that fits a size inside an available size less a margin on every side.</summary>
        public static float FittingScale(Vector2 size, Vector2 available, float margin)
        {
            if (size.x <= 0 || size.y <= 0)
            {
                return 1f;
            }
            var room = available - Vector2.one * (margin * 2f);
            return Mathf.Clamp(Mathf.Min(room.x / size.x, room.y / size.y), 0.01f, 1f);
        }

        /// <summary>Applies the fitting scale for the parent's current size.</summary>
        private void Fit()
        {
            if (parent == null)
            {
                return;
            }
            fittedParentSize = parent.rect.size;
            fittedSize = rectTransform.rect.size;
            var scale = FittingScale(fittedSize, fittedParentSize, margin);
            rectTransform.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
