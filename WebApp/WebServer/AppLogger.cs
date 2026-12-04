namespace DoW4CastTool.WebServer;

/// <summary>
/// Writes the errors the server reports (e.g. a startup failure) to the console and to a log file, so the reason survives a console
/// window that closes at once: {executable directory}/Logs/{executable name}_{yyyy-MM-dd}.log.
/// Each entry is one line: the time, the type and the message, no stack trace.
/// </summary>
public static class AppLogger
{
    private static readonly object fileLock = new object();
    private static readonly string logFilePath = Path.Combine(
        AppContext.BaseDirectory,
        "Logs",
        $"{Path.GetFileNameWithoutExtension(Environment.ProcessPath)}_{DateTime.Now:yyyy-MM-dd}.log");

    /// <summary>
    /// Logs the exceptions nothing caught (e.g. the port already in use when the server starts), before the process ends.
    /// </summary>
    public static void LogUnhandledExceptions()
    {
        AppDomain.CurrentDomain.UnhandledException += (_, eventArgs) =>
        {
            var exception = (Exception)eventArgs.ExceptionObject;
            Error($"{exception.GetType().Name}: {exception.Message}");
        };

        return;
    }

    /// <summary>
    /// Reports an error: on the console, and appended to the log file.
    /// </summary>
    public static void Error(string message)
    {
        Console.Error.WriteLine(message);

        var entry = $"[{DateTime.Now:HH:mm:ss}] Error: {message}{Environment.NewLine}";
        try
        {
            lock (fileLock)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(logFilePath)!);
                File.AppendAllText(logFilePath, entry);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Not writable (e.g. a read-only folder): the console has it.
        }

        return;
    }
}
