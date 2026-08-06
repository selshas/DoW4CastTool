using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class PlayerPlate : MonoBehaviour
{
    [SerializeField] private Button button_Remove;

    [SerializeField] private Toggle toggle_factionSelection;
    [SerializeField] private Toggle toggle_heroSelection;

    [SerializeField] private RawImage image_Faction;
    [SerializeField] private RawImage image_Hero;

    [SerializeField] private TMP_InputField inputField_PlayerName;

    private Canvas rootCanvas;
    private RectTransform rectTransform;
    private CanvasGroup canvasGroup;
    private PlayerSlot originSlot;
    private PlayerNameAutoCompletionList autoCompletionList;
    private Vector2 dragOffset;
    private int playerId = -1;

    public PlayerSlot OriginSlot => originSlot;
    public int PlayerId => playerId;
    public bool Dragging { get; private set; }

    /// <summary>
    /// Caches references and wires the remove button.
    /// </summary>
    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        rootCanvas = GetComponentInParent<Canvas>().rootCanvas;

        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null)
            canvasGroup = gameObject.AddComponent<CanvasGroup>();

        toggle_factionSelection.onValueChanged.AddListener((isOn) => 
        {
            if (!isOn)
            {
                MatchSetup.Instance.FactionSelector.Close();
                return;
            }

            var playerData = MatchDataManager.Instance.GetPlayerData(playerId);
            MatchSetup.Instance.FactionSelector.Open(playerData, (factionData) =>
            {
                MatchSetup.Instance.ChangeFaction(playerData.PlayerId, factionData.Name);
                MatchSetup.Instance.FactionSelector.Close();
            });
            MatchSetup.Instance.FactionSelector.AttachTo((RectTransform)toggle_factionSelection.transform);
        });
        toggle_heroSelection.onValueChanged.AddListener((isOn) =>
        {
            if (isOn)
            {
                MatchSetup.Instance.HeroSelector.Close();
                return;
            }
            
            var playerData = MatchDataManager.Instance.GetPlayerData(playerId);
            MatchSetup.Instance.HeroSelector.Open(playerData, (heroData) =>
            {
                MatchSetup.Instance.ChangeHero(playerData.PlayerId, heroData.Name);
                MatchSetup.Instance.HeroSelector.Close();
            });
            MatchSetup.Instance.HeroSelector.AttachTo((RectTransform)toggle_heroSelection.transform);
        });

        button_Remove.onClick.AddListener(() => MatchSetup.Instance.RemovePlayer(playerId, preventRefresh: false));
        inputField_PlayerName.onValueChanged.AddListener(OnPlayerNameChanged);
    }

    /// <summary>
    /// Syncs the input field text to the MatchPlayer data and triggers auto-completion.
    /// </summary>
    private void OnPlayerNameChanged(string value)
    {
        if (playerId < 0)
            return;

        MatchDataManager.Instance.GetPlayerData(playerId).Name = value;

        if (!string.IsNullOrEmpty(value))
            ShowAutoCompletion(value);
        else
            HideAutoCompletion();
    }

    /// <summary>
    /// Positions the auto-completion list below the input field and refreshes candidates.
    /// </summary>
    private void ShowAutoCompletion(string keyword)
    {
        if (autoCompletionList == null)
        { 
            autoCompletionList = Instantiate(
                typeof(PlayerNameAutoCompletionList)
                    .GetCustomAttribute<PrefabAttribute>()
                    .GetAsset<PlayerNameAutoCompletionList>(),
                MatchSetup.Instance.transform
            );
        }
        
        autoCompletionList.gameObject.SetActive(true);
        autoCompletionList.Refresh(keyword);

        autoCompletionList.AttachTo(inputField_PlayerName);
    }

    /// <summary>
    /// Hides the auto-completion list.
    /// </summary>
    private void HideAutoCompletion()
    {
        if (autoCompletionList == null)
            return;

        autoCompletionList.Close();
    }

    /// <summary>
    /// Sets the slot this plate originated from.
    /// </summary>
    public void SetOriginSlot(PlayerSlot slot)
    {
        originSlot = slot;
    }

    /// <summary>
    /// Sets the faction symbol and hero portrait from the player's data.
    /// </summary>
    public void ApplyPlayerData(MatchPlayer playerData)
    {
        playerId = playerData.PlayerId;

        var factionData = FactionDataLoader.Instance.GetByName(playerData.FactionName);
        if (factionData == null)
            return;

        if (factionData.SymbolTexture != null)
            image_Faction.texture = factionData.SymbolTexture;

        if (factionData.Heroes.TryGetValue(playerData.HeroName, out var heroData) && heroData.PortraitTexture != null)
            image_Hero.texture = heroData.PortraitTexture;
    }

    /// <summary>
    /// Detaches from the parent slot and begins floating over the canvas.
    /// </summary>
    public void OnHandleBeginDrag(PointerEventData eventData)
    {
        Dragging = true;
        SetRemoveButtonVisible(false);
        canvasGroup.blocksRaycasts = false;

        var slotRect = originSlot.GetComponent<RectTransform>();
        var slotSize = slotRect.rect.size;

        rectTransform.SetParent(rootCanvas.transform, true);
        rectTransform.SetAsLastSibling();

        rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        rectTransform.sizeDelta = slotSize;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            rootCanvas.transform as RectTransform,
            eventData.position,
            eventData.pressEventCamera,
            out var localPoint
        );

        dragOffset = (Vector2)rectTransform.localPosition - localPoint;
    }

    /// <summary>
    /// Follows the cursor while dragging.
    /// </summary>
    public void OnHandleDrag(PointerEventData eventData)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            rootCanvas.transform as RectTransform,
            eventData.position,
            eventData.pressEventCamera,
            out var localPoint
        );

        rectTransform.localPosition = localPoint + dragOffset;
    }

    /// <summary>
    /// Returns to the origin slot when the handle drag ends.
    /// </summary>
    public void OnHandleEndDrag(PointerEventData eventData)
    {
        Dragging = false;
        canvasGroup.blocksRaycasts = true;
        SetRemoveButtonVisible(true);

        ReturnToSlot();
    }

    /// <summary>
    /// Reattaches this plate to its origin slot as a child.
    /// </summary>
    public void ReturnToSlot()
    {
        if (originSlot == null)
            return;

        rectTransform.SetParent(originSlot.transform, false);
        rectTransform.anchorMin = Vector2.zero;
        rectTransform.anchorMax = Vector2.one;
        rectTransform.offsetMin = Vector2.zero;
        rectTransform.offsetMax = Vector2.zero;
    }

    /// <summary>
    /// Toggles the remove button's visibility and interactability.
    /// </summary>
    private void SetRemoveButtonVisible(bool visible)
    {
        button_Remove.gameObject.SetActive(visible);
    }
}
