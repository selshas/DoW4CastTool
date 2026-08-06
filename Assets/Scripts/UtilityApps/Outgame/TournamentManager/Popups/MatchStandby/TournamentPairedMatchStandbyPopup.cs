[Prefab("Prefabs/Tournament/Popups/TournamentPairedMatchStandby")]
public class TournamentPairedMatchStandbyPopup : Popup
{
    public TournamentPairedMatchStandbyForm Form;

    private void Awake()
    {
        Form = GetComponent<TournamentPairedMatchStandbyForm>();
        Form.OnSubmit.AddListener((node) => Close());
    }

}