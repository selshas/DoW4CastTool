namespace DoW4CastTool.WebServer;

/// <summary>
/// Stores the placeholder text data as a plain text file.
/// </summary>
public sealed class TextDataStore : FileDataStore<string>
{
    /// <summary>
    /// Creates the store in the given data directory.
    /// </summary>
    public TextDataStore(string directoryPath)
        : base(directoryPath, "TextData.txt")
    {
        return;
    }

    protected override string DefaultValue => string.Empty;

    /// <summary>
    /// The text is stored as is.
    /// </summary>
    protected override string Serialize(string data) => data;

    /// <summary>
    /// The text is stored as is.
    /// </summary>
    protected override string Deserialize(string content) => content;
}
