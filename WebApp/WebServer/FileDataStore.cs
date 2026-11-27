namespace DoW4CastTool.WebServer;

/// <summary>
/// Base class for data stored in a single local file.
/// Handles the file access boilerplate: exclusive access, missing file, and safe replacement on save.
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
    public Task<T> LoadAsync()
        => AccessExclusivelyAsync(ReadAsync);

    /// <summary>
    /// Saves the data, then returns it.
    /// </summary>
    public Task<T> SaveAsync(T data)
        => AccessExclusivelyAsync(async () =>
        {
            await WriteAsync(data);

            return data;
        });

    /// <summary>
    /// Reads the data, applies the change, and saves the result as one step, so no other access comes in between.
    /// </summary>
    public Task<T> UpdateAsync(Func<T, T> change)
        => AccessExclusivelyAsync(async () =>
        {
            var data = change(await ReadAsync());
            await WriteAsync(data);

            return data;
        });

    /// <summary>
    /// Runs the given file access while holding the lock, so reads and writes never overlap.
    /// </summary>
    private async Task<TResult> AccessExclusivelyAsync<TResult>(Func<Task<TResult>> access)
    {
        await fileLock.WaitAsync();
        try
        {
            return await access();
        }
        finally
        {
            fileLock.Release();
        }
    }

    /// <summary>
    /// Reads the file. Returns <see cref="DefaultValue"/> if it does not exist.
    /// </summary>
    private async Task<T> ReadAsync()
    {
        if (!File.Exists(filePath))
            return DefaultValue;

        var content = await File.ReadAllTextAsync(filePath);

        return Deserialize(content);
    }

    /// <summary>
    /// Writes to a temporary file first, then replaces the target,
    /// so an interrupted write never leaves a half-written file behind.
    /// </summary>
    private async Task WriteAsync(T data)
    {
        var content = Serialize(data);
        var tempFilePath = filePath + ".tmp";

        Directory.CreateDirectory(directoryPath);
        await File.WriteAllTextAsync(tempFilePath, content);
        File.Move(tempFilePath, filePath, overwrite: true);

        return;
    }
}
