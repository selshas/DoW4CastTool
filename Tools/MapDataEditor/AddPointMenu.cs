using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace DoW4CastTool.MapDataEditor;

/// <summary>
/// The colors of a menu button: its background, and its text when enabled and when disabled.
/// </summary>
public sealed record ButtonColors(Color Background, Color Foreground, Color DisabledForeground);

/// <summary>
/// A little menu of buttons at a spot of the minimap, each adding a new point there. Picking one closes the menu.
/// Shown on the unscaled overlay above the minimap, like the form over a point.
/// </summary>
public sealed class AddPointMenu
{
    /// <summary>
    /// A button of the menu: its icon and label, its colors, and what picking it does. Without an action, the button is disabled.
    /// </summary>
    public sealed record Item(Control Icon, string Label, ButtonColors Colors, Action? Pick);

    private const double IconSize = 32; // The icon images, transparent border included.
    private const double IconOverlap = 6; // The icon's transparent border overlaps the button's padding, keeping the button thin.
    private const double DisabledIconOpacity = 0.4;

    private const double HoverShade = 0.15;   // Hovered buttons are lighter by this much.
    private const double PressedShade = -0.15; // Pressed buttons are darker by this much.

    private readonly Canvas overlay;
    private readonly StackPanel buttons = new StackPanel { Spacing = 4 };
    private readonly Border menu;

    public AddPointMenu(Canvas overlay)
    {
        this.overlay = overlay;

        menu = OverlayPopup.CreateFrame(buttons, 6);

        return;
    }

    /// <summary>
    /// Opens the menu of the items, with its top left corner at the position on the overlay, kept inside the overlay.
    /// </summary>
    public void Open(Point position, IEnumerable<Item> items)
    {
        buttons.Children.Clear();
        foreach (var item in items)
            buttons.Children.Add(CreateButton(item));

        if (!overlay.Children.Contains(menu))
            overlay.Children.Add(menu);

        menu.Measure(Size.Infinity);
        Canvas.SetLeft(menu, Math.Clamp(position.X, 0, Math.Max(0, overlay.Bounds.Width - menu.DesiredSize.Width)));
        Canvas.SetTop(menu, Math.Clamp(position.Y, 0, Math.Max(0, overlay.Bounds.Height - menu.DesiredSize.Height)));

        return;
    }

    /// <summary>
    /// Closes the menu.
    /// </summary>
    public void Close()
    {
        overlay.Children.Remove(menu);

        return;
    }

    /// <summary>
    /// Creates the button of the item: its icon left of its label, colored by it. Picking it closes the menu, then runs its action.
    /// </summary>
    private Button CreateButton(Item item)
    {
        var enabled = (item.Pick != null);

        var icon = item.Icon;
        icon.Width = IconSize;
        icon.Height = IconSize;
        icon.Margin = new Thickness(0, -IconOverlap);
        icon.Opacity = (enabled) ? 1 : DisabledIconOpacity;

        var content = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8,
        };
        content.Children.Add(icon);
        content.Children.Add(new TextBlock
        {
            Text = item.Label,
            FontWeight = FontWeight.Bold,
            VerticalAlignment = VerticalAlignment.Center,
        });

        var button = new Button
        {
            Content = content,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Left,
            Padding = new Thickness(4, 4, 8, 4),
            IsEnabled = enabled,
        };
        button.Click += (sender, e) =>
        {
            Close();
            item.Pick?.Invoke();
        };

        // The theme's button template reads its colors from these resources, for each state.
        var colors = item.Colors;
        button.Resources["ButtonBackground"] = new SolidColorBrush(colors.Background);
        button.Resources["ButtonBackgroundPointerOver"] = new SolidColorBrush(Shade(colors.Background, HoverShade));
        button.Resources["ButtonBackgroundPressed"] = new SolidColorBrush(Shade(colors.Background, PressedShade));
        button.Resources["ButtonBackgroundDisabled"] = new SolidColorBrush(colors.Background);
        button.Resources["ButtonForeground"] = new SolidColorBrush(colors.Foreground);
        button.Resources["ButtonForegroundPointerOver"] = new SolidColorBrush(colors.Foreground);
        button.Resources["ButtonForegroundPressed"] = new SolidColorBrush(colors.Foreground);
        button.Resources["ButtonForegroundDisabled"] = new SolidColorBrush(colors.DisabledForeground);

        return button;
    }

    /// <summary>
    /// Returns the color lighter (positive amount) or darker (negative amount), by the fraction toward white or black.
    /// </summary>
    private static Color Shade(Color color, double amount)
    {
        var target = (amount > 0) ? 255 : 0;
        var weight = Math.Abs(amount);
        byte Mix(byte channel) => (byte)Math.Round(channel + ((target - channel) * weight));

        return Color.FromArgb(color.A, Mix(color.R), Mix(color.G), Mix(color.B));
    }
}
