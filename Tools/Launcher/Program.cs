using System.Diagnostics;
using System.Net.Sockets;
using System.Runtime.InteropServices;

namespace DoW4CastTool.Launcher;

/// <summary>
/// Starts the cast tool from the published folder, where it sits next to both apps: the web app first, then the overlay once the web
/// server answers (the overlay quits if it cannot connect at startup). A running web server only opens the browser again (single instance).
/// </summary>
public static class Program
{
    private const string WebServerFileName = "DoW4CastTool.WebServer.exe";
    private const string OverlayFileName = "DoW4 Cast Tool.exe";

    private const int ServerPort = 5170; // The web server's default -port, and the overlay's default -serverPort.
    private static readonly TimeSpan ServerWaitLimit = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan ServerPollInterval = TimeSpan.FromMilliseconds(200);

    private const string Caption = "DoW4 Cast Tool Launcher";

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int MessageBox(IntPtr owner, string text, string caption, uint type);
    private const uint MB_ICONERROR = 0x00000010;

    /// <summary>
    /// Entry point. Starts the web server, waits for it to answer, then starts the overlay. Reports a missing app or a server that never
    /// answers in a message box.
    /// </summary>
    public static void Main()
    {
        var webServerPath = Path.Combine(AppContext.BaseDirectory, WebServerFileName);
        var overlayPath = Path.Combine(AppContext.BaseDirectory, OverlayFileName);
        if (!File.Exists(webServerPath) || !File.Exists(overlayPath))
        {
            ShowError($"Place the launcher next to '{WebServerFileName}' and '{OverlayFileName}'.");
            return;
        }

        StartApp(webServerPath);

        if (!WaitForServer())
        {
            ShowError($"The web server did not answer on port {ServerPort} within {ServerWaitLimit.TotalSeconds} seconds. See its Logs folder.");
            return;
        }

        StartApp(overlayPath);

        return;
    }

    /// <summary>
    /// Starts the app in its own folder, where it finds its Content, Shared and Data folders.
    /// </summary>
    private static void StartApp(string path)
    {
        Process.Start(new ProcessStartInfo
        {
            FileName = path,
            WorkingDirectory = AppContext.BaseDirectory,
            UseShellExecute = false,
        });

        return;
    }

    /// <summary>
    /// Returns whether the web server accepts connections on its port before the wait limit.
    /// </summary>
    private static bool WaitForServer()
    {
        var waiting = Stopwatch.StartNew();
        while (waiting.Elapsed < ServerWaitLimit)
        {
            if (IsServerListening())
                return true;

            Thread.Sleep(ServerPollInterval);
        }

        return false;
    }

    /// <summary>
    /// Returns whether a connection to the web server's port succeeds.
    /// </summary>
    private static bool IsServerListening()
    {
        try
        {
            using var client = new TcpClient();
            client.Connect("localhost", ServerPort);
            return true;
        }
        catch (SocketException)
        {
            return false;
        }
    }

    /// <summary>
    /// Shows the error in a message box: the launcher has no console.
    /// </summary>
    private static void ShowError(string message)
        => MessageBox(IntPtr.Zero, message, Caption, MB_ICONERROR);
}
