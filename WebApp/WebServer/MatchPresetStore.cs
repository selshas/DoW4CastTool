using System.Text.Json;

namespace DoW4CastTool.WebServer;

/// <summary>
/// Stores the match presets as JSON. Empty until the web app saves its first preset.
/// </summary>
public sealed class MatchPresetStore : FileDataStore<List<MatchData>>
{
    /// <summary>
    /// Creates the store in the given data directory.
    /// </summary>
    public MatchPresetStore(string directoryPath)
        : base(directoryPath, "MatchDataPresets.json")
    {
        return;
    }

    protected override List<MatchData> DefaultValue => new List<MatchData>();

    /// <summary>
    /// Writes the presets as JSON.
    /// </summary>
    protected override string Serialize(List<MatchData> data) => JsonSerializer.Serialize(data, AppJsonContext.Default.ListMatchData);

    /// <summary>
    /// Reads the presets from JSON.
    /// </summary>
    protected override List<MatchData> Deserialize(string content) => JsonSerializer.Deserialize(content, AppJsonContext.Default.ListMatchData) ?? DefaultValue;
}
