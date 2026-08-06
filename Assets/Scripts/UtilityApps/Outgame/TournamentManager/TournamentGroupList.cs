using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TournamentGroupList : SingletonBehaviour<TournamentGroupList>
{
    public RectTransform groupButtonContainer;

    public GameObject Prefab_TournamentGroupButton;
    private Button CreateGroupButton;

    private UIItemList<Tournament.Group> groupUIItemList;

    protected override void OnInitialize()
    {
        Refresh();

        return;
    }

    public void Refresh()
    {
        var groups = TournamentDataLoader.Instance.Groups.Values.ToArray();

        if (groupUIItemList == null)
        {
            groupUIItemList = new UIItemList<Tournament.Group>(groupButtonContainer, groups, (child, data, index) =>
            {
                var button = child.GetComponent<Button>();
                button.onClick.AddListener(() => OpenGroupView(data.Id));

                var titleText = child.Find("Text_Title").GetComponent<TextMeshProUGUI>();
                titleText.text = data.Title;
            });
        }
        else
        {
            groupUIItemList.Clear();
            groupUIItemList.UpdateItems(groups);
        }

        AddNewTournamentButton();

        return;
    }

    public void OpenGroupView(int groupId)
    {
        TournamentGroupList.Instance.gameObject.SetActive(false);
        TournamentGroupView.Instance.gameObject.SetActive(true);

        TournamentGroupView.Instance.LoadData(groupId);

        return;
    }

    public void OpenEditor(Tournament.Group groupData = null)
    {
        var editor = PopupManager.Instance.ShowPopup<TournamentGroupEditorPopup>(0, new PopupConfiguration() 
        {
            Veiling = true,
            UsingBlocker = true,
        });

        editor.Form.SetData(groupData);

        return;
    }

    private void AddNewTournamentButton()
    {
        var createGroupButtonObject = Instantiate(Prefab_TournamentGroupButton, groupButtonContainer);
        CreateGroupButton = createGroupButtonObject.GetComponent<Button>();
        CreateGroupButton.onClick.AddListener(() => OpenEditor());
        CreateGroupButton.transform.SetSiblingIndex(1);

        return;
    }
}
