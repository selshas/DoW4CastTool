using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

public class PlayerSlot_new : DraggableUIElementReceiver<PlayerCardDraggable, PlayerSlot_new>
{
    [SerializeField] private GameObject emptyStateGroup;
    [SerializeField] private GameObject occupiedStateGroup;
    [SerializeField] private GameObject swapGuide;
    
    public GameObject LoadoutSpace;

    public Button AddPlayerButton;

    public bool IsLocked = false;
    public PlayerCard AttachedPlayerCard { get; private set; }

    public bool IsEmpty
        => (AttachedPlayerCard == null);

    private void Start()
    {
        OnItemDropped = (draggable, receiver) =>
        {
            if (IsLocked)
                return false;

            if (draggable.PlayerCard.AttachedSlot == receiver)
                return false;
            
            if (receiver.AttachedPlayerCard != null)
                draggable.PlayerCard.AttachedSlot.SwapPlayerCard(receiver);
            else
                AttachPlayerCard(draggable.PlayerCard);
            
            return true;
        };

        OnItemHover.AddListener((draggable, receiver) =>
        {
            receiver.swapGuide.SetActive(true);
        });

        OnItemLeave.AddListener((draggable, receiver) =>
        {
            receiver.swapGuide.SetActive(false);
        });
    }

    public PlayerCard CreatePlayerCard(MatchPlayer playerData)
    {
        var prefabPath = typeof(PlayerCard).GetCustomAttribute<PrefabAttribute>().PrefabPath;
        var playerCardObj = Resources.Load<GameObject>(prefabPath);
        var playerCard = playerCardObj.GetComponent<PlayerCard>();
        playerCard.SetData(playerData);

        return playerCard;
    }

    public void AttachPlayerCard(PlayerCard playerCard)
    {
        if (playerCard.AttachedSlot != null)
            playerCard.AttachedSlot.RemovePlayerCard();
        
        AttachedPlayerCard = playerCard;

        occupiedStateGroup.SetActive(playerCard != null);
        emptyStateGroup.SetActive(playerCard == null);

        if (playerCard == null)
            return;

        playerCard.AttachedSlot = this;

        var playerCardTransform = (RectTransform)playerCard.transform;
        playerCardTransform.MakeFit((RectTransform)occupiedStateGroup.transform);
    }

    public void RemovePlayerCard()
    {
        if (AttachedPlayerCard == null)
            throw new MissingReferenceException($"There's no attached {nameof(PlayerCard)} at the {nameof(PlayerSlot)}.");

        AttachedPlayerCard.AttachedSlot = null;
        AttachedPlayerCard = null;

        occupiedStateGroup.SetActive(false);
        emptyStateGroup.SetActive(true);

        Destroy(AttachedPlayerCard);
    }

    private PlayerCard DetachPlayerCard()
    {
        var playerCard = AttachedPlayerCard;
        playerCard.AttachedSlot = null;

        AttachedPlayerCard = null;

        return playerCard;
    }

    public void SwapPlayerCard(PlayerSlot_new dstSlot)
    {
        var srcSlot = this;
        if (srcSlot == dstSlot)
            return;

        var srcCard = srcSlot.DetachPlayerCard();
        var dstCard = dstSlot.DetachPlayerCard();

        srcSlot.AttachPlayerCard(dstCard);
        dstSlot.AttachPlayerCard(srcCard);
    }
}
