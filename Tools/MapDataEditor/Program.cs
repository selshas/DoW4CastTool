using Avalonia;

namespace DoW4CastTool.MapDataEditor;

public static class Program
{
    /// <summary>
    /// Entry point. Starts the editor window.
    /// </summary>
    [STAThread]
    public static void Main(string[] args)
        => BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);

    /// <summary>
    /// Configures the Avalonia application. Also used by the XAML previewer of the IDE.
    /// </summary>
    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>().UsePlatformDetect();
}
