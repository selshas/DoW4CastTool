using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using TMPro;
using MatchSetupResult = MatchSetupForm.MatchSetupResult;
using System.Linq;
using static UnityEngine.GraphicsBuffer;

public class TeamEditorForm : UIForm<(int TeamIndex, MatchTeam TeamData), MatchSetupResult>
{
    [Header("Parent Form")]
    public MatchSetupForm MatchSetupForm;

    [Header("Score Change")]
    [SerializeField] private RectTransform scoreAdjRoot;
    [SerializeField] private TextMeshProUGUI scoreText;
    [SerializeField] private Button scoreIncreasingButton;
    [SerializeField] private Button scoreDecreasingButton;

    [Header("Team Adjustment")]
    [SerializeField] private RectTransform teamAdjRoot;
    [SerializeField] private Button removeTeamButton;

    [Header("PlayerSlotCount Change")]
    [SerializeField] private RectTransform playerSlotAdjRoot;
    [SerializeField] private Button slotIncreasingButton;
    [SerializeField] private Button slotDescreasingButton;

    [Header("Player Slot")]
    [SerializeField] private RectTransform playerSlotsRoot;
    private UIItemList<int> playerSlotUIItemList;
    public readonly List<PlayerSlot> PlayerSlots = new List<PlayerSlot>();

    private void Awake()
    {
        playerSlotUIItemList = new UIItemList<int>(playerSlotsRoot, null, (child, playerIndex, i) =>
        {
            var playerSlot = child.GetComponent<PlayerSlot>();
            if (playerSlot == null)
                throw new MissingComponentException($"Component '{nameof(PlayerSlot)}' does not present on the prototype item object.");

            PlayerSlots.Add(playerSlot);
            playerSlot.AddPlayerButton.onClick.AddListener(() =>
            {
                var playerIndex = AddPlayer(i);
                CreatePlayerViewEditor(i, playerIndex);
            });

            playerSlot.DraggableSystem = MatchSetupForm.GetComponent<MatchSetupForm_PlayerViewDraggableSystem>();

            playerSlot.RebuildLayout();

            if (playerIndex != -1)
            {
                var playerView = CreatePlayerViewEditor(i, playerIndex);
            }

            return;
        });

        return;
    }

    public override void SetData((int TeamIndex, MatchTeam TeamData) data)
    {
        base.SetData(data);

        var teamIndex = Data.TeamIndex;
        var matchData = MatchSetupForm.Data.MatchData;
        var teamData = data.TeamData;

        var matchMode = matchData.MatchMode;
        var matchConfig = MatchDataManager.MATCH_CONFIGS[matchMode];
        var fixedTeamCount = (matchConfig.TeamCount > 0);
        var fixedTeamSize = (matchConfig.TeamSize > 0);

        removeTeamButton.gameObject.SetActive(!fixedTeamCount);
        playerSlotAdjRoot.gameObject.SetActive(!fixedTeamSize);
        teamAdjRoot.gameObject.SetActive(!fixedTeamCount || !fixedTeamSize);

        ToggleScore(matchData.UsingScoreBoard);
        scoreText.text = teamData.Score.ToString();

        LayoutRebuild();

        return;
    }

    public void ToggleScore(bool isOn)
    {
        scoreAdjRoot.gameObject.SetActive(isOn);

        return;
    }

    public void ChangeScore(int delta)
    {
        var teamIndex = Data.TeamIndex;
        var teamData = MatchSetupForm.Data.MatchData.Teams[teamIndex];
        teamData.Score += delta;

        scoreText.text = teamData.Score.ToString();

        MatchSetupForm.IsDirty = true;

        return;
    }

