public class PlayerCardDraggable : DraggableUIElement<PlayerCardDraggable, PlayerSlot_new>
{
    public PlayerCard PlayerCard;

    public void RevertPosition()
    {
        if (PlayerCard.AttachedSlot == null)
            return;

        PlayerCard.AttachedSlot.AttachPlayerCard(PlayerCard);
    }
}