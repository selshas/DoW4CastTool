namespace DoW4CastTool.MapDataEditor;

/// <summary>
/// The map folder opened last, remembered across runs in %LocalAppData%\DoW4CastTool\MapDataEditor\lastOpenedFolder.txt.
/// Failing to remember is not an error: the editor then starts from the executable's folder.
/// </summary>
public static class LastOpenedFolder
{
    private static readonly string filePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DoW4CastTool", "MapDataEditor", "lastOpenedFolder.txt");

    /// <summary>
    /// Returns where the folder picker starts: the folder holding the map opened last (e.g. Content/Maps, to pick it or another map),
    /// or the executable's folder if none is remembered or it no longer exists.
    /// </summary>
    public static string GetPickerStartPath()
    {
        var lastFolder = Load();
        var lastFolderParent = (lastFolder == null) ? null : Path.GetDirectoryName(lastFolder);

        return ((lastFolderParent != null) && Directory.Exists(lastFolderParent))
            ? lastFolderParent
            : AppContext.BaseDirectory;
    }

    /// <summary>
    /// Remembers the folder as the one opened last.
    /// </summary>
    public static void Save(string folderPath)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
            File.WriteAllText(filePath, folderPath);
        }
        catch (Exception exception) when ((exception is IOException) || (exception is UnauthorizedAccessException))
        {
            // Not remembered: the next run starts from the executable's folder.
        }

        return;
    }

    /// <summary>
    /// Returns the folder opened last, or null if none is remembered (or it cannot be read).
    /// </summary>
    private static string? Load()
    {
        try
        {
            return File.ReadAllText(filePath).Trim();
        }
        catch (Exception exception) when ((exception is IOException) || (exception is UnauthorizedAccessException))
        {
            return null;
        }
    }
}
