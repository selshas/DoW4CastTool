using UnityEngine;
using UnityEngine.UI;
using TMPro;

[Prefab("Prefabs/Popups/ConfirmationPopup")]
public class ConfirmationPopup : Popup
{
    [SerializeField] private TextMeshProUGUI message;
    [SerializeField] private RectTransform buttonGroup;

    private UIItemList<PopupConfiguration.Button> buttonList;

    public override void ApplyPopupConfig()
    {
        base.ApplyPopupConfig();

        message.text = Config.Message;

        if (buttonList == null)
        {
            buttonList = new UIItemList<PopupConfiguration.Button>(buttonGroup, Config.Buttons, (child, buttonCfg, index) =>
            {
                var button = child.GetComponent<Button>();

                var colors = button.colors;
                colors.normalColor = buttonCfg.Color;
                button.colors = colors;

                var label = child.GetComponentInChildren<TextMeshProUGUI>();
                label.text = buttonCfg.Label;

                button.onClick.RemoveAllListeners();
                button.onClick.AddListener(() => buttonCfg.OnClick(this));
            });
        }
        else
        {
            buttonList.Clear();
            buttonList.UpdateItems(Config.Buttons);
        }

        return;
    }

}