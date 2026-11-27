using System.Text.Json;
using Avalonia.Media.Imaging;

namespace DoW4CastTool.MapDataEditor;

/// <summary>
/// A map folder of the content: {Content}/Maps/{Map}/mapData.json and minimap.png.
/// Owns the minimap bitmap; dispose it when the folder is closed.
/// </summary>
public sealed class MapFolder : IDisposable
{
    public const string DataFileName = "mapData.json";
    public const string MinimapFileName = "minimap.png";

    public readonly string DirectoryPath;
    public readonly MapData Data;
    public readonly Bitmap Minimap;

    private MapFolder(string directoryPath, MapData data, Bitmap minimap)
    {
        DirectoryPath = directoryPath;
        Data = data;
        Minimap = minimap;

        return;
    }

    /// <summary>
    /// Reads the map data and the minimap of the folder. A map without a default match mode gets the one for its players.
    /// Throws if a file is missing (FileNotFoundException) or broken (JsonException, or Avalonia's image decoding error).
    /// </summary>
    public static MapFolder Load(string directoryPath)
    {
        var dataText = File.ReadAllText(Path.Combine(directoryPath, DataFileName));
        var data = JsonSerializer.Deserialize(dataText, MapDataJsonContext.Default.MapData)
            ?? throw new JsonException($"{DataFileName} is empty.");
        if (data.DefaultMatchMode == "")
            data.DefaultMatchMode = MatchMode.ForPlayerCount(data.MaxPlayerCount).Name;

        using var minimapStream = File.OpenRead(Path.Combine(directoryPath, MinimapFileName));
        var minimap = new Bitmap(minimapStream);

        return new MapFolder(directoryPath, data, minimap);
    }

    /// <summary>
    /// Saves the map data to the folder's mapData.json, without the points reserved to be removed.
    /// Throws if the file cannot be written (e.g. IOException, UnauthorizedAccessException).
    /// </summary>
    public void Save()
    {
        MapDataWriter.Write(Data.WithoutReserved(), Path.Combine(DirectoryPath, DataFileName));

        return;
    }

    /// <summary>
    /// Releases the minimap bitmap.
    /// </summary>
    public void Dispose()
    {
        Minimap.Dispose();

        return;
    }
}
