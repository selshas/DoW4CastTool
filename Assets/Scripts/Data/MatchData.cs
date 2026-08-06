using System.Collections.Generic;

public class MatchData
{
    public string Title = "";

    public readonly List<MatchPlayer> Players = new List<MatchPlayer>();
    public readonly List<MatchTeam> Teams = new List<MatchTeam>();

    public MatchMode MatchMode = MatchMode.OneOnOne;
    public string MapName = "";
}