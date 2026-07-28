using TMPro;

[Prefab("Prefabs/Popups/PopupMessage")]
public class PopupMessage : Popup
{
    public TextMeshProUGUI Text;

    public override void ApplyPopupConfig()
    {
        Text.text = Config.Message;
    }
}
