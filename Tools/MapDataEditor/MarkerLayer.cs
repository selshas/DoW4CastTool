using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media.Imaging;

namespace DoW4CastTool.MapDataEditor;

/// <summary>
/// A marker of a point: its control, and the part of it seen as the marker, in the control's coordinates
/// (e.g. without the transparent margin and the soft shadow of an icon).
/// </summary>
public sealed record Marker(Control Control, Rect VisibleBounds);

/// <summary>
/// The markers over the minimap. Each marker shows a map point, centered on it.
/// The markers are on an unscaled canvas above the minimap, so they keep their size on screen however the minimap is scaled;
/// their positions are mapped from the minimap, again after every layout pass (e.g. the window resized).
/// Pressing a marker and moving past the dead zone drags it, which moves its point within the minimap.
/// Releasing it without leaving the dead zone is a click.
/// </summary>
public sealed class MarkerLayer
{
    private const double DeadZoneRadius = 6; // On screen, in device-independent pixels (1 px at 100% scaling).
    private const double ReservedOpacity = 0.5;

    private static readonly Cursor moveCursor = new Cursor(StandardCursorType.SizeAll);

    private readonly Control map;    // The minimap as shown (scaled); a point's position is mapped from it.
    private readonly Canvas canvas;  // Unscaled, holds the markers.
    private readonly Dictionary<MapPoint, Marker> markers = new Dictionary<MapPoint, Marker>();

    private Size mapSize;            // Layout size of the minimap, before it is scaled.

    private MapPoint? pressedPoint;
    private PointPosition positionBeforeDrag;
    private Vector grabOffset;       // From the point to the pointer, kept while dragging.
    private Point pressPosition;     // On screen (window coordinates), for the dead zone.
    private bool leftDeadZone;

    public MarkerLayer(Control map, Canvas canvas)
    {
        this.map = map;
        this.canvas = canvas;

        // After a layout pass, where the minimap is shown is final (a new minimap, the window resized...).
        // Placing sets the same positions again on the following passes, so it settles at once.
        map.LayoutUpdated += (sender, e) => PlaceAll();

        return;
    }

    /// <summary> Raised when a point's marker is clicked (pressed and released within the dead zone). </summary>
    public event Action<MapPoint>? PointClicked;

    /// <summary> Raised when a point's marker is right clicked. </summary>
    public event Action<MapPoint>? PointRightClicked;

    /// <summary> Raised whenever a point moves: each step of a drag, <see cref="MovePoint"/>, <see cref="RestorePosition"/>. </summary>
    public event Action<MapPoint>? PointMoved;

    /// <summary>
    /// Raised when a move of a point is completed (a drag released, or <see cref="MovePoint"/>) and the point is not where it was.
    /// Gives the point's position before the move.
    /// </summary>
    public event Action<MapPoint, PointPosition>? PointMoveCompleted;

    /// <summary>
    /// Pixel size of the minimap image, the unit of a point's X/Y.
    /// </summary>
    public PixelSize MapPixelSize { get; private set; }

    /// <summary>
    /// Removes every marker and takes the size of the given minimap.
    /// </summary>
    public void Reset(Bitmap minimap)
    {
        canvas.Children.Clear();
        markers.Clear();
        mapSize = minimap.Size;
        MapPixelSize = minimap.PixelSize;

        return;
    }

    /// <summary>
    /// Adds a marker of the point, and makes it draggable. Hovering it shows the move cursor.
    /// The marker of a point reserved to be removed is half transparent; it works the same.
    /// </summary>
    public void Add(Marker marker, MapPoint point, bool reserved)
    {
        var control = marker.Control;
        control.Opacity = (reserved) ? ReservedOpacity : 1;
        control.Cursor = moveCursor;
        control.PointerPressed += (sender, e) => OnPressed(control, point, e);
        control.PointerMoved += (sender, e) => OnMoved(point, e);
        control.PointerReleased += (sender, e) => OnReleased(point, e);

        markers.Add(point, marker);
        Place(control, point);
        canvas.Children.Add(control);

        return;
    }

    /// <summary>
    /// Moves the point to the position in minimap pixels (origin: top left), clamped into the minimap, as one completed move.
    /// </summary>
    public void MovePoint(MapPoint point, double x, double y)
    {
        var before = point.GetPosition();
        point.SetPixelPosition(x, y, MapPixelSize);
        ShowMoved(point);
        CompleteMove(point, before);

        return;
    }

    /// <summary>
    /// Puts the point back to the position as it is (e.g. from the history). Not a move of its own: nothing is completed.
    /// </summary>
    public void RestorePosition(MapPoint point, PointPosition position)
    {
        point.SetPosition(position);
        ShowMoved(point);

        return;
    }

    /// <summary>
    /// Returns the visible bounds of the point's marker in the coordinates of the given visual (e.g. an unscaled overlay).
    /// Computed from the point, not the marker's layout, so it is right even before the moved marker is laid out again.
    /// </summary>
    public Rect GetMarkerBounds(MapPoint point, Visual relativeTo)
    {
        var marker = markers[point];
        var center = map.TranslatePoint(GetCenter(point), relativeTo) ?? default;
        var controlTopLeft = center - new Vector(marker.Control.Width / 2, marker.Control.Height / 2);

        return marker.VisibleBounds.Translate(controlTopLeft);
    }

