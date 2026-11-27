namespace DoW4CastTool.WebServer;

/// <summary>
/// Base class for data stored in a single local file.
/// Handles the file access boilerplate: thread-safe access, missing file, and safe replacement on save.
/// Terminal stores only define the file name, the default value, and the conversion between the data and its file content.
/// </summary>
public abstract class FileDataStore<T>
{
    private readonly string directoryPath;
    private readonly string filePath;
    private readonly SemaphoreSlim fileLock = new SemaphoreSlim(1, 1);

    /// <summary>
    /// Creates a store that reads and writes `{directoryPath}/{fileName}`.
    /// </summary>
    protected FileDataStore(string directoryPath, string fileName)
    {
        this.directoryPath = directoryPath;
        filePath = Path.Combine(directoryPath, fileName);

        return;
    }

    /// <summary>
    /// Value returned by <see cref="LoadAsync"/> when nothing has been saved yet.
    /// </summary>
    protected abstract T DefaultValue { get; }

    /// <summary>
    /// Converts the data into the file content.
    /// </summary>
    protected abstract string Serialize(T data);

    /// <summary>
    /// Converts the file content back into the data.
    /// </summary>
    protected abstract T Deserialize(string content);

    /// <summary>
    /// Reads the latest saved data. Returns <see cref="DefaultValue"/> if nothing has been saved yet.
    /// </summary>
    public async Task<T> LoadAsync()
    {
        var content = default(string);

        await fileLock.WaitAsync();
        try
        {
            if (File.Exists(filePath))
                content = await File.ReadAllTextAsync(filePath);
        }
        finally
        {
            fileLock.Release();
        }

        return (content == null)
            ? DefaultValue
            : Deserialize(content);
    }

    /// <summary>
    /// Saves the data. Writes to a temporary file first, then replaces the target,
    /// so an interrupted write never leaves a half-written file behind.
    /// </summary>
    public async Task SaveAsync(T data)
    {
        var content = Serialize(data);
        var tempFilePath = filePath + ".tmp";

        await fileLock.WaitAsync();
        try
        {
            Directory.CreateDirectory(directoryPath);
            await File.WriteAllTextAsync(tempFilePath, content);
            File.Move(tempFilePath, filePath, overwrite: true);
        }
        finally
        {
            fileLock.Release();
        }

        return;
    }
}
