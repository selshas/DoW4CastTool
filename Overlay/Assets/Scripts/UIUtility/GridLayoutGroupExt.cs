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

    private void CalculateDistributedCellSize(int axis)
    {
        var otherAxis = (axis == 0) ? 1 : 0; 

        var containerSize = (axis == 0) ? rectTransform.rect.width : rectTransform.rect.height;
        var padding = (axis == 0) ? this.padding.horizontal : this.padding.vertical;
        var availableSpace = (containerSize - padding);
        var spacing = (axis == 0) ? this.spacing.x : this.spacing.y;
        var totalSpacing = spacing * (constraintCount - 1);
        var cellSize = (availableSpace - totalSpacing) / constraintCount;

        m_CellSize[axis] = cellSize;
        
        if (m_cellAspectRatio >= 0)
            m_CellSize[otherAxis] = cellSize * m_cellAspectRatio;

        return;
    }

    public override void CalculateLayoutInputHorizontal()
    {
        if (m_cellSizeAutoDistribution)
        {
            switch (constraint)
            {
                case Constraint.FixedColumnCount:
                    {
                        CalculateDistributedCellSize(0);
                        break;
                    }
                case Constraint.FixedRowCount:
                    {
                        CalculateDistributedCellSize(1);
                        break;
                    }
                default:

                    break;
            }
        }

        base.CalculateLayoutInputHorizontal();

        return;
    }

}