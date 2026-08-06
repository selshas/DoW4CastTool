using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Linq;

[AddComponentMenu("Tournament/TournamentEntryCard")]
public class TournamentEntryCard : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] private RectTransform playerCardContainer;

    private Tournament.Entry entryData;
    private MatchPlayer[] playerSlots;

    private RectTransform rectTransform;
    private UIItemList<MatchPlayer> playerCardList;

    public RectTransform[] GetPlayerTransforms()
        => playerCardContainer.GetComponentsInChildren<RectTransform>();

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();

        playerCardList = new UIItemList<MatchPlayer>(playerCardContainer, playerSlots, (child, playerData, index) => 
        {
            if (playerData == null)
                return;

            var playerCard = child.GetComponent<PlayerCard>();
            playerCard.SetData(playerData);
        });

        rectTransform.ForceUpdateRectTransforms();

        return;
    }

    public void SetData(Tournament.Entry entryData)
    {
        this.entryData = entryData;

        var groupData = TournamentDataLoader.Instance.Groups[TournamentGroupView.Instance.GroupId];
        playerSlots = new MatchPlayer[groupData.TeamSize];

        if (entryData != null)
        {
            for (var i = 0; i < entryData.PlayerIndices.Count; i++)
            {
                var playerIndex = entryData.PlayerIndices[i];
                if (playerIndex == -1)
                    continue;

                var playerData = groupData.Players[playerIndex];
                playerSlots[i] = playerData;
            }
        }

        Rebuild();

        if (!entryData.IsAlive)
        {
            
        }

        return;
    }

    public void Rebuild()
    {
        playerCardList.Clear();

        var groupData = TournamentDataLoader.Instance.Groups[TournamentGroupView.Instance.GroupId];
        if (entryData != null)
        {
            var playetDatas = entryData.PlayerIndices.Select(x => groupData.Players[x]).ToList();
            playerCardList.UpdateItems(playetDatas);
            LayoutRebuilder.ForceRebuildLayoutImmediate(rectTransform);
        }

        return;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (!entryData.IsAlive)
            return;

        var groupData = TournamentGroupView.Instance.GetCurrentGroupData();
        if (groupData.IsOngoing)
            return;

        // Open EntryEditor
        var popup = PopupManager.Instance.ShowPopup<TournamentEntryEditorPopup>(1, new PopupConfiguration()
        {
            Veiling = true,
            UsingBlocker = true,
        });
        popup.Form.SetData(entryData);
        popup.Form.OnSubmit.AddListener((entryData) => 
        {
            Rebuild();
            TournamentGroupView.Instance.SaveData();
        });

        return;
    }

}