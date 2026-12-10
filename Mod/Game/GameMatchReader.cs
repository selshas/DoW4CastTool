using System;
using System.Linq;
using KingArt.Application;
using KingArt.BattleLib.Config;
using KingArt.Dow.Pool;
using KingArt.GameLib;
using KingArt.Localization.Internal;
using KingArt.UI.DataBindingItems.InGameHud;
using UnityEngine;
using BattleSlotId = KingArt.BattleLib.Factions.BattleSlotId;

namespace DoW4CastTool.Mod;

/// <summary>
/// Reads the running match from the game.
/// </summary>
public static class GameMatchReader
{
    private const string SpectatorName = "Spectator"; // The slot the Dow4Observer mod adds.

    public static KingArt.GameLib.Game Game => ModelInstanceVfxController.Game; // The game's own shortcut to it.

    /// <summary>
    /// Returns whether a replay is being played, not a match.
    /// </summary>
    public static bool IsReplay => Game?._state is GameState.Replay or GameState.ReplayPlaying;

    /// <summary>
    /// Returns the running battle's identity, or zero while none is running and ready to be read. A finished one
    /// runs until the game is left to the lobby: it can still be watched.
    /// </summary>
    public static IntPtr FindBattle()
    {
        var game = Game;
        if (game == null || !game.IsBattleRunning)
            return IntPtr.Zero;

        var battleView = game.BattleView;
        if (battleView == null || !battleView.SystemActorsReady)
            return IntPtr.Zero;

        return battleView.Pointer;
    }

    /// <summary>
    /// Reads the match. Null when it has no players.
    /// </summary>
    public static MatchData Read()
    {
        var scenario = Game.ScenarioConfig;
        var match = new MatchData
        {
            MapName = GetMapName(scenario),
            GameMode = scenario.SelectedGameMode.ToString(),
        };
        Plugin.Logger.LogInfo($"Match: '{match.MapName}' ({scenario.Identifier}), {match.GameMode}.");

        var slots = new System.Collections.Generic.List<KingArt.BattleLib.Factions.BattleSlot>();
        var names = new System.Collections.Generic.Dictionary<int, string>();
        foreach (var pair in Game.BattleView.BattleParticipantSystemActor._battleParticipantSystem.Operators)
        {
            var slot = pair.Value.AssignedSlot;
            if (slot == null || !IsPlayer(slot, scenario) || names.ContainsKey((int)slot.Id))
                continue;

            slots.Add(slot);
            names.Add((int)slot.Id, pair.Value.PlayerName);
        }

        match.Teams = slots
            .OrderBy(slot => (int)slot.Id)
            .GroupBy(slot => (int)slot.TeamId)
            .OrderBy(team => team.Key)
            .Select(team => new MatchTeam
            {
                Players = team.Select(slot => ReadPlayer(slot, names[(int)slot.Id])).ToList(),
            })
            .ToList();
        if (match.Teams.Count == 0)
            return null;

        return match;
    }

    /// <summary>
    /// Returns the map's name in the game's language, or its identifier when the name cannot be read: the match goes on without it.
    /// </summary>
    private static string GetMapName(ScenarioConfig scenario)
    {
        try
        {
            // Not by ILocalizationService.Localize(): its interop wrapper does not load.
            var localization = Game.Cast<ServiceGame>().Localization.Cast<LocalizationService>();

            return localization._textManager.LocalizeString(scenario.TitleLocaKey, scenario.Identifier, false);
        }
        catch (Exception exception)
        {
            Plugin.Logger.LogError($"Failed to read the map's name: {exception}");

            return scenario.Identifier;
        }
    }

    /// <summary>
    /// Returns whether the slot is played: not neutral, nor a spectator's.
    /// </summary>
    private static bool IsPlayer(KingArt.BattleLib.Factions.BattleSlot slot, ScenarioConfig scenario)
    {
        if (slot.Faction <= Faction.Neutral)
            return false;

        return scenario.GetBattleSlotByID(slot.Id)?.DisplayName != SpectatorName;
    }

    /// <summary>
    /// Reads the colour the game shows the battle slot's player in now. White when it cannot be read.
    /// </summary>
    public static Color ReadColor(int slotId)
        => MatchDataManager.Try<Color?>("read a player's colour", () => MiniMapModuleViewModel.BattleManager.GetBattleSlotColor((BattleSlotId)slotId, false)) ?? Color.white;

    /// <summary>
    /// Reads the player of the slot.
    /// </summary>
    private static MatchPlayer ReadPlayer(KingArt.BattleLib.Factions.BattleSlot slot, string name)
    {
        var faction = slot.Faction.ToString();
        var heroes = slot.ChosenHeroIdentifiers;
        var hero = (heroes != null && heroes.Count > 0)
            ? heroes[0]
            : slot.NoHeroFallback ?? "";

        var player = new MatchPlayer
        {
            SlotId = (int)slot.Id,
            Name = name,
            Color = ReadColor((int)slot.Id),
            FactionSymbol = FactionContent.GetSymbol(faction),
            HeroPortrait = MatchDataManager.Try("read the hero's portrait", () => GamePortraitReader.Read(hero, slot.SubFactionId)),
        };
        Plugin.Logger.LogInfo($"  '{name}': team {slot.TeamId}, slot {slot.Id}, {faction}, hero '{hero}', colour #{ColorUtility.ToHtmlStringRGB(player.Color)}, portrait '{player.HeroPortrait?.Texture.name ?? "(none)"}'.");

        return player;
    }
}
