using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DoW4CastTool.Mod;

/// <summary>
/// The panel of the match's teams and players.
/// </summary>
public class MatchPanel : UtilityAppBase
{
    public GameObject standingByTemplate;
    public List<MatchPanelTemplate> templates;

    /// <summary>
    /// Follows the match.
    /// </summary>
    public override void Initialize()
    {
        MatchDataManager.MatchDataChanged += ShowMatch;
        MatchDataManager.PlayerColorsChanged += ShowMatch;
        ModConfig.AutoTitle.SettingChanged += OnTitleChanged;
        ModConfig.CustomTitle.SettingChanged += OnTitleChanged;
        ShowMatch(null);

        return;
    }

    /// <summary>
    /// Lays out the match, which may have come while the panel was hidden.
    /// </summary>
    public override void OnActivated() => ShowMatch(MatchDataManager.MatchData);

    /// <summary>
    /// Shows the title changed in the configuration.
    /// </summary>
    private void OnTitleChanged(object sender, EventArgs arguments) => ShowMatch(MatchDataManager.MatchData);

    /// <summary>
    /// Shows the template of the match's mode, filled with the match. No match: the standing-by template.
    /// </summary>
    private void ShowMatch(MatchData matchData)
    {
        var template = (matchData != null)
            ? FindTemplate(matchData)
            : null;

        standingByTemplate.SetActive(template == null);
        templates.ForEach(candidate => candidate.GameObject.SetActive(candidate == template));
        template?.SetData(matchData);

        return;
    }

    /// <summary>
    /// Returns the template of exactly the match's mode, or else of several modes including it.
    /// </summary>
    private MatchPanelTemplate FindTemplate(MatchData matchData)
    {
        var mode = matchData.MatchMode;

        return templates.Find(template => template.MatchMode == mode) ?? templates.Find(template => template.MatchMode.HasFlag(mode));
    }
}

/// <summary>
/// The panel's layout for some match modes.
/// </summary>
public abstract class MatchPanelTemplate : UIElement
{
    public MatchMode MatchMode;

    public TextMeshProUGUI MatchTitleText;

    // The boards of the teams: cloned under the root from its first child, or fixed ones.
    public RectTransform TeamBoardsRoot;
    public List<IngameTeamBoard> TeamBoards;

    private UIItemList<IngameTeamBoard> clonedBoards;

    /// <summary>
    /// Fills the title and the boards with the match.
    /// </summary>
    public void SetData(MatchData matchData)
    {
        if (MatchTitleText != null)
            MatchTitleText.text = matchData.Title;

        if (TeamBoardsRoot == null)
        {
            for (var i = 0; i < matchData.Teams.Count; i++)
                TeamBoards[i].SetData(matchData.Teams[i]);

            return;
        }

        clonedBoards ??= UIItemList.Create(Binder.Find<IngameTeamBoard>(TeamBoardsRoot.GetChild(0)));
        clonedBoards.Show(matchData.Teams, (board, team, _) => board.SetData(team));
        Binder.Find<GridLayoutGroupExt>(TeamBoardsRoot)?.DistributeCells();

        return;
    }
}

/// <summary>
/// Two teams, 1v1 ~ 4v4.
/// </summary>
public class MatchPanelTemplate_NvN : MatchPanelTemplate { }

/// <summary>
/// Two teams of three.
/// </summary>
public class MatchPanelTemplate_3v3 : MatchPanelTemplate { }

/// <summary>
/// Any number of teams.
/// </summary>
public class MatchPanelTemplate_FreeTeams : MatchPanelTemplate { }

/// <summary>
/// A team in the match panel: its players.
/// </summary>
public class IngameTeamBoard : UIElement
{
    public Transform playersRoot;
    public RectTransform scoreBoardRoot;

    private UIItemList<IngameTeamBoard_Player> playerPlates;

    /// <summary>
    /// Shows the team's players. The score board is hidden: the game knows no score.
    /// </summary>
    public void SetData(MatchTeam team)
    {
        if (scoreBoardRoot != null)
            scoreBoardRoot.gameObject.SetActive(false);

        playerPlates ??= UIItemList.Create(Binder.Find<IngameTeamBoard_Player>(playersRoot.GetChild(0)));
        playerPlates.Show(team.Players, (plate, player, _) => plate.SetData(player));

        LayoutRebuilder.ForceRebuildLayoutImmediate(Transform.GetComponent<RectTransform>());
        Binder.Find<GridLayoutGroupExt>(playersRoot)?.DistributeCells();

        return;
    }
}

/// <summary>
/// A player in a team board. Clicking it copies the player's name.
/// </summary>
public class IngameTeamBoard_Player : UIElement
{
    public TextMeshProUGUI nameText;
    public RawImage factionSymbol;
    public RawImage heroPortrait;

    /// <summary>
    /// Makes a click on the plate copy the player's name.
    /// </summary>
    public override void Initialize()
    {
        var clickHandler = GameObject.GetComponent<ClickHandler>() ?? GameObject.AddComponent<ClickHandler>(); // A cloned plate has its prototype's.
        clickHandler.Clicked = CopyName;

        return;
    }

    /// <summary>
    /// Copies the player's name to the clipboard.
    /// </summary>
    private void CopyName() => GUIUtility.systemCopyBuffer = nameText.text;

    /// <summary>
    /// Shows the player. An unknown faction or hero has no image.
    /// </summary>
    public void SetData(MatchPlayer player)
    {
        nameText.text = player.Name;
        ShowImage(factionSymbol, player.FactionSymbol);
        factionSymbol.color = player.Color; // The symbols are white.
        ShowImage(heroPortrait, player.HeroPortrait?.Texture);
        heroPortrait.uvRect = player.HeroPortrait?.UVRect ?? MapData.FullImage;

        LayoutRebuilder.ForceRebuildLayoutImmediate(Transform.GetComponent<RectTransform>());

        return;
    }

    /// <summary>
    /// Shows the texture, or nothing.
    /// </summary>
    private static void ShowImage(RawImage image, Texture texture)
    {
        image.texture = texture;
        image.enabled = (texture != null);

        return;
    }
}
