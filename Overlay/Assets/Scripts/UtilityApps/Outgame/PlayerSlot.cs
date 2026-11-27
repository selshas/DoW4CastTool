using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.GraphicsBuffer;

public class PlayerSlot : DraggableUIElementReceiver<PlayerViewDraggable, PlayerSlot>
{
    [Header("Sub Elements")]
    [SerializeField] private GameObject emptyStateGroup;
    [SerializeField] private GameObject occupiedStateGroup;
    [SerializeField] private GameObject swapGuide;

    [SerializeField] private RectTransform layoutDesignator;

    public int TeamIndex = -1;
    public int SlotIndex = -1;

    public GameObject LoadoutSpace;

    public Button AddPlayerButton;
    public PlayerView AttachedPlayerView { get; private set; }
    
    [Header("Parent Form")]
    public MatchSetupForm MatchSetupForm;

    private void Start()
    {
        OnItemDropped = (draggable, receiver) =>
        {
            if (draggable.PlayerView.AttachedSlot == receiver)
                return false;

            var srcSlot = draggable.PlayerView.AttachedSlot;
            var dstSlot = receiver;
            MatchSetupForm.SwapPlayerSlots(srcSlot.TeamIndex, srcSlot.SlotIndex, receiver.TeamIndex, receiver.SlotIndex);

            if (receiver.AttachedPlayerView != null)
                draggable.PlayerView.AttachedSlot.SwapPlayerView(receiver);
            else
                AttachPlayerView(draggable.PlayerView);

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

        return;
    }

    private void OnEnable()
    {
        LayoutRebuilder.ForceRebuildLayoutImmediate(layoutDesignator);

        return;
    }

    public void AttachPlayerView(PlayerView playerView)
    {
        if (playerView.AttachedSlot != null)
            playerView.AttachedSlot.RemovePlayerView();
        
        AttachedPlayerView = playerView;

        occupiedStateGroup.SetActive(playerView != null);
        emptyStateGroup.SetActive(playerView == null);

        if (playerView == null)
            return;

        playerView.AttachedSlot = this;

        var playerViewTransform = (RectTransform)playerView.transform;
        playerViewTransform.MakeFit((RectTransform)occupiedStateGroup.transform);

        return;
    }

    public void RemovePlayerView()
    {
        if (AttachedPlayerView == null)
            throw new MissingReferenceException($"There's no attached {nameof(PlayerView)} at the {nameof(PlayerSlot)}.");

        AttachedPlayerView.AttachedSlot = null;
        AttachedPlayerView = null;

        occupiedStateGroup.SetActive(false);
        emptyStateGroup.SetActive(true);

        Destroy(AttachedPlayerView);

        return;
    }

    public PlayerView DetachPlayerView()
    {
        var playerCard = AttachedPlayerView;
        playerCard.AttachedSlot = null;

        AttachedPlayerView = null;

        occupiedStateGroup.SetActive(false);
        emptyStateGroup.SetActive(true);

        return playerCard;
    }

    public void RebuildLayout()
    {
        var layoutGroups = GetComponentsInChildren<ILayoutGroup>();
        for (var i = layoutGroups.Length - 1; i >= 0; i--)
        {
            var target = (RectTransform)((Component)layoutGroups[i]).transform;
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)((Component)layoutGroups[i]).transform);
        }

        LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)occupiedStateGroup.transform);
        LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)occupiedStateGroup.transform.parent);

        return;
    }

    public void SwapPlayerView(PlayerSlot dstSlot)
    {
        var srcSlot = this;
        if (srcSlot == dstSlot)
            return;

        var srcCard = srcSlot.DetachPlayerView();
        var dstCard = dstSlot.DetachPlayerView();

        srcSlot.AttachPlayerView(dstCard);
        dstSlot.AttachPlayerView(srcCard);

        return;
    }

}