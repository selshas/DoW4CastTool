using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[DefaultExecutionOrder(-200)]
public class MatchDataManager : GlobalSingletonBehaviour<MatchDataManager>
{
    public int SelectedPresetIndex = 0;
    public MatchData MatchData => MatchDataPresetLoader.Instance.Presets[SelectedPresetIndex];
    
    public int TotalPlayerCount => MatchData.Teams.Sum(x => x.PlayerIndices.Count);
    public MatchMode CurrentMatchMode => MatchData.MatchMode;
    public bool UsingScoreBoard => MatchData.UsingScoreBoard;

    public static readonly Dictionary<MatchMode, MatchConfig> MATCH_CONFIGS = new Dictionary<MatchMode, MatchConfig>
    {
        {
            MatchMode.OneOnOne, new MatchConfig
            {
                Mode = MatchMode.OneOnOne,
                Label = "1v1",
                TeamCount = 2,
                TeamSize = 1,
            }
        },
        {
            MatchMode.TwoOnTwo, new MatchConfig
            {
                Mode = MatchMode.TwoOnTwo,
                Label = "2v2",
                TeamCount = 2,
                TeamSize = 2,
            }
        },
        {
            MatchMode.ThreeOnThree, new MatchConfig
            {
                Mode = MatchMode.ThreeOnThree,
                Label = "3v3",
                TeamCount = 2,
                TeamSize = 3,
            }
        },
        {
            MatchMode.FourOnFour, new MatchConfig
            {
                Mode = MatchMode.FourOnFour,
                Label = "4v4",
                TeamCount = 2,
                TeamSize = 4,
            }
        },
        {
            MatchMode.FreeForAll, new MatchConfig
            {
                Mode = MatchMode.FreeForAll,
                Label = "FFA",
                TeamCount = -1,
                TeamSize = 1,
            }
        },
        {
            MatchMode.Free, new MatchConfig
            {
                Mode = MatchMode.Free,
                Label = "Free",
                TeamCount = -1,
                TeamSize = -1,
            }
        },
    };

    protected override void OnInitialize()
    {
        return;
    }

    public void Reset()
    {
        Debug.Log($"[{nameof(MatchDataManager)}] Reset all team setup.");

        return;
    }

    public MapData GetMapData()
    {
        if (!MapDataLoader.Maps.TryGetValue(MatchData.MapName, out var mapData))
            return null;

        return mapData;
    }

}