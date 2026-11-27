using UnityEngine;
using UnityEngine.UI;
using TMPro;

[Prefab("Prefabs/PlayerCard")]
[AddComponentMenu("Common/PlayerCard/PlayerCard")]
public partial class PlayerView : MonoBehaviour
{
    public MatchPlayer PlayerData { get; private set; }
    public PlayerSlot AttachedSlot;

    public RectTransform Loadout;
    public RawImage FactionSymbol;
    public RawImage HeroPortrait;
    
    public TextMeshProUGUI PlayerNameLabel;

    public ComponentValueCache<Selectable, bool> LoadoutActiveStateCache;

    private void Awake()
    {
        LoadoutActiveStateCache = new ComponentValueCache<Selectable, bool>(Loadout.gameObject);
        LoadoutActiveStateCache.OnCache = (component) =>
        {
            var value = component.enabled;
            component.enabled = false;
            return value;
        };
        LoadoutActiveStateCache.OnRestore = (component, value) =>
        {
            component.enabled = value;
        };

        return;
    }

    public virtual void SetData(MatchPlayer playerData)
    {
        if (playerData == null)
            return;

        this.PlayerData = playerData;

        var factionData = FactionDataLoader.Instance.GetFactionByName(playerData.FactionName);
        var heroData = factionData.Heroes[playerData.HeroName];

        if (FactionSymbol != null)
            FactionSymbol.texture = factionData.SymbolTexture;

        if (HeroPortrait != null)
            HeroPortrait.texture = heroData.PortraitTexture;

        if (PlayerNameLabel != null)
            PlayerNameLabel.text = playerData.Name;

        return;
    }

    public void SetLoadoutVisibility(bool value)
    { 
        Loadout.gameObject.SetActive(value);
        LoadoutActiveStateCache.SetState(value); // Not just its visibility, prevent modification also by deactivating components.

        return;
    }

}