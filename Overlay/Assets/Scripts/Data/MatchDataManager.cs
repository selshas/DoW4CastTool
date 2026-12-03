using System;
using UnityEngine;

/// <summary>
/// Holds the match currently presented by the overlay. The match is set up in the web app, and arrives as its "match" message
/// (see NetworkManager.Overlay); none until it sends one, meanwhile each app shows its no data state.
/// </summary>
[DefaultExecutionOrder(-200)]
public class MatchDataManager : GlobalSingletonBehaviour<MatchDataManager>
{
    private const string MatchMessageType = "match"; // The web server's OverlayMessage type.

    private NetworkEndPoint overlayEndPoint; // Kept to unsubscribe: at quit, NetworkManager.Instance may already be destroyed.

    public MatchData MatchData
    {
        get => matchData;
        set
        {
            matchData = value;
            MatchDataChanged?.Invoke(value);
        }
    }
    private MatchData matchData;

    // Static, so an app can unsubscribe in OnDisable even while the manager is being destroyed (at quit).
    // Set the match on the main thread: the listeners change the scene.
    public static event Action<MatchData> MatchDataChanged; // With the new match (null: none).

    public bool HasMatch => MatchData != null;

    public MatchMode CurrentMatchMode => MatchData.MatchMode;
    public bool UsingScoreBoard => MatchData.UsingScoreBoard;

    /// <summary>
    /// Receives the web app's matches: each one sent becomes the current match (on the main thread, see NetworkEndPoint).
    /// </summary>
    protected override void OnInitialize()
    {
        overlayEndPoint = NetworkManager.Instance.Overlay;
        overlayEndPoint.Subscribe<MatchData>(MatchMessageType, ReceiveMatch);

        return;
    }

    /// <summary>
    /// Stops receiving the web app's matches.
    /// </summary>
    protected override void OnDispose()
    {
        overlayEndPoint?.Unsubscribe<MatchData>(MatchMessageType, ReceiveMatch);

        return;
    }

    /// <summary>
    /// Makes the received match the current one.
    /// </summary>
    private void ReceiveMatch(MatchData match)
    {
        Debug.Log($"[{nameof(MatchDataManager)}] Match received: '{match.Title}' on '{match.MapName}'.");
        MatchData = match;

        return;
    }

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
