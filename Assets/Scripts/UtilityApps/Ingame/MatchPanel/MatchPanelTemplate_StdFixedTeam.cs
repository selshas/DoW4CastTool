using System.Linq;

public class MatchPanelTemplate_NvN : MatchPanelTemplate
{
    public override void SetData(MatchData matchData)
    {
        var teamPlates = GetComponentsInChildren<IngameTeamPlate>();
        var teamDatas = MatchDataManager.Instance.GetTeamDatas().ToArray();
        for (var i = 0; i < teamDatas.Length; i++)
        {
            var teamData = teamDatas[i];
            var teamPlate = teamPlates[i];

            teamPlate.LoadTeamData(teamData);
        }

        base.SetData(matchData);

        return;
    }

}