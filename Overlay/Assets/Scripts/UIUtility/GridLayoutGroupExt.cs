using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Expanding builtIn GridLayoutGroup, added cell size distribution feature adjusts the cell size automatically by the portion of the container size.
/// </summary>
[ExecuteAlways]
public class GridLayoutGroupExt : GridLayoutGroup
{
    public enum CellSizeControl
    {
        Fixed,
        ConstraintAxisControlsOther
    }

    [SerializeField] private bool m_cellSizeAutoDistribution = false;

    [SerializeField] private CellSizeControl m_cellAspectRatioControl = CellSizeControl.Fixed;
    [SerializeField] private float m_cellAspectRatio = -1.0f;

    /// <summary>
    /// The axis whose cell size is distributed from the container size: 0 is horizontal, 1 is vertical, -1 is none.
    /// </summary>
    private int DistributedAxis => (m_cellSizeAutoDistribution, constraint) switch
    {
        (true, Constraint.FixedColumnCount) => 0,
        (true, Constraint.FixedRowCount) => 1,
        _ => -1
    };

    /// <summary>
    /// Divides the container size into the cells. The container size must be settled on the axis: call it from SetLayout, not from CalculateLayoutInput.
    /// </summary>
    private void DistributeCellSize(int axis)
    {
        var cellSpace = rectTransform.rect.size[axis] - GetReservedSpace(axis);
        var cellSize = Mathf.Max(0.0f, cellSpace / constraintCount);

        m_CellSize[axis] = cellSize;

        if (m_cellAspectRatio >= 0)
            m_CellSize[1 - axis] = cellSize * m_cellAspectRatio;

        return;
    }

    /// <summary>
    /// Reports the size which fits the largest child into every cell. It comes from the children, as the cell size itself depends on the container size.
    /// </summary>
    private void SetDistributedLayoutInput(int axis)
    {
        var minCellSize = 0.0f;
        var preferredCellSize = 0.0f;
        foreach (var child in rectChildren)
        {
            minCellSize = Mathf.Max(minCellSize, LayoutUtility.GetMinSize(child, axis));
            preferredCellSize = Mathf.Max(preferredCellSize, LayoutUtility.GetPreferredSize(child, axis));
        }

        var reservedSpace = GetReservedSpace(axis);
        SetLayoutInputForAxis(
            reservedSpace + (minCellSize * constraintCount),
            reservedSpace + (preferredCellSize * constraintCount),
            -1.0f,
            axis
        );

        return;
    }

    /// <summary>
    /// Returns the space the cells can not use: the padding and the spacing between the cells.
    /// </summary>
    private float GetReservedSpace(int axis)
    {
        var totalPadding = (axis == 0)
            ? padding.horizontal
            : padding.vertical;

        return totalPadding + (spacing[axis] * (constraintCount - 1));
    }

    /// <summary>
    /// Calculates the min/preferred width.
    /// </summary>
    public override void CalculateLayoutInputHorizontal()
    {
        base.CalculateLayoutInputHorizontal(); // Collects rectChildren too.

        if (DistributedAxis == 0)
            SetDistributedLayoutInput(0);

        return;
    }

    /// <summary>
    /// Calculates the min/preferred height.
    /// </summary>
    public override void CalculateLayoutInputVertical()
    {
        base.CalculateLayoutInputVertical();

        if (DistributedAxis == 1)
            SetDistributedLayoutInput(1);

        return;
    }

    /// <summary>
    /// Distributes the cell width from the settled container width, then applies the cell size to the children.
    /// </summary>
    public override void SetLayoutHorizontal()
    {
        if (DistributedAxis == 0)
            DistributeCellSize(0);

        base.SetLayoutHorizontal();

        return;
    }

    /// <summary>
    /// Distributes the cell height from the settled container height, then places the children.
    /// </summary>
    public override void SetLayoutVertical()
    {
        if (DistributedAxis == 1)
            DistributeCellSize(1);

        base.SetLayoutVertical();

        return;
    }

} // end of class