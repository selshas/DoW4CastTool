using System.Collections.Generic;

/// <summary>
/// The match the overlay presents. Set up in the web app; the overlay only reads it.
/// </summary>
public class MatchData
{
    public string Title = "";
    public MatchMode MatchMode = MatchMode.OneOnOne;
    public string GameMode = "";
    public string MapName = "";
    public bool UsingScoreBoard = true;

    public List<MatchPlayer> Players = new List<MatchPlayer>();
    public List<MatchTeam> Teams = new List<MatchTeam>();
}
