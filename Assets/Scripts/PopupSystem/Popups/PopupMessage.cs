using TMPro;

[Prefab("Prefabs/Popups/PopupMessage")]
public class PopupMessage : Popup
{
    public TextMeshProUGUI Text;

    public override void OnInitialize()
    {
        Text.text = Config.Message;
    }
}
