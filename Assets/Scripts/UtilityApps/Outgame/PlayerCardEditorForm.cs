using System.Collections.Generic;
using TMPro;
using UnityEngine;

[Prefab("Prefabs/PlayerCardEditor")]
[AddComponentMenu("Common/PlayerCard/Form")]
public class PlayerCardEditorForm : UIForm<int>
{
    [SerializeField] private PlayerCard playerCard;
    
    public PlayerCardDraggable Draggable;
    public bool IsDraggable => (Draggable != null) && (Draggable.enabled);
    
    public FactionSelector FactionSelector;
    public HeroSelector HeroSelector;

    [SerializeField] private TMP_InputField playerNameInputField;

    private string factionName;
    public string FactionName
    {
        get => factionName;
        set => ChangeFaction(value);
    }

    private string heroName;
    public string HeroName
    {
        get => heroName;
        set => ChangeHero(value);
    }

    private string playerName;
    public string PlayerName
    {
        get => playerName;
        set => ChangePlayerName(value);
    }

    private void Awake()
    {
        if (playerCard == null)
            playerCard = GetComponent<PlayerCard>();
    }

    public void OpenFactionSelector()
    {
        var groupData = TournamentGroupView.Instance.GetCurrentGroupData();
        var playerData = groupData.Players[Data];

        FactionSelector.Open(playerData, (factionData) =>
        {
            ChangeFaction(factionData.Name);
            FactionSelector.Close();
        });
        FactionSelector.AttachTo((RectTransform)playerCard.factionSymbol.transform);
        HeroSelector.Close();
    }

    public void OpenHeroSelector()
    {
        var groupData = TournamentGroupView.Instance.GetCurrentGroupData();
        var playerData = groupData.Players[Data];

        HeroSelector.Open(playerData, (heroData) =>
        {
            ChangeHero(heroData.Name);
            HeroSelector.Close();
        });
        HeroSelector.AttachTo((RectTransform)playerCard.factionSymbol.transform);
        FactionSelector.Close();
    }

    public void ChangeFaction(string factionName)
    {
        this.factionName = factionName;
        this.heroName = FactionDataLoader.Instance.GetRandomHeroName(factionName);

        var factionData = FactionDataLoader.Instance.GetByName(factionName);
        var heroData = factionData.Heroes[heroName];

        if (playerCard.factionSymbol != null)
            playerCard.factionSymbol.texture = factionData.SymbolTexture;

        if (playerCard.heroPortrait != null)
            playerCard.heroPortrait.texture = heroData.PortraitTexture;

        var groupData = TournamentGroupView.Instance.GetCurrentGroupData();
        var playerData = groupData.Players[Data];

        playerData.FactionName = factionName;
        playerData.HeroName = heroName;
    }

    public void ChangeHero(string heroName)
    {
        this.heroName = heroName;

        var factionData = FactionDataLoader.Instance.GetByName(factionName);
        if (!factionData.Heroes.TryGetValue(heroName, out var heroData))
            throw new KeyNotFoundException($"Faction '{factionName}' doen't have '{heroName}' as a hero.");

        if (playerCard.heroPortrait != null)
            playerCard.heroPortrait.texture = heroData.PortraitTexture;

        var groupData = TournamentGroupView.Instance.GetCurrentGroupData();
        var playerData = groupData.Players[Data];

        playerData.HeroName = heroName;
    }

    public void ChangePlayerName(string playerName)
    {
        if (playerNameInputField != null)
            playerNameInputField.text = playerName;

        var groupData = TournamentGroupView.Instance.GetCurrentGroupData();
        var playerData = groupData.Players[Data];

        playerData.Name = playerName;
    }

    public override void SetData(int playerIndex)
    {
        Data = playerIndex;

        var groupData = TournamentGroupView.Instance.GetCurrentGroupData();
        var playerData = groupData.Players[Data];

        PlayerName = playerData.Name;
        FactionName = playerData.FactionName;
        HeroName = playerData.HeroName;
    }

    public void UseLoadoutEditor(bool value)
    {
        playerCard.SetLoadoutVisibility(value);
    }
}