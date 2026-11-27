using System.Text.Json;

namespace DoW4CastTool.WebServer;

/// <summary>
/// Settings of the web app.
/// </summary>
public sealed class AppSettings
{
    public int Language { get; set; } // Index in the content's "names": 0 English, 1 Korean, ...
}

/// <summary>
/// Stores the web app settings as JSON.
/// </summary>
public sealed class AppSettingsStore : FileDataStore<AppSettings>
{
    /// <summary>
    /// Creates the store in the given data directory.
    /// </summary>
    public AppSettingsStore(string directoryPath)
        : base(directoryPath, "Settings.json")
    {
        return;
    }

    protected override AppSettings DefaultValue => new AppSettings();

    /// <summary>
    /// Writes the settings as JSON.
    /// </summary>
    protected override string Serialize(AppSettings data) => JsonSerializer.Serialize(data, AppJsonContext.Default.AppSettings);

    /// <summary>
    /// Reads the settings from JSON.
    /// </summary>
    protected override AppSettings Deserialize(string content) => JsonSerializer.Deserialize(content, AppJsonContext.Default.AppSettings) ?? DefaultValue;
}
