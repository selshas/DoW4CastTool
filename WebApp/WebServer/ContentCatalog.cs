using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace DoW4CastTool.WebServer;

// Name: the folder name, which identifies the item (presets store it, the overlay looks it up by it).
// Names: the display names, one per language. Empty if the folder has no description file.
// Maps: see MapInfo.
public sealed record HeroInfo(string Name, List<string> Names, string PortraitUrl);
public sealed record FactionInfo(string Name, List<string> Names, string? SymbolUrl, List<HeroInfo> Heroes);
public sealed record GameModeInfo(string Name, List<string> Names);

// The description file of factions and heroes: factionData.json, heroData.json.
public sealed record NamesFile(List<string> Names);

/// <summary>
/// Lists the game content shared with the overlay. Same folder layout the overlay's loaders read:
///   {Content}/GameModes.json
///   {Content}/Maps/{Map}/minimap.(png|jpg), mapData.json
///   {Content}/Factions/{Faction}/Symbol.(png|jpg|jpeg), factionData.json
///   {Content}/Factions/{Faction}/Heroes/{Hero}/Portrait.(png|jpg|jpeg), heroData.json
/// Folder names are arbitrary (e.g. `0. Cinder's Pit`, `0. Captain`); folders are listed in natural order of their names.
/// "names" holds the display names, one per language: index 0 English, 1 Korean, and so on.
/// Images are referenced by their url under <see cref="UrlPath"/>.
/// </summary>
public sealed record ContentCatalog(List<GameModeInfo> GameModes, List<MapInfo> Maps, List<FactionInfo> Factions)
{
    public const string UrlPath = "/content";

    // Same extensions the overlay's loaders accept.
    private static readonly string[] minimapExtensions = { ".png", ".jpg" };
    private static readonly string[] factionImageExtensions = { ".png", ".jpg", ".jpeg" };

    /// <summary>
    /// Reads the content folder. Read on every request, so added content shows up without a restart.
    /// </summary>
    public static ContentCatalog Load(string contentDirectory)
    {
        var mapsDirectory = Path.Combine(contentDirectory, "Maps");
        var factionsDirectory = Path.Combine(contentDirectory, "Factions");

        var maps = GetSortedSubdirectories(mapsDirectory)
            .Select(mapDirectory => LoadMap(contentDirectory, mapDirectory))
            .OfType<MapInfo>()
            .ToList();
        var factions = GetSortedSubdirectories(factionsDirectory)
            .Select(factionDirectory => LoadFaction(contentDirectory, factionDirectory))
            .ToList();
        var gameModes = ReadJson(Path.Combine(contentDirectory, "GameModes.json"), AppJsonContext.Default.ListGameModeInfo)
            ?? new List<GameModeInfo>();

        return new ContentCatalog(gameModes, maps, factions);
    }

    /// <summary>
    /// Reads a map folder. Returns null if the map has no minimap image, like the overlay.
    /// </summary>
    private static MapInfo? LoadMap(string contentDirectory, string mapDirectory)
    {
        var minimapUrl = ToUrl(contentDirectory, FindImage(mapDirectory, "minimap", minimapExtensions));
        if (minimapUrl == null)
            return null;

        var map = ReadJson(Path.Combine(mapDirectory, "mapData.json"), AppJsonContext.Default.MapInfo)
            ?? new MapInfo();
        map.Name = Path.GetFileName(mapDirectory);
        map.MinimapUrl = minimapUrl;

        return map;
    }

    /// <summary>
    /// Reads a faction folder and its heroes. Heroes without a portrait are skipped, like the overlay.
    /// </summary>
    private static FactionInfo LoadFaction(string contentDirectory, string factionDirectory)
    {
        var heroes = GetSortedSubdirectories(Path.Combine(factionDirectory, "Heroes"))
            .Select(heroDirectory => LoadHero(contentDirectory, heroDirectory))
            .OfType<HeroInfo>()
            .ToList();
        var symbolUrl = ToUrl(contentDirectory, FindImage(factionDirectory, "Symbol", factionImageExtensions));

        return new FactionInfo(Path.GetFileName(factionDirectory), LoadNames(factionDirectory, "factionData.json"), symbolUrl, heroes);
    }

    /// <summary>
    /// Reads a hero folder. Returns null if the hero has no portrait, like the overlay.
    /// </summary>
    private static HeroInfo? LoadHero(string contentDirectory, string heroDirectory)
    {
        var portraitUrl = ToUrl(contentDirectory, FindImage(heroDirectory, "Portrait", factionImageExtensions));
        if (portraitUrl == null)
            return null;

        return new HeroInfo(Path.GetFileName(heroDirectory), LoadNames(heroDirectory, "heroData.json"), portraitUrl);
    }

    /// <summary>
    /// Reads the display names in the folder's description file. Empty if the file is missing.
    /// </summary>
    private static List<string> LoadNames(string directory, string fileName)
        => ReadJson(Path.Combine(directory, fileName), AppJsonContext.Default.NamesFile)?.Names
            ?? new List<string>();

    /// <summary>
    /// Reads a JSON file of the content folder. Returns null if the file is missing or broken;
    /// a broken file is reported on the console, so one typo does not break the whole content listing.
    /// </summary>
    private static T? ReadJson<T>(string path, JsonTypeInfo<T> typeInfo) where T : class
    {
        if (!File.Exists(path))
            return null;

        try
        {
            return JsonSerializer.Deserialize(File.ReadAllText(path), typeInfo);
        }
        catch (JsonException exception)
        {
            Console.Error.WriteLine($"Broken content file '{path}': {exception.Message}");
            return null;
        }
    }

    /// <summary>
    /// Returns the subdirectories in natural order of their names, or none if the directory does not exist.
    /// </summary>
    private static IEnumerable<string> GetSortedSubdirectories(string directory)
    {
        if (!Directory.Exists(directory))
            return Enumerable.Empty<string>();

        return Directory.GetDirectories(directory).OrderBy(Path.GetFileName, NaturalStringComparer.Instance);
    }

    /// <summary>
    /// Finds `{baseName}{extension}` in the directory, trying the extensions in order. Returns null if none exists.
    /// </summary>
    private static string? FindImage(string directory, string baseName, string[] extensions)
        => extensions
            .Select(extension => Path.Combine(directory, baseName + extension))
            .FirstOrDefault(File.Exists);

    /// <summary>
    /// Converts a file path in the content folder into its url. Each path segment is escaped (spaces, non-ASCII names).
    /// </summary>
    private static string? ToUrl(string contentDirectory, string? filePath)
    {
        if (filePath == null)
            return null;

        var segments = Path.GetRelativePath(contentDirectory, filePath).Split(Path.DirectorySeparatorChar);

        return UrlPath + "/" + string.Join("/", segments.Select(Uri.EscapeDataString));
    }
}
