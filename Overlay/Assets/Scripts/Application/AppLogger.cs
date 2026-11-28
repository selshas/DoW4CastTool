using System;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;

/// <summary>
/// Writes the errors and exceptions the overlay reports (e.g. invalid content data) to a log file, so a user can report or diagnose them:
/// {application directory}/Logs/{product name}_{yyyy-MM-dd}.log, beside the executable (in the editor, the project's Logs folder).
/// Each entry is one line: the time, the type and the message, no stack trace. Starts before the first scene loads; every thread's reports are written.
/// </summary>
public static class AppLogger
{
    private static readonly object fileLock = new object();
    private static string logFilePath;

    /// <summary>
    /// Starts writing to today's log file, before the first scene loads (and its data loaders run).
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void StartLogging()
    {
        // Build: {exe dir}/{name}_Data -> {exe dir}. Editor: Overlay/Assets -> Overlay.
        var logDirectory = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Logs");
        Directory.CreateDirectory(logDirectory);
        logFilePath = Path.Combine(logDirectory, $"{Application.productName}_{DateTime.Now:yyyy-MM-dd}.log");

        // Once each, even when the editor keeps the statics between plays.
        Application.logMessageReceivedThreaded -= WriteEntry;
        Application.logMessageReceivedThreaded += WriteEntry;
        TaskScheduler.UnobservedTaskException -= ReportUnobservedTaskException;
        TaskScheduler.UnobservedTaskException += ReportUnobservedTaskException;

        return;
    }

    /// <summary>
    /// Reports the exceptions of a background task nobody awaited (e.g. a hook callback on the thread pool), which would otherwise vanish.
    /// They surface when the task is collected, so they are logged late, but logged.
    /// </summary>
    private static void ReportUnobservedTaskException(object sender, UnobservedTaskExceptionEventArgs eventArgs)
    {
        foreach (var exception in eventArgs.Exception.InnerExceptions)
            Debug.LogException(exception);

        return;
    }

    /// <summary>
    /// Appends an error or an exception to the log file. Other log types are left to Unity's own log.
    /// </summary>
    private static void WriteEntry(string message, string stackTrace, LogType type)
    {
        if ((type != LogType.Error) && (type != LogType.Exception) && (type != LogType.Assert))
            return;

        var entry = $"[{DateTime.Now:HH:mm:ss}] {type}: {message}{Environment.NewLine}";
        try
        {
            lock (fileLock)
                File.AppendAllText(logFilePath, entry);
        }
        catch (IOException)
        {
            // Not writable (e.g. a read-only folder): nothing to report it to, as reporting would log again.
        }

        return;
    }
}
