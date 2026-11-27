using System.Reflection;
using TMPro;
using UnityEngine;
using MatchSetupResult = MatchSetupForm.MatchSetupResult;

[Prefab("Prefabs/PlayerCardEditor")]
[AddComponentMenu("Common/PlayerCard/Form")]
public class PlayerViewEditorForm : UIForm<MatchPlayer, MatchSetupResult>
{
    public MatchSetupForm MatchSetupForm;
    
    [SerializeField] private PlayerView playerView;
    
    public PlayerViewDraggable Draggable;
    public bool IsDraggable => (Draggable != null) && (Draggable.enabled);
    
    public FactionSelector FactionSelector;
    public HeroSelector HeroSelector;

    [SerializeField] private TMP_InputField playerNameInputField;
    [SerializeField] private PlayerNameAutoCompletionList playerNameAutoCompletionList;

    public string FactionName
    {
        get => Data.FactionName;
        set => ChangeFaction(value);
    }

    public string HeroName
    {
        get => Data.HeroName;
        set => ChangeHero(value);
    }

    public string PlayerName
    {
        get => Data.Name;
        set => ChangePlayerName(value);
    }

    private void Awake()
    {
        if (playerView == null)
            playerView = GetComponent<PlayerView>();

        playerNameInputField.onSelect.AddListener((value) =>
        {
            if (value == "")
                return;

            ShowPlayerNameAutoCompletion(value);
        });
        playerNameInputField.onValueChanged.AddListener((value) =>
        {
            ShowPlayerNameAutoCompletion(value);

            MatchSetupForm.IsDirty = true;
        });

        return;
    }

    public override void SetData(MatchPlayer data)
    {
        Data = data;
        playerView.SetData(Data);
        playerNameInputField.SetTextWithoutNotify(Data.Name);

        return;
    }

    public void ToggleFactionSelector()
    {
        if (FactionSelector.gameObject.activeSelf)
        {
            FactionSelector.Close();
            return;
        }

        FactionSelector.Open(Data, (factionData) =>
        {
            ChangeFaction(factionData.Name);
            FactionSelector.Close();
        });
        FactionSelector.AttachTo((RectTransform)playerView.FactionSymbol.transform);
        HeroSelector.Close();

        return;
    }

    public void ToggleHeroSelector()
    {
        if (HeroSelector.gameObject.activeSelf)
        {
            HeroSelector.Close();
            return;
        }

        HeroSelector.Open(Data, (heroData) =>
        {
            ChangeHero(heroData.Name);
            HeroSelector.Close();
        });
        HeroSelector.AttachTo((RectTransform)playerView.FactionSymbol.transform);
        FactionSelector.Close();

        return;
    }

    public void ChangeFaction(string factionName)
    {
        var factionData = FactionDataLoader.Instance.GetFactionByName(factionName);

        Data.FactionName = factionData.Name;

        if (playerView.FactionSymbol != null)
            playerView.FactionSymbol.texture = factionData.SymbolTexture;
        
        MatchSetupForm.IsDirty = true;

        var heroName = FactionDataLoader.Instance.GetRandomHeroName(factionData.Name);
        ChangeHero(heroName);

        return;
    }

    public void ChangeHero(string heroName)
    {
        var factionData = FactionDataLoader.Instance.GetFactionByName(FactionName);
        var heroData = FactionDataLoader.Instance.GetHeroByName(FactionName, heroName);

        Data.HeroName = heroData.Name;

        if (playerView.HeroPortrait != null)
            playerView.HeroPortrait.texture = heroData.PortraitTexture;

        MatchSetupForm.IsDirty = true;

        return;
    }

    public void ChangePlayerName(string playerName)
    {
        if (playerNameInputField != null)
            playerNameInputField.text = playerName;

        Data.Name = playerName;

        MatchSetupForm.IsDirty = true;

        return;
    }

    /// <summary>
    /// Positions the auto-completion list below the input field and refreshes candidates.
    /// </summary>
    private void ShowPlayerNameAutoCompletion(string keyword)
    {
        if (playerNameAutoCompletionList == null)
        {
            playerNameAutoCompletionList = Instantiate(
                typeof(PlayerNameAutoCompletionList)
                    .GetCustomAttribute<PrefabAttribute>()
                    .GetAsset<PlayerNameAutoCompletionList>(),
                MatchSetup.Instance.transform
            );
        }

        playerNameAutoCompletionList.gameObject.SetActive(true);
        playerNameAutoCompletionList.Refresh(keyword);

        playerNameAutoCompletionList.AttachTo(playerNameInputField);

        return;
    }

    public override MatchSetupResult Validate()
    {
        if (Data.FactionName == "")
            return MatchSetupResult.NoFactionSelected;

        if (Data.HeroName == "")
            return MatchSetupResult.NoHeroSelected;

        if (string.IsNullOrEmpty(Data.Name) || string.IsNullOrWhiteSpace(Data.Name))
            return MatchSetupResult.EmptyPlayerName;

        if (Data.PlayerIndex == -1 || Data.TeamIndex == -1)
            return MatchSetupResult.Failed;

        return MatchSetupResult.Success;
    }

}