    /// <summary>
    /// Returns the pointer's position in minimap pixels, or null if it is outside the minimap.
    /// </summary>
    public Point? GetPixelPosition(PointerEventArgs e)
    {
        var position = e.GetPosition(map);
        var insideMap = new Rect(mapSize).Contains(position);
        if (!insideMap)
            return null;

        return ToPixels(position);
    }

    /// <summary>
    /// Grabs the marker with the left button, where it is pressed; reports a right click.
    /// Any press on a marker stays with it (e.g. no menu of the map behind).
    /// </summary>
    private void OnPressed(Control marker, MapPoint point, PointerPressedEventArgs e)
    {
        e.Handled = true;
        var buttons = e.GetCurrentPoint(marker).Properties;
        if (buttons.IsRightButtonPressed)
        {
            PointRightClicked?.Invoke(point);
            return;
        }

        if (!buttons.IsLeftButtonPressed)
            return;

        pressedPoint = point;
        positionBeforeDrag = point.GetPosition();
        grabOffset = e.GetPosition(map) - GetCenter(point);
        pressPosition = e.GetPosition(null);
        leftDeadZone = false;
        e.Pointer.Capture(marker);

        return;
    }

    /// <summary>
    /// Drags the grabbed point to the pointer, once the pointer has left the dead zone.
    /// A right button pressed meanwhile cancels the drag: with the left button held, that press arrives as a move, not a press.
    /// </summary>
    private void OnMoved(MapPoint point, PointerEventArgs e)
    {
        if (pressedPoint != point)
            return;

        if (e.GetCurrentPoint(null).Properties.PointerUpdateKind == PointerUpdateKind.RightButtonPressed)
        {
            CancelDrag(point, e);
            return;
        }

        leftDeadZone = leftDeadZone || (Point.Distance(e.GetPosition(null), pressPosition) > DeadZoneRadius);
        if (!leftDeadZone)
            return;

        var center = ToPixels(e.GetPosition(map) - grabOffset);
        point.SetPixelPosition(center.X, center.Y, MapPixelSize);
        ShowMoved(point);

        return;
    }

    /// <summary>
    /// Releases the grabbed point: completes its drag, or, if it was not dragged, it was clicked.
    /// </summary>
    private void OnReleased(MapPoint point, PointerReleasedEventArgs e)
    {
        if (pressedPoint != point)
            return;

        var clicked = !leftDeadZone;
        pressedPoint = null;
        e.Pointer.Capture(null);
        e.Handled = true;

        if (clicked)
            PointClicked?.Invoke(point);
        else
            CompleteMove(point, positionBeforeDrag);

        return;
    }

    /// <summary>
    /// Lets go of the grabbed point, back where it was grabbed. Not a move: nothing is completed.
    /// The left button's release after it is neither a click nor a drag.
    /// </summary>
    private void CancelDrag(MapPoint point, PointerEventArgs e)
    {
        pressedPoint = null;
        e.Pointer.Capture(null);
        RestorePosition(point, positionBeforeDrag);

        return;
    }

    /// <summary>
    /// Places the moved point's marker, and reports the move.
    /// </summary>
    private void ShowMoved(MapPoint point)
    {
        Place(markers[point].Control, point);
        PointMoved?.Invoke(point);

        return;
    }

    /// <summary>
    /// Reports a completed move, if the point is not where it was before.
    /// </summary>
    private void CompleteMove(MapPoint point, PointPosition before)
    {
        if (point.GetPosition() != before)
            PointMoveCompleted?.Invoke(point, before);

        return;
    }

    /// <summary>
    /// Centers every marker on its point.
    /// </summary>
    private void PlaceAll()
    {
        foreach (var (point, marker) in markers)
            Place(marker.Control, point);

        return;
    }

    /// <summary>
    /// Centers the marker on its point, mapped from the minimap onto the marker canvas.
    /// Skipped until the minimap is laid out; it is placed then.
    /// </summary>
    private void Place(Control marker, MapPoint point)
    {
        var center = map.TranslatePoint(GetCenter(point), canvas);
        if (center == null)
            return;

        Canvas.SetLeft(marker, center.Value.X - (marker.Width / 2));
        Canvas.SetTop(marker, center.Value.Y - (marker.Height / 2));

        return;
    }

    /// <summary>
    /// Converts a position in the minimap's layout (before it is scaled) into minimap pixels.
    /// </summary>
    private Point ToPixels(Point layoutPosition)
        => new Point(layoutPosition.X / mapSize.Width * MapPixelSize.Width, layoutPosition.Y / mapSize.Height * MapPixelSize.Height);

    /// <summary>
    /// Returns the point's position in the minimap's layout, before it is scaled.
    /// </summary>
    private Point GetCenter(MapPoint point)
        => new Point(point.U * mapSize.Width, point.V * mapSize.Height);
}
