using UnityEngine;
using UnityEngine.UI;

namespace UnityTemplate.UserInterface.Kit
{
    /// <summary>Lays its children out in a grid with one column count in landscape and another in portrait (a row of four buttons becomes two rows of two). Cells share the width, up to an optional maximum, and a short last row is centred.</summary>
    [AddComponentMenu("Layout/Adaptive Grid Layout Group")]
    public class AdaptiveGridLayoutGroup : LayoutGroup
    {
        [Min(1)] [SerializeField] private int landscapeColumns = 4;
        [Min(1)] [SerializeField] private int portraitColumns = 2;
        [Min(0)] [SerializeField] private float rowHeight = 116f;
        [Tooltip("The widest a cell gets; 0 lets cells share all the width.")]
        [Min(0)] [SerializeField] private float maximumCellWidth;
        [SerializeField] private Vector2 spacing = new(40f, 40f);

        /// <summary>How many columns the grid has for the screen's current shape.</summary>
        public int Columns => ScreenShape.IsPortrait(transform) ? portraitColumns : landscapeColumns;

        /// <summary>Sets the column counts, cell size limits and spacing (used by Editor tools).</summary>
        public void Configure(int landscape, int portrait, float height, float maximumWidth, Vector2 gap)
        {
            landscapeColumns = Mathf.Max(1, landscape);
            portraitColumns = Mathf.Max(1, portrait);
            rowHeight = Mathf.Max(0, height);
            maximumCellWidth = Mathf.Max(0, maximumWidth);
            spacing = gap;
            SetDirty();
        }

        /// <summary>Asks only for the padding's width and is flexible, since the cells share whatever width the parent gives.</summary>
        public override void CalculateLayoutInputHorizontal()
        {
            base.CalculateLayoutInputHorizontal();
            var width = padding.horizontal;
            SetLayoutInputForAxis(width, width, 1, 0);
        }

        /// <summary>Reports the height of the rows the children fill.</summary>
        public override void CalculateLayoutInputVertical()
        {
            var height = padding.vertical + Rows * rowHeight + Mathf.Max(0, Rows - 1) * spacing.y;
            SetLayoutInputForAxis(height, height, -1, 1);
        }

        /// <summary>Places each child in its column.</summary>
        public override void SetLayoutHorizontal()
        {
            var columns = Columns;
            var cellWidth = CellWidth(rectTransform.rect.width - padding.horizontal, columns, spacing.x, maximumCellWidth);
            for (var index = 0; index < rectChildren.Count; index++)
            {
                var row = index / columns;
                var inRow = Mathf.Min(columns, rectChildren.Count - row * columns);
                var rowWidth = inRow * cellWidth + (inRow - 1) * spacing.x;
                var start = padding.left + (rectTransform.rect.width - padding.horizontal - rowWidth) * 0.5f;
                SetChildAlongAxis(rectChildren[index], 0, start + index % columns * (cellWidth + spacing.x), cellWidth);
            }
        }

        /// <summary>Places each child in its row.</summary>
        public override void SetLayoutVertical()
        {
            var columns = Columns;
            for (var index = 0; index < rectChildren.Count; index++)
            {
                SetChildAlongAxis(rectChildren[index], 1, padding.top + index / columns * (rowHeight + spacing.y), rowHeight);
            }
        }

        /// <summary>Returns the width of each cell when a number of columns with gaps between them share the given width, capped at the maximum when there is one.</summary>
        public static float CellWidth(float width, int columns, float gap, float maximum)
        {
            var shared = Mathf.Max(0, (width - (columns - 1) * gap) / columns);
            return maximum > 0 ? Mathf.Min(shared, maximum) : shared;
        }

        /// <summary>Rebuilds the grid when the screen changes shape, since that changes the column count.</summary>
        protected override void OnRectTransformDimensionsChange()
        {
            base.OnRectTransformDimensionsChange();
            SetDirty();
        }

        private int Rows => rectChildren.Count == 0 ? 0 : (rectChildren.Count + Columns - 1) / Columns;
    }
}
