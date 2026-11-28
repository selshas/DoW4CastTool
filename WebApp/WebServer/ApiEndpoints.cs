namespace DoW4CastTool.WebServer;

/// <summary>
/// The API the web app and the overlay use.
///   GET    /api/content         : game modes, maps, factions and heroes in the content folder
///   GET    /api/presets         : the saved match presets
///   PUT    /api/presets         : replaces all presets
///   GET    /api/players         : the known player names
///   POST   /api/players         : adds names to the known player names
///   DELETE /api/players/{name}  : removes a known player name
///   GET    /api/settings        : the web app settings
///   PUT    /api/settings        : replaces the web app settings
///   GET    /api/overlay/status  : the overlay's connection and missed heartbeats, as server-sent events (JSON) on each change
///   POST   /api/overlay/match   : sends the match to the overlay (204), or 409 Conflict when no overlay is connected
///   WS     /ws/overlay          : the overlay's connection (see OverlayLink)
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

        app.MapGet("/api/overlay/status", (HttpContext context, OverlayLink link, IHostApplicationLifetime lifetime) =>
            link.StreamStatusAsync(context.Response, StopToken(context, lifetime)));
        app.MapPost("/api/overlay/match", async (MatchData match, OverlayLink link, CancellationToken cancellation) =>
            (await link.SendMatchAsync(match, cancellation))
                ? Results.NoContent()
                : Results.Conflict());
        app.Map("/ws/overlay", async (HttpContext context, OverlayLink link, IHostApplicationLifetime lifetime) =>
        {
            if (!context.WebSockets.IsWebSocketRequest)
            {
                context.Response.StatusCode = StatusCodes.Status400BadRequest;
                return;
            }

            using var socket = await context.WebSockets.AcceptWebSocketAsync();
            await link.HoldAsync(socket, StopToken(context, lifetime));

            return;
        });

        return;
    }

    /// <summary>
    /// Cancelled when the request's client goes away or the app stops, so a long-lived connection does not hold up the shutdown.
    /// </summary>
    private static CancellationToken StopToken(HttpContext context, IHostApplicationLifetime lifetime) =>
        CancellationTokenSource.CreateLinkedTokenSource(context.RequestAborted, lifetime.ApplicationStopping).Token;
}
