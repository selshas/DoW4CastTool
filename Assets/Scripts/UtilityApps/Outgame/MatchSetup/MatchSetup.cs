using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

using static GlobalInputSystem;

using DeviceType = GlobalInputSystem.DeviceType;
using KeyCode = SharpHook.Data.KeyCode;
using MatchSetupResult = MatchSetupForm.MatchSetupResult;
using System.Linq;

public class MatchSetup : UtilityAppBase
{
    public static MatchSetup Instance { get; private set; }
    public int SelectedPresetIndex = 0;

    [SerializeField] private MatchSetupForm form;

    [Header("Preset Tabs")]
    [SerializeField] private RectTransform tabItemRoot;
    [SerializeField] private UIItemList<MatchData> tabItemList;
    private ToggleGroup tabItemToggleGrp;
    
    [Header("Actions")]
    [SerializeField] private Button button_StartMatch;

    private Toggle selectedPresetToggle;

    private void Awake()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        button_StartMatch.onClick.AddListener(StartMatch);

        return;
    }

    protected override void Start()
    {
        base.Start();

        tabItemToggleGrp = tabItemRoot.GetComponent<ToggleGroup>();
        var presets = MatchDataPresetLoader.Instance.Presets;
        tabItemList = new UIItemList<MatchData>(tabItemRoot, presets, (child, data, index) => 
        {
            var text = child.GetComponentInChildren<TextMeshProUGUI>();
            var toggle = child.GetComponent<Toggle>();
            toggle.interactable = true;

            text.text = data.Title;

            toggle.group = tabItemToggleGrp;
            toggle.onValueChanged.RemoveAllListeners();
            toggle.onValueChanged.AddListener((isOn) =>
            {
                if (!isOn)
                    return;

                if (!form.IsDirty)
                {
                    SelectPreset(index);
                    return;
                }

                // Revert temporarily
                selectedPresetToggle.SetIsOnWithoutNotify(true);

                PopupManager.Instance.ShowPopup<ConfirmationPopup>(1, new PopupConfiguration()
                {
                    Message = "저장되지 않은 데이터가 있습니다. 저장 하시겠습니까?",
                    Buttons =
                    {
                        new PopupConfiguration.Button()
                        {
                            Color = Color.white,
                            Label = "예",
                            OnClick = (popup) =>
                            {
                                var result = form.Validate();
                                if (result != MatchSetupResult.Success)
                                {
                                    ShowErrorPopup(result);

                                    popup.Close();
                                    return;
                                }

                                form.Submit();
                                SelectPreset(index);

                                popup.Close();

                                return;
                            },
                        },
                        new PopupConfiguration.Button()
                        {
                            Color = Color.white,
                            Label = "아니오",
                            OnClick = (popup) =>
                            {
                                popup.Close();

                                return;
                            }
                        }
                    }
                });

                return;
            });

            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)child);
        });
        LayoutRebuilder.ForceRebuildLayoutImmediate(tabItemRoot);
        LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)tabItemRoot.parent);

        SelectPreset(MatchDataManager.Instance.SelectedPresetIndex);

        return;
    }

    private void UpdatePresetTabState()
    {
        var toggleGrp = tabItemRoot.GetComponent<ToggleGroup>();
        foreach (var toggle in toggleGrp.GetComponentsInChildren<Toggle>())
            toggle.interactable = !toggle.isOn;

        return;
    }

    public override void InitializeInputs()
    {
        return;
    }

    public void RefreshPresetTab()
    {
        var presets = MatchDataPresetLoader.Instance.Presets;
        tabItemList.UpdateItems(presets);

        LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)tabItemRoot.parent);

        UpdatePresetTabState();

        return;
    }

    public void CreateNewPreset()
    {
        var matchData = MatchDataPresetLoader.Instance.CreateDefaultPresetData();
        var index = MatchDataPresetLoader.Instance.Presets.Count;
        
        MatchDataPresetLoader.Instance.Presets.Add(matchData);
        tabItemList.UpdateItems(MatchDataPresetLoader.Instance.Presets);

        SelectPreset(index);
        UpdatePresetTabState();

        MatchDataPresetLoader.Instance.SaveAll();

        return;
    }

    public void SelectPreset(int index)
    {
        Debug.Log($"[{nameof(MatchSetup)}] Select preset '{index}'.");

        var item = tabItemList.GetInstance(index);
        var toggle = item.GetComponent<Toggle>();
        toggle.SetIsOnWithoutNotify(true);

        SelectedPresetIndex = index;
        selectedPresetToggle = tabItemToggleGrp.GetFirstActiveToggle();

        var matchData = MatchDataPresetLoader.Instance.Presets[index];
        var data = (index, matchData.Clone());
        form.SetData(data);

        UpdatePresetTabState();

        return;
    }

    private void ShowErrorPopup(MatchSetupResult resultCode)
    {
        var matchData = form.Data.MatchData;
        switch (resultCode)
        {
            case MatchSetupResult.InvalidMap:
                PopupManager.Instance.ShowPopup<MessagePopup>(2, new PopupConfiguration()
                {
                    Message = $"<color=#ff6666>맵이 선택되지 않았습니다</color>",
                    UsingBlocker = true,
                    Lifetime = 1.0f
                });
                return;

            case MatchSetupResult.IncompatibleMap:
                PopupManager.Instance.ShowPopup<MessagePopup>(2, new PopupConfiguration()
                {
                    Message = $"<color=#ff6666>선택한 맵은 현재 게임 모드/설정과 호환되지 않습니다.\n다른 맵을 선택해주세요.</color>",
                    UsingBlocker = true,
                    Lifetime = 1.0f
                });
                return;

            case MatchSetupResult.DuplicatedPlayerName:
                PopupManager.Instance.ShowPopup<MessagePopup>(1, new PopupConfiguration()
                {
                    Message = $"<color=#ff6666>플레이어의 이름은 중복될 수 없습니다.</color>",
                    UsingBlocker = true,
                    Lifetime = 1.0f
                });
                return;

            case MatchSetupResult.EmptyPlayerName:
                var emptyNamePlayerData = matchData.Players.Find(x => string.IsNullOrWhiteSpace(x.Name));
                var emptyNamePlayerIndex = matchData.Players.IndexOf(emptyNamePlayerData);
                PopupManager.Instance.ShowPopup<MessagePopup>(1, new PopupConfiguration()
                {
                    Message = $"<color=#ff6666>'플레이어{emptyNamePlayerIndex}'의 이름이 설정되지 않았습니다.</color>",
                    UsingBlocker = true,
                    Lifetime = 1.0f
                });
                return;

            case MatchSetupResult.InsufficientTeamCount:
                PopupManager.Instance.ShowPopup<MessagePopup>(1, new PopupConfiguration()
                {
                    Message = "<color=#ff6666>최소한 둘 이상의 팀이 필요합니다.</color>",
                    UsingBlocker = true,
                    Lifetime = 1.0f
                });
                return;

            case MatchSetupResult.EmptyTeam:
                var emptyTeamData = matchData.Teams.Find(x => x.PlayerIndices.All(x => x == -1));
                var emptyTeamIndex = matchData.Teams.IndexOf(emptyTeamData);
                PopupManager.Instance.ShowPopup<MessagePopup>(1, new PopupConfiguration()
                {
                    Message = $"<color=#ff6666>'팀{emptyTeamIndex}'에 플레이어가 존재하지 않습니다.</color>",
                    UsingBlocker = true,
                    Lifetime = 1.0f
                });
                return;

            case MatchSetupResult.Failed:
                PopupManager.Instance.ShowPopup<MessagePopup>(1, new PopupConfiguration()
                {
                    Message = $"<color=#ff6666>알 수 없는 에러.</color>",
                    UsingBlocker = true,
                    Lifetime = 1.0f
                });
                return;

            case MatchSetupResult.Success:
            default:
                break;
        }

        return;
    }

    /// <summary>
    /// Validates match data, persists player names, and loads the IngameOverlay scene.
    /// </summary>
    private void StartMatch()
    {
        var resultCode = form.Validate();
        if (resultCode != MatchSetupResult.Success)
        {
            ShowErrorPopup(resultCode);
            return;
        }

        form.RemoveEmptyPlayerSlots();
        form.Submit();

        MatchDataManager.Instance.SelectedPresetIndex = form.Data.Index;
        SceneManager.LoadScene(SceneName.IngameOverlay);

        return;
    }

    protected override void OnDestroy()
    {
        if (Instance == this)
            Instance = null;

        base.OnDestroy();

        return;
    }

}
