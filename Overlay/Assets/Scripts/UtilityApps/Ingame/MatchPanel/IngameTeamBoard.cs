using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class IngameTeamBoard : MonoBehaviour
{
    public int TeamIndex
    {
        get => teamId;
        set => SetData(MatchDataManager.Instance.MatchData.Teams[value]);
    }
    private int teamId;

    private MatchTeam teamData;

    [SerializeField] private Transform playersRoot;
    [SerializeField] private RectTransform scoreBoardRoot;
    [SerializeField] private TextMeshProUGUI scoreText;

    private UIItemList<MatchPlayer> playerUIItems;

    private UIEffector_Greyscale greyscaleEffector;


    /// <summary>
    /// Caches all child Graphics, their original colors and materials, and prepares the greyscale material.
    /// </summary>
    private void Awake()
    {
        greyscaleEffector ??= GetComponent<UIEffector_Greyscale>();

        return;
    }

    public void SetData(MatchTeam teamData)
    {
        this.teamData = teamData;

        var matchData = MatchDataManager.Instance.MatchData;
        var playerDatas = teamData.PlayerIndices.Where(x => x != -1).Select(x => matchData.Players[x]).ToArray();
        playerUIItems = new UIItemList<MatchPlayer>(playersRoot, playerDatas, (child, data, i) => 
        {
            var playerPlate = child.GetComponent<IngameTeamBoard_Player>();
            playerPlate.SetData(data);
        });

        // ScoreBoard
        if (scoreBoardRoot != null)
            scoreBoardRoot.gameObject.SetActive(MatchDataManager.Instance.UsingScoreBoard);

        if (scoreText != null)
            scoreText.text = teamData.Score.ToString();

        LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)transform);

        return;
    }

    private void SetState(bool dimmed)
    {
        greyscaleEffector.enabled = dimmed;

        return;
    }

    public void EvaluateDimState()
    {
        var dimmedPlayerCount = playersRoot.GetComponentsInChildren<UIEffector_Greyscale>().Where(x => x.enabled).Count();
        var dimmed = (teamData.PlayerIndices.Count == dimmedPlayerCount);
        SetState(dimmed);

        return;
    }

}
