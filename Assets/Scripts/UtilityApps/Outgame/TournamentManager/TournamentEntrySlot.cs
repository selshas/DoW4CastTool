using Unity.Android.Gradle.Manifest;
using UnityEngine;
using UnityEngine.UI;

public class TournamentEntrySlot : MonoBehaviour
{
    private int nodeIndex;
    public int NodeIndex { get => nodeIndex; set => SetNodeIndex(value); }

    private RectTransform rectTransform;
    private ContentSizeFitter contentSizeFitter;
    
    [SerializeField] private RectTransform PlayerSlotContainer;

    [SerializeField] private Button button_matchStandby;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        contentSizeFitter = GetComponent<ContentSizeFitter>();
    }

    public void SetSlotCount(int count)
    {
        for (var i = 0; i < PlayerSlotContainer.childCount; i++)
            PlayerSlotContainer.GetChild(i).gameObject.SetActive(i < count);

        contentSizeFitter.enabled = false;
        contentSizeFitter.enabled = true;

        rectTransform.ForceLayoutUpdate();
    }

    public void SetNodeIndex(int nodeIndex)
    { 
        this.nodeIndex = nodeIndex;

        var groupData = TournamentGroupView.Instance.GetCurrentGroupData();
        
        var node = groupData.Matchups.GetNode(nodeIndex);
        var leftNode = groupData.Matchups.GetNode(node.LeftIndex);
        var rightNode = groupData.Matchups.GetNode(node.RightIndex);

        var hasEntry = (leftNode?.Value != default || rightNode?.Value != default);
        var isMatchupButtonEnabled = (!node.IsLeaf && hasEntry);
        button_matchStandby.gameObject.SetActive(isMatchupButtonEnabled);
        if (isMatchupButtonEnabled)
        {
            button_matchStandby.onClick.RemoveAllListeners();
            button_matchStandby.onClick.AddListener(() =>
            {
                var groupData = TournamentGroupView.Instance.GetCurrentGroupData();
                var node = groupData.Matchups.GetNode(nodeIndex);

                var leftNode = groupData.Matchups.GetNode(node.LeftIndex);
                var rightNode = groupData.Matchups.GetNode(node.RightIndex);

                var isPairedMatch = (leftNode.Value != default && rightNode.Value != default);
                var isBye = (leftNode.Value == default || rightNode.Value == default);

                if (isPairedMatch)
                {
                    var popup = PopupManager.Instance.ShowPopup<TournamentPairedMatchStandbyPopup>(1, new PopupConfiguration()
                    {
                        Veiling = true,
                        UsingBlocker = true,
                    });
                    popup.Form.SetData(nodeIndex);
                }
                else if (isBye)
                {
                    var popup = PopupManager.Instance.ShowPopup<TournamentByeConfirmationPopup>(1, new PopupConfiguration()
                    {
                        Veiling = true,
                        UsingBlocker = true,
                    });

                    popup.SetData(nodeIndex);
                }
                else
                {
                    var popup = PopupManager.Instance.ShowPopup<MessagePopup>(1, new PopupConfiguration()
                    {
                        Message = "최소한 하나의 후보자가 필요합니다.",
                        UsingBlocker = true,
                        Lifetime = 1.25f
                    });
                }
            });
        }
    }

}