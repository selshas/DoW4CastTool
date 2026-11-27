namespace DoW4CastTool.WebServer;

/// <summary>
/// The API the web app (and later the overlay) uses.
///   GET    /api/content         : game modes, maps, factions and heroes in the content folder
///   GET    /api/presets         : the saved match presets
///   PUT    /api/presets         : replaces all presets
///   GET    /api/players         : the known player names
///   POST   /api/players         : adds names to the known player names
///   DELETE /api/players/{name}  : removes a known player name
///   GET    /api/settings        : the web app settings
///   PUT    /api/settings        : replaces the web app settings
/// </summary>
public static class ApiEndpoints
{
    /// <summary>
    /// Maps every API endpoint onto the app.
    /// </summary>
    public static void Map(WebApplication app, string contentDirectory)
    {
        app.MapGet("/api/content", () => ContentCatalog.Load(contentDirectory));

        app.MapGet("/api/presets", (MatchPresetStore store) => store.LoadAsync());
        app.MapPut("/api/presets", (List<MatchData> presets, MatchPresetStore store) => store.SaveAsync(presets));

        app.MapGet("/api/players", (KnownPlayerStore store) => store.LoadAsync());
        app.MapPost("/api/players", (List<string> names, KnownPlayerStore store) => store.MergeAsync(names));
        app.MapDelete("/api/players/{name}", (string name, KnownPlayerStore store) => store.RemoveAsync(name));

        app.MapGet("/api/settings", (AppSettingsStore store) => store.LoadAsync());
        app.MapPut("/api/settings", (AppSettings settings, AppSettingsStore store) => store.SaveAsync(settings));

        return;
    }
}
