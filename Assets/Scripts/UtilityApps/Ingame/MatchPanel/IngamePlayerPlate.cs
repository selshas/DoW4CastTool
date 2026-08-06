using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class IngamePlayerPlate : MonoBehaviour, IPointerClickHandler
{
    public int PlayerId 
    {
        get => playerId;
        set => LoadPlayerData(MatchDataManager.Instance.GetPlayerData(playerId));
    }
    private int playerId;

    private MatchPlayer playerData;

    [SerializeField] private TextMeshProUGUI nameText;
    [SerializeField] private RawImage factionSymbol;
    [SerializeField] private RawImage heroPortrait;

    private IngameTeamPlate teamPlate;

    private UIEffector_Greyscale greyscaleEffector;

    /// <summary>
    /// Caches all child Graphics, their original colors and materials, and prepares the greyscale material.
    /// </summary>
    private void Awake()
    {
        teamPlate = GetComponentInParent<IngameTeamPlate>();
        greyscaleEffector = GetComponent<UIEffector_Greyscale>();

        return;
    }

    public void LoadPlayerData(MatchPlayer playerData)
    {
        this.playerData = playerData;
        playerId = playerData.PlayerId;

        nameText.text = playerData.Name;

        var factionData = FactionDataLoader.Instance.GetByName(playerData.FactionName);
        if (factionData == null || !factionData.Heroes.TryGetValue(playerData.HeroName, out var heroData))
        {
            factionSymbol.texture = FactionDataLoader.Instance.FactionSymbolPlaceholderTexture;
            heroPortrait.texture = FactionDataLoader.Instance.HeroPortraitPlaceholderTexture;

            return;
        }

        factionSymbol.texture = factionData.SymbolTexture;
        heroPortrait.texture = heroData.PortraitTexture;

        return;
    }

    /// <summary>
    /// Toggles dark-greyscale dim on left click.
    /// </summary>
    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left)
            return;

        greyscaleEffector.enabled = !greyscaleEffector.enabled;

        if (teamPlate != null)
            teamPlate.EvaluateDimState();

        return;
    }
}
