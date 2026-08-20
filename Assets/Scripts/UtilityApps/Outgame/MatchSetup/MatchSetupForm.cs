using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MatchSetupForm : UIForm<(int Index, MatchData MatchData), MatchSetupForm.MatchSetupResult>
{
    public enum MatchSetupResult
    {
        NoFactionSelected = -21,
        NoHeroSelected = -21,
        EmptyName = -20,
        
        EmptyTeam = -11,
        InsufficientTeamCount = -10,
        
        InvalidMap = -1,
        Failed = 0,
        
        Success = 1,
    }

    [Header("Preset Management")]
    [SerializeField] private TMP_InputField inputField_title;
    [SerializeField] private Button saveButton;
    [SerializeField] private Button resetFormButton;
    [SerializeField] private Button deleteTabButton;

    [Header("Match Mode Selection")]
    [SerializeField] private ToggleGroup toggleGroup_matchModeSelector;

    [Header("Scoring")]
    [SerializeField] private Toggle usingScoreBoardToggle;

    [Header("Map Selector")]
    public MapSelector MapSelector;

    [Header("Team Editor")]
    [SerializeField] private RectTransform teamEditorRoot;
    private UIItemList<MatchTeam> teamEditorUIItems;

    public GameObject Prefab_PlayerViewEditor;

    [SerializeField] public FactionSelector FactionSelector;
    [SerializeField] public HeroSelector HeroSelector;

    [SerializeField] private Button addTeamButton;

    public bool IsDirty
    {
        get => isDirty;
        set 
        {
            isDirty = value;

            if (saveButton != null)
                saveButton.interactable = value;
        }
    }
    private bool isDirty = false;


    private static readonly MatchMode[] MODE_ORDER =
    {
        MatchMode.OneOnOne,
        MatchMode.TwoOnTwo,
        MatchMode.ThreeOnThree,
        MatchMode.FourOnFour,
        MatchMode.FreeForAll,
        MatchMode.Free,
    };

    private void Awake()
    {
        var matchData = MatchDataPresetLoader.Instance.Presets[0];
        var config = MatchDataManager.MATCH_CONFIGS[matchData.MatchMode];
        var teamSize = config.TeamSize;

        teamEditorUIItems = new UIItemList<MatchTeam>(teamEditorRoot, null, (child, data, index) =>
        {
            var teamEditor = child.GetComponent<TeamEditorForm>();

            if (teamEditor.MatchSetupForm == null)
                teamEditor.MatchSetupForm = this;

            teamEditor.SetData((index, data));

            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)child);

            return;
        });

        inputField_title.onEndEdit.AddListener(ChangeTitle);

        InitializeMatchModeSelector();

        MapSelector.OnValueChanged.AddListener(ChangeMap);

        usingScoreBoardToggle.onValueChanged.AddListener(SetScoreBoardUsage);

        saveButton.onClick.AddListener(Submit);
        resetFormButton.onClick.AddListener(Reset);
        deleteTabButton.onClick.AddListener(DeletePreset);

        return;
    }

    public override void Reset()
    {
        var presetIndex = Data.Index;
        var matchData = MatchDataPresetLoader.Instance.Presets[Data.Index].Clone();
        SetData((presetIndex, matchData));
    }

    public void AddTeam()
    {
        var matchData = Data.MatchData;
        var teamIndex = matchData.AddTeam();

        teamEditorUIItems.UpdateItems(matchData.Teams);

        LayoutRebuilder.ForceRebuildLayoutImmediate(teamEditorRoot);

        var matchCfg = MatchDataManager.MATCH_CONFIGS[Data.MatchData.MatchMode];
        addTeamButton.gameObject.SetActive(matchCfg.TeamCount == -1 && Data.MatchData.Teams.Count < 8);

        return;
    }

    private void InitializeMatchModeSelector()
    {
        Debug.Log($"[{nameof(MatchSetup)}] MatchModeList Initialized.");

        var items = MODE_ORDER.Select(x => MatchDataManager.MATCH_CONFIGS[x]).ToArray();
        var uiItemList = new UIItemList<MatchConfig>(toggleGroup_matchModeSelector.transform, items, (child, data, i) =>
        {
            child.gameObject.name = data.Mode.ToString();

            var label = child.Find("Label").GetComponent<TextMeshProUGUI>();
            var toggle = child.GetComponentInChildren<Toggle>();

            label.text = data.Label;
            toggle.group = toggleGroup_matchModeSelector;

            var matchMode = data.Mode;
            toggle.onValueChanged.RemoveAllListeners();
            toggle.onValueChanged.AddListener((isSet) =>
            {
                if (!isSet)
                    return;

                if (Data.MatchData.MatchMode == matchMode)
                    return;

                Data.MatchData.ApplyMatchMode(matchMode);
                ReconstructByMatchMode(matchMode);
            });
        });

        uiItemList.GetInstance(0).GetComponentInChildren<Toggle>().SetIsOnWithoutNotify(true);

        return;
    }

    public override MatchSetupResult Validate()
    {
        // Validate Team Editors
        foreach (var teamEditorUIItem in teamEditorUIItems)
        {
            var teamEditorForm = teamEditorUIItem.GetComponent<TeamEditorForm>();
            var result = teamEditorForm.Validate();
            if (result == MatchSetupResult.Success)
                continue;

            return result;
        }

        var matchData = Data.MatchData;
        if (matchData.Teams.Count < 2)
            return MatchSetupResult.InsufficientTeamCount;

        if (MapSelector.SelectedMap == null)
            return MatchSetupResult.InvalidMap;

        return MatchSetupResult.Success;
    }

    public override void SetData((int Index, MatchData MatchData) data)
    {
        base.SetData(data);

        var matchData = Data.MatchData;

        inputField_title.text = matchData.Title;
        MapSelector.SelectedMap = null;

        var matchModeToggles = toggleGroup_matchModeSelector.GetComponentsInChildren<Toggle>().Where(x => x.gameObject.activeSelf).ToArray();
        for (var i = 0; i < MODE_ORDER.Length; i++)
        {
            if (MODE_ORDER[i] != matchData.MatchMode)
                continue;

            matchModeToggles[i].SetIsOnWithoutNotify(true);
            break;
        }

        Data.MatchData.ApplyMatchMode(matchData.MatchMode);

        SetScoreBoardUsage(matchData.UsingScoreBoard);

        ReconstructByMatchMode(matchData.MatchMode);

        MapSelector.SelectMap(matchData.MapName);

        IsDirty = false;

        return;
    }

    public void ReconstructTeamEditors()
    {
        teamEditorUIItems.UpdateItems(Data.MatchData.Teams);

        LayoutRebuilder.ForceRebuildLayoutImmediate(teamEditorRoot);

        for (var i = 0; i < teamEditorUIItems.Count; i++)
            LayoutRebuilder.ForceRebuildLayoutImmediate(teamEditorUIItems.GetInstance(i) as RectTransform);

        return;
    }

    public void ReconstructByMatchMode(MatchMode matchMode)
    {
        ReconstructTeamEditors();

        var matchCfg = MatchDataManager.MATCH_CONFIGS[Data.MatchData.MatchMode];
        MapSelector.RefreshMapDropdown(new MapDataLoader.FilterCondition()
        {
            MatchMode = Data.MatchData.MatchMode,
            PlayerCount = matchCfg.TeamCount * matchCfg.TeamSize,
        });

        addTeamButton.gameObject.SetActive(matchCfg.TeamCount == -1 && Data.MatchData.Teams.Count < 8);

        IsDirty = true;
        return;
    }

    public void ChangeTitle(string title)
    {
        Data.MatchData.Title = title;

        IsDirty = true;

        return;
    }

    public void ChangeMap(string mapName)
    {
        Data.MatchData.MapName = mapName;

        IsDirty = true;

        return;
    }

    public void SetScoreBoardUsage(bool isSet)
    {
        usingScoreBoardToggle.SetIsOnWithoutNotify(isSet);
        Data.MatchData.UsingScoreBoard = isSet;

        foreach (var teamEditorUIItem in teamEditorUIItems)
        {
            var teamEditorForm = teamEditorUIItem.GetComponent<TeamEditorForm>();
            teamEditorForm.ToggleScore(Data.MatchData.UsingScoreBoard);
            teamEditorForm.LayoutRebuild();
        }

        return;
    }

    public override void Submit()
    {
        SavePlayerNames();

        MatchDataPresetLoader.Instance.Presets[Data.Index] = Data.MatchData;
        MatchDataPresetLoader.Instance.SaveAll();

        MatchSetup.Instance.RefreshPresetTab();

        base.Submit();

        // Preserves the preset index, clone the data.
        SetData((Data.Index, Data.MatchData.Clone()));

        return;
    }

    public void RemoveEmptyPlayerSlots()
    {
        var teamDatas = Data.MatchData.Teams;
        for (var i = 0; i < teamDatas.Count; i++)
            Data.MatchData.TrimPlayerSlots(i);

        return;
    }

    private void SavePlayerNames()
    {
        // Remove all empty slots from all teams.
        var teamDatas = Data.MatchData.Teams;
        var playerNames = teamDatas
            .SelectMany(x => x.PlayerIndices.Where(y => y != -1))
            .Select(x => Data.MatchData.Players[x].Name);

        PlayerDataLoader.Instance.MergeNames(playerNames);

        return;
    }

    public void DeletePreset()
    {
        MatchDataPresetLoader.Instance.Remove(Data.Index);
        MatchSetup.Instance.RefreshPresetTab();

        return;
    }

}