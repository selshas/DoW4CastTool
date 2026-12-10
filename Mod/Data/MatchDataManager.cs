using System;
using UnityEngine;

namespace DoW4CastTool.Mod;

/// <summary>
/// Holds the match the game is playing, and its map. A failed reading is logged, and leaves that part empty.
/// </summary>
public static class MatchDataManager
{
    private const float PollInterval = 0.5f;
    private const float MapReadDelay = 3.0f; // Seconds into the match: the game's HUD is being built before.
    private const float MapReadTimeout = 20.0f;

    private static float nextPoll;

    private static IntPtr currentBattle; // Zero: none.
    private static float matchTime; // When the match was found.
    private static bool mapLoaded;

    private static string lastError; // Not logged again and again while polling.

    public static bool IsBattleRunning => currentBattle != IntPtr.Zero; // Also while its match is not read yet, or cannot be.

    public static MatchData MatchData { get; private set; } // Null without a match.
    public static bool HasMatch => MatchData != null;

    public static event Action<MatchData> MatchDataChanged;
    public static event Action<MatchData> PlayerColorsChanged; // During a match: by the game's settings, or the player watched.
    public static event Action<MapData> MapDataChanged; // Comes after its match. Null: none, or not known yet.

    /// <summary>
    /// Looks for a new match, or the end of the current one, now and then. Called each frame.
    /// </summary>
    public static void Update()
    {
        if (Time.unscaledTime < nextPoll)
            return;

        nextPoll = Time.unscaledTime + PollInterval;

        var battle = Try("find the battle", GameMatchReader.FindBattle);
        if (battle != currentBattle)
        {
            currentBattle = battle;
            SetMatch(null); // The previous match is over.
        }

        if (battle != IntPtr.Zero && !HasMatch)
        {
            var match = Try("read the match", GameMatchReader.Read);
            if (match != null)
                SetMatch(match);
        }

        if (HasMatch)
            UpdateColors();

        if (HasMatch && !mapLoaded)
            LoadMap();

        return;
    }

    /// <summary>
    /// Sets the match, its map not known yet.
    /// </summary>
    private static void SetMatch(MatchData matchData)
    {
        MatchData = matchData;
        matchTime = Time.unscaledTime;
        mapLoaded = false;

        Notify(MatchDataChanged, MatchData);
        Notify(MapDataChanged, null);

        return;
    }

    /// <summary>
    /// Takes the players' present colours from the game.
    /// </summary>
    private static void UpdateColors()
    {
        var changed = false;
        foreach (var team in MatchData.Teams)
        {
            foreach (var player in team.Players)
            {
                var color = GameMatchReader.ReadColor(player.SlotId);
                changed |= (color != player.Color);
                player.Color = color;
            }
        }

        if (changed)
            Notify(PlayerColorsChanged, MatchData);

        return;
    }

    /// <summary>
    /// Reads the match's map, once the game's minimap shows it.
    /// </summary>
    private static void LoadMap()
    {
        var elapsedTime = Time.unscaledTime - matchTime;
        if (elapsedTime < MapReadDelay)
            return;

        var mapData = Try("read the map", GameMapReader.Read);
        var incomplete = (mapData == null || mapData.StrategicPoints.Count == 0);
        if (incomplete && (elapsedTime < MapReadTimeout))
            return;

        mapLoaded = true;
        Plugin.Logger.LogInfo($"Map: '{MatchData.MapName}', read: {mapData != null}, {mapData?.StartPoints.Count} start points, {mapData?.StrategicPoints.Count} strategic points.");
        Notify(MapDataChanged, mapData);

        return;
    }

    /// <summary>
    /// Passes the data to each of the event's handlers. One's failure is logged, and leaves the others be.
    /// </summary>
    private static void Notify<T>(Action<T> changed, T data)
    {
        foreach (Action<T> handler in changed?.GetInvocationList() ?? Array.Empty<Delegate>())
        {
            try
            {
                handler(data);
            }
            catch (Exception exception)
            {
                Plugin.Logger.LogError($"{handler.Target?.GetType().Name} failed to show the {typeof(T).Name}: {exception}");
            }
        }

        return;
    }

    /// <summary>
    /// Returns what the function reads. A failure is logged, and returns nothing.
    /// </summary>
    public static T Try<T>(string action, Func<T> read)
    {
        try
        {
            return read();
        }
        catch (Exception exception)
        {
            var error = $"Failed to {action}: {exception}";
            if (error != lastError)
                Plugin.Logger.LogError(error);

            lastError = error;

            return default;
        }
    }
}
