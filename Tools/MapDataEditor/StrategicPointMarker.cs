using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace DoW4CastTool.MapDataEditor;

/// <summary>
/// The marker of a strategic point: the icon of its type, from Shared/Images, at the icon's own pixel size on screen.
/// Each type also has the colors of its button in the menu adding points, after its icon.
/// </summary>
public static class StrategicPointMarker
{
    private sealed record Style(string IconPath, ButtonColors MenuColors);
    private sealed record Icon(Bitmap Image, Rect VisibleBounds);

    private static readonly Dictionary<string, Style> styles = new Dictionary<string, Style>
    {
        [StrategicPoint.Requisition] = new Style("point_requisition.png", new ButtonColors(Color.Parse("#E09A30"), Color.Parse("#1A1208"), Color.Parse("#7A5A2A"))),
        [StrategicPoint.Power] = new Style("point_power.png", new ButtonColors(Color.Parse("#2A62D0"), Colors.White, Color.Parse("#8FA8D8"))),
        [StrategicPoint.VictoryPoint] = new Style("point_victory.png", new ButtonColors(Color.Parse("#F2F2F2"), Colors.Black, Color.Parse("#B4B4B4"))),
    };
    private static readonly Dictionary<string, Icon> icons = new Dictionary<string, Icon>();

    /// <summary>
    /// Creates the marker of a strategic point of the type. Returns null for an unknown type.
    /// </summary>
    public static Marker? Create(string type)
    {
        if (!styles.ContainsKey(type))
            return null;

        var icon = GetIcon(type);
        var control = new Image
        {
            Source = icon.Image,
            Width = icon.Image.PixelSize.Width,
            Height = icon.Image.PixelSize.Height,
        };

        return new Marker(control, icon.VisibleBounds);
    }

    /// <summary>
    /// Creates the icon of the type for the menu adding points: the whole icon image. Sized by the caller.
    /// </summary>
    public static Control CreateIcon(string type)
        => new Image { Source = GetIcon(type).Image };

    /// <summary>
    /// Returns the icon of the type, loaded on first use.
    /// </summary>
    private static Icon GetIcon(string type)
    {
        if (!icons.TryGetValue(type, out var icon))
        {
            var image = EmbeddedImage.Load(styles[type].IconPath);
            icon = new Icon(image, EmbeddedImage.GetVisibleBounds(image));
            icons.Add(type, icon);
        }

        return icon;
    }

    /// <summary>
    /// Returns the colors of the type's button in the menu adding points.
    /// </summary>
    public static ButtonColors GetMenuColors(string type)
        => styles[type].MenuColors;
}
