namespace DoW4CastTool.WebServer;

/// <summary>
/// A match set up in the web app and presented by the overlay. Mirrors the overlay's MatchData.
/// Empty player slots are -1 in <see cref="MatchTeam.PlayerIndices"/>. Removed players are null in <see cref="Players"/>.
/// </summary>
public sealed class MatchData
{
    public string Title { get; set; } = "";
    public int MatchMode { get; set; } // Flags of the overlay's MatchMode enum.
    public string GameMode { get; set; } = ""; // Name in GameModes.json; the map list is filtered by it.
    public string MapName { get; set; } = "";
    public bool UsingScoreBoard { get; set; } = true;

    public List<MatchPlayer?> Players { get; set; } = new List<MatchPlayer?>();
    public List<MatchTeam> Teams { get; set; } = new List<MatchTeam>();
}

public sealed class MatchPlayer
{
    public int PlayerIndex { get; set; }
    public int TeamIndex { get; set; }

    public string Name { get; set; } = "";

    public string FactionName { get; set; } = "";
    public string HeroName { get; set; } = "";

    public int StartPosition { get; set; } = -1; // Index of the map's start point (A = 0), given by the default rule when the player is added; -1 without one.
    public string Color { get; set; } = ""; // Key of a player colour (match.js PLAYER_COLORS), given by the default rule when the player is added; empty in presets saved before colours.
}

public sealed class MatchTeam
{
    public string Name { get; set; } = "";
    public TeamColor Color { get; set; } = new TeamColor();
    public int Score { get; set; }

    public List<int> PlayerIndices { get; set; } = new List<int>();
}

/// <summary>
/// Same fields as UnityEngine.Color, so the overlay reads it directly.
/// </summary>
public sealed class TeamColor
{
    public float R { get; set; } = 1;
    public float G { get; set; } = 1;
    public float B { get; set; } = 1;
    public float A { get; set; } = 1;
}
