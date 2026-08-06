using UnityEngine.UI;

[Prefab("Prefabs/Tournament/Popups/TournamentGroupEditor")]
public class TournamentGroupEditorPopup : Popup
{
    public Button SubmitButton;
    public Button CloseButton;

    public TournamentGroupEditorForm Form;

    public void Start()
    {
        Form = GetComponent<TournamentGroupEditorForm>();
        Form.OnSubmit.AddListener((groupData) => Close());

        SubmitButton.onClick.AddListener(Form.Submit);
        CloseButton.onClick.AddListener(Close);
    }

}