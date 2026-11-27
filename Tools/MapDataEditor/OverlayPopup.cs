using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace DoW4CastTool.MapDataEditor;

/// <summary>
/// The look and placement shared by the popups on the unscaled overlay above the minimap (the form over a point, the menus).
/// </summary>
public static class OverlayPopup
{
    private const double Gap = 6; // Between a point's marker and a popup over it.

    private static readonly IBrush background = new SolidColorBrush(Color.Parse("#2A2F37"));
    private static readonly IBrush border = new SolidColorBrush(Color.Parse("#4A515C"));

    /// <summary>
    /// Creates the frame of a popup around the content. Clicking the popup does not reach the map behind it (which would close it).
    /// </summary>
    public static Border CreateFrame(Control content, double padding)
    {
        var frame = new Border
        {
            Child = content,
            Padding = new Thickness(padding),
            CornerRadius = new CornerRadius(6),
            Background = background,
            BorderBrush = border,
            BorderThickness = new Thickness(1),
        };
        frame.PointerPressed += (sender, e) => e.Handled = true;

        return frame;
    }

    /// <summary>
    /// Places the popup centered above the marker's visible bounds (on the overlay); below them if there is no room above.
    /// Kept inside the overlay horizontally.
    /// </summary>
    public static void PlaceOver(Control popup, Rect markerBounds, Canvas overlay)
    {
        popup.Measure(Size.Infinity);
        var popupSize = popup.DesiredSize;

        var top = markerBounds.Top - Gap - popupSize.Height;
        if (top < 0)
            top = markerBounds.Bottom + Gap;

        var left = markerBounds.Center.X - (popupSize.Width / 2);
        left = Math.Clamp(left, 0, Math.Max(0, overlay.Bounds.Width - popupSize.Width));

        Canvas.SetLeft(popup, left);
        Canvas.SetTop(popup, top);

        return;
    }
}
