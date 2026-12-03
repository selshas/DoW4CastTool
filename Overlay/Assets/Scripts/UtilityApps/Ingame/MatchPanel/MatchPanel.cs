using System.Collections.Generic;
using System.Text;
using UnityEngine;

public class MatchPanel : UtilityAppBase
{
    public GameObject standingByTemplate;
    public List<MatchPanelTemplate> templates;

    /// <summary>
    /// No hotkey bindings for MatchPanel.
    /// </summary>
    public override void InitializeInputs() { }

    /// <summary>
    /// Shows the current match, and follows its changes while the panel is active.
    /// </summary>
    protected override void OnEnable()
    {
        base.OnEnable();

        MatchDataManager.MatchDataChanged += ShowMatch;
        ShowMatch(MatchDataManager.Instance.MatchData);

        return;
    }

    /// <summary>
    /// Stops following the match while the panel is inactive.
    /// </summary>
    private void OnDisable()
    {
        MatchDataManager.MatchDataChanged -= ShowMatch;

        return;
    }

    /// <summary>
    /// Shows the template of the match's mode, filled with the match. No match: the standing-by template (the no data state).
    /// </summary>
    private void ShowMatch(MatchData matchData)
    {
        if (matchData == null)
        {
            templates.ForEach(x => x.gameObject.SetActive(false));
            standingByTemplate.SetActive(true);
            return;
        }

        var matchMode = matchData.MatchMode;

        // Override matchMode when TeamCount is 2.
        if ((matchMode == MatchMode.FreeForAll || matchMode == MatchMode.Free) && matchData.Teams.Count == 2)
            matchMode = MatchMode.NvM;

        Debug.Log($"[{nameof(MatchPanel)}] Select Template by match mode '{matchMode}'");
        DumpTeamSetup(matchData); // Before the template reads it, so it is logged even when that throws.

        var template = templates.Find(x => x.MatchMode == matchMode);
        if (template == null)
            template = templates.Find(x => (x.MatchMode & matchMode) == matchMode);

        template.SetData(matchData);

        templates.ForEach(x => x.gameObject.SetActive(x == template));
        standingByTemplate.SetActive(false);

        return;
    }

    /// <summary>
    /// Logs the match's team setup, to diagnose a match the templates cannot show: each team's slots (player indices) and the player
    /// each points to. A slot not pointing to a player is marked: empty (-1), out of range, or a removed player (null).
    /// </summary>
    private static void DumpTeamSetup(MatchData matchData)
    {
        var dump = new StringBuilder();
        dump.AppendLine($"[{nameof(MatchPanel)}] Team setup of '{matchData.Title}': mode {matchData.MatchMode}, map '{matchData.MapName}', {matchData.Players.Count} player entries, {matchData.Teams.Count} teams");

        for (var teamIndex = 0; teamIndex < matchData.Teams.Count; teamIndex++)
        {
            var team = matchData.Teams[teamIndex];
            dump.AppendLine($"  Team {teamIndex} '{team.Name}': slots [{string.Join(", ", team.PlayerIndices)}]");
            foreach (var playerIndex in team.PlayerIndices)
                dump.AppendLine($"    {playerIndex}: {DescribeSlot(matchData, playerIndex)}");
        }

        Debug.Log(dump.ToString());

        return;
    }

    /// <summary>
    /// Describes the player a slot points to, or why it points to none.
    /// </summary>
    private static string DescribeSlot(MatchData matchData, int playerIndex)
    {
        if (playerIndex < 0)
            return "(empty slot)";

        if (playerIndex >= matchData.Players.Count)
            return $"(OUT OF RANGE: only {matchData.Players.Count} player entries)";

        var player = matchData.Players[playerIndex];
        if (player == null)
            return "(removed player: null)";

        return $"'{player.Name}' team {player.TeamIndex}, {player.FactionName}/{player.HeroName}, start {player.StartPosition}, colour {player.Color}";
    }

} // end of class