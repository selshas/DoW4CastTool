using System;
using UnityEngine;

/// <summary>
/// Holds the match currently presented by the overlay. The match is set up in the web app; none until it sends one, meanwhile
/// each app shows its no data state.
/// </summary>
[DefaultExecutionOrder(-200)]
public class MatchDataManager : GlobalSingletonBehaviour<MatchDataManager>
{
    public MatchData MatchData
    {
        get => matchData;
        set
        {
            matchData = value;
            MatchDataChanged?.Invoke();
        }
    }
    private MatchData matchData;

    // Static, so an app can unsubscribe in OnDisable even while the manager is being destroyed (at quit).
    // Set the match on the main thread: the listeners change the scene.
    public static event Action MatchDataChanged;

    public bool HasMatch => MatchData != null;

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
