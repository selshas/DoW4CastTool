using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;

namespace DoW4CastTool.MapDataEditor;

public partial class App : Application
{
    /// <summary>
    /// Loads the application resources and styles (App.axaml).
    /// </summary>
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);

        return;
    }

    /// <summary>
    /// Opens the editor window. A folder path given as the first command line argument is opened right away
    /// (e.g. a map folder dropped onto the executable).
    /// </summary>
    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var mainWindow = new MainWindow();
            if ((desktop.Args != null) && (desktop.Args.Length > 0))
                mainWindow.OpenFolder(desktop.Args[0]);

            desktop.MainWindow = mainWindow;
        }

        base.OnFrameworkInitializationCompleted();

        return;
    }
}
