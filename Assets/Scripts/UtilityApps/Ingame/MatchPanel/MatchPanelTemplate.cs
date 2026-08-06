using UnityEngine;
using TMPro;
using System.Linq;

public abstract class MatchPanelTemplate : MonoBehaviour
{
    public MatchMode MatchMode = MatchMode.None; // Flag to filtering

    public MatchData matchData;

    public TextMeshProUGUI MatchTitleText;

    private UIItemList<MatchTeam> teamBoardItems;
    public Transform TeamBoardContainer;

    public Transform ScoresRoot; // Placeholder for future implementation
    public TextMeshProUGUI[] ScoreTexts;

    public virtual void SetTitle(string title)
    {
        MatchTitleText.text = title;

        return;
    }

    public virtual void SetTeamDatas(MatchTeam[] teamDatas)
    {
        if (ScoresRoot == null || ScoreTexts.Length > 0)
        {
            teamBoardItems = new UIItemList<MatchTeam>(TeamBoardContainer, teamDatas, (child, data, i) =>
            {
                var teamPlate = child.GetComponent<IngameTeamPlate>();
                teamPlate.LoadTeamData(data);
            });

            for (var i = 0; i < teamDatas.Length; i++)
            {
                var teamData = teamDatas[i];
                ScoreTexts[i].text = teamData.Score.ToString();
            }
        }
        else
        {
            teamBoardItems = new UIItemList<MatchTeam>(TeamBoardContainer, teamDatas, (child, data, i) =>
            {
                var teamPlate = child.GetComponent<IngameTeamPlate>();
                teamPlate.LoadTeamData(data);
            });
        }

        return;
    }

    public virtual void SetData(MatchData matchData)
    {
        var teamDatas = MatchDataManager.Instance.GetTeamDatas().ToArray();

        SetTitle(matchData.Title);
        SetTeamDatas(teamDatas);

        return;
    }

}