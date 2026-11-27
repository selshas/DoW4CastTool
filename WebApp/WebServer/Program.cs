using System.Diagnostics;
using System.Net;
using Microsoft.Extensions.FileProviders;

namespace DoW4CastTool.WebServer;

public static class Program
{
    private const string SingleInstanceMutexName = "DoW4CastTool.WebServer.SingleInstance";

    private const string DefaultAppUrl = "http://localhost";
    private const int MinPort = 1;

    private static readonly Dictionary<string, CmdArgument> cmdArguments = new[]
    {
        new CmdArgument("-port", "5170"),
        new CmdArgument("-storagePath", "Data"),
        new CmdArgument("-noBrowser"),
    }.ToDictionary(cmdArgument => cmdArgument.Name, StringComparer.OrdinalIgnoreCase);
    private static string[] commandLineArgs = Array.Empty<string>();

    /// <summary>
    /// Entry point. Hosts the local web application (wwwroot, embedded in the executable) and its API on localhost,
    /// then opens the web application in the default browser unless `-noBrowser` is given.
    /// If an instance is already running, only opens the browser and exits.
    /// The port and the storage path can be overridden by the `-port {PORT}` and `-storagePath {PATH}` command line arguments.
    /// A relative storage path is resolved from the executable's directory.
    /// </summary>
    public static void Main(string[] args)
    {
        commandLineArgs = args;

        TryGetArg("-port", out var portValue); // Always true: '-port' has a default value.
        var port = ParsePortValue(portValue);
        if (port == -1)
        {
            Console.Error.WriteLine($"Invalid '-port' argument. It has non-digit letter or out of valid port range. Usage: -port <{MinPort}-{IPEndPoint.MaxPort}>");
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
        builder.Services.AddSingleton(new TextDataStore(storageDirectory));

        var app = builder.Build();

        app.UseDefaultFiles();
        app.UseStaticFiles();

        app.MapGet("/api/data", GetData);
        app.MapPut("/api/data", PutData);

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
    /// GET /api/data : Returns the latest saved data.
    /// </summary>
    private static async Task<IResult> GetData(TextDataStore store)
    {
        var text = await store.LoadAsync();

        return Results.Ok(new TextData(text));
    }

    /// <summary>
    /// PUT /api/data : Saves the received data, then responds with the saved data.
    /// </summary>
    private static async Task<IResult> PutData(TextData data, TextDataStore store)
    {
        if (data.Text == null)
            return Results.BadRequest("'text' is required.");

        await store.SaveAsync(data.Text);

        return Results.Ok(data);
    }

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
