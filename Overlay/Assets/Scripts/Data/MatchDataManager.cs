using UnityEngine;

/// <summary>
/// Holds the match currently presented by the overlay. The match is set up in the web app.
/// </summary>
[DefaultExecutionOrder(-200)]
public class MatchDataManager : GlobalSingletonBehaviour<MatchDataManager>
{
    public MatchData MatchData { get; set; }

    public MatchMode CurrentMatchMode => MatchData.MatchMode;
    public bool UsingScoreBoard => MatchData.UsingScoreBoard;

    /// <summary>
    /// Returns the map of the current match, or null if the map does not exist in the content.
    /// </summary>
    public MapData GetMapData()
    {
        if (!MapDataLoader.Maps.TryGetValue(MatchData.MapName, out var mapData))
            return null;

        return mapData;
    }

}
