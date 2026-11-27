using System.Text.Json;
using System.Text.Json.Serialization;
using Avalonia;

namespace DoW4CastTool.MapDataEditor;

/// <summary>
/// The contents of a map folder's mapData.json. Fields missing in the file keep their defaults.
/// Only the file's fields belong here: the editor's own state (e.g. the history) is never stored in the map data.
/// </summary>
public sealed class MapData
{
    public const int MinPlayerCount = 2;

    public List<string> Names { get; set; } = new List<string>(); // By language: 0 English, 1 Korean, ...
    public string GameMode { get; set; } = GameModes.Annihilation;
    public int MaxPlayerCount { get; set; } = MinPlayerCount;
    public string DefaultMatchMode { get; set; } = ""; // A MatchMode name. Missing in the file: set by MaxPlayerCount on load.

    public float Rotation { get; set; } // Degrees.
    public List<MapPoint> StartPoints { get; set; } = new List<MapPoint>();
    public List<StrategicPoint> StrategicPoints { get; set; } = new List<StrategicPoint>();

    /// <summary>
    /// Returns why the map data cannot be saved, or null if it can.
    /// The English name is required: it is shown when a name in another language is missing.
    /// </summary>
    public string? FindSaveProblem()
    {
        var englishName = (Names.Count > 0) ? Names[0] : "";
        if (string.IsNullOrWhiteSpace(englishName))
            return "The English name is required: it is shown when the Korean name is empty.";

        return null;
    }

    /// <summary>
    /// Returns a copy of the map data without the points reserved to be removed: what is saved. This map data keeps them.
    /// </summary>
    public MapData WithoutReserved()
    {
        var saved = (MapData)MemberwiseClone();
        saved.StartPoints = StartPoints.Where(point => !IsReserved(point)).ToList();
        saved.StrategicPoints = StrategicPoints.Where(point => !IsReserved(point)).ToList();

        return saved;
    }

    /// <summary>
    /// Returns whether the map is played in Domination (its game mode in any letter case), the only mode with victory points.
    /// </summary>
    public bool IsPlayedInDomination()
        => string.Equals(GameMode, GameModes.Domination, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Returns whether the point is reserved to be removed: it stays and can be edited, but is not saved (see <see cref="WithoutReserved"/>).
    /// A victory point while the map is not played in Domination; a start point beyond the number of players (A is the 1st).
    /// Changing the game mode or the number of players back makes it a kept point again.
    /// </summary>
    public bool IsReserved(MapPoint point)
    {
        if (point is StrategicPoint strategicPoint)
            return (strategicPoint.Type == StrategicPoint.VictoryPoint) && !IsPlayedInDomination();

        return (StartPoints.IndexOf(point) >= MaxPlayerCount);
    }
}

/// <summary>
/// The game modes a map is played in, as in Content/GameModes.json.
/// </summary>
public static class GameModes
{
    public const string Annihilation = "Annihilation";
    public const string Domination = "Domination";
    public const string Maelstrom = "Maelstrom";

    public static readonly string[] All = { Annihilation, Domination, Maelstrom };
}

/// <summary>
/// The match modes a map can default to, and the number of players each needs.
/// A team mode needs exactly its players (as the web app filters maps for it); FFA any number from its players up.
/// </summary>
public sealed record MatchMode(string Name, int PlayerCount)
{
    public static readonly MatchMode OneOnOne = new MatchMode("1v1", 2);
    public static readonly MatchMode TwoOnTwo = new MatchMode("2v2", 4);
    public static readonly MatchMode ThreeOnThree = new MatchMode("3v3", 6);
    public static readonly MatchMode FreeForAll = new MatchMode("FFA", 2); // At least.

    public static readonly MatchMode[] All = { OneOnOne, TwoOnTwo, ThreeOnThree, FreeForAll };

    /// <summary>
    /// Returns the match mode of the name (in any letter case), or null if there is none.
    /// </summary>
    public static MatchMode? Find(string name)
        => All.FirstOrDefault(matchMode => string.Equals(matchMode.Name, name, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// Returns the match mode for the players: the team mode of exactly that many (2 1v1, 4 2v2, 6 3v3), otherwise FFA (e.g. 5 players).
    /// </summary>
    public static MatchMode ForPlayerCount(int playerCount)
        => All.FirstOrDefault(matchMode => (matchMode != FreeForAll) && matchMode.Fits(playerCount)) ?? FreeForAll;

    /// <summary>
    /// Returns whether the mode can be played by the players: a team mode by exactly its players, FFA by its players or more.
    /// </summary>
    public bool Fits(int playerCount)
        => (this == FreeForAll)
            ? (playerCount >= PlayerCount)
            : (playerCount == PlayerCount);
}

/// <summary>
/// A point on the minimap: X/Y in pixels of the minimap image, U/V normalized to 0~1. Moved by dragging its marker.
/// </summary>
public class MapPoint
{
    public float X { get; set; }
    public float Y { get; set; }

    public float U { get; set; }
    public float V { get; set; }

    /// <summary>
    /// Returns the point's position, e.g. as a state recorded in the history.
    /// </summary>
    public PointPosition GetPosition()
        => new PointPosition(X, Y, U, V);

    /// <summary>
    /// Restores the point to the position as it is, e.g. from the history.
    /// </summary>
    public void SetPosition(PointPosition position)
    {
        X = position.X;
        Y = position.Y;
        U = position.U;
        V = position.V;

        return;
    }

    /// <summary>
    /// Moves the point to the position in minimap pixels (origin: top left), clamped into the minimap.
    /// Same precision as the files: X/Y 1 decimal, U/V 5 decimals.
    /// </summary>
    public void SetPixelPosition(double x, double y, PixelSize mapPixelSize)
    {
        X = (float)Math.Round(Math.Clamp(x, 0, mapPixelSize.Width), 1);
        Y = (float)Math.Round(Math.Clamp(y, 0, mapPixelSize.Height), 1);
        U = (float)Math.Round(X / mapPixelSize.Width, 5);
        V = (float)Math.Round(Y / mapPixelSize.Height, 5);

        return;
    }
}

/// <summary>
/// A capturable point on the minimap. Type: `requisition`, `power` or `victoryPoint`.
/// </summary>
public sealed class StrategicPoint : MapPoint
{
    public const string Requisition = "requisition";
    public const string Power = "power";
    public const string VictoryPoint = "victoryPoint"; // Only in the Domination game mode.

    public string Type { get; set; } = "";
}

/// <summary>
/// JSON serialization code generated at build time, required by Native AOT. Same naming as the files (camelCase).
/// </summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(MapData))]
internal partial class MapDataJsonContext : JsonSerializerContext
{
}
