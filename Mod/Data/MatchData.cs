using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace DoW4CastTool.Mod;

/// <summary>
/// The match being played (see GameMatchReader).
/// </summary>
public class MatchData
{
    public string MapName; // In the game's language.
    public string GameMode; // See GameMode.
    public List<MatchTeam> Teams = new List<MatchTeam>();

    /// <summary>
    /// The title to show: by the configuration, the map's name or the user's own.
    /// </summary>
    public string Title => (ModConfig.AutoTitle.Value)
        ? MapName
        : ModConfig.CustomTitle.Value;

    /// <summary>
    /// The match mode of the teams' sizes.
    /// </summary>
    public MatchMode MatchMode
    {
        get
        {
            var largestTeam = Teams.Max(team => team.Players.Count);
            if (Teams.Count == 2 && largestTeam <= 4)
                return (MatchMode)(1 << (largestTeam - 1));

            return (largestTeam == 1)
                ? MatchMode.FreeForAll
                : MatchMode.Free;
        }
    }

    /// <summary>
    /// Returns the player of the battle slot, or null.
    /// </summary>
    public MatchPlayer FindPlayer(int slotId)
        => Teams.Select(team => team.Players.Find(player => player.SlotId == slotId)).FirstOrDefault(player => player != null);
}

/// <summary>
/// A team of the match.
/// </summary>
public class MatchTeam
{
    public List<MatchPlayer> Players = new List<MatchPlayer>();
}

/// <summary>
/// A player of the match.
/// </summary>
public class MatchPlayer
{
    public int SlotId; // The game's battle slot.
    public string Name;

    public Texture2D FactionSymbol; // Null if unknown, as the portrait.
    public Portrait HeroPortrait;

    public Color Color; // The game's, which may change (see MatchDataManager.PlayerColorsChanged).
}

/// <summary>
/// A hero's image.
/// </summary>
public class Portrait
{
    public Texture Texture;
    public Rect UVRect; // The image's part of the texture.
}

/// <summary>
/// The match modes. Same flags as the Overlay project's.
/// </summary>
[Flags]
public enum MatchMode
{
    None = 0,
    OneOnOne = 0b00001,
    TwoOnTwo = 0b00010,
    ThreeOnThree = 0b00100,
    FourOnFour = 0b01000,
    FreeForAll = 0b10000,
    Free = 0b11111,
}

/// <summary>
/// The game modes, by the game's names.
/// </summary>
public static class GameMode
{
    public const string Domination = nameof(KingArt.BattleLib.BattlePlan.GameMode.Domination);
}
