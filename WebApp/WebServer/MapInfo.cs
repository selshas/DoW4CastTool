namespace DoW4CastTool.WebServer;

/// <summary>
/// A map of the content folder: its mapData.json, plus the folder name and the minimap url, which are not in the file.
/// Fields missing in the file keep their defaults.
/// </summary>
public sealed class MapInfo
{
    public string Name { get; set; } = ""; // The folder name, which identifies the map.
    public string MinimapUrl { get; set; } = "";

    public List<string> Names { get; set; } = new List<string>();
    public string GameMode { get; set; } = "";
    public int MaxPlayerCount { get; set; }
    public string DefaultMatchMode { get; set; } = ""; // "1v1", "2v2", "3v3" or "FFA". Empty if the file has none.

    public float Rotation { get; set; } // Degrees.
    public List<MapPoint> StartPoints { get; set; } = new List<MapPoint>();
    public List<StrategicPoint> StrategicPoints { get; set; } = new List<StrategicPoint>();
}

/// <summary>
/// A point on the minimap: X/Y in pixels of the minimap image, U/V normalized to 0~1.
/// </summary>
public sealed record MapPoint(float X, float Y, float U, float V);

/// <summary>
/// A capturable point on the minimap. Type: `requisition`, `power` or `victoryPoint`.
/// </summary>
public sealed record StrategicPoint(string Type, float X, float Y, float U, float V);
