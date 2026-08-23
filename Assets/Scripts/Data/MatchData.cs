using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;

public class MatchData
{
    public string Title = "";
    public MatchMode MatchMode = MatchMode.OneOnOne;
    public string MapName = "";
    public bool UsingScoreBoard = true;

    public List<MatchPlayer> Players = new List<MatchPlayer>();
    public List<MatchTeam> Teams = new List<MatchTeam>();


    /// <summary>
    /// Creates a new team with one initial player.
    /// </summary>
    public int AddTeam()
    {
        var teamIndex = Teams.IndexOf(null);
        if (teamIndex == -1)
        {
            teamIndex = Teams.Count;
            Teams.Add(null);
        }

        var teamData = new MatchTeam
        {
            Name = "",
            Color = Color.white,
            Score = 0,
            PlayerIndices = new List<int> { -1 },
        };
        Teams[teamIndex] = teamData;

        return teamIndex;
    }

    /// <summary>
    /// Remove a team from the 
    /// </summary>
    /// <param name="teamIndex"></param>
    public void RemoveTeam(int teamIndex)
    {
        var teamData = Teams[teamIndex];
        for (var i = teamData.PlayerIndices.Count - 1; i >= 0; i--)
        {
            var playerIndex = teamData.PlayerIndices[i];
            if (playerIndex == -1)
                continue;

            RemovePlayer(playerIndex);
        }

        Teams.RemoveAt(teamIndex);

        for (var i = teamIndex; i < Teams.Count; i++)
        {
            foreach (var playerIndex in Teams[i].PlayerIndices)
            {
                if (playerIndex == -1)
                    continue;

                Players[playerIndex].TeamIndex--;
            }
        }

        return;
    }

    /// <summary>
    /// Set teamCount
    /// </summary>
    private void SetTeamCount(int teamCount)
    {
        if (teamCount >= 0)
        {
            if (Teams.Count > teamCount)
            {
                for (var i = Teams.Count - 1; i >= teamCount; i--)
                    RemoveTeam(i);
            }
            else
            {
                for (var i = Teams.Count; i < teamCount; i++)
                    AddTeam();
            }
        }

        return;
    }

    /// <summary>
    /// Add a player slot to the team
    /// </summary>
    public int IncreasePlayerSlot(int teamIndex)
    {
        var teamData = Teams[teamIndex];
        if (teamData.PlayerIndices.Count == 4)
            return -1;

        teamData.PlayerIndices.Add(-1); // add empty slot.

        return (teamData.PlayerIndices.Count - 1);
    }

    public void DecreasePlayerSlot(int teamIndex, int count = 1)
    {
        var teamData = Teams[teamIndex];
        if (teamData.PlayerIndices.Count == 1)
            return;

        var lastIndex = (teamData.PlayerIndices.Count - 1);
        for (var i = 0; i < count; i++)
        {
            var playerIndex = teamData.PlayerIndices[lastIndex];
            if (playerIndex != -1)
                RemovePlayer(playerIndex);

            teamData.PlayerIndices.RemoveAt(lastIndex);
            lastIndex--;
        }

        return;
    }

    public bool HasEmptyPlayerSlot(int teamIndex)
        => (GetEmptyPlayerSlotIndex(teamIndex) != -1);

    public int GetVacantTeamIndex()
    {
        var teamData = Teams.FirstOrDefault(x => x.PlayerIndices.IndexOf(-1) != -1);
        return Teams.IndexOf(teamData);
    }

    public int GetEmptyPlayerSlotIndex(int teamIndex)
    {
        var teamData = Teams[teamIndex];
        var emptySlotIndex = teamData.PlayerIndices.IndexOf(-1);

        return emptySlotIndex;
    }

    /// <summary>
    /// Set teamSize for given team
    /// </summary>
    public void SetTeamSize(int teamIndex, int count)
    {
        var teamData = Teams[teamIndex];
        var diff = count - teamData.PlayerIndices.Count;
        if (diff == 0)
            return;

        if (diff < 0)
        {
            for (var i = teamData.PlayerIndices.Count; i > count; i--)
            {
                var playerIndex = teamData.PlayerIndices[i - 1];
                if (playerIndex == -1)
                    continue;

                Players[playerIndex] = null;
            }
            TrimPlayerList();

            teamData.PlayerIndices.RemoveRange(teamData.PlayerIndices.Count + diff, -diff);
        }
        else
        {
            var arr = new int[diff];
            Array.Fill(arr, -1);

            teamData.PlayerIndices.AddRange(arr);
        }

        return;
    }

    /// <summary>
    /// Set teamSize for all exsiting teams
    /// </summary>
    private void SetTeamSizeAll(int teamSize)
    {
        for (var i = 0; i < Teams.Count; i++)
            SetTeamSize(i, teamSize);
    }

    public void RemoveEmptyTeams()
    {
        for (var i = Teams.Count - 1; i >= 0; i--)
        {
            var teamData = Teams[i];
            if (teamData.PlayerIndices.Any(x => x != -1))
                continue;

            RemoveTeam(i);
        }
        return;
    }

    public void TrimPlayerSlots(int teamIndex)
    {
        var teamData = Teams[teamIndex];
        for (var i = teamData.PlayerIndices.Count - 1; i >= 0; i--)
        {
            if (teamData.PlayerIndices[i] != -1)
                continue;

            teamData.PlayerIndices.RemoveAt(i);
        }

        return;
    }

