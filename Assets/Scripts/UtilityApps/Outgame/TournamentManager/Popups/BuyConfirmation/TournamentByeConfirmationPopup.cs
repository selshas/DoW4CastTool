using UnityEngine;
using UnityEngine.UI;

[Prefab("Prefabs/Tournament/Popups/TournamentByeConfirmation")]
public class TournamentByeConfirmationPopup : Popup
{
    [SerializeField] private Button confirmButton;
    [SerializeField] private Button closeButton;

    [SerializeField] private RectTransform playerSlotRoot;
    [SerializeField] private PlayerCard[] playerCards;

    private int nodeIndex;
    private Tournament.Entry entryData;

    private void Awake()
    {
        confirmButton.onClick.AddListener(Confirm);
        closeButton.onClick.AddListener(Close);

        if (playerCards == null || playerCards.Length == 0)
            playerCards = playerSlotRoot.GetComponentsInChildren<PlayerCard>();

        return;
    }

    public void SetData(int nodeIndex)
    {
        this.nodeIndex = nodeIndex;

        var groupData = TournamentGroupView.Instance.GetCurrentGroupData();
        var node = groupData.Matchups.GetNode(nodeIndex);
        var leftNode = groupData.Matchups.GetNode(node.LeftIndex);
        var rightNode = groupData.Matchups.GetNode(node.RightIndex);

        entryData = (leftNode.Value != default)
            ? leftNode.Value
            : rightNode.Value;

        for (var i = 0; i < playerSlotRoot.childCount; i++)
        {
            if (i >= entryData.PlayerIndices.Count)
            {
                playerSlotRoot.GetChild(i).gameObject.SetActive(false);
                continue;
            }

            var playerIndex = entryData.PlayerIndices[i];
            var playerData = groupData.Players[playerIndex];
            playerCards[i].SetData(playerData);
            playerSlotRoot.GetChild(i).gameObject.SetActive(true);
        }

        LayoutRebuilder.ForceRebuildLayoutImmediate(playerSlotRoot);

        return;
    }

    private void Confirm()
    {
        var byeConfirmationPopup = this;
        PopupManager.Instance.ShowPopup<ConfirmationPopup>(2, new PopupConfiguration()
        {
            Message = "해당 팀을 부전승으로 올리겠습니까?",
            UsingBlocker = true,
            Veiling = true,
            Buttons =
                {
                    new PopupConfiguration.Button()
                    {
                        Label = "Confirm",
                        onClick = (popup) =>
                        {
                            var groupData = TournamentGroupView.Instance.GetCurrentGroupData();
                            var node = groupData.Matchups.GetNode(nodeIndex);

                            var leftNode = groupData.Matchups.GetNode(node.LeftIndex);
                            var rightNode = groupData.Matchups.GetNode(node.RightIndex);

                            groupData.Win((leftNode.Value != default)
                                ? node.LeftIndex
                                : node.RightIndex
                            );

                            TournamentGroupView.Instance.RebuildLayout();

                            TournamentDataLoader.Instance.SaveGroup(groupData);

                            popup.Close();
                            byeConfirmationPopup.Close();

                            var championNode = groupData.Matchups.GetNode(0);
                            if (championNode.Value == default)
                                return;
                        
                            // Champion.
                        }
                    },
                    new PopupConfiguration.Button()
                    {
                        Label = "Cancel",
                        Color = Color.red,
                        onClick = (popup) =>
                        {
                            popup.Close();
                        }
                    },
                }
        });

        return;
    }

}