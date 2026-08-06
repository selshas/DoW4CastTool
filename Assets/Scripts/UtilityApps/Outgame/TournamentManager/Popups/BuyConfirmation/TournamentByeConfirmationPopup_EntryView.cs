using UnityEngine;

public class TournamentByeConfirmationPopup_EntryView : UIForm<Tournament.Entry>
{
    [SerializeField] private RectTransform playerSlots;
    private PlayerCard[] playerCards;

    private void Awake()
    {
        playerCards = playerSlots.GetComponentsInChildren<PlayerCard>();
    }

    public override void SetData(Tournament.Entry data)
    {
        base.SetData(data);

        var groupData = TournamentGroupView.Instance.GetCurrentGroupData();
        for (var i = 0; i < playerSlots.childCount; i++)
        {
            if (i >= data.PlayerIndices.Count)
            {
                playerSlots.GetChild(i).gameObject.SetActive(false);
                continue;
            }

            var playerIndex = data.PlayerIndices[i];
            var playerData = groupData.Players[playerIndex];

            playerCards[i].SetData(playerData);
            playerSlots.GetChild(i).gameObject.SetActive(true);
        }
    }

}
