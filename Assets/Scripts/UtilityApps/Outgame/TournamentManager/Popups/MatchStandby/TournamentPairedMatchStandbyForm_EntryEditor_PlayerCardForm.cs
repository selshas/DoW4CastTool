using UnityEngine;

public class TournamentPairedMatchStandbyForm_EntryEditor_PlayerCardForm : UIForm<MatchPlayer>
{
    [SerializeField] private PlayerCard playerCard;
    [SerializeField] private RectTransform LoadoutGroup;

    public override void SetData(MatchPlayer data)
    {
        base.SetData(data);

        var groupData = TournamentGroupView.Instance.GetCurrentGroupData();
        var isLoadoutEditable = (groupData.LoadoutRule) switch
        {
            TournamentLoadoutRule.Predetermined => false,
            TournamentLoadoutRule.Free => true,
            _ => true,
        };

        playerCard.SetData(data);
    }

}