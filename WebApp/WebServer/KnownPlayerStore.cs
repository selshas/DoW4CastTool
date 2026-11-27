namespace DoW4CastTool.WebServer;

/// <summary>
/// Stores the player names used before, one per line. Names are unique and sorted, ignoring case.
/// </summary>
public sealed class KnownPlayerStore : FileDataStore<List<string>>
{
    /// <summary>
    /// Creates the store in the given data directory.
    /// </summary>
    public KnownPlayerStore(string directoryPath)
        : base(directoryPath, "PlayerNames.txt")
    {
        return;
    }

    protected override List<string> DefaultValue => new List<string>();

    /// <summary>
    /// Writes one name per line.
    /// </summary>
    protected override string Serialize(List<string> data) => string.Join(Environment.NewLine, data);

    /// <summary>
    /// Reads one name per line.
    /// </summary>
    protected override List<string> Deserialize(string content) => Normalize(content.Split('\n'));

    /// <summary>
    /// Adds the names which are not known yet. Returns the updated names.
    /// </summary>
    public Task<List<string>> MergeAsync(IEnumerable<string> names)
        => UpdateAsync(knownNames => Normalize(knownNames.Concat(names)));

    /// <summary>
    /// Removes the name, ignoring case. Returns the updated names.
    /// </summary>
    public Task<List<string>> RemoveAsync(string name)
        => UpdateAsync(knownNames => knownNames.Where(knownName => !string.Equals(knownName, name, StringComparison.OrdinalIgnoreCase)).ToList());

    /// <summary>
    /// Trims the names, then drops the empty ones and the duplicates, and sorts them. Case is ignored.
    /// </summary>
    private static List<string> Normalize(IEnumerable<string> names)
        => names
            .Select(name => name.Trim())
            .Where(name => name.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Order(StringComparer.OrdinalIgnoreCase)
            .ToList();
}
