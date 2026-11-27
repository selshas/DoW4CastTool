using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;

namespace DoW4CastTool.MapDataEditor;

/// <summary>
/// A little form over a point, editing its X/Y in minimap pixels (origin: top left).
/// The typed values move the point when committed: Enter, leaving the input, or closing the form.
/// Shown on an unscaled overlay above the minimap, so it stays readable; it follows its point (moved, dragged, or the window resized).
/// </summary>
public sealed class PointEditor
{
    private readonly Canvas overlay;
    private readonly MarkerLayer markerLayer;

    private readonly Border form;
    private readonly TextBox xInput = new TextBox();
    private readonly TextBox yInput = new TextBox();

    private MapPoint? editedPoint;

    public PointEditor(Canvas overlay, MarkerLayer markerLayer)
    {
        this.overlay = overlay;
        this.markerLayer = markerLayer;

        var fields = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("Auto, 80"),
            RowDefinitions = new RowDefinitions("Auto, Auto"),
            ColumnSpacing = 8,
            RowSpacing = 6,
        };
        AddField(fields, 0, "X", xInput);
        AddField(fields, 1, "Y", yInput);

        form = OverlayPopup.CreateFrame(fields, 10);

        foreach (var input in new[] { xInput, yInput })
        {
            input.KeyDown += (sender, e) => OnInputKeyDown(e);
            input.LostFocus += (sender, e) => Commit();
        }

        markerLayer.PointMoved += OnPointMoved;
        overlay.LayoutUpdated += (sender, e) => Reposition(); // Follows the minimap's new place on screen, like the markers.

        return;
    }

    /// <summary>
    /// Opens the form over the point, showing its position. The values typed for the previous point are committed first.
    /// </summary>
    public void Open(MapPoint point)
    {
        Commit();
        editedPoint = point;
        ShowValues(point);

        if (!overlay.Children.Contains(form))
            overlay.Children.Add(form);

        Reposition();

        return;
    }

    /// <summary>
    /// Commits the typed values, then closes the form.
    /// </summary>
    public void Close()
    {
        Commit();
        editedPoint = null;
        overlay.Children.Remove(form);

        return;
    }

    /// <summary>
    /// Enter commits the typed values.
    /// </summary>
    private void OnInputKeyDown(KeyEventArgs e)
    {
        if (e.Key != Key.Enter)
            return;

        Commit();
        e.Handled = true;

        return;
    }

    /// <summary>
    /// Moves the edited point to the typed values (clamped into the minimap). A value which is not a number is reverted.
    /// Values the same as the point's (to the 1 decimal kept) leave the point as it is: moving it would recompute its U/V,
    /// which may differ slightly from the file's, and record a change nobody made.
    /// </summary>
    private void Commit()
    {
        if (editedPoint == null)
            return;

        var xParsed = double.TryParse(xInput.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out var x);
        var yParsed = double.TryParse(yInput.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out var y);
        var unchanged = ((float)Math.Round(x, 1) == editedPoint.X) && ((float)Math.Round(y, 1) == editedPoint.Y);
        if (!xParsed || !yParsed || unchanged)
        {
            ShowValues(editedPoint);
            return;
        }

        markerLayer.MovePoint(editedPoint, x, y);

        return;
    }

    /// <summary>
    /// Follows the edited point when it moves.
    /// </summary>
    private void OnPointMoved(MapPoint point)
    {
        if (point != editedPoint)
            return;

        ShowValues(point);
        Reposition();

        return;
    }

    /// <summary>
    /// Shows the point's position in the inputs.
    /// </summary>
    private void ShowValues(MapPoint point)
    {
        xInput.Text = point.X.ToString("0.0", CultureInfo.InvariantCulture);
        yInput.Text = point.Y.ToString("0.0", CultureInfo.InvariantCulture);

        return;
    }

    /// <summary>
    /// Places the form over the edited point.
    /// </summary>
    private void Reposition()
    {
        if (editedPoint == null)
            return;

        OverlayPopup.PlaceOver(form, markerLayer.GetMarkerBounds(editedPoint, overlay), overlay);

        return;
    }

    /// <summary>
    /// Adds a labeled input as a row of the grid.
    /// </summary>
    private static void AddField(Grid grid, int row, string label, Control input)
    {
        var labelText = new TextBlock
        {
            Text = label,
            VerticalAlignment = VerticalAlignment.Center,
        };
        Grid.SetRow(labelText, row);
        Grid.SetRow(input, row);
        Grid.SetColumn(input, 1);
        grid.Children.Add(labelText);
        grid.Children.Add(input);

        return;
    }
}
