using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class IngameTeamBoard_Player : MonoBehaviour, IPointerClickHandler
{
    public int PlayerIndex 
    {
        get => playerIndex;
        set => SetData(MatchDataManager.Instance.MatchData.Players[value]);
    }
    private int playerIndex;

    private MatchPlayer playerData;

    [SerializeField] private TextMeshProUGUI nameText;
    [SerializeField] private RawImage factionSymbol;
    [SerializeField] private RawImage heroPortrait;

    private IngameTeamBoard teamBoard;

    private UIEffector_Greyscale greyscaleEffector;

    /// <summary>
    /// Caches all child Graphics, their original colors and materials, and prepares the greyscale material.
    /// </summary>
    private void Awake()
    {
        teamBoard = GetComponentInParent<IngameTeamBoard>();
        greyscaleEffector = GetComponent<UIEffector_Greyscale>();

        return;
    }

    public void SetData(MatchPlayer playerData)
    {
        this.playerData = playerData;
        playerIndex = playerData.PlayerIndex;

        nameText.text = playerData.Name;

        var factionData = FactionDataLoader.Instance.GetFactionByName(playerData.FactionName);
        if (factionData == null || !factionData.Heroes.TryGetValue(playerData.HeroName, out var heroData))
        {
            factionSymbol.texture = FactionDataLoader.Instance.FactionSymbolPlaceholderTexture;
            heroPortrait.texture = FactionDataLoader.Instance.HeroPortraitPlaceholderTexture;

            return;
        }

        factionSymbol.texture = factionData.SymbolTexture;
        heroPortrait.texture = heroData.PortraitTexture;

        LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)transform);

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

        if (teamBoard != null)
            teamBoard.EvaluateDimState();

        return;
    }
}
