using UnityEngine;
using TMPro;
using UnityEngine.UI;

public abstract class MatchPanelTemplate : MonoBehaviour
{
    public MatchMode MatchMode = MatchMode.None; // Flag to filtering

    public MatchData matchData;

    public TextMeshProUGUI MatchTitleText;

    private UIItemList<MatchTeam> teamBoardItems;
    public RectTransform TeamBoardsRoot;
    public IngameTeamBoard[] TeamBoards;

    public virtual void SetTitle(string title)
    {
        MatchTitleText.text = title;

        return;
    }

    public virtual void SetTeamDatas(MatchTeam[] teamDatas)
    {
        var teamPlates = GetComponentsInChildren<IngameTeamBoard>();
        if (TeamBoardsRoot != null)
        {
            teamBoardItems = new UIItemList<MatchTeam>(TeamBoardsRoot, teamDatas, (child, data, i) =>
            {
                var teamPlate = child.GetComponent<IngameTeamBoard>();
                teamPlate.SetData(data);
            });

            LayoutRebuilder.ForceRebuildLayoutImmediate(TeamBoardsRoot);
        }
        else if (TeamBoards != null && TeamBoards.Length > 0)
        {
            for (var i = 0; i < teamDatas.Length; i++)
            {
                var teamBoard = TeamBoards[i];
                teamBoard.SetData(teamDatas[i]);
            }
        }

        return;
    }

    public virtual void SetData(MatchData matchData)
    {
        var teamDatas = MatchDataManager.Instance.MatchData.Teams.ToArray();

        SetTitle(matchData.Title);
        SetTeamDatas(teamDatas);

        return;
    }

}