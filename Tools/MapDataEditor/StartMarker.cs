using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace DoW4CastTool.MapDataEditor;

/// <summary>
/// The start location marker, from Shared/Images/start_icon (see its manifest.json). Three layers:
///   base.png        : drawn as is.
///   colormask.png   : a pure white disc multiplied by the tint, which is just the tint through the mask's alpha.
///   label_{A~F}.png : the start location's letter.
/// Drawn at the images' own pixel size on screen, above the strategic point markers.
/// </summary>
public static class StartMarker
{
    public const int MaxCount = 6; // Labels A~F.

    private const double MenuIconPadding = 6; // No transparent border, unlike the point icons: padded to look as large as their discs.

    public static readonly ButtonColors MenuColors = new ButtonColors(Color.Parse("#5A6069"), Colors.White, Color.Parse("#8C9199"));

    private static readonly IBrush plateTint = new SolidColorBrush(Color.Parse("#333333")); // The editor has no team colors.
    private static readonly Bitmap baseImage = EmbeddedImage.Load("start_icon/base.png");
    private static readonly Rect visibleBounds = EmbeddedImage.GetVisibleBounds(baseImage); // The base is the marker's outline.
    private static readonly Bitmap colorMask = EmbeddedImage.Load("start_icon/colormask.png");
    private static readonly Dictionary<char, Bitmap> labelImages = new Dictionary<char, Bitmap>();

    /// <summary>
    /// Creates the marker of the start location of the index, lettered A, B, C... (index below <see cref="MaxCount"/>).
    /// </summary>
    public static Marker Create(int index)
    {
        var label = (char)('A' + index);
        if (!labelImages.TryGetValue(label, out var labelImage))
        {
            labelImage = EmbeddedImage.Load($"start_icon/label_{label}.png");
            labelImages.Add(label, labelImage);
        }

        var marker = CreatePlate();
        marker.Width = baseImage.PixelSize.Width;
        marker.Height = baseImage.PixelSize.Height;
        marker.ZIndex = 1;
        marker.Children.Add(new Image { Source = labelImage });

        return new Marker(marker, visibleBounds);
    }

    /// <summary>
    /// Creates the icon of a start location, without a letter, for the menu adding points. Sized by the caller; the plate is padded inside.
    /// </summary>
    public static Control CreateIcon()
        => new Border
        {
            Child = CreatePlate(),
            Padding = new Thickness(MenuIconPadding),
        };

    /// <summary>
    /// Creates the base and the tinted color plate, filling the size given to them.
    /// </summary>
    private static Panel CreatePlate()
    {
        var plate = new Panel();
        plate.Children.Add(new Image { Source = baseImage });
        plate.Children.Add(new Rectangle
        {
            Fill = plateTint,
            OpacityMask = new ImageBrush(colorMask),
        });

        return plate;
    }
}