    private void TrimPlayerList()
    {
        for (var i = Players.Count - 1; Players[i] == null; i--)
            Players.RemoveAt(i);

        return;
    }

    /// <summary>
    /// Creates a new player and assigns it to the specified team.
    /// </summary>
    public int AddPlayer(int teamIndex, int playerSlotIndex = -1)
    {
        var teamData = Teams[teamIndex];
        if (playerSlotIndex == -1)
            playerSlotIndex = GetEmptyPlayerSlotIndex(teamIndex);

        if (playerSlotIndex == -1)
            throw new IndexOutOfRangeException($"No available slot for team '{teamIndex}'");

        if (teamData.PlayerIndices[playerSlotIndex] != -1)
            throw new ArgumentException($"PlayerSlot '{playerSlotIndex}' for team '{teamIndex}' has already been occupied.");

        var playerIndex = Players.IndexOf(null);
        if (playerIndex == -1) // If no empty player data, add new item to the list.
        {
            playerIndex = Players.Count;
            Players.Add(null);
        }

        var factionName = FactionDataLoader.Instance.GetRandomFactionName();
        var heroName = FactionDataLoader.Instance.GetRandomHeroName(factionName);

        var playerData = new MatchPlayer()
        {
            PlayerIndex = playerIndex,
            TeamIndex = teamIndex,
            Name = "Player",
            FactionName = factionName,
            HeroName = heroName,
        };

        Players[playerIndex] = playerData;
        teamData.PlayerIndices[playerSlotIndex] = playerIndex;

        return playerIndex;
    }

    /// <summary>
    /// Remove a player from the current match
    /// </summary>
    public void RemovePlayer(int playerIndex)
    {
        if (playerIndex < 0 || playerIndex >= Players.Count)
            throw new Exception($"Player index '{playerIndex}' is out of valid range.");

        var playerData = Players[playerIndex];
        var teamData = Teams[playerData.TeamIndex];

        var playerSlotIndex = teamData.PlayerIndices.IndexOf(playerIndex);
        teamData.PlayerIndices[playerSlotIndex] = -1;

        playerData.TeamIndex = -1;

        Players[playerIndex] = null;

        TrimPlayerList();

        return;
    }

    public void RemovePlayerFromTeam(int teamIndex, int playerSlotIndex)
    {
        var teamData = Teams[teamIndex];
        RemovePlayer(teamData.PlayerIndices[playerSlotIndex]);

        return;
    }

    /// <summary>
    /// Moves an existing player from its current team to a new team.
    /// </summary>
    public void MovePlayerToTeam(int playerIndex, int targetTeamIndex, int dstPlayerSlotIndex = -1)
    {
        var playerData = Players[playerIndex];
        if (playerData.TeamIndex < 0)
            throw new ArgumentException($"Player '{playerIndex}' have not been signed to any team.");

        var srcTeamData = Teams[playerData.TeamIndex];
        var dstTeamData = Teams[targetTeamIndex];

        if (dstPlayerSlotIndex != -1)
        {
            if (dstTeamData.PlayerIndices[dstPlayerSlotIndex] != -1)
               throw new ArgumentException($"PlayerSlot '{dstPlayerSlotIndex}' for Team '{targetTeamIndex}' has already been occupied.");
        }
        else
        {
            dstPlayerSlotIndex = GetEmptyPlayerSlotIndex(targetTeamIndex);
        }

        var srcPlayerSlotIndex = srcTeamData.PlayerIndices.IndexOf(playerIndex);

        playerData.TeamIndex = targetTeamIndex;

        srcTeamData.PlayerIndices[srcPlayerSlotIndex] = -1;
        dstTeamData.PlayerIndices[dstPlayerSlotIndex] = playerIndex;

        Debug.Log($"[{nameof(MatchDataManager)}] MovePlayerToTeam: Player {playerIndex} moved from Team {playerData.TeamIndex} to Team {targetTeamIndex}.");

        return;
    }

    public void ChangeMap(MapData mapData)
        => ChangeMap(mapData.Name);

    public void ChangeMap(string mapName)
    {
        MapName = mapName;

        return;
    }

    /// <summary>
    /// Applies the given match mode, adjusting team count and trimming excess players.
    /// </summary>
    public void ApplyMatchMode(MatchMode mode)
    {
        MatchMode = mode;

        var config = MatchDataManager.MATCH_CONFIGS[mode];
        var teamCount = config.TeamCount;

        SetTeamCount(config.TeamCount);

        if (config.TeamSize >= 0)
            SetTeamSizeAll(config.TeamSize);

        return;
    }

    public MatchData Clone()
    {
        var clone = new MatchData()
        {
            Title = this.Title,
            MatchMode = this.MatchMode,
            MapName = this.MapName,
            UsingScoreBoard = this.UsingScoreBoard,
            
            Players = new List<MatchPlayer>(),
            Teams = new List<MatchTeam>(),
        };

        foreach (var playerData in Players)
            clone.Players.Add((playerData == null) ? null : playerData.Clone());

        foreach (var teamData in Teams)
            clone.Teams.Add(teamData.Clone());

        return clone;
    }

}