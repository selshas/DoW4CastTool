using TMPro;
using UnityEngine;
using UnityEngine.UI;

[Prefab("Prefabs/Popups/PopupWindow")]
public class PopupWindow : Popup
{
    public TextMeshProUGUI Title;
    public TextMeshProUGUI Message;

    public RectTransform ButtonContainer;

    public Button Button_Close;

    public override void ApplyPopupConfig()
    {
        Title.text = Config.Title;
        Message.text = Config.Message;

        var uiItemList = new UIItemList<PopupConfiguration.Button>(ButtonContainer, Config.Buttons, (child, data, index) => 
        {
            var button = child.GetComponent<Button>();
            if (button == null || data.onClick == null)
                return;

            var popup = this;
            var onClick = data.onClick;
            button.onClick.AddListener(() => onClick(popup));
        });

        if (Button_Close != null)
            Button_Close.onClick.AddListener(Close);
    }
}
