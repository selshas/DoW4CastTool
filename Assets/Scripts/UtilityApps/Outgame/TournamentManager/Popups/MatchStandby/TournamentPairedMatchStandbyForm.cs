using UnityEngine.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

public class TournamentPairedMatchStandbyForm : UIForm<int>
{
    private TournamentPairedMatchStandbyPopup popup;
    [SerializeField] private RectTransform body;
    [SerializeField] private MapSelector mapSelector;

    private TournamentPairedMatchStandbyForm_EntryEditorForm[] entryEditors;
    
    private void Awake()
    {
        popup = GetComponent<TournamentPairedMatchStandbyPopup>();
        entryEditors = body.GetComponentsInChildren<TournamentPairedMatchStandbyForm_EntryEditorForm>();

        return;
    }

    public override void SetData(int data)
    {
        base.SetData(data);

        var groupData = TournamentGroupView.Instance.GetCurrentGroupData();
        var node = groupData.Matchups.GetNode(Data);

        var leftNode = groupData.Matchups.GetNode(node.LeftIndex);
        var rightNode = groupData.Matchups.GetNode(node.RightIndex);

        // Set active state for entity editors
        var entryEditor_left = entryEditors[0];
        var entryEditor_right = entryEditors[1];

        entryEditor_left.gameObject.SetActive(leftNode.Value != default);
        entryEditor_right.gameObject.SetActive(rightNode.Value != default);

        if (leftNode.Value != default)
            entryEditor_left.SetData(leftNode.Value);

        if (rightNode.Value != default)
            entryEditor_right.SetData(rightNode.Value);

        LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)entryEditor_left.transform);
        LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)entryEditor_right.transform);
        LayoutRebuilder.ForceRebuildLayoutImmediate(body);

        var matchMode = GetMatchMode();
        mapSelector.RefreshMapDropdown(new MapDataLoader.FilterCondition()
        {
            MatchMode = matchMode,
            PlayerCount = groupData.TeamSize * 2,
        });

        return;
    }

    private MatchMode GetMatchMode()
    {
        var groupData = TournamentGroupView.Instance.GetCurrentGroupData();
        var matchMode = (groupData.TeamSize) switch
        {
            1 => MatchMode.OneOnOne,
            2 => MatchMode.TwoOnTwo,
            3 => MatchMode.ThreeOnThree,
            4 => MatchMode.FourOnFour,
            _ => MatchMode.None,
        };
        if (matchMode == MatchMode.None)
            throw new System.Exception($"Teamsize {groupData.TeamSize} is not supported for tournament.");

        return matchMode;
    }

    public void Confirm()
    {
        PopupManager.Instance.ShowPopup<ConfirmationPopup>(2, new PopupConfiguration()
        {
            Message = "대전을 시작하겠습니까?",
            UsingBlocker = true,
            Buttons =
                {
                    new PopupConfiguration.Button()
                    {
                        Label = "Confirm",
                        onClick = (popup) =>
                        {
                            Submit();
                            popup.Close();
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

    public override void Submit()
    {
        var groupData = TournamentGroupView.Instance.GetCurrentGroupData();
        var node = groupData.Matchups.GetNode(Data);

        var leftNode = groupData.Matchups.GetNode(node.LeftIndex);
        var rightNode = groupData.Matchups.GetNode(node.RightIndex);

        var isPairedMatch = (leftNode.Value != default && rightNode.Value != default);
        if (!isPairedMatch)
        {
            PopupManager.Instance.ShowPopup<MessagePopup>(2, new PopupConfiguration()
            {
                Message = "후보자가 모두 준비되어야 진행 할 수 있습니다.",
                Lifetime = 1.5f,
                UsingBlocker = true,
            });
        }

        MatchDataManager.Instance.Reset();

        var matchMode = GetMatchMode();
        MatchDataManager.Instance.ApplyMatchMode(matchMode); // this creates default enpty team setup

        var entries = new Tournament.Entry[2]
        {
            leftNode.Value,
            rightNode.Value,
        };

        for (var teamIndex = 0; teamIndex < entries.Length; teamIndex++)
        {
            var entryData = entries[teamIndex];
            
            // Add players in the entry into the team
            for (var i = 0; i < entryData.PlayerIndices.Count; i++)
            {
                var playerIndex = entryData.PlayerIndices[i]; // this is tournament player index. it is different with match player index.
                var playerData = groupData.Players[playerIndex];

                var matchPlayerIndex = MatchDataManager.Instance.AddPlayer(playerData);
                MatchDataManager.Instance.AddPlayerToTeam(teamIndex, matchPlayerIndex);
            }
        }

        if (mapSelector.SelectedMap == null)
        {
            PopupManager.Instance.ShowPopup<MessagePopup>(2, new PopupConfiguration()
            {
                Message = "<color=#ff6666>Choose different map.</color>",
                Lifetime = 1.0f,
            });
            return;
        }

        MatchDataManager.Instance.ChangeMap(mapSelector.SelectedMap);

        base.Submit();

        PopupManager.Instance.ShowPopup<MatchStartPopup>(2, new PopupConfiguration()
        {
            Veiling = true,
            UsingBlocker = true,
            Lifetime = 5.0f
        });

        return;
    }

}