using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;

[Prefab("Prefabs/Popups/MatchStartPopup")]
public class MatchStartPopup : Popup
{
    [SerializeField] private TextMeshProUGUI countdownText;

    public float Timer = 5.0f;
    private int countdown = 0;

    private void Update()
    {
        var countdown = Mathf.RoundToInt(Lifetime);
        if (this.countdown == countdown)
            return;

        this.countdown = countdown;
        countdownText.text = countdown.ToString();

        return;
    }

    public override void OnClosed()
    {
        SceneManager.LoadScene(SceneName.IngameOverlay);

        return;
    }

}
