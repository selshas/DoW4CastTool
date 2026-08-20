using UnityEngine;
using UnityEngine.UI;
using TMPro;

[Prefab("Prefabs/PlayerCard")]
[AddComponentMenu("Common/PlayerCard/PlayerCard")]
public partial class PlayerView : MonoBehaviour
{
    public MatchPlayer playerData { get; private set; }
    public PlayerSlot AttachedSlot;

    public RectTransform Loadout;
    public RawImage factionSymbol;
    public RawImage heroPortrait;
    
    public TextMeshProUGUI playerNameLabel;

    public ComponentValueCache<Selectable, bool> loadoutActiveStateCache;

    private void Awake()
    {
        loadoutActiveStateCache = new ComponentValueCache<Selectable, bool>(Loadout.gameObject);
        loadoutActiveStateCache.OnCache = (component) =>
        {
            var value = component.enabled;
            component.enabled = false;
            return value;
        };
        loadoutActiveStateCache.OnRestore = (component, value) =>
        {
            component.enabled = value;
        };

        return;
    }

    public virtual void SetData(MatchPlayer playerData)
    {
        if (playerData == null)
            return;

        this.playerData = playerData;

        var factionData = FactionDataLoader.Instance.GetFactionByName(playerData.FactionName);
        var heroData = factionData.Heroes[playerData.HeroName];

        playerNameLabel.text = playerData.FactionName;

        if (factionSymbol != null)
            factionSymbol.texture = factionData.SymbolTexture;

        if (heroPortrait != null)
            heroPortrait.texture = heroData.PortraitTexture;

        if (playerNameLabel != null)
            playerNameLabel.text = playerData.Name;

        return;
    }

    public void SetLoadoutVisibility(bool value)
    { 
        Loadout.gameObject.SetActive(value);
        loadoutActiveStateCache.SetState(value); // Not just its visibility, prevent modification also by deactivating components.

        return;
    }

}