    public void LayoutRebuild()
    {
        if (playerSlotUIItemList != null)
            playerSlotUIItemList.Clear();

        PlayerSlots.Clear();

        var teamIndex = Data.TeamIndex;
        var teamData = MatchSetupForm.Data.MatchData.Teams[teamIndex];
        if (teamData == null)
            throw new KeyNotFoundException($"Team ID '{teamIndex}' does not exist.");

        playerSlotUIItemList.UpdateItems(teamData.PlayerIndices.ToArray());

        /*
        foreach (var playerSlot in PlayerSlots.Where(x => x.AttachedPlayerView != null))
        {
            var target = (RectTransform)playerSlot.transform;
            LayoutRebuilder.ForceRebuildLayoutImmediate(target);
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)target.parent);

            ((RectTransform)playerSlot.AttachedPlayerView.transform).MakeFit(target);
        }
        */

        LayoutRebuilder.ForceRebuildLayoutImmediate(playerSlotsRoot);
        LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)transform);

        return;
    }

    public void MakeFitPlayerViews()
    {
        foreach (var playerSlot in PlayerSlots)
        {
            if (playerSlot.AttachedPlayerView == null)
                continue;

            var playerView = playerSlot.DetachPlayerView();
            playerSlot.AttachPlayerView(playerView);
        }

        return;
    }

    public PlayerView CreatePlayerViewEditor(int playerSlotIndex, int playerIndex)
    {
        var matchData = MatchSetupForm.Data.MatchData;
        
        var teamIndex = Data.TeamIndex;
        var teamData = Data.TeamData;
        
        var playerData = matchData.Players[playerIndex];

        var playerSlot = PlayerSlots[playerSlotIndex];

        var playerViewObject = Instantiate(MatchSetupForm.Prefab_PlayerViewEditor, playerSlot.transform);
        var playerView = playerViewObject.GetComponent<PlayerView>();
        var playerViewEditorForm = playerViewObject.GetComponent<PlayerViewEditorForm>();

        if (playerViewEditorForm.Draggable.DraggableSystem == null)
            playerViewEditorForm.Draggable.DraggableSystem = MatchSetupForm.GetComponent<MatchSetupForm_PlayerViewDraggableSystem>();
    
        playerViewEditorForm.MatchSetupForm = MatchSetupForm;
        playerViewEditorForm.SetData(playerData);
        playerSlot.AttachPlayerView(playerView);

        playerViewEditorForm.FactionSelector = MatchSetupForm.FactionSelector;
        playerViewEditorForm.HeroSelector = MatchSetupForm.HeroSelector;

        return playerView;
    }

    public int AddPlayer(int playerSlotIndex)
    {
        var matchData = MatchSetupForm.Data.MatchData;
        var playerIndex = matchData.AddPlayer(Data.TeamIndex, playerSlotIndex);

        MatchSetupForm.IsDirty = true;

        return playerIndex;
    }

    public void RemoveTeam()
    {
        var matchData = MatchSetupForm.Data.MatchData;
        var matchMode = matchData.MatchMode;
        var matchConfig = MatchDataManager.MATCH_CONFIGS[matchMode];
        var fixedTeamCount = (matchConfig.TeamCount > 0);
        if (fixedTeamCount)
            return;

        matchData.RemoveTeam(Data.TeamIndex);

        MatchSetupForm.IsDirty = true;

        MatchSetupForm.ReconstructTeamEditors();

        var playerSlotCount = matchData.Teams.Sum(x => x.PlayerIndices.Count);
        MatchSetupForm.MapSelector.RefreshMapDropdown(new MapDataLoader.FilterCondition()
        {
            MatchMode = matchMode,
            PlayerCount = playerSlotCount
        });

        return;
    }

    public void IncreasePlayerSlot()
    {
        var matchData = MatchSetupForm.Data.MatchData;
        var matchMode = matchData.MatchMode;
        var matchConfig = MatchDataManager.MATCH_CONFIGS[matchMode];
        var fixedTeamSize = (matchConfig.TeamSize > 0);
        if (fixedTeamSize)
            return;

        var teamData = matchData.Teams[Data.TeamIndex];
        if (teamData.PlayerIndices.Count >= 4)
            return;

        Debug.Log($"[{nameof(TeamEditorForm)}] Increase PlayerSlot for team '{Data}'");

        matchData.IncreasePlayerSlot(Data.TeamIndex);
        MatchSetupForm.IsDirty = true;

        LayoutRebuild();

        var playerSlotCount = matchData.Teams.Sum(x => x.PlayerIndices.Count);
        MatchSetupForm.MapSelector.RefreshMapDropdown(new MapDataLoader.FilterCondition()
        {
            MatchMode = matchMode,
            PlayerCount = playerSlotCount
        });

        return;
    }

    public void DecreasePlayerSlot()
    {
        var matchData = MatchSetupForm.Data.MatchData;
        var matchMode = matchData.MatchMode;
        var matchConfig = MatchDataManager.MATCH_CONFIGS[matchMode];
        var fixedTeamSize = (matchConfig.TeamSize > 0);
        if (fixedTeamSize)
            return;

        var teamData = Data.TeamData;
        if (teamData.PlayerIndices.Count == 1)
            return;

        Debug.Log($"[{nameof(TeamEditorForm)}] Decrease PlayerSlot for team '{Data}'");

        matchData.DecreasePlayerSlot(Data.TeamIndex, 1);
        MatchSetupForm.IsDirty = true;

        LayoutRebuild();

        var playerSlotCount = matchData.Teams.Sum(x => x.PlayerIndices.Count);
        MatchSetupForm.MapSelector.RefreshMapDropdown(new MapDataLoader.FilterCondition()
        {
            MatchMode = matchMode,
            PlayerCount = playerSlotCount
        });

        return;
    }

    public override MatchSetupResult Validate()
    {
        var teamData = Data.TeamData;
        if (teamData.PlayerIndices.All(x => x == -1))
            return MatchSetupResult.EmptyTeam;

        var playerViewEditorForms = PlayerSlots
            .Where(x => x.AttachedPlayerView != null)
            .Select(x => x.AttachedPlayerView.GetComponent<PlayerViewEditorForm>());

        // Validate player editors
        foreach (var playerViewEditorForm in playerViewEditorForms)
        {
            var result = playerViewEditorForm.Validate();
            if (result == MatchSetupResult.Success)
                continue;

            return result;
        }

        return MatchSetupResult.Success;
    }

}