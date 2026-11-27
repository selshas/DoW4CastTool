using Avalonia.Controls;
using Avalonia.Layout;

namespace DoW4CastTool.MapDataEditor;

/// <summary>
/// A little popup over a point asking whether to delete it. Yes deletes it, No cancels. Either closes the popup.
/// Shown on the unscaled overlay above the minimap; it follows its point, like the form over a point.
/// </summary>
public sealed class DeletePointPopup
{
    private readonly Canvas overlay;
    private readonly MarkerLayer markerLayer;
    private readonly Border popup;

    private MapPoint? askedPoint;

    public DeletePointPopup(Canvas overlay, MarkerLayer markerLayer)
    {
        this.overlay = overlay;
        this.markerLayer = markerLayer;

        var yesButton = new Button { Content = "Yes" };
        var noButton = new Button { Content = "No" };
        yesButton.Click += (sender, e) => Confirm();
        noButton.Click += (sender, e) => Close();

        var answers = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Center,
            Spacing = 8,
        };
        answers.Children.Add(yesButton);
        answers.Children.Add(noButton);

        var content = new StackPanel { Spacing = 8 };
        content.Children.Add(new TextBlock { Text = "Delete this point?" });
        content.Children.Add(answers);

        popup = OverlayPopup.CreateFrame(content, 10);
        overlay.LayoutUpdated += (sender, e) => Reposition(); // Follows the minimap's new place on screen, like the markers.

        return;
    }

    /// <summary> Raised when deleting the point is confirmed. </summary>
    public event Action<MapPoint>? DeleteConfirmed;

    /// <summary>
    /// Opens the popup over the point.
    /// </summary>
    public void Open(MapPoint point)
    {
        askedPoint = point;
        if (!overlay.Children.Contains(popup))
            overlay.Children.Add(popup);

        Reposition();

        return;
    }

    /// <summary>
    /// Closes the popup without deleting.
    /// </summary>
    public void Close()
    {
        askedPoint = null;
        overlay.Children.Remove(popup);

        return;
    }

    /// <summary>
    /// Closes the popup, and reports the point to delete.
    /// </summary>
    private void Confirm()
    {
        var point = askedPoint;
        Close();
        if (point != null)
            DeleteConfirmed?.Invoke(point);

        return;
    }

    /// <summary>
    /// Places the popup over the asked point.
    /// </summary>
    private void Reposition()
    {
        if (askedPoint == null)
            return;

        OverlayPopup.PlaceOver(popup, markerLayer.GetMarkerBounds(askedPoint, overlay), overlay);

        return;
    }
}
