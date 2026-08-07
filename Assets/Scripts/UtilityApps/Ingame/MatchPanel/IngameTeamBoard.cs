using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public class IngameTeamBoard : MonoBehaviour
{
    public int TeamId
    {
        get => teamId;
        set => SetData(MatchDataManager.Instance.GetTeamData(value));
    }
    private int teamId;

    private MatchTeam teamData;

    [SerializeField] private Transform playerContainer;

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

        new UIItemList<MatchPlayer>(playerContainer, teamData.Players, (child, data, i) => 
        {
            var playerPlate = child.GetComponent<IngameTeamBoard_Player>();
            playerPlate.SetData(data);
        });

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
        var dimmedPlayerCount = GetComponentsInChildren<UIEffector_Greyscale>().Where(x => x.enabled).Count();
        var dimmed = (teamData.PlayerCount == dimmedPlayerCount);
        SetState(dimmed);

        return;
    }

}
