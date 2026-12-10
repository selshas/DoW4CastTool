using UnityEngine;
using UnityEngine.UI;

namespace DoW4CastTool.Mod;

/// <summary>
/// A grid whose columns share its container's width.
/// </summary>
public class GridLayoutGroupExt : UIElement
{
    /// <summary>
    /// Fits the columns: first to the widest item, which sizes a container following its content, then to the container.
    /// Call it once the items are set.
    /// </summary>
    public void DistributeCells()
    {
        var grid = Transform.GetComponent<GridLayoutGroup>();
        var rectTransform = Transform.GetComponent<RectTransform>();

        var widestItem = 0.0f;
        for (var i = 0; i < rectTransform.childCount; i++)
        {
            var item = rectTransform.GetChild(i).GetComponent<RectTransform>();
            if (item.gameObject.activeSelf)
                widestItem = Mathf.Max(widestItem, LayoutUtility.GetPreferredSize(item, 0));
        }

        SetCellWidth(grid, rectTransform, widestItem);

        var reservedWidth = grid.padding.horizontal + (grid.spacing.x * (grid.constraintCount - 1));
        SetCellWidth(grid, rectTransform, (rectTransform.rect.width - reservedWidth) / grid.constraintCount);

        return;
    }

    /// <summary>
    /// Sets the columns' width, and lays the grid out.
    /// </summary>
    private static void SetCellWidth(GridLayoutGroup grid, RectTransform rectTransform, float width)
    {
        grid.cellSize = new Vector2(Mathf.Max(0.0f, width), grid.cellSize.y);
        LayoutRebuilder.ForceRebuildLayoutImmediate(rectTransform);

        return;
    }
}
