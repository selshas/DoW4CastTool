using System.Collections.Generic;
using TMPro;
using UnityEngine.UI;

public class TournamentGroupEditorForm : UIForm<Tournament.Group>
{
    private int id = -1;

    public TMP_InputField InputField_Title;
    public TMP_Dropdown Dropdown_TeamSize;
    public TMP_Dropdown Dropdown_TargetScore;
    public TMP_InputField InputField_EntryCount;

    private static List<byte> teamSizes = new List<byte>()
    {
        1, 2, 3, 4
    };
    private static List<byte> targetScores = new List<byte>()
    {
        1, 2, 3, 4
    };

    public Toggle[] Toggles_LoadoutRule;

    public void LoadGroupData(int groupId)
    {
        var groupData = TournamentDataLoader.Instance.Groups[groupId];
        LoadGroupData(groupData);
    }

    private TournamentLoadoutRule GetSelectedLoadoutRule()
    {
        var i = 0;
        while (i < Toggles_LoadoutRule.Length)
        {
            if (Toggles_LoadoutRule[i].isOn)
                break;

            i++;
        }

        return (TournamentLoadoutRule)i;
    }

    public void LoadGroupData(Tournament.Group groupData)
    {
        id = groupData.Id;

        InputField_Title.text = groupData.Title;
        Dropdown_TeamSize.value = teamSizes.IndexOf(groupData.TeamSize);
        Dropdown_TargetScore.value = teamSizes.IndexOf(groupData.TargetScore);
        InputField_EntryCount.text = groupData.InitialEntryCount.ToString();

        for (var i = 0; i < Toggles_LoadoutRule.Length; i++)
            Toggles_LoadoutRule[i].isOn = ((int)groupData.LoadoutRule == i);
    }

    public override void SetData(Tournament.Group data)
    {
        base.SetData(data);

        if (data == null)
        {
            id = -1;
            Toggles_LoadoutRule[0].isOn = true;
        }
        else
        {
            id = data.Id;

            InputField_Title.text = data.Title;
            Dropdown_TeamSize.value = teamSizes.IndexOf(data.TeamSize);
            InputField_EntryCount.text = data.InitialEntryCount.ToString();

            for (var i = 0; i < Toggles_LoadoutRule.Length; i++)
                Toggles_LoadoutRule[i].isOn = ((int)data.LoadoutRule == i);
        }
    }

    public override void Submit()
    {
        if (id < 0)
        {
            if (!CreateNewGroup())
                return;
        }
        else
        {
            if (!ModifyExistingGroup())
                return;
        }

        base.Submit();

        TournamentGroupList.Instance.Refresh();
    }

    public bool ValidateInputs()
    {
        var title = InputField_Title.text;
        if (title == "")
        {
            ShowAssertPopup("<color=\"red\">타이틀을 입력 해주십시오.</color>");
            return false;
        }

        var teamSize = teamSizes[Dropdown_TeamSize.value];

        if (!byte.TryParse(InputField_EntryCount.text, out var entryCount))
        {
            ShowAssertPopup("<color=\"red\">엔트리 개수는 숫자만 입력 할 수 있습니다.</color>");
            return false;
        }

        return true;
    }

    public bool CreateNewGroup()
    {
        if (!ValidateInputs())
            return false;

        var title = InputField_Title.text;
        var teamSize = teamSizes[Dropdown_TeamSize.value];
        var entryCount = byte.Parse(InputField_EntryCount.text);
        var loadoutRule = GetSelectedLoadoutRule();
        var targetScore = teamSizes[Dropdown_TargetScore.value];

        var groupData = TournamentManager.Instance.CreateNewGroup(title, teamSize, entryCount, targetScore, loadoutRule);

        return true;
    }

    public bool ModifyExistingGroup()
    {
        if (!ValidateInputs())
            return false;

        var title = InputField_Title.text;
        var teamSize = teamSizes[Dropdown_TeamSize.value];
        var entryCount = byte.Parse(InputField_EntryCount.text);
        var loadoutRule = GetSelectedLoadoutRule();

        var groupData = TournamentManager.Instance.ModifyExistingGroup(id, title, teamSize, entryCount, loadoutRule);
        if (groupData.IsOngoing)
            ShowAssertPopup("<color=\"red\">이미 경기를 진행중인 그룹은 편집 할 수 없습니다.</color>");

        return true;
    }

    public void ShowAssertPopup(string message)
    {
        PopupManager.Instance.ShowPopup<MessagePopup>(1, new PopupConfiguration()
        {
            Lifetime = 1.0f,
            Message = message,
        });
    }

}