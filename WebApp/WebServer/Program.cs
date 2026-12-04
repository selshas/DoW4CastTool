using System.Diagnostics;
using System.Net;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.FileProviders;

namespace DoW4CastTool.WebServer;

public static class Program
{
    private const string SingleInstanceMutexName = "DoW4CastTool.WebServer.SingleInstance";

    private const string DefaultAppUrl = "http://localhost";
    private const int MinPort = 1;

    private const string SharedUrlPath = "/shared";

    private static readonly Dictionary<string, CmdArgument> cmdArguments = new[]
    {
        new CmdArgument("-port", "5170"),
        new CmdArgument("-storagePath", "Data"),
        new CmdArgument("-contentPath", "Content"),
        new CmdArgument("-sharedPath", "Shared"),
        new CmdArgument("-noBrowser"),
    }.ToDictionary(cmdArgument => cmdArgument.Name, StringComparer.OrdinalIgnoreCase);
    private static string[] commandLineArgs = Array.Empty<string>();

    /// <summary>
    /// Entry point. Hosts the local web application (wwwroot, embedded in the executable) and its API on localhost,
    /// then opens the web application in the default browser unless `-noBrowser` is given.
    /// If an instance is already running, only opens the browser and exits.
    /// The port and the paths can be overridden by the `-port {PORT}`, `-storagePath {PATH}`, `-contentPath {PATH}` and `-sharedPath {PATH}` command line arguments.
    /// Relative paths are resolved from the executable's directory. The content and shared folders are shared with the overlay, and must exist.
    /// </summary>
    public static void Main(string[] args)
    {
        AppLogger.LogUnhandledExceptions();

        commandLineArgs = args;

        TryGetArg("-port", out var portValue); // Always true: '-port' has a default value.
        var port = ParsePortValue(portValue);
        if (port == -1)
        {
            AppLogger.Error($"Invalid '-port' argument. It has non-digit letter or out of valid port range. Usage: -port <{MinPort}-{IPEndPoint.MaxPort}>");
            Environment.ExitCode = 1;

            return;
        }

        var contentDirectory = ResolveRequiredDirectory("-contentPath");
        var sharedDirectory = ResolveRequiredDirectory("-sharedPath");
        if ((contentDirectory == string.Empty) || (sharedDirectory == string.Empty))
        {
            Environment.ExitCode = 1;

            return;
        }

        var appUrl = $"{DefaultAppUrl}:{port}";
        var opensBrowser = !TryGetArg("-noBrowser", out _);

        using var singleInstanceMutex = new Mutex(true, SingleInstanceMutexName, out var createdNew);
        if (!createdNew)
        {
            if (opensBrowser)
                OpenBrowser(appUrl);

            return;
        }

        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseUrls(appUrl);
        builder.Logging.AddFilter("Microsoft.AspNetCore", LogLevel.Warning);
        builder.Environment.WebRootFileProvider = new ManifestEmbeddedFileProvider(typeof(Program).Assembly, "wwwroot");
        builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.TypeInfoResolverChain.Insert(0, AppJsonContext.Default));

        TryGetArg("-storagePath", out var storagePath); // Always true: '-storagePath' has a default value.
        var storageDirectory = Path.Combine(AppContext.BaseDirectory, storagePath);
        builder.Services.AddSingleton(new MatchPresetStore(storageDirectory));
        builder.Services.AddSingleton(new KnownPlayerStore(storageDirectory));
        builder.Services.AddSingleton(new AppSettingsStore(storageDirectory));
        builder.Services.AddSingleton(new OverlayLink());

        var app = builder.Build();

        app.UseWebSockets();
        app.UseDefaultFiles();
        app.UseStaticFiles(new StaticFileOptions
        {
            OnPrepareResponse = RequireRevalidation,
        });
        app.UseStaticFiles(new StaticFileOptions
        {
            FileProvider = new PhysicalFileProvider(contentDirectory),
            RequestPath = ContentCatalog.UrlPath,
            OnPrepareResponse = RequireRevalidation,
        });
        app.UseStaticFiles(new StaticFileOptions
        {
            FileProvider = new PhysicalFileProvider(sharedDirectory),
            RequestPath = SharedUrlPath,
            OnPrepareResponse = RequireRevalidation,
        });

        ApiEndpoints.Map(app, contentDirectory);

        if (opensBrowser)
            app.Lifetime.ApplicationStarted.Register(() => OpenBrowser(appUrl));

        app.Run();

        return;
    }

    /// <summary>
    /// Parse the port value, return -1 if the input value is not landed in the valid range or failed to be parsed.
    /// </summary>
    private static int ParsePortValue(string portValue)
    {
        var formatValidation = int.TryParse(portValue, out var port);
        var rangeValidation = ((port >= MinPort) && (port <= IPEndPoint.MaxPort));
        if (!formatValidation || !rangeValidation)
            return -1;

        return port;
    }

    /// <summary>
    /// Resolves the folder given by the path argument into a full path. Returns empty, and reports it, if the folder does not exist.
    /// </summary>
    private static string ResolveRequiredDirectory(string argumentName)
    {
        TryGetArg(argumentName, out var path); // Always true: path arguments have a default value.
        var directory = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, path));
        if (!Directory.Exists(directory))
        {
            AppLogger.Error($"Folder not found: '{directory}'. Usage: {argumentName} <PATH>");
            return string.Empty;
        }

        return directory;
    }

    /// <summary>
    /// Finds the command line argument registered by the given name.
    /// - Given on the command line : returns true. The output is the following value, or empty if the argument is a flag (or the value is missing).
    /// - Absent, but has a default value : returns true, treated as given with the default value.
    /// - Absent, and is a flag : returns false. The output is empty.
    /// Throws if the name is not registered in <see cref="cmdArguments"/>.
    /// </summary>
    private static bool TryGetArg(string name, out string value)
    {
        var cmdArgument = cmdArguments[name];
        var argumentIndex = Array.FindIndex(commandLineArgs, arg => string.Equals(arg, cmdArgument.Name, StringComparison.OrdinalIgnoreCase));
        var takesValue = (cmdArgument.DefaultValue != null);
        
        value = string.Empty;

        if (argumentIndex < 0)
        {
            value = cmdArgument.DefaultValue ?? string.Empty;
            return takesValue;
        }

        if (!takesValue)
            return true;

        var valueIndex = argumentIndex + 1;
        if (valueIndex < commandLineArgs.Length)
            value = commandLineArgs[valueIndex];

        return true;
    }

    /// <summary>
    /// Makes the browser check a file with the server before using its cached copy (304 when unchanged),
    /// so a rebuilt page or an edited content file shows on the next load, not a stale cached one.
    /// </summary>
    private static void RequireRevalidation(StaticFileResponseContext context) => context.Context.Response.Headers.CacheControl = "no-cache";

    /// <summary>
    /// Opens the given url in the default browser.
    /// </summary>
    private static void OpenBrowser(string url)
    {
        Process.Start(new ProcessStartInfo
        {
            FileName = url,
            UseShellExecute = true,
        });

        return;
    }
